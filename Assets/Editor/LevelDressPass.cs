using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class LevelDressPass
{
    const string RootName = "Level Dressing";
    const string MatDir = "Assets/Materials/Dressing";
    const int GroundLayer = 3;

    class Theme
    {
        public string scene, level, key;
        public Color grass, soil, rock, bush, stone, accent, skyTint, ground, fog, sun;
        public Color? wall, cover;
        public float sunIntensity = 1f, exposure = 1.05f;
        public bool tiers = true, recolorWalls, magma, flowers = true;
    }

    static readonly Theme[] Themes =
    {
        new Theme
        {
            scene = SkyLevelsBuilder.L1, level = "Level_01", key = "Outpost", tiers = false,
            grass = new Color(0.45f, 0.66f, 0.33f), soil = new Color(0.50f, 0.37f, 0.26f), rock = new Color(0.44f, 0.37f, 0.31f),
            bush = new Color(0.24f, 0.50f, 0.22f), stone = new Color(0.58f, 0.57f, 0.58f), accent = new Color(1f, 0.85f, 0.3f),
            skyTint = new Color(0.45f, 0.62f, 0.95f), ground = new Color(0.62f, 0.72f, 0.86f), fog = new Color(0.70f, 0.80f, 0.92f),
            sun = new Color(1f, 0.96f, 0.88f), sunIntensity = 1.15f,
            wall = new Color(0.66f, 0.61f, 0.54f), cover = new Color(0.58f, 0.40f, 0.24f),
        },
        new Theme
        {
            scene = SkyLevelsBuilder.L2, level = "Level_02", key = "SkyIslands",
            grass = new Color(0.42f, 0.70f, 0.30f), soil = new Color(0.55f, 0.40f, 0.27f), rock = new Color(0.47f, 0.41f, 0.37f),
            bush = new Color(0.22f, 0.52f, 0.20f), stone = new Color(0.60f, 0.58f, 0.56f), accent = new Color(1f, 0.55f, 0.75f),
            skyTint = new Color(0.38f, 0.60f, 1f), ground = new Color(0.70f, 0.80f, 0.92f), fog = new Color(0.74f, 0.84f, 0.96f),
            sun = new Color(1f, 0.97f, 0.90f), sunIntensity = 1.2f,
        },
        new Theme
        {
            scene = SkyLevelsBuilder.L3, level = "Level_03", key = "SpikeBridge",
            grass = new Color(0.66f, 0.62f, 0.30f), soil = new Color(0.68f, 0.50f, 0.33f), rock = new Color(0.52f, 0.42f, 0.36f),
            bush = new Color(0.55f, 0.48f, 0.20f), stone = new Color(0.62f, 0.55f, 0.48f), accent = new Color(1f, 0.6f, 0.2f),
            skyTint = new Color(0.95f, 0.62f, 0.40f), ground = new Color(0.86f, 0.70f, 0.58f), fog = new Color(0.95f, 0.78f, 0.62f),
            sun = new Color(1f, 0.80f, 0.58f), sunIntensity = 1.1f, exposure = 1.15f,
        },
        new Theme
        {
            scene = SkyLevelsBuilder.L4, level = "Level_04", key = "BossArena", recolorWalls = true, magma = true, flowers = false,
            grass = new Color(0.38f, 0.35f, 0.42f), soil = new Color(0.24f, 0.21f, 0.26f), rock = new Color(0.26f, 0.23f, 0.28f),
            bush = new Color(0.30f, 0.27f, 0.33f), stone = new Color(0.44f, 0.40f, 0.48f), accent = new Color(1f, 0.38f, 0.08f),
            skyTint = new Color(0.55f, 0.25f, 0.45f), ground = new Color(0.35f, 0.18f, 0.22f), fog = new Color(0.45f, 0.26f, 0.36f),
            sun = new Color(1f, 0.62f, 0.45f), sunIntensity = 0.95f, exposure = 0.8f,
        },
    };

    struct Frame
    {
        public Vector3 center, size;
        public Quaternion rot;
        public Vector3 At(float x, float y, float z) => center + rot * new Vector3(x, y, z);
        public float Top => size.y * 0.5f;
        public bool Flat => Vector3.Angle(rot * Vector3.up, Vector3.up) < 3f;
    }

    [MenuItem("Tools/Cloud Strike/Dress Levels")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (Theme t in Themes) Dress(t);
        AssetDatabase.SaveAssets();
        Debug.Log("Levels dressed: " + Themes.Length);
    }

    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }

    static Material Mat(string name, Color c, float smooth = 0.1f, Color? emission = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Dressing");
        string path = $"{MatDir}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        Tint(m, c, smooth);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else m.DisableKeyword("_EMISSION");
        m.enableInstancing = true;
        return m;
    }

    static void Tint(Material m, Color c, float smooth)
    {
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
    }

    static Transform root;
    static System.Random rng;
    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    static void Dress(Theme t)
    {
        Scene scene = EditorSceneManager.OpenScene(t.scene);
        foreach (GameObject g in scene.GetRootGameObjects().Where(g => g.name == RootName).ToArray())
            Object.DestroyImmediate(g);
        Physics.SyncTransforms();

        rng = new System.Random(t.key.GetHashCode() & 0x7fffffff);
        root = new GameObject(RootName).transform;

        Material grass = Mat(t.key + "_Grass", t.grass);
        Material soil = Mat(t.key + "_Soil", t.soil);
        Material rock = Mat(t.key + "_Rock", t.rock);
        Material bush = Mat(t.key + "_Bush", t.bush);
        Material stone = Mat(t.key + "_Stone", t.stone, 0.2f);
        Material accent = Mat(t.key + "_Accent", t.accent, 0.3f, t.magma ? t.accent * 2.5f : (Color?)null);
        Material trunk = Mat(t.key + "_Trunk", t.soil * 0.75f);
        Material cloud = Mat(t.key + "_Cloud", Color.Lerp(Color.white, t.fog, 0.25f), 0f, Color.Lerp(Color.white, t.fog, 0.5f) * 0.35f);

        if (t.wall.HasValue) Tint(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Outpost/Wall.mat"), t.wall.Value, 0.15f);
        if (t.cover.HasValue) Tint(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Outpost/Cover.mat"), t.cover.Value, 0.2f);

        List<Collider> platforms = Platforms(scene);
        Vector3[] keepClear = KeepClear(t.level);
        Bounds all = platforms.Count > 0 ? platforms[0].bounds : new Bounds(Vector3.zero, Vector3.one * 20f);

        foreach (Collider p in platforms)
        {
            all.Encapsulate(p.bounds);
            if (p.isTrigger || p.name.Contains("Bridge")) continue;

            Frame f = FrameOf(p);
            p.GetComponent<Renderer>().sharedMaterial = soil;
            Cap(f, grass, t.magma ? accent : null);
            if (!f.Flat) continue;
            if (t.tiers && Mathf.Min(f.size.x, f.size.z) >= 2.5f) Tiers(f, rock);
            Scatter(p, f, bush, stone, accent, t, keepClear);
        }

        if (t.recolorWalls)
            foreach (MeshRenderer r in WallLike(scene, platforms)) r.sharedMaterial = stone;

        Satellites(all, grass, soil, rock, bush, trunk, t);
        Clouds(all, cloud);
        Atmosphere(t);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"{t.key}: {platforms.Count} platforms, {root.childCount} dressing objects");
    }

    static Frame FrameOf(Collider c)
    {
        Transform tr = c.transform;
        Bounds local = c.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 s = tr.lossyScale;
        return new Frame
        {
            center = tr.TransformPoint(local.center),
            size = Vector3.Scale(local.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z))),
            rot = tr.rotation,
        };
    }

    static List<Collider> Platforms(Scene scene)
    {
        var list = new List<Collider>();
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (Collider c in g.GetComponentsInChildren<Collider>(true))
            {
                GameObject o = c.gameObject;
                if (!o.activeInHierarchy || o.layer != GroundLayer || !(c is BoxCollider || c is MeshCollider)) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (o.GetComponent<MeshRenderer>() == null || mf == null || mf.sharedMesh == null) continue;
                if (o.GetComponentInParent<Rigidbody>() != null || o.GetComponents<MonoBehaviour>().Length > 0) continue;
                if (c.bounds.size.x < 1.5f || c.bounds.size.z < 1.5f) continue;
                list.Add(c);
            }
        return list;
    }

    static IEnumerable<MeshRenderer> WallLike(Scene scene, List<Collider> platforms)
    {
        foreach (GameObject g in scene.GetRootGameObjects())
        {
            if (g.name == RootName) continue;
            foreach (BoxCollider c in g.GetComponentsInChildren<BoxCollider>(true))
            {
                GameObject o = c.gameObject;
                MeshRenderer r = o.GetComponent<MeshRenderer>();
                if (r == null || c.isTrigger || platforms.Contains(c)) continue;
                if (o.GetComponentInParent<Rigidbody>() != null || o.GetComponentInParent<MonoBehaviour>() != null) continue;
                if (Mathf.Max(c.bounds.size.x, c.bounds.size.z) < 2f) continue;
                yield return r;
            }
        }
    }

    static Vector3[] KeepClear(string levelFile)
    {
        LevelData d = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/Data/Levels/{levelFile}.asset");
        if (d == null) return new Vector3[0];
        return d.enemies.SelectMany(e => new[] { e.position }.Concat(e.patrolPoints ?? new Vector3[0])).ToArray();
    }

    static GameObject Piece(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool shadows = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = scale;
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        go.isStatic = true;
        return go;
    }

    static void Cap(Frame f, Material grass, Material edge)
    {
        float lip = Mathf.Min(0.25f, Mathf.Min(f.size.x, f.size.z) * 0.04f);
        Vector3 size = new Vector3(f.size.x + lip * 2f, 0.28f, f.size.z + lip * 2f);
        Piece(PrimitiveType.Cube, "Cap", f.At(0f, f.Top - 0.12f, 0f), size, f.rot, grass);
        if (edge == null) return;

        float y = f.Top - 0.3f, hx = f.size.x * 0.5f + lip, hz = f.size.z * 0.5f + lip;
        Piece(PrimitiveType.Cube, "Magma N", f.At(0f, y, hz), new Vector3(size.x, 0.08f, 0.08f), f.rot, edge);
        Piece(PrimitiveType.Cube, "Magma S", f.At(0f, y, -hz), new Vector3(size.x, 0.08f, 0.08f), f.rot, edge);
        Piece(PrimitiveType.Cube, "Magma E", f.At(hx, y, 0f), new Vector3(0.08f, 0.08f, size.z), f.rot, edge);
        Piece(PrimitiveType.Cube, "Magma W", f.At(-hx, y, 0f), new Vector3(0.08f, 0.08f, size.z), f.rot, edge);
    }

    static void Tiers(Frame f, Material rock)
    {
        Vector3 bottom = f.At(0f, -f.Top, 0f);
        float maxDepth = 7f;
        if (Physics.Raycast(bottom + Vector3.down * 0.05f, Vector3.down, out RaycastHit hit, 12f, 1 << GroundLayer, QueryTriggerInteraction.Ignore))
            maxDepth = Mathf.Min(maxDepth, hit.distance - 0.5f);
        float depth = Mathf.Clamp(Mathf.Min(f.size.x, f.size.z) * 0.45f, 1.2f, maxDepth);
        if (depth < 1f) return;
        Stack(bottom, f.size.x, f.size.z, depth, f.rot, rock);
    }

    static void Stack(Vector3 top, float w, float d, float depth, Quaternion rot, Material rock)
    {
        float[] widths = { 0.86f, 0.6f, 0.3f };
        float y = 0f, step = depth / widths.Length;
        foreach (float k in widths)
        {
            Vector3 c = top + rot * new Vector3(R(-0.3f, 0.3f), y - step * 0.5f, R(-0.3f, 0.3f));
            Piece(PrimitiveType.Cube, "Underside", c, new Vector3(w * k, step, d * k), rot * Quaternion.Euler(0f, R(-4f, 4f), 0f), rock, true);
            y -= step;
        }
    }

    static void Scatter(Collider platform, Frame f, Material bush, Material stone, Material accent, Theme t, Vector3[] keepClear)
    {
        float hx = f.size.x * 0.5f, hz = f.size.z * 0.5f;
        int count = Mathf.Clamp(Mathf.RoundToInt(f.size.x * f.size.z * 0.06f), 2, 28);
        float maxInset = Mathf.Min(1.6f, Mathf.Min(f.size.x, f.size.z) * 0.2f);

        for (int i = 0, tries = 0; i < count && tries < count * 8; tries++)
        {
            float inset = R(0.35f, maxInset);
            float lx, lz;
            if (rng.Next(2) == 0) { lx = R(-hx + inset, hx - inset); lz = rng.Next(2) == 0 ? -hz + inset : hz - inset; }
            else { lx = rng.Next(2) == 0 ? -hx + inset : hx - inset; lz = R(-hz + inset, hz - inset); }
            Vector3 p = f.At(lx, f.Top + 0.02f, lz);

            if (keepClear.Any(k => new Vector2(k.x - p.x, k.z - p.z).sqrMagnitude < 2.25f)) continue;
            if (Physics.OverlapSphere(p + Vector3.up * 0.5f, 0.55f, ~0, QueryTriggerInteraction.Collide).Any(c => c != platform)) continue;

            Decor(p, rng.Next(t.flowers ? 4 : 3), bush, stone, accent, t.magma);
            i++;
        }
    }

    static void Decor(Vector3 p, int kind, Material bush, Material stone, Material accent, bool magma)
    {
        Quaternion yaw = Quaternion.Euler(0f, R(0f, 360f), 0f);
        if (kind == 0)
        {
            float s = R(0.45f, 0.8f);
            Piece(PrimitiveType.Sphere, "Bush", p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.7f, s), yaw, bush);
            Piece(PrimitiveType.Sphere, "Bush", p + yaw * new Vector3(s * 0.45f, s * 0.2f, 0f), new Vector3(s, s * 0.6f, s) * 0.7f, yaw, bush);
        }
        else if (kind == 1)
        {
            float s = R(0.18f, 0.38f);
            Piece(PrimitiveType.Cube, "Stone", p + Vector3.up * s * 0.25f, new Vector3(s, s * 0.6f, s * 0.8f),
                Quaternion.Euler(R(-15f, 15f), R(0f, 360f), R(-15f, 15f)), stone);
        }
        else if (kind == 2 && magma)
        {
            float h = R(0.5f, 1.1f);
            Piece(PrimitiveType.Cube, "Crystal", p + Vector3.up * h * 0.4f, new Vector3(0.18f, h, 0.18f),
                Quaternion.Euler(R(-20f, 20f), R(0f, 360f), 45f), accent);
        }
        else
        {
            for (int f = 0; f < 3; f++)
                Piece(PrimitiveType.Sphere, "Flower", p + new Vector3(R(-0.3f, 0.3f), 0.08f, R(-0.3f, 0.3f)), Vector3.one * 0.14f, Quaternion.identity, accent);
        }
    }

    static void Tree(Vector3 p, float h, Material trunk, Material crown, bool magma)
    {
        if (magma)
        {
            Piece(PrimitiveType.Cube, "Spire", p + Vector3.up * h * 0.45f, new Vector3(0.6f, h, 0.6f), Quaternion.Euler(0f, R(0f, 90f), R(-6f, 6f)), crown, true);
            return;
        }
        Piece(PrimitiveType.Cylinder, "Trunk", p + Vector3.up * h * 0.3f, new Vector3(0.22f, h * 0.3f, 0.22f), Quaternion.identity, trunk, true);
        Piece(PrimitiveType.Sphere, "Crown", p + Vector3.up * h * 0.75f, new Vector3(h * 0.55f, h * 0.5f, h * 0.55f), Quaternion.identity, crown, true);
        Piece(PrimitiveType.Sphere, "Crown", p + new Vector3(h * 0.15f, h * 0.95f, 0f), Vector3.one * h * 0.35f, Quaternion.identity, crown, true);
    }

    static void Satellites(Bounds all, Material grass, Material soil, Material rock, Material bush, Material trunk, Theme t)
    {
        Vector3 c = all.center;
        var placed = new List<Vector3>();
        for (int tries = 0; placed.Count < 14 && tries < 120; tries++)
        {
            float a = R(0f, Mathf.PI * 2f), gap = R(5f, 20f);
            Vector3 p = new Vector3(c.x + Mathf.Cos(a) * (all.extents.x + gap), all.max.y + R(-7f, 3f), c.z + Mathf.Sin(a) * (all.extents.z + gap));
            float w = R(2.5f, 6f), d = R(2.5f, 6f);
            if (placed.Any(q => (q - p).sqrMagnitude < 81f)) continue;
            if (Physics.CheckBox(p, new Vector3(w * 0.5f + 2f, 5f, d * 0.5f + 2f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) continue;

            Quaternion yaw = Quaternion.Euler(0f, R(0f, 90f), 0f);
            Piece(PrimitiveType.Cube, "Islet", p, new Vector3(w, 0.35f, d), yaw, grass);
            Piece(PrimitiveType.Cube, "Islet", p + Vector3.down * 0.6f, new Vector3(w * 0.96f, 0.9f, d * 0.96f), yaw, soil, true);
            Stack(p + Vector3.down * 1.05f, w, d, Mathf.Min(w, d) * 0.7f, yaw, rock);

            Vector3 topP = p + Vector3.up * 0.18f;
            if (rng.Next(3) > 0) Tree(topP + yaw * new Vector3(R(-w, w) * 0.2f, 0f, R(-d, d) * 0.2f), R(2f, 3.4f), trunk, t.magma ? rock : bush, t.magma);
            else Decor(topP, 0, bush, rock, rock, false);
            placed.Add(p);
        }
    }

    static void Clouds(Bounds all, Material cloud)
    {
        Vector3 c = all.center;
        float rx = all.extents.x + 30f, rz = all.extents.z + 30f;
        int n = Mathf.Clamp(Mathf.RoundToInt(rx * rz / 120f), 18, 45);
        for (int i = 0; i < n; i++)
            Puff(new Vector3(c.x + R(-rx, rx), all.min.y - R(10f, 16f), c.z + R(-rz, rz)), R(5f, 9f), cloud);
        for (int i = 0; i < 10; i++)
        {
            float a = R(0f, Mathf.PI * 2f), d = Mathf.Max(rx, rz) + R(5f, 25f);
            Puff(new Vector3(c.x + Mathf.Cos(a) * d, all.max.y + R(-6f, 8f), c.z + Mathf.Sin(a) * d), R(4f, 7f), cloud);
        }
    }

    static void Puff(Vector3 p, float size, Material m)
    {
        int parts = rng.Next(3, 6);
        for (int i = 0; i < parts; i++)
        {
            float s = size * R(0.55f, 1f);
            Vector3 o = new Vector3(R(-size, size) * 0.7f, R(0f, size * 0.15f), R(-size, size) * 0.4f);
            Piece(PrimitiveType.Sphere, "Cloud", p + o, new Vector3(s * 1.4f, s * 0.55f, s), Quaternion.identity, m);
        }
    }

    static void Atmosphere(Theme t)
    {
        string path = $"{MatDir}/Sky_{t.key}.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, path);
        }
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_AtmosphereThickness", t.magma ? 1.1f : 0.85f);
        sky.SetColor("_SkyTint", t.skyTint);
        sky.SetColor("_GroundColor", t.ground);
        sky.SetFloat("_Exposure", t.exposure);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = t.fog;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 200f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(t.skyTint, Color.white, 0.35f);
        RenderSettings.ambientEquatorColor = t.fog;
        RenderSettings.ambientGroundColor = t.soil;

        Light sun = Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(t.magma ? 28f : 52f, -35f, 0f);
            sun.color = t.sun;
            sun.intensity = t.sunIntensity;
            EditorUtility.SetDirty(sun);
        }
    }
}
