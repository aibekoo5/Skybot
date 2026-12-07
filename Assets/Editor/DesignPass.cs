using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class DesignPass
{
    const string Dir = "Assets/Texture/UI";
    public const string RoundPath = Dir + "/ui_round.png";
    public const string SkyPath = Dir + "/ui_sky.png";
    const string TitleMatPath = Dir + "/TitleText.mat";

    static readonly string[] Scenes =
    {
        "Assets/Scenes/Main menu.unity",
        "Assets/Scenes/Win.unity",
        "Assets/Scenes/Level1_Outpost.unity",
        "Assets/Scenes/Level2_SkyIslands.unity",
        "Assets/Scenes/Level3_SpikeBridge.unity",
        "Assets/Scenes/Level4_BossArena.unity",
    };

    static readonly string[] FullPanels = { "SettingsPanel", "HelpPanel", "LevelSelectPanel" };
    static readonly string[] BigTexts = { "Title", "WinTitle", "WinText ", "SaveStatus", "Tagline" };
    static readonly Color PanelTint = new Color(0.04f, 0.08f, 0.19f, 0.80f);
    static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.35f);

    [MenuItem("Tools/Cloud Strike/Apply Design Pass")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        System.IO.Directory.CreateDirectory(Dir);
        Sprite round = SaveSprite(RoundPath, RoundedTexture(128, 40), new Vector4(48, 48, 48, 48));
        Sprite sky = SaveSprite(SkyPath, SkyTexture(960, 540), Vector4.zero);
        Material title = TitleMaterial();

        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (GameObject root in scene.GetRootGameObjects()) Style(root.transform, round, sky, title);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        EditorSceneManager.OpenScene(Scenes[0]);
        Debug.Log("Design pass applied to " + Scenes.Length + " scenes");
    }

    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }

    static void Style(Transform root, Sprite round, Sprite sky, Material title)
    {
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            string n = img.name;
            if (img.sprite != null && img.sprite.name == "UISprite")
            {
                img.sprite = round;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
            }
            if (n == "Background" && img.transform.parent.GetComponent<Canvas>() != null)
            {
                img.sprite = sky;
                img.color = Color.white;
            }
            if (System.Array.IndexOf(FullPanels, n) >= 0) img.color = PanelTint;
            if (n == "MainMenuPanel") img.color = new Color(0f, 0f, 0f, 0.08f);
            if (n == "TimerPlate") img.rectTransform.sizeDelta = new Vector2(Mathf.Max(img.rectTransform.sizeDelta.x, 470f), img.rectTransform.sizeDelta.y);
            if (n.StartsWith("hp")) img.color = Color.white;

            Button b = img.GetComponent<Button>();
            if (b != null && img.sprite == round && img.GetComponent<Shadow>() == null)
            {
                Shadow s = img.gameObject.AddComponent<Shadow>();
                s.effectColor = ShadowColor;
                s.effectDistance = new Vector2(0f, -6f);
            }
            EditorUtility.SetDirty(img);
        }

        foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (System.Array.IndexOf(BigTexts, t.name) < 0) continue;
            t.fontSharedMaterial = title;
            EditorUtility.SetDirty(t);
        }
    }

    static Material TitleMaterial()
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(TitleMatPath);
        if (m == null)
        {
            m = new Material(TMP_Settings.defaultFontAsset.material);
            AssetDatabase.CreateAsset(m, TitleMatPath);
        }
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0f, 0.03f, 0.1f, 0.65f));
        m.SetFloat("_UnderlayOffsetX", 0.6f);
        m.SetFloat("_UnderlayOffsetY", -0.8f);
        m.SetFloat("_UnderlaySoftness", 0.35f);
        m.SetFloat("_FaceDilate", 0.05f);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    static Sprite SaveSprite(string path, Texture2D tex, Vector4 border)
    {
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spriteBorder = border;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D RoundedTexture(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - radius), 0f);
            float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - radius), 0f);
            float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D SkyTexture(int w, int h)
    {
        Color top = new Color(0.07f, 0.12f, 0.30f);
        Color mid = new Color(0.16f, 0.32f, 0.62f);
        Color low = new Color(0.47f, 0.66f, 0.90f);
        Vector4[] clouds =
        {
            new Vector4(0.10f, 0.14f, 0.22f, 0.07f), new Vector4(0.30f, 0.08f, 0.26f, 0.08f),
            new Vector4(0.55f, 0.12f, 0.20f, 0.06f), new Vector4(0.80f, 0.07f, 0.28f, 0.09f),
            new Vector4(0.97f, 0.16f, 0.18f, 0.06f), new Vector4(0.20f, 0.30f, 0.12f, 0.035f),
            new Vector4(0.72f, 0.34f, 0.14f, 0.04f), new Vector4(0.46f, 0.26f, 0.09f, 0.03f),
        };

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            float v = y / (h - 1f);
            Color sky = v > 0.55f ? Color.Lerp(mid, top, (v - 0.55f) / 0.45f) : Color.Lerp(low, mid, v / 0.55f);
            for (int x = 0; x < w; x++)
            {
                float u = x / (w - 1f), cloud = 0f;
                foreach (Vector4 c in clouds)
                {
                    float dx = (u - c.x) / c.z, dy = (v - c.y) / (c.w * w / h);
                    cloud = Mathf.Max(cloud, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(dx * dx + dy * dy)));
                }
                tex.SetPixel(x, y, Color.Lerp(sky, new Color(0.86f, 0.91f, 0.98f), cloud * 0.55f));
            }
        }
        tex.Apply();
        return tex;
    }
}
