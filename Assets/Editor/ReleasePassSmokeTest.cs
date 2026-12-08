using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ReleasePassSmokeTest
{
    const string MenuScene = "Assets/Scenes/Main menu.unity";
    const string TestPublisher = "ca-app-pub-3940256099942544";

    static readonly List<string> errors = new List<string>();
    static readonly List<string> report = new List<string>();
    static string outDir, storeDir, backup;
    static bool prevOptsEnabled;
    static EnterPlayModeOptions prevOpts;
    static IEnumerator routine;
    static Func<bool> waitUntil;
    static double waitEnd;
    static string waitWhat;

    [MenuItem("Tools/Cloud Strike/Smoke Test Release Pass")]
    public static void Run()
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        outDir = Path.Combine(root, "Logs/SmokeTest");
        storeDir = Path.Combine(root, "Docs/Store/screenshots");
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(storeDir);
        errors.Clear(); report.Clear();

        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditModeChecks(root);

        string save = SaveSystem.FilePath;
        backup = save + ".release-backup";
        if (File.Exists(save)) File.Copy(save, backup, true);
        if (File.Exists(save)) File.Delete(save);
        SaveSystem.Load();

        AdsManager.Simulate = true;
        prevOptsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        prevOpts = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene(MenuScene);

        routine = PlayChecks();
        waitUntil = () => EditorApplication.isPlaying && Time.frameCount > 5;
        waitEnd = double.MaxValue;
        waitWhat = "enter play mode";
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Add($"{msg}\n{stack}");
    }

    static void Check(bool ok, string what)
    {
        report.Add((ok ? "PASS  " : "FAIL  ") + what);
        if (!ok) errors.Add("CHECK FAILED: " + what);
    }

    static void Info(string what) => report.Add("INFO  " + what);

    static void EditModeChecks(string root)
    {
        string[] ids = { AdsManager.AndroidAppId, AdsManager.BannerId, AdsManager.InterstitialId, AdsManager.RewardedId };
        Check(ids.All(id => id.StartsWith(TestPublisher)), "A: every ad id is a Google TEST id (" + TestPublisher + ")");

        string settings = File.Exists(Path.Combine(root, "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"))
            ? File.ReadAllText(Path.Combine(root, "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset")) : "";
        Check(settings.Contains("adMobAndroidAppId: " + AdsManager.AndroidAppId), "A: GoogleMobileAdsSettings uses the test Android app id");
        Check(Mathf.Approximately(AdsManager.InterstitialGap, 180f), "A: interstitial gap is 3 minutes");

        string[] keys = Directory.GetFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "Library" + Path.DirectorySeparatorChar))
            .Where(f => f.EndsWith(".keystore") || f.EndsWith(".jks") || f.EndsWith("keystore.properties")).ToArray();
        Check(keys.Length == 0, "B: no keystore or password file inside the project" + (keys.Length > 0 ? ": " + string.Join(", ", keys) : ""));
        string ignore = File.ReadAllText(Path.Combine(root, ".gitignore"));
        Check(ignore.Contains("*.keystore") && ignore.Contains("*.jks"), "B: .gitignore blocks *.keystore and *.jks");
        Check(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP, "B: Android scripting backend = IL2CPP");
        Check(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "B: target architecture = ARM64");
        Info($"B: version {PlayerSettings.bundleVersion}, versionCode {PlayerSettings.Android.bundleVersionCode}, id {PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}");

        Check(PlayerSettings.productName.Length <= 30, "C: product name <= 30 characters");
        Check(TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset.name.StartsWith("NotoSans"), "C: default TMP font is Noto Sans");
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        bool all = font.HasCharacters(ReleasePassBuilder.AllCharacters(), out uint[] missingCodes, false, false);
        char[] missing = (missingCodes ?? new uint[0]).Select(u => (char)u).ToArray();
        Check(all, "C: Noto Sans has every character of en/ru/kk strings" + (all ? "" : ": " + new string(missing)));
        Check(font.HasCharacters(ReleasePassBuilder.KazakhLetters), "C: font has ә ғ қ ң ө ұ ү һ і (and capitals)");

        int keyCount = 0, bad = 0;
        foreach (string key in Loc.Keys)
        {
            keyCount++;
            int holes = Regex.Matches(key, @"\{\d\}").Count;
            foreach (Lang l in new[] { Lang.Ru, Lang.Kk })
            {
                string s = Loc.T(key, l);
                bool ok = !string.IsNullOrWhiteSpace(s) && Regex.Matches(s, @"\{\d\}").Count == holes;
                if (!ok) { bad++; errors.Add($"bad {l} translation for '{key}'"); }
            }
        }
        Check(bad == 0, $"C: all {keyCount} strings have ru + kk with the same {{0}} slots");
        Check(Loc.Keys.Any(k => Loc.T(k, Lang.Kk).IndexOfAny(ReleasePassBuilder.KazakhLetters.ToCharArray()) >= 0), "C: Kazakh strings really use Kazakh letters");

        int prefabTexts = 0, prefabWrong = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            foreach (TMP_Text t in AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponentsInChildren<TMP_Text>(true))
            {
                prefabTexts++;
                if (t.font != font) prefabWrong++;
            }
        Check(prefabWrong == 0, $"C: enemy prefabs: {prefabTexts} state labels use Noto Sans");
        Check(PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).Any(i => i != null && i.name == "app_icon"), "C: app icon set (Assets/Texture/Icon/app_icon.png)");

        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            Scene scene = EditorSceneManager.OpenScene(s.path);
            var texts = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMP_Text>(true)).ToList();
            int wrongFont = texts.Count(t => t.font != font);
            int notLocalized = texts.Count(t => Loc.Has(t.text) && t.GetComponent<LocalizedText>() == null
                                                && t.GetComponentInParent<TMP_Dropdown>(true) == null && t.name != "Text_PlayerName");
            int legacy = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Text>(true)).Count(t => t.GetComponentInParent<Toggle>(true) != null);
            Check(wrongFont == 0 && notLocalized == 0 && legacy == 0,
                  $"C: {scene.name}: {texts.Count} texts, all Noto Sans, static texts localized (wrong font {wrongFont}, missing {notLocalized}, legacy {legacy})");
        }
    }

    static void Tick()
    {
        if (routine == null) return;
        if (waitUntil != null)
        {
            bool done;
            try { done = waitUntil(); }
            catch (Exception e) { done = false; errors.Add("wait check threw: " + e.Message); }
            if (!done && EditorApplication.timeSinceStartup < waitEnd) return;
            if (!done) Check(false, "timeout: " + waitWhat);
            waitUntil = null;
        }

        try
        {
            if (!routine.MoveNext()) { Finish(); return; }
            object y = routine.Current;
            if (y is float sec) { double end = EditorApplication.timeSinceStartup + sec; waitUntil = () => EditorApplication.timeSinceStartup >= end; waitEnd = double.MaxValue; }
            else if (y is Until u) { waitUntil = u.cond; waitEnd = EditorApplication.timeSinceStartup + u.timeout; waitWhat = u.what; }
        }
        catch (Exception e)
        {
            errors.Add("smoke test threw: " + e);
            Finish();
        }
    }

    class Until
    {
        public Func<bool> cond; public double timeout; public string what;
        public Until(Func<bool> c, double t, string w) { cond = c; timeout = t; what = w; }
    }

    static IEnumerator PlayChecks()
    {
        yield return new Until(() => AdsManager.Instance != null, 10, "AdsManager created");
        Check(AdsManager.Instance != null, "A: AdsManager starts by itself (DontDestroyOnLoad)");
        yield return 0.5f;

        MenuButtons menu = Object.FindAnyObjectByType<MenuButtons>();
        Check(AdsManager.BannerVisible, "A: banner shown on the main menu");
        menu.Settings();
        yield return 0.3f;
        Check(!AdsManager.BannerVisible, "A: banner hidden when Settings covers the menu (no ad over buttons)");
        menu.Back();
        yield return 0.3f;
        Check(AdsManager.BannerVisible, "A: banner back on the main menu");

        foreach (Lang lang in new[] { Lang.Kk, Lang.Ru, Lang.En })
        {
            Loc.Set(lang);
            yield return 0.4f;
            TMP_Text play = GameObject.Find("Btn_Start").GetComponentInChildren<TMP_Text>();
            Check(play.text == Loc.T("PLAY", lang), $"C: menu in {lang}: PLAY = '{play.text}'");
            CheckGlyphs($"menu {lang}");
            Capture($"menu_{Loc.Codes[(int)lang]}", true);
        }

        RewardButton reward = Object.FindAnyObjectByType<RewardButton>();
        Button rewardBtn = reward.GetComponent<Button>();
        Check(SaveSystem.Data.bonusHearts == 0, "A: no bonus heart before the ad");
        rewardBtn.onClick.Invoke();
        yield return 0.3f;
        Check(SaveSystem.Data.bonusHearts == 1, "A: rewarded ad callback gives +1 bonus heart (saved)");
        Check(!rewardBtn.interactable, "A: reward button disabled while the bonus is unused");
        rewardBtn.onClick.Invoke();
        Check(SaveSystem.Data.bonusHearts == 1, "A: bonus heart cannot stack above 1");

        Loc.Set(Lang.Kk);
        menu.Settings();
        yield return 0.4f;
        CheckGlyphs("settings kk");
        Capture("settings_kk", true);
        menu.Back();
        menu.OpenHelp();
        yield return 0.3f;
        CheckGlyphs("help kk");
        Capture("help_kk", false);
        menu.CloseHelp();
        menu.Play();
        yield return 0.4f;
        CheckGlyphs("level select kk");
        Capture("level_select_kk", true);
        Check(!AdsManager.BannerVisible, "A: no banner on level select");

        GameSession.PlayFirst();
        yield return new Until(() => LevelRunner.Current != null && Object.FindAnyObjectByType<Health>() != null, 30, "level 1 loaded");
        yield return 0.5f;
        Check(!AdsManager.BannerVisible, "A: no banner during gameplay");
        Health hp = Object.FindAnyObjectByType<Health>();
        Check(hp.MaxHp == 4 && hp.hp == 4, $"A: bonus heart used: player starts with {hp.hp}/{hp.MaxHp} hearts");
        Check(SaveSystem.Data.bonusHearts == 0, "A: bonus heart consumed after one level start");
        HUD hud = Object.FindAnyObjectByType<HUD>();
        Check(hud.hearts.Length == 4 && hud.hearts[3].enabled, "A: HUD shows the 4th (bonus) heart");
        CheckGlyphs("level 1 kk");
        Capture("level1_kk", true);

        IEnumerator pool = PoolChecks();
        while (pool.MoveNext()) yield return pool.Current;

        Loc.Set(Lang.Ru);

        LevelRunner.Current.Complete();
        yield return new Until(() => SceneManager.GetActiveScene().name == "Level2_SkyIslands" && LevelRunner.Current != null, 40, "level 2 after level 1");
        Check(float.IsFinite(AdsManager.LastInterstitialTime), "A: interstitial shown between level 1 and level 2");
        float firstAd = AdsManager.LastInterstitialTime;
        yield return 3f;
        Capture("level2_ru", true);
        Loc.Set(Lang.En);

        LevelRunner.Current.Complete();
        yield return new Until(() => SceneManager.GetActiveScene().name == "Level3_SpikeBridge" && LevelRunner.Current != null, 40, "level 3 after level 2");
        Check(AdsManager.LastInterstitialTime == firstAd, $"A: no 2nd interstitial within 3 min (cooldown left {AdsManager.InterstitialCooldownLeft:0} s)");
        yield return 3f;
        Capture("level3_en", true);
        Loc.Set(Lang.Kk);

        LevelRunner.Current.Complete();
        yield return new Until(() => SceneManager.GetActiveScene().name == "Level4_BossArena" && LevelRunner.Current != null, 40, "boss level");
        yield return 3.5f;
        Capture("boss_kk", true);

        Object.FindAnyObjectByType<PauseMenu>().Pause();
        yield return 0.3f;
        CheckGlyphs("pause kk");
        Capture("pause_kk", false);
        Object.FindAnyObjectByType<PauseMenu>().Resume();

        LevelRunner.Current.Complete();
        yield return new Until(() => SceneManager.GetActiveScene().name == "Win", 40, "win scene");
        yield return 0.5f;
        Check(AdsManager.BannerVisible, "A: banner on the Win screen (a menu)");
        CheckGlyphs("win kk");
        Capture("win_kk", false);
    }

    static IEnumerator PoolChecks()
    {
        Shooter shooter = Object.FindAnyObjectByType<Shooter>();
        Check(Pools.CountInactive(shooter.bulletPrefab) >= Shooter.PrewarmBullets, $"B: {Shooter.PrewarmBullets} bullets pre-made when the level starts");

        foreach (bool pooled in new[] { true, false })
        {
            Pools.Enabled = pooled;
            int created = Pools.Created;
            long bytes = 0; int frames = 0;
            using (var rec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                Vector3 far = new Vector3(0, 200, 0);
                for (int f = 0; f < 30; f++)
                {
                    for (int i = 0; i < 4; i++)
                        Pools.Spawn(shooter.bulletPrefab, far + Vector3.right * i, Quaternion.identity).Launch(Vector3.up, 1f, 0, 0.05f);
                    yield return 0.02f;
                    if (rec.Valid && rec.LastValue > 0) { bytes += rec.LastValue; frames++; }
                }
            }
            int made = Pools.Created - created;
            string gc = frames > 0 ? $"{bytes / frames / 1024f:0.0} KB GC alloc per frame" : "GC alloc counter not available";
            if (pooled) Check(made <= 4, $"B: POOL ON: 120 bullets fired, {made} new objects, {gc}");
            else Check(made == 120, $"B: POOL OFF (before): 120 bullets fired, {made} new objects, {gc}");
        }
        Pools.Enabled = true;
        yield return 0.3f;
    }

    static void CheckGlyphs(string where)
    {
        var missing = new HashSet<char>();
        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>())
        {
            if (!t.isActiveAndEnabled || t.font == null) continue;
            t.ForceMeshUpdate();
            foreach (char c in t.GetParsedText())
                if (!char.IsWhiteSpace(c) && !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format
                    && !t.font.HasCharacter(c, true, true)) missing.Add(c);
        }
        Check(missing.Count == 0, $"C: {where}: every visible letter has a glyph" + (missing.Count > 0 ? " - missing: " + new string(missing.ToArray()) : ""));
    }

    static void Capture(string name, bool store)
    {
        const int W = 1920, H = 1080;
        Camera cam = Camera.main;
        if (cam == null) { report.Add("no camera for " + name); return; }
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        Canvas[] canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas).ToArray();
        var modes = canvases.Select(c => c.renderMode).ToArray();
        var hidden = new List<GameObject>();
        foreach (Canvas c in canvases)
        {
            if (c.name == "FPS Canvas" && c.gameObject.activeSelf) { c.gameObject.SetActive(false); hidden.Add(c.gameObject); continue; }
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f;
        }
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(outDir, "release_" + name + ".png"), png);
        if (store) File.WriteAllBytes(Path.Combine(storeDir, name + ".png"), png);

        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        for (int i = 0; i < canvases.Length; i++) if (canvases[i] != null) canvases[i].renderMode = modes[i];
        foreach (GameObject g in hidden) g.SetActive(true);
    }

    static void Finish()
    {
        routine = null;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        AdsManager.Simulate = false;
        Pools.Enabled = true;

        File.WriteAllText(Path.Combine(outDir, "release_report.txt"),
            string.Join("\n", report) + "\n\n" + (errors.Count == 0 ? "OK - no errors" : string.Join("\n\n", errors)));
        Debug.Log($"[SmokeTest] release: {report.Count(r => r.StartsWith("PASS"))} pass, {report.Count(r => r.StartsWith("FAIL"))} fail, {errors.Count} errors");

        EditorApplication.ExitPlaymode();
        EditorSettings.enterPlayModeOptionsEnabled = prevOptsEnabled;
        EditorSettings.enterPlayModeOptions = prevOpts;

        string save = SaveSystem.FilePath;
        if (File.Exists(backup)) { File.Copy(backup, save, true); File.Delete(backup); }
        else if (File.Exists(save)) File.Delete(save);

        if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
    }
}
