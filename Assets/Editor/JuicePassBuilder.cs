using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Tools → Cloud Strike → Build Juice Pass (Assignment 13). Қайта іске қосуға болады (re-run safe).
//   1) бөлшек текстуралары мен материалдары (URP Particles/Unlit: additive ұшқын, alpha түтін/шаң, конфетти)
//   2) 8 бөлшек prefab-ы: Hit, Muzzle, Pickup, Heal, Death, Land, Win, Hurt  → Assets/Prefabs/FX
//   3) Resources/JuiceSettings (prefab-тар + шайқалу / hit stop сандары; бар болса — сандар сақталады)
//   4) Shader Graph CS_HitFlash: жаулар мен бастықтың материалдары соған көшеді (текстура, түс сақталады)
//   5) URP Volume профилі (Bloom, Color Adjustments, Vignette) әр сахнада + камерада Post Processing қосулы
// Batch: Unity.exe -batchmode -projectPath . -executeMethod JuicePassBuilder.RunBatch -quit
public static class JuicePassBuilder
{
    const string TexDir = "Assets/Texture/FX";
    const string MatDir = "Assets/Materials/FX";
    const string FlashMatDir = "Assets/Materials/HitFlash";
    const string FxDir = "Assets/Prefabs/FX";
    const string ShaderPath = "Assets/Shaders/CS_HitFlash.shadergraph";
    const string SettingsPath = "Assets/Resources/JuiceSettings.asset";
    const string ProfilePath = "Assets/Settings/JuiceVolumeProfile.asset";
    const string EnemyPrefabDir = "Assets/Prefabs/Enemies";

    static readonly string[] Scenes =
    {
        "Assets/Scenes/Main menu.unity",
        "Assets/Scenes/Level1_Outpost.unity",
        "Assets/Scenes/Level2_SkyIslands.unity",
        "Assets/Scenes/Level3_SpikeBridge.unity",
        "Assets/Scenes/Level4_BossArena.unity",
        "Assets/Scenes/Win.unity",
    };

    static Material matAdd, matAddRing, matSmoke, matConfetti;
    static readonly Dictionary<Material, Material> flashCache = new Dictionary<Material, Material>();
    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/Cloud Strike/Build Juice Pass (Assignment 13)")]
    public static void Run()
    {
        log.Clear();
        flashCache.Clear();
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();

        foreach (string d in new[] { TexDir, MatDir, FlashMatDir, FxDir, "Assets/Resources" }) EnsureFolder(d);

        BuildMaterials();
        var prefabs = BuildFxPrefabs();
        BuildSettings(prefabs);
        Shader sg = CheckShader();
        if (sg != null) ConvertEnemies(sg);
        VolumeProfile profile = BuildProfile();
        foreach (string s in Scenes) SetupScene(s, profile, sg);

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Scenes[1]);
        Debug.Log("[Juice Pass] done:\n  " + string.Join("\n  ", log));
    }

    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // ================= 1) текстуралар мен материалдар =================

    static void BuildMaterials()
    {
        Texture2D soft = MakeTexture("fx_soft", (x, y) => { float r = Mathf.Sqrt(x * x + y * y); float a = Mathf.Clamp01(1f - r); return a * a; });
        Texture2D ring = MakeTexture("fx_ring", (x, y) => { float r = Mathf.Sqrt(x * x + y * y); float d = (r - 0.78f) / 0.12f; return Mathf.Exp(-d * d); });
        Texture2D square = MakeTexture("fx_square", (x, y) => Mathf.Clamp01((0.92f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y))) * 20f));

        // additive түстер HDR (×3): bloom шегінен (1.8) асатын тек ұшқындар, платформалар емес
        matAdd = ParticleMat("FX_Additive", soft, true, new Color(3f, 3f, 3f, 1f));
        matAddRing = ParticleMat("FX_AdditiveRing", ring, true, new Color(2.5f, 2.5f, 2.5f, 1f));
        matSmoke = ParticleMat("FX_Smoke", soft, false, Color.white);
        matConfetti = ParticleMat("FX_Confetti", square, false, Color.white);
    }

    static Texture2D MakeTexture(string name, Func<float, float, float> alpha)
    {
        string path = $"{TexDir}/{name}.png";
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(u, v))));
            }
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ParticleMat(string name, Texture2D tex, bool additive, Color tint)
    {
        string path = $"{MatDir}/{name}.mat";
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1f);                                   // Transparent
        m.SetFloat("_Blend", additive ? 2f : 0f);                     // Additive / Alpha
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);                                      // екі жағы
        m.SetFloat("_ColorMode", 0f);                                 // vertex түсіне көбейту
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================= 2) бөлшек prefab-тары =================

    static Dictionary<FxKind, ParticleSystem> BuildFxPrefabs()
    {
        var map = new Dictionary<FxKind, ParticleSystem>();
        map[FxKind.Hit] = SavePrefab("FX_Hit", BuildHit);
        map[FxKind.Muzzle] = SavePrefab("FX_Muzzle", BuildMuzzle);
        map[FxKind.Pickup] = SavePrefab("FX_Pickup", r => BuildPickup(r, new Color(1f, 0.82f, 0.25f), new Color(1f, 0.55f, 0.1f), -0.4f));
        map[FxKind.Heal] = SavePrefab("FX_Heal", r => BuildPickup(r, new Color(1f, 0.35f, 0.45f), new Color(1f, 0.7f, 0.8f), -1.2f));
        map[FxKind.Death] = SavePrefab("FX_Death", BuildDeath);
        map[FxKind.Land] = SavePrefab("FX_Land", BuildLand);
        map[FxKind.Win] = SavePrefab("FX_Win", BuildWin);
        map[FxKind.Hurt] = SavePrefab("FX_Hurt", BuildHurt);
        return map;
    }

    static ParticleSystem SavePrefab(string name, Action<ParticleSystem> build)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        build(ps);
        string path = $"{FxDir}/{name}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        log.Add("prefab " + path);
        return saved.GetComponent<ParticleSystem>();
    }

    // ортақ баптау: бір рет «жарылады» (burst), әлем кеңістігінде, prefab масштабымен
    static ParticleSystem Setup(ParticleSystem ps, Material mat, int burst, float lifeMin, float lifeMax,
                                float speedMin, float speedMax, float sizeMin, float sizeMax, float duration = 0.5f)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.maxParticles = Mathf.Max(burst, 1) * 2;
        main.stopAction = ParticleSystemStopAction.None;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.maxParticleSize = 0.25f;     // камераға жақын келсе де экранның ¼-нен үлкен болмайды — жауды/батырманы жаппайды
        r.sortingFudge = 0f;
        return ps;
    }

    static ParticleSystem Child(ParticleSystem parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go.AddComponent<ParticleSystem>();
    }

    static void Shape(ParticleSystem ps, ParticleSystemShapeType type, float radius, float angle = 25f, float thickness = 1f)
    {
        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = type;
        sh.radius = radius;
        sh.angle = angle;
        sh.radiusThickness = thickness;
        sh.arc = 360f;
    }

    static void NoShape(ParticleSystem ps) { var sh = ps.shape; sh.enabled = false; }

    static Gradient Grad(Color a, Color b, float alphaStart = 1f)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                  new[] { new GradientAlphaKey(alphaStart, 0f), new GradientAlphaKey(alphaStart, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static void Fade(ParticleSystem ps, Color a, Color b, float alphaStart = 1f)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Grad(a, b, alphaStart));
    }

    static void SizeCurve(ParticleSystem ps, float start, float end)
    {
        var s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, start, 1f, end));
    }

    static void Drag(ParticleSystem ps, float drag)
    {
        var lv = ps.limitVelocityOverLifetime;
        lv.enabled = true;
        lv.limit = 1000f;
        lv.drag = drag;
        lv.multiplyDragByParticleSize = false;
        lv.multiplyDragByParticleVelocity = true;
    }

    static void Stretch(ParticleSystem ps, float velocityScale, float length)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = velocityScale;
        r.lengthScale = length;
    }

    static void Flash(ParticleSystem ps, Color c, float size, float life)
    {
        Setup(ps, matAdd, 1, life, life, 0f, 0f, size, size, life);
        NoShape(ps);
        var main = ps.main; main.startColor = c;
        SizeCurve(ps, 1f, 0.3f);
        Fade(ps, c, c);
    }

    // оқ тиді: сары-қызғылт ұшқындар (оқ келген жаққа шашырайды) + қысқа жарқыл
    static void BuildHit(ParticleSystem ps)
    {
        Setup(ps, matAdd, 12, 0.12f, 0.28f, 4f, 9f, 0.04f, 0.08f, 0.3f);
        Shape(ps, ParticleSystemShapeType.Cone, 0.02f, 40f);
        var main = ps.main; main.gravityModifier = 1.2f; main.startColor = new Color(1f, 0.85f, 0.4f);
        Stretch(ps, 0.035f, 1.5f);
        Fade(ps, new Color(1f, 0.9f, 0.5f), new Color(1f, 0.35f, 0.05f));
        Flash(Child(ps, "Flash"), new Color(1f, 0.85f, 0.55f), 0.45f, 0.06f);
    }

    // ату: мылтық ұшында 0.05 с жарқыл + бірнеше ұшқын
    static void BuildMuzzle(ParticleSystem ps)
    {
        Flash(ps, new Color(1f, 0.8f, 0.45f), 0.38f, 0.05f);
        var sp = Child(ps, "Sparks");
        Setup(sp, matAdd, 5, 0.05f, 0.1f, 5f, 9f, 0.025f, 0.04f, 0.1f);
        Shape(sp, ParticleSystemShapeType.Cone, 0.01f, 18f);
        var m = sp.main; m.startColor = new Color(1f, 0.85f, 0.45f);
        Stretch(sp, 0.03f, 1.2f);
    }

    // монета / жүрек: ұшқындар жоғары ұшады + кеңейетін сақина
    static void BuildPickup(ParticleSystem ps, Color a, Color b, float gravity)
    {
        Setup(ps, matAdd, 16, 0.4f, 0.65f, 1.5f, 3.2f, 0.07f, 0.14f, 0.7f);
        Shape(ps, ParticleSystemShapeType.Sphere, 0.2f);
        var main = ps.main; main.gravityModifier = gravity; main.startColor = a;
        Drag(ps, 2.5f);
        Fade(ps, a, b);
        SizeCurve(ps, 1f, 0.2f);

        var ring = Child(ps, "Ring");
        Setup(ring, matAddRing, 1, 0.3f, 0.3f, 0f, 0f, 1.6f, 1.6f, 0.3f);
        NoShape(ring);
        var rm = ring.main; rm.startColor = a;
        SizeCurve(ring, 0.15f, 1f);
        Fade(ring, a, b);
    }

    // жау өлді: сұр түтін + қызыл-сары сынықтар + үлкен жарқыл
    static void BuildDeath(ParticleSystem ps)
    {
        Setup(ps, matSmoke, 9, 0.6f, 0.95f, 0.6f, 1.6f, 0.5f, 0.9f, 1f);
        Shape(ps, ParticleSystemShapeType.Sphere, 0.45f);
        var main = ps.main; main.gravityModifier = -0.15f; main.startColor = new Color(0.35f, 0.33f, 0.32f, 0.75f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Drag(ps, 2f);
        SizeCurve(ps, 0.6f, 1.3f);
        Fade(ps, new Color(0.45f, 0.42f, 0.4f), new Color(0.25f, 0.25f, 0.25f), 0.7f);
        ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.2f;

        var debris = Child(ps, "Debris");
        Setup(debris, matAdd, 22, 0.35f, 0.7f, 4f, 8.5f, 0.05f, 0.11f, 0.8f);
        Shape(debris, ParticleSystemShapeType.Sphere, 0.25f);
        var dm = debris.main; dm.gravityModifier = 1.4f; dm.startColor = new Color(1f, 0.6f, 0.2f);
        Stretch(debris, 0.03f, 1.4f);
        Fade(debris, new Color(1f, 0.75f, 0.3f), new Color(0.9f, 0.15f, 0.05f));

        Flash(Child(ps, "Flash"), new Color(1f, 0.7f, 0.4f), 1.6f, 0.1f);
    }

    // жерге түсу / секіру: аяқтың айналасында шеңбер бойымен шаң
    static void BuildLand(ParticleSystem ps)
    {
        Setup(ps, matSmoke, 14, 0.35f, 0.55f, 1.6f, 3f, 0.2f, 0.38f, 0.6f);
        // Juice.Play жүйені +Z жоғары қаратып қояды → Circle (XY жазықтығы) жерге жатады
        Shape(ps, ParticleSystemShapeType.Circle, 0.25f, 0f, 0f);
        var main = ps.main; main.startColor = new Color(0.92f, 0.88f, 0.8f, 0.55f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Drag(ps, 4f);
        SizeCurve(ps, 0.6f, 1.4f);
        Fade(ps, new Color(0.95f, 0.92f, 0.85f), new Color(0.85f, 0.82f, 0.78f), 0.55f);
        ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.15f;
    }

    // жеңіс: түрлі түсті конфетти жоғары атылады, баяу түседі
    static void BuildWin(ParticleSystem ps)
    {
        Setup(ps, matConfetti, 90, 2f, 3f, 7f, 11f, 0.07f, 0.14f, 3f);
        Shape(ps, ParticleSystemShapeType.Cone, 0.5f, 30f);
        var main = ps.main;
        main.gravityModifier = 0.7f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var g = new Gradient { mode = GradientMode.Fixed };
        g.SetKeys(new[]
        {
            new GradientColorKey(new Color(1f, 0.3f, 0.3f), 0.16f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
            new GradientColorKey(new Color(0.3f, 0.9f, 0.4f), 0.5f), new GradientColorKey(new Color(0.3f, 0.7f, 1f), 0.66f),
            new GradientColorKey(new Color(0.85f, 0.4f, 1f), 0.83f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f),
        }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        main.maxParticles = 120;
        Drag(ps, 1.6f);
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(fade);

        var sparkle = Child(ps, "Sparkle");
        Setup(sparkle, matAdd, 24, 0.5f, 0.9f, 2f, 5f, 0.1f, 0.2f, 1f);
        Shape(sparkle, ParticleSystemShapeType.Sphere, 0.6f);
        var sm = sparkle.main; sm.startColor = new Color(1f, 0.9f, 0.5f); sm.gravityModifier = -0.2f;
        Drag(sparkle, 2f);
        Fade(sparkle, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.2f));
    }

    // ойыншыға тиді: қызыл ұшқындар + қызыл жарқыл
    static void BuildHurt(ParticleSystem ps)
    {
        Setup(ps, matAdd, 14, 0.2f, 0.4f, 3f, 6f, 0.05f, 0.1f, 0.5f);
        Shape(ps, ParticleSystemShapeType.Sphere, 0.3f);
        var main = ps.main; main.gravityModifier = 0.8f; main.startColor = new Color(1f, 0.25f, 0.2f);
        Stretch(ps, 0.03f, 1.3f);
        Fade(ps, new Color(1f, 0.4f, 0.3f), new Color(0.7f, 0.05f, 0.05f));
        Flash(Child(ps, "Flash"), new Color(1f, 0.25f, 0.2f), 1.1f, 0.08f);
    }

    // ================= 3) JuiceSettings =================

    static void BuildSettings(Dictionary<FxKind, ParticleSystem> prefabs)
    {
        var s = AssetDatabase.LoadAssetAtPath<JuiceSettings>(SettingsPath);
        if (s == null) { s = ScriptableObject.CreateInstance<JuiceSettings>(); AssetDatabase.CreateAsset(s, SettingsPath); }
        var list = new List<JuiceSettings.FxEntry>();
        foreach (var kv in prefabs)
        {
            JuiceSettings.FxEntry old = s.Get(kv.Key);
            int pool = old != null ? old.poolSize : (kv.Key == FxKind.Hit || kv.Key == FxKind.Muzzle ? 6 : kv.Key == FxKind.Win ? 1 : 4);
            list.Add(new JuiceSettings.FxEntry { kind = kv.Key, prefab = kv.Value, poolSize = pool });
        }
        s.effects = list.ToArray();
        EditorUtility.SetDirty(s);
        log.Add($"{SettingsPath}: {s.effects.Length} effects");
    }

    // ================= 4) Shader Graph → жаулардың материалдары =================

    static Shader CheckShader()
    {
        AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
        Shader sg = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (sg == null) { Debug.LogError("[Juice Pass] " + ShaderPath + " missing — run Tools/make_hitflash_shadergraph.py"); return null; }
        bool err = ShaderUtil.ShaderHasError(sg);
        foreach (ShaderMessage m in ShaderUtil.GetShaderMessages(sg))
            if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) Debug.LogError($"[Juice Pass] {sg.name}: {m.message} (line {m.line})");
        log.Add($"shader '{sg.name}' errors={err} props: _FlashAmount={sg.FindPropertyIndex("_FlashAmount") >= 0} _BaseMap={sg.FindPropertyIndex("_BaseMap") >= 0}");
        return err ? null : sg;
    }

    static Material FlashMaterial(Material src, Shader sg)
    {
        if (src == null) return null;
        if (src.shader == sg) return src;
        if (flashCache.TryGetValue(src, out Material done)) return done;

        string sn = src.shader != null ? src.shader.name : "";
        bool lit = sn == "Universal Render Pipeline/Lit" || sn == "Universal Render Pipeline/Simple Lit" || sn == "Standard";
        bool transparent = src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f;
        if (!lit || transparent) { flashCache[src] = src; return src; }      // лазер, мөлдір, TMP — өзгермейді

        string path = $"{FlashMatDir}/{src.name.Replace('/', '_')}_HitFlash.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sg); AssetDatabase.CreateAsset(m, path); }
        m.shader = sg;
        Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
        Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", col);
        if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null) m.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
        m.SetFloat("_Metallic", src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f);
        m.SetFloat("_Smoothness", src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.4f);
        m.SetColor("_FlashColor", new Color(3f, 3f, 3f, 1f));
        m.SetFloat("_FlashAmount", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        flashCache[src] = m;
        return m;
    }

    static int ConvertRenderers(GameObject root, Shader sg)
    {
        int n = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            if (r.GetComponent<TMPro.TMP_Text>() != null) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material f = FlashMaterial(mats[i], sg);
                if (f != mats[i]) { mats[i] = f; changed = true; n++; }
            }
            if (changed) r.sharedMaterials = mats;
        }
        return n;
    }

    static void ConvertEnemies(Shader sg)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyPrefabDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<EnemyBase>() != null)
            {
                int n = ConvertRenderers(root, sg);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add($"{path}: {n} material slots -> CS_HitFlash");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ================= 5) Post-processing =================

    static VolumeProfile BuildProfile()
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, ProfilePath); }

        // Bloom: тек ұшқын, жарқыл, CS_HitFlash. Күн жарығы intensity 2 — платформаның беті HDR-де ~1.6-ға
        // дейін жетеді, сондықтан шек 1.8: әйтпесе Bloom платформаны ағартып жібереді.
        Bloom bloom = Get<Bloom>(p);
        bloom.threshold.Override(1.8f);
        bloom.intensity.Override(0.45f);
        bloom.scatter.Override(0.6f);
        bloom.highQualityFiltering.Override(false);                 // телефонға арзан
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);

        // Түс: аспан-мультфильм стилі — сәл контраст пен қанықтық
        ColorAdjustments ca = Get<ColorAdjustments>(p);
        ca.postExposure.Override(0f);
        ca.contrast.Override(8f);
        ca.saturation.Override(14f);

        // Vignette: шеттер сәл қараяды, ортадағы әрекет оқылады. UI (батырмалар) Overlay — оған әсер етпейді.
        Vignette v = Get<Vignette>(p);
        v.intensity.Override(0.24f);
        v.smoothness.Override(0.45f);
        v.color.Override(new Color(0.05f, 0.08f, 0.15f));

        // Tonemapping Neutral (бұрынғы шаблон Volume-дағыдай): HDR ұшқындар ақ болып «күйіп» кетпейді
        Tonemapping tm = Get<Tonemapping>(p);
        tm.mode.Override(TonemappingMode.Neutral);

        EditorUtility.SetDirty(p);
        log.Add($"{ProfilePath}: Bloom, ColorAdjustments, Vignette, Tonemapping");
        return p;
    }

    static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T c)) { c.active = true; return c; }
        c = p.Add<T>(false);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    static void SetupScene(string path, VolumeProfile profile, Shader sg)
    {
        Scene scene = EditorSceneManager.OpenScene(path);
        profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);   // OpenScene-нен кейін қайта аламыз

        GameObject go = null;
        foreach (GameObject r in scene.GetRootGameObjects()) if (r.name == "Juice Volume") go = r;
        if (go == null) go = new GameObject("Juice Volume");
        Volume vol = go.GetComponent<Volume>();
        if (vol == null) vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.sharedProfile = profile;
        if (go.GetComponent<JuiceVolume>() == null) go.AddComponent<JuiceVolume>();

        // URP шаблонынан қалған "Global Volume" (SampleSceneProfile: ACES tonemapping, өз bloom-ы) өшеді:
        // сурет тек Juice Volume-нан шығады, сонда FX OFF — шын «эффектісіз» кадр
        string old = "";
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r != go && r.activeSelf && r.GetComponent<Volume>() != null) { r.SetActive(false); old += $", old '{r.name}' disabled"; }

        int cams = 0;
        foreach (Camera c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (!c.CompareTag("MainCamera")) continue;
            UniversalAdditionalCameraData data = c.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            c.allowHDR = true;
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(c);
            cams++;
        }

        string extra = "";
        Boss boss = UnityEngine.Object.FindAnyObjectByType<Boss>(FindObjectsInactive.Include);
        if (boss != null && sg != null)
        {
            int n = ConvertRenderers(boss.gameObject, sg);
            if (boss.GetComponent<HitFlash>() == null) boss.gameObject.AddComponent<HitFlash>();
            EditorUtility.SetDirty(boss.gameObject);
            extra = $", boss: {n} material slots -> CS_HitFlash + HitFlash";
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.Add($"{path}: Juice Volume{old}, post-processing on {cams} camera(s){extra}");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
