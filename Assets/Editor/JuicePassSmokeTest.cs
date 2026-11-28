using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Tools → Cloud Strike → Smoke Test Juice Pass
// Batch: -executeMethod JuicePassSmokeTest.Run (-nographics-сыз: скриншоттар керек)
//   Edit Mode: Shader Graph қатесіз, жаулардың материалы CS_HitFlash, әр сахнада Volume + камерада post-processing
//   Play Mode (Level1_Outpost): 8 эффект ойнайды, жау жарқылы, hit stop → timeScale әрқашан 1-ге қайтады
//                               (пауза кезінде де, сахна ауысса да), FX OFF — ешнәрсе ойнамайды
// Нәтиже: Logs/SmokeTest/juice_report.txt + before/after PNG.
public static class JuicePassSmokeTest
{
    const string Level = "Assets/Scenes/Level1_Outpost.unity";
    static int step;
    static double nextTime;
    static readonly List<string> errors = new List<string>();
    static readonly List<string> report = new List<string>();
    static string outDir;
    static bool prevOptsEnabled;
    static EnterPlayModeOptions prevOpts;
    static EnemyBase target;
    static float seenFlash;

    [MenuItem("Tools/Cloud Strike/Smoke Test Juice Pass")]
    public static void Run()
    {
        outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/SmokeTest"));
        Directory.CreateDirectory(outDir);
        errors.Clear(); report.Clear();
        step = 0;

        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditModeChecks();

        prevOptsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        prevOpts = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene(Level);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        nextTime = double.MaxValue;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Add($"[step {step}] {msg}\n{stack}");
    }

    static void Check(bool ok, string what)
    {
        report.Add((ok ? "PASS  " : "FAIL  ") + what);
        if (!ok) errors.Add("CHECK FAILED: " + what);
    }

    // ---------------- Edit Mode ----------------

    static void EditModeChecks()
    {
        Shader sg = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/CS_HitFlash.shadergraph");
        Check(sg != null && !ShaderUtil.ShaderHasError(sg), "Shader Graph CS_HitFlash imports and compiles without errors");
        Check(sg != null && sg.FindPropertyIndex("_FlashAmount") >= 0 && sg.FindPropertyIndex("_FlashColor") >= 0 && sg.FindPropertyIndex("_BaseMap") >= 0,
              "CS_HitFlash has _BaseMap, _FlashColor, _FlashAmount");

        var js = Resources.Load<JuiceSettings>("JuiceSettings");
        int fx = 0;
        if (js != null) foreach (FxKind k in System.Enum.GetValues(typeof(FxKind))) if (js.Get(k) != null && js.Get(k).prefab != null) fx++;
        Check(fx == System.Enum.GetValues(typeof(FxKind)).Length, $"JuiceSettings: {fx} effects with prefabs (Hit, Muzzle, Pickup, Heal, Death, Land, Win, Hurt)");

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Enemies" }))
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (p.GetComponent<EnemyBase>() == null) continue;
            int total = 0, flash = 0;
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r.GetComponent<TMPro.TMP_Text>() != null) continue;
                foreach (Material m in r.sharedMaterials) { if (m == null) continue; total++; if (m.shader == sg) flash++; }
            }
            Check(flash > 0, $"{p.name}: {flash}/{total} materials use CS_HitFlash");
        }

        foreach (string path in new[] { "Assets/Scenes/Level1_Outpost.unity", "Assets/Scenes/Level2_SkyIslands.unity",
                                        "Assets/Scenes/Level3_SpikeBridge.unity", "Assets/Scenes/Level4_BossArena.unity" })
        {
            EditorSceneManager.OpenScene(path);
            JuiceVolume jv = Object.FindAnyObjectByType<JuiceVolume>();
            Volume v = jv != null ? jv.GetComponent<Volume>() : null;
            int others = Object.FindObjectsByType<Volume>().Length - (v != null ? 1 : 0);
            bool fxOk = v != null && v.sharedProfile.TryGet(out Bloom b) && b.active && b.intensity.overrideState
                        && v.sharedProfile.TryGet(out ColorAdjustments c) && c.active
                        && v.sharedProfile.TryGet(out Vignette vg) && vg.active;
            Camera cam = Camera.main;
            bool pp = cam != null && cam.GetUniversalAdditionalCameraData().renderPostProcessing;
            string boss = "";
            Boss bs = Object.FindAnyObjectByType<Boss>(FindObjectsInactive.Include);
            if (bs != null) boss = bs.GetComponent<HitFlash>() != null ? ", boss has HitFlash" : ", BOSS WITHOUT HitFlash";
            Check(fxOk && pp && others == 0 && !boss.Contains("WITHOUT"),
                  $"{Path.GetFileNameWithoutExtension(path)}: Juice Volume (Bloom, Color Adjustments, Vignette), {others} other active volumes, camera post-processing={pp}{boss}");
        }
    }

    // ---------------- Play Mode ----------------

    static ParticleSystem[] Pool(FxKind k)
    {
        Transform root = Juice.Instance.transform.Find("FX Pool");
        var list = new List<ParticleSystem>();
        string prefix = Juice.Instance.Settings.Get(k).prefab.name + " #";
        foreach (Transform t in root) if (t.name.StartsWith(prefix)) list.Add(t.GetComponent<ParticleSystem>());
        return list.ToArray();
    }

    static int Alive(FxKind k)
    {
        int n = 0;
        foreach (ParticleSystem ps in Pool(k)) n += ps.particleCount + (ps.isPlaying ? 1 : 0);
        foreach (ParticleSystem ps in Pool(k)) foreach (ParticleSystem c in ps.GetComponentsInChildren<ParticleSystem>()) n += c.particleCount;
        return n;
    }

    static Vector3 InFront(float dist = 4f, float side = 0f)
    {
        Transform c = Camera.main.transform;
        return c.position + c.forward * dist + c.right * side;
    }

    static float FlashOf(EnemyBase e)
    {
        var mpb = new MaterialPropertyBlock();
        float best = 0f;
        foreach (Renderer r in e.GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(mpb);
            best = Mathf.Max(best, mpb.GetFloat("_FlashAmount"));
        }
        return best;
    }

    static void Wait(double seconds) => nextTime = EditorApplication.timeSinceStartup + seconds;

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (nextTime == double.MaxValue) { Wait(3.0); return; }          // сахна жүктеліп, Start-тар өтсін
        if (EditorApplication.timeSinceStartup < nextTime) return;

        switch (step)
        {
            case 0:
            {
                Check(Juice.Instance != null && Juice.Instance.Settings != null, "Juice manager created automatically + JuiceSettings loaded");
                Check(Object.FindAnyObjectByType<FpsCounter>() != null, "FPS counter on screen");
                Check(Application.targetFrameRate == 60, "targetFrameRate = 60 (Android default is 30)");
                Capture("j01_fx_on");
                Juice.SetEnabled(false);
                Volume v = Object.FindAnyObjectByType<JuiceVolume>().GetComponent<Volume>();
                Check(v.weight == 0f, "FX OFF: post-processing Volume weight 0");
                Capture("j02_fx_off_same_moment");
                Juice.SetEnabled(true);
                Check(v.weight == 1f, "FX ON: Volume weight 1");

                int i = 0;
                foreach (FxKind k in System.Enum.GetValues(typeof(FxKind)))
                    Juice.Play(k, InFront(4f, -2.4f + 0.7f * i++));

                foreach (EnemyBase e in Object.FindObjectsByType<EnemyBase>())
                    if (!e.IsDead) { target = e; break; }
                target.TakeHit(1);
                // жарқыл 0.1 с қана, ал batchmode-та кадрлар ~100 мс — сондықтан EnemyBase.LateUpdate-ті
                // осы кадрда өзіміз шақырып, MaterialPropertyBlock-қа не жазылғанын бірден оқимыз
                typeof(EnemyBase).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                                 .Invoke(target, null);
                seenFlash = FlashOf(target);
                Juice.HitStop(0.05f);
                Check(Mathf.Approximately(Time.timeScale, 0.05f), $"hit stop: timeScale {Time.timeScale} (0.05)");
                Wait(0.03);
                break;
            }
            case 1:
            {
                foreach (FxKind k in System.Enum.GetValues(typeof(FxKind)))
                    Check(Alive(k) > 0, $"particles play for {k}");
                Check(seenFlash > 0.5f, $"enemy {target.name}: hit -> Shader Graph _FlashAmount = {seenFlash:0.00} (MaterialPropertyBlock)");
                Capture("j03_all_effects");
                Wait(0.4);
                break;
            }
            case 2:
            {
                Check(Time.timeScale == 1f, $"hit stop ended: timeScale back to {Time.timeScale}");
                Check(target == null || FlashOf(target) == 0f, "flash faded out");
                // hit stop + пауза: hit stop біткенде пауза бұзылмауы керек
                Juice.HitStop(0.05f);
                Object.FindAnyObjectByType<PauseMenu>().Pause();
                Wait(0.3);
                break;
            }
            case 3:
            {
                Check(Time.timeScale == 0f && PauseMenu.IsPaused, "hit stop ended during pause: game stays paused (timeScale 0)");
                Object.FindAnyObjectByType<PauseMenu>().Resume();
                Check(Time.timeScale == 1f, "resume: timeScale 1");
                // ұзақ hit stop кезінде сахна ауысты — жаңа сахна қатып қалмауы керек
                Juice.HitStop(10f);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                Wait(3.0);
                break;
            }
            case 4:
            {
                Check(Time.timeScale == 1f && !Juice.IsHitStopped, $"scene reloaded during hit stop: timeScale {Time.timeScale}");
                target = null;
                foreach (EnemyBase e in Object.FindObjectsByType<EnemyBase>()) if (!e.IsDead) { target = e; break; }
                target.TakeHit(999);
                Check(Time.timeScale < 1f, "enemy death: hit stop");
                Wait(0.08);
                break;
            }
            case 5:
            {
                Check(Alive(FxKind.Death) > 0, "enemy death: smoke + debris particles");
                Check(Juice.ShakeOffset.sqrMagnitude > 0f, $"enemy death: camera shake offset {Juice.ShakeOffset.ToString("F3")}");
                // 3 секундта жау ойыншыны атып үлгерген болуы мүмкін — қорғаныс уақытын өшіреміз
                Health h = Object.FindAnyObjectByType<Health>();
                typeof(Health).GetField("invincible", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(h, false);
                h.TakeDamage(1);
                Wait(0.05);
                break;
            }
            case 6:
            {
                Check(Alive(FxKind.Hurt) > 0, "player hurt: red sparks");
                Capture("j04_player_hurt_shake");
                Juice.Play(FxKind.Win, InFront(6f) + Vector3.down * 1.5f);
                Wait(0.7);
                break;
            }
            case 7:
            {
                Capture("j05_win_confetti");
                Check(Time.timeScale == 1f, $"after all effects timeScale = {Time.timeScale}");
                Juice.SetEnabled(false);
                foreach (FxKind k in System.Enum.GetValues(typeof(FxKind))) Juice.Play(k, InFront());
                Juice.HitStop(0.5f);
                Juice.Shake(1f);
                Check(Time.timeScale == 1f && Juice.ShakeOffset == Vector3.zero, "FX OFF: no hit stop, no shake");
                Wait(0.05);
                break;
            }
            case 8:
            {
                int alive = 0;
                foreach (FxKind k in System.Enum.GetValues(typeof(FxKind))) alive += Alive(k);
                Check(alive == 0, "FX OFF: no particles");
                Juice.SetEnabled(true);
                Finish();
                return;
            }
        }
        step++;
    }

    static void Capture(string name)
    {
        var cam = Camera.main;
        if (cam == null) { report.Add("no camera for " + name); return; }
        var canvases = Object.FindObjectsByType<Canvas>();
        var modes = new RenderMode[canvases.Length];
        for (int i = 0; i < canvases.Length; i++)
        {
            modes[i] = canvases[i].renderMode;
            canvases[i].renderMode = RenderMode.ScreenSpaceCamera; canvases[i].worldCamera = cam; canvases[i].planeDistance = 1f;
        }
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        for (int i = 0; i < canvases.Length; i++) if (canvases[i] != null) canvases[i].renderMode = modes[i];
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        File.WriteAllText(Path.Combine(outDir, "juice_report.txt"),
            string.Join("\n", report) + "\n\n" + (errors.Count == 0 ? "OK - no errors" : string.Join("\n\n", errors)));
        Debug.Log($"[SmokeTest] juice: {report.Count} checks, {errors.Count} errors");
        EditorApplication.ExitPlaymode();
        EditorSettings.enterPlayModeOptionsEnabled = prevOptsEnabled;
        EditorSettings.enterPlayModeOptions = prevOpts;
        if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
    }
}
