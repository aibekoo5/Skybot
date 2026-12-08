using System;
using System.IO;
using System.Linq;
using UnityEngine;

public enum SaveLoadResult { NewGame, Loaded, BrokenFileReset }

public static class SaveSystem
{
    const float SaveDelay = 0.5f;
    public const int MaxBonusHearts = 1;

    static SaveData data;
    static float saveDueTime = -1f;

    public static SaveLoadResult LastLoad { get; private set; }
    public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
    static string TempPath => FilePath + ".tmp";
    static string BrokenPath => Path.Combine(Application.persistentDataPath, "save_broken.json");

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static SettingsData Settings => Data.settings;

    public static void Load()
    {
        string path = File.Exists(FilePath) ? FilePath : File.Exists(TempPath) ? TempPath : null;
        if (path == null)
        {
            data = new SaveData();
            LastLoad = SaveLoadResult.NewGame;
            return;
        }

        try
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (loaded == null) throw new InvalidDataException("save file is empty");
            loaded.Repair();
            data = loaded;
            LastLoad = SaveLoadResult.Loaded;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save file is broken, using defaults. " + e.Message);
            try { File.Copy(path, BrokenPath, true); } catch (Exception) { }
            data = new SaveData();
            LastLoad = SaveLoadResult.BrokenFileReset;
        }
    }

    public static bool Save()
    {
        saveDueTime = -1f;
        if (data == null) return false;
        try
        {
            File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(TempPath, FilePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Could not write the save file: " + e.Message);
            return false;
        }
    }

    public static void SaveSoon() => saveDueTime = Time.unscaledTime + SaveDelay;

    internal static void Tick()
    {
        if (saveDueTime >= 0f && Time.unscaledTime >= saveDueTime) Save();
    }

    public static bool IsUnlocked(int level) => Data.unlockedLevels.Contains(level);

    public static int BestScore(int level) => Data.records.Find(r => r.level == level)?.bestScore ?? 0;

    public static int TotalBestScore => Data.records.Sum(r => r.bestScore);

    public static bool CompleteLevel(int level, int score)
    {
        if (!Data.unlockedLevels.Contains(level + 1)) Data.unlockedLevels.Add(level + 1);
        Data.unlockedLevels.Sort();

        LevelRecord r = Data.records.Find(x => x.level == level);
        if (r == null) { r = new LevelRecord { level = level }; Data.records.Add(r); }
        bool newBest = score > r.bestScore;
        if (newBest) r.bestScore = score;

        Save();
        return newBest;
    }

    public static bool AddBonusHeart()
    {
        if (Data.bonusHearts >= MaxBonusHearts) return false;
        Data.bonusHearts++;
        Save();
        return true;
    }

    public static int TakeBonusHearts()
    {
        int n = Data.bonusHearts;
        if (n == 0) return 0;
        Data.bonusHearts = 0;
        Save();
        return n;
    }

    public static void ResetProgress()
    {
        data = new SaveData { settings = Data.settings, bonusHearts = Data.bonusHearts };
        Save();
    }

    public static void ApplyAudio()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
    }

    public static void ApplyScreen()
    {
        if (!Application.isMobilePlatform) Screen.fullScreen = Settings.fullscreen;
    }
}
