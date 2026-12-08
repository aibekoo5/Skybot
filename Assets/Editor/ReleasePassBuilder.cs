using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using static MobileUIBuilder;

public static class ReleasePassBuilder
{
    internal const string FontDir = "Assets/Fonts";
    internal const string RegularFontPath = FontDir + "/NotoSans SDF.asset";
    internal const string BoldFontPath = FontDir + "/NotoSans-Bold SDF.asset";
    internal const string IconPath = "Assets/Texture/Icon/app_icon.png";
    internal const string KazakhLetters = "әғқңөұүһіӘҒҚҢӨҰҮҺІ";

    const string MenuScene = "Assets/Scenes/Main menu.unity";
    const string HelpEn =
        "<b>Goal</b>: finish 4 levels. Defeat the enemies, collect the coins and beat the boss in level 4.\n\n" +
        "<b>Joystick</b> (bottom-left): run.\n" +
        "<b>JUMP</b> (bottom-right): jump over pits and rocks.\n" +
        "<b>FIRE</b>: shoot where the hero is looking.\n" +
        "<b>II</b> (top-right): pause the game.\n\n" +
        "You have 3 hearts. Rocks, spikes and enemies take one. Pick up a heart to heal. " +
        "Watch an ad in the menu to get a bonus heart for the next level.";

    static readonly string[] NeverLocalize = { "Text_PlayerName" };

    [MenuItem("Tools/Cloud Strike/Apply Release Pass (ads, languages, font)")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Loc.Reload();
        TMP_FontAsset font = Fonts();
        AdMobSettings();
        PlayerSettingsPass();

        var report = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            Scene scene = EditorSceneManager.OpenScene(s.path);
            if (s.path == MenuScene) BuildMenu(scene);
            if (scene.name == "Win") BuildWin(scene);
            foreach (HUD hud in FindAll<HUD>(scene)) FourthHeart(hud);
            foreach (RectTransform rt in FindAll<RectTransform>(scene).Where(r => r.name == "WinText "))
                rt.sizeDelta = new Vector2(1300, 330);
            LocalizeScene(scene, font, report);
            Save(scene);
        }
        EditorSceneManager.OpenScene(MenuScene);
        PrefabFonts(font, report);
        AssetDatabase.SaveAssets();

        File.WriteAllText(Path.GetFullPath("Logs/release_pass_texts.txt"), string.Join("\n", report));
        Debug.Log($"[ReleasePass] done. {report.Count(r => r.StartsWith("KEY"))} texts localized, " +
                  $"{report.Count(r => r.StartsWith("DYN"))} left to code. See Logs/release_pass_texts.txt");
    }

    public static void FontsBatch()
    {
        Loc.Reload();
        Fonts();
        EditorApplication.Exit(0);
    }

    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }

    static IEnumerable<T> FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

    internal static TMP_FontAsset Fonts()
    {
        TMP_FontAsset regular = MakeFont(FontDir + "/NotoSans-Regular.ttf", RegularFontPath);
        TMP_FontAsset bold = MakeFont(FontDir + "/NotoSans-Bold.ttf", BoldFontPath);

        TMP_FontWeightPair[] table = regular.fontWeightTable;
        table[7].regularTypeface = bold;
        table[7].italicTypeface = bold;

        TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        foreach (TMP_FontAsset fa in new[] { regular, bold })
        {
            if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (liberation != null && !fa.fallbackFontAssetTable.Contains(liberation)) fa.fallbackFontAssetTable.Add(liberation);
            var fso = new SerializedObject(fa);
            fso.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            fso.ApplyModifiedPropertiesWithoutUndo();
            string need = new string(AllCharacters().Where(c => !fa.HasCharacter(c)).ToArray());
            string missing = null;
            bool added = need.Length == 0 || fa.TryAddCharacters(need, out missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"[ReleasePass] {fa.name} has no glyphs for: {missing}");
            EditorUtility.SetDirty(fa);
            foreach (Texture2D tex in fa.atlasTextures) if (tex != null) EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssetIfDirty(fa);
            Debug.Log($"[ReleasePass] {fa.name}: added={added}, characters={fa.characterTable.Count}, atlases={fa.atlasTextures.Length}");
        }

        var settings = new SerializedObject(TMP_Settings.instance);
        settings.FindProperty("m_defaultFontAsset").objectReferenceValue = regular;
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);
        AssetDatabase.SaveAssets();
        return regular;
    }

    internal static string AllCharacters()
    {
        var set = new SortedSet<char>();
        for (char c = ' '; c <= '~'; c++) set.Add(c);
        for (char c = 'А'; c <= 'я'; c++) set.Add(c);
        foreach (char c in "ЁёӘәҒғҚқҢңӨөҰұҮүҺһІі—–«»…№•×") set.Add(c);
        foreach (string key in Loc.Keys)
            foreach (Lang l in Enum.GetValues(typeof(Lang)))
                foreach (char c in Loc.T(key, l)) if (!char.IsControl(c)) set.Add(c);
        return new string(set.ToArray());
    }

    static TMP_FontAsset MakeFont(string ttf, string path)
    {
        TMP_FontAsset fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null) return fa;

        Font src = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        if (src == null) throw new Exception("Font not found: " + ttf);
        fa = TMP_FontAsset.CreateFontAsset(src, 72, 7, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        fa.name = Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = fa.name + " Atlas";
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.isMultiAtlasTexturesEnabled = true;
        AssetDatabase.SaveAssets();
        return fa;
    }

    static void AdMobSettings()
    {
        Type t = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
        if (t == null) { Debug.LogError("[ReleasePass] Google Mobile Ads plugin is not installed"); return; }
        var load = t.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var asset = (ScriptableObject)load.Invoke(null, null);
        var so = new SerializedObject(asset);
        so.FindProperty("adMobAndroidAppId").stringValue = AdsManager.AndroidAppId;
        so.FindProperty("adMobIOSAppId").stringValue = "ca-app-pub-3940256099942544~1458002511";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
    }

    static void PlayerSettingsPass()
    {
        PlayerSettings.productName = "Cloud Strike";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.kemel.cloudstrike");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.useCustomKeystore = false;

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null)
        {
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (PlatformIcon pi in icons)
                    for (int layer = 0; layer < pi.maxLayerCount; layer++) pi.SetTexture(icon, layer);
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
        }
    }

    static void BuildMenu(Scene scene)
    {
        MenuButtons menu = FindAll<MenuButtons>(scene).First();
        RectTransform panel = (RectTransform)menu.mainMenuPanel.transform;
        RectTransform safe = Child(panel, "SafeArea");
        Ensure<BannerSpot>(panel);

        Place(FindDeep(safe, "Field_Name"), Anchor.Center, new Vector2(0, 175), new Vector2(640, 105));
        Place(FindDeep(safe, "Btn_Start"), Anchor.Center, new Vector2(0, 30), new Vector2(640, 150));
        Place(FindDeep(safe, "Btn_Settings"), Anchor.Center, new Vector2(-380, -135), new Vector2(350, 120));
        Place(FindDeep(safe, "Btn_Help"), Anchor.Center, new Vector2(0, -135), new Vector2(350, 120));
        Place(FindDeep(safe, "Btn_Quit"), Anchor.Center, new Vector2(380, -135), new Vector2(350, 120));

        Button reward = MakeButton(safe, "Btn_Reward", "WATCH AD: +1 HEART", Coral, Color.white, 38, new Vector2(0, -265), new Vector2(760, 100));
        RewardButton rb = Ensure<RewardButton>(reward);
        var rso = new SerializedObject(rb);
        rso.FindProperty("button").objectReferenceValue = reward;
        rso.FindProperty("label").objectReferenceValue = reward.GetComponentInChildren<TextMeshProUGUI>(true);
        rso.ApplyModifiedPropertiesWithoutUndo();
        for (int i = reward.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(reward.onClick, i);

        RectTransform status = FindDeep(safe, "SaveStatus");
        if (status != null) Place(status, Anchor.BottomCenter, new Vector2(0, 150), new Vector2(1600, 50));

        LanguageRow(safe, "LanguageMenu", Anchor.TopRight, new Vector2(-30, -30), 110, 74, 34);

        RectTransform settings = (RectTransform)menu.settingsPanel.transform;
        RectTransform sSafe = Child(settings, "SafeArea");
        float y0 = 300, step = 108;
        MoveY(FindDeep(sSafe, "Toggle_Fullscreen"), y0);
        MoveY(FindDeep(sSafe, "Toggle_Music"), y0 - step);
        MoveY(FindDeep(sSafe, "Ball color"), y0 - step * 2);
        MoveY(FindDeep(sSafe, "DropdownColor"), y0 - step * 2);
        MoveY(FindDeep(sSafe, "MusicVolume"), y0 - step * 3);
        MoveY(FindDeep(sSafe, "Slider"), y0 - step * 3);
        MoveY(FindDeep(sSafe, "MusicDb"), y0 - step * 3);
        MoveY(FindDeep(sSafe, "SfxVolume"), y0 - step * 4);
        MoveY(FindDeep(sSafe, "SliderSfx"), y0 - step * 4);
        MoveY(FindDeep(sSafe, "SfxDb"), y0 - step * 4);

        RectTransform langLabel = FindDeep(sSafe, "LanguageLabel") ?? NewRect("LanguageLabel", sSafe);
        Ensure<TextMeshProUGUI>(langLabel);
        Label(langLabel, "Language", new Vector2(-230, y0 - step * 5));
        RectTransform row = LanguageRow(sSafe, "LanguageSettings", Anchor.Center, new Vector2(230, y0 - step * 5), 132, 90, 38);
        row.pivot = new Vector2(0.5f, 0.5f);

        Button privacy = MakeButton(sSafe, "Btn_Privacy", "Privacy policy", Steel, Color.white, 32, Vector2.zero, Vector2.zero);
        Place(privacy.transform as RectTransform, Anchor.BottomLeft, new Vector2(40, 60), new Vector2(460, 100));
        Wire(privacy, menu.OpenPrivacyPolicy);

        RectTransform help = (RectTransform)menu.helpPanel.transform;
        ScrollRect sr = help.GetComponentInChildren<ScrollRect>(true);
        TextMeshProUGUI body = sr.content.GetComponentInChildren<TextMeshProUGUI>(true);
        body.text = HelpEn;
        EditorUtility.SetDirty(menu);
    }

    static void PrefabFonts(TMP_FontAsset font, List<string> report)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in texts) t.font = font;
            if (texts.Length > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.Add($"FONT {path}: {texts.Length} text(s)");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void MoveY(RectTransform rt, float y)
    {
        if (rt == null) return;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }

    static RectTransform LanguageRow(RectTransform parent, string name, Anchor anchor, Vector2 pos, float w, float h, float font)
    {
        RectTransform row = Child(parent, name, true) ?? NewRect(name, parent);
        float gap = 12;
        Place(row, anchor, pos, new Vector2(w * 3 + gap * 2, h));
        HorizontalLayoutGroup hl = Ensure<HorizontalLayoutGroup>(row);
        hl.spacing = gap; hl.childControlWidth = hl.childControlHeight = true;
        hl.childForceExpandWidth = hl.childForceExpandHeight = true;
        LanguageButtons lb = Ensure<LanguageButtons>(row);
        var so = new SerializedObject(lb);
        SerializedProperty arr = so.FindProperty("buttons");
        arr.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            Button b = MakeButton(row, "Btn_" + Loc.Codes[i], Loc.Names[i], Steel, Color.white, font, Vector2.zero, new Vector2(w, h));
            b.transform.SetSiblingIndex(i);
            for (int k = b.onClick.GetPersistentEventCount() - 1; k >= 0; k--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(b.onClick, k);
            arr.GetArrayElementAtIndex(i).objectReferenceValue = b;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return row;
    }

    static void BuildWin(Scene scene)
    {
        foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
            if (t.name == "MainMenuPanel") Ensure<BannerSpot>(t);
    }

    static void FourthHeart(HUD hud)
    {
        if (hud.hearts == null || hud.hearts.Length == 0 || hud.hearts.Length >= 4) return;
        Image last = hud.hearts[hud.hearts.Length - 1];
        Image extra = UnityEngine.Object.Instantiate(last, last.transform.parent);
        extra.name = "hp (3)";
        RectTransform rt = extra.rectTransform;
        rt.anchoredPosition = last.rectTransform.anchoredPosition + new Vector2(112, 0);
        extra.color = new Color(1f, 0.8f, 0.3f);
        var list = hud.hearts.ToList();
        list.Add(extra);
        hud.hearts = list.ToArray();
        EditorUtility.SetDirty(hud);
    }

    static void LocalizeScene(Scene scene, TMP_FontAsset font, List<string> report)
    {
        Material title = DesignPass.TitleMaterial();

        foreach (Text legacy in FindAll<Text>(scene).ToList())
        {
            if (legacy.GetComponentInParent<Toggle>(true) == null) continue;
            GameObject go = legacy.gameObject;
            string text = legacy.text; int size = legacy.fontSize; Color color = legacy.color;
            UnityEngine.Object.DestroyImmediate(legacy);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
        }

        foreach (TMP_InputField f in FindAll<TMP_InputField>(scene)) { f.fontAsset = font; EditorUtility.SetDirty(f); }

        foreach (TMP_Text t in FindAll<TMP_Text>(scene))
        {
            bool wasTitle = t.fontSharedMaterial != null && t.fontSharedMaterial.name.StartsWith("TitleText");
            if (t.font != font) t.font = font;
            if (wasTitle) t.fontSharedMaterial = title;

            string path = PathOf(t.transform);
            bool dynamic = NeverLocalize.Contains(t.name)
                           || t.GetComponentInParent<TMP_Dropdown>(true) != null
                           || IsInputText(t);
            LocalizedText lt = t.GetComponent<LocalizedText>();

            if (!dynamic && Loc.Has(t.text))
            {
                if (lt == null) lt = t.gameObject.AddComponent<LocalizedText>();
                var so = new SerializedObject(lt);
                so.FindProperty("key").stringValue = t.text;
                so.ApplyModifiedPropertiesWithoutUndo();
                AutoSize(t);
                report.Add($"KEY  {scene.name}: {path} = {Short(t.text)}");
            }
            else
            {
                if (lt != null && !Loc.Has(lt.Key)) UnityEngine.Object.DestroyImmediate(lt);
                else if (lt != null) { report.Add($"KEY  {scene.name}: {path} = {Short(lt.Key)}"); continue; }
                if (!string.IsNullOrWhiteSpace(t.text)) report.Add($"DYN  {scene.name}: {path} = {Short(t.text)}");
            }
            EditorUtility.SetDirty(t);
        }
    }

    static bool IsInputText(TMP_Text t)
    {
        TMP_InputField f = t.GetComponentInParent<TMP_InputField>(true);
        return f != null && f.textComponent == t;
    }

    static void AutoSize(TMP_Text t)
    {
        if (t.enableAutoSizing) return;
        float size = t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = Mathf.Round(size * 0.55f);
    }

    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    static string Short(string s) => s.Replace("\n", "\\n").Length > 60 ? s.Replace("\n", "\\n").Substring(0, 60) + "..." : s.Replace("\n", "\\n");
}
