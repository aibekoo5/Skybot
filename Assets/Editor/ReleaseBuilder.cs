using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuilder
{
    const string OutDir = "Builds";

    static string PropsPath => Environment.GetEnvironmentVariable("CLOUDSTRIKE_KEYSTORE_PROPS")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Keystores", "cloudstrike-keystore.properties");

    [MenuItem("Tools/Cloud Strike/Release/Build Signed AAB + APK")]
    public static void BuildRelease() => Build(true, true);

    [MenuItem("Tools/Cloud Strike/Release/Build Signed APK (test)")]
    public static void BuildApk() => Build(false, true);

    public static void BuildReleaseBatch() => Build(true, true);

    static void Build(bool aab, bool apk)
    {
        if (!LoadKeystore(out string error)) { Fail(error); return; }
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.connectProfiler = false;

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory(OutDir);
        var results = new List<string>();
        bool ok = true;

        if (aab)
        {
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            string file = $"{OutDir}/CloudStrike-{PlayerSettings.bundleVersion}-vc{PlayerSettings.Android.bundleVersionCode}.aab";
            ok &= BuildOne(scenes, file, true, results);
        }
        if (apk && ok) ok &= BuildOne(scenes, $"{OutDir}/CloudStrike.apk", false, results);

        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";

        string msg = "[Release] " + string.Join("\n", results);
        if (ok) Debug.Log(msg); else Debug.LogError(msg);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool BuildOne(string[] scenes, string file, bool bundle, List<string> results)
    {
        EditorUserBuildSettings.buildAppBundle = bundle;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = file,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        });
        BuildSummary s = report.summary;
        results.Add($"{s.result}: {Path.GetFullPath(file)}  {s.totalSize / (1024f * 1024f):0.0} MB, " +
                    $"versionCode {PlayerSettings.Android.bundleVersionCode}, {s.totalErrors} errors, {s.totalTime.TotalMinutes:0.0} min");
        return s.result == BuildResult.Succeeded;
    }

    static bool LoadKeystore(out string error)
    {
        error = null;
        if (!File.Exists(PropsPath))
        {
            error = $"Keystore properties not found: {PropsPath}\nCreate it (keystore=, alias=, storePass=, keyPass=) outside the repository.";
            return false;
        }
        var p = File.ReadAllLines(PropsPath)
            .Where(l => l.Contains('=') && !l.TrimStart().StartsWith("#"))
            .ToDictionary(l => l.Substring(0, l.IndexOf('=')).Trim(), l => l.Substring(l.IndexOf('=') + 1).Trim());

        string keystore = p.GetValueOrDefault("keystore");
        if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore)) { error = "Keystore file not found: " + keystore; return false; }
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        if (Path.GetFullPath(keystore).StartsWith(project, StringComparison.OrdinalIgnoreCase))
        {
            error = "The keystore is inside the project folder. Move it out of the repository.";
            return false;
        }

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = p.GetValueOrDefault("storePass");
        PlayerSettings.Android.keyaliasName = p.GetValueOrDefault("alias");
        PlayerSettings.Android.keyaliasPass = p.GetValueOrDefault("keyPass");
        return true;
    }

    static void Fail(string msg)
    {
        Debug.LogError("[Release] " + msg);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
