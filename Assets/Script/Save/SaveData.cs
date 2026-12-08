using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public List<int> unlockedLevels = new List<int> { 1 };
    public List<LevelRecord> records = new List<LevelRecord>();
    public SettingsData settings = new SettingsData();
    public int bonusHearts;

    public void Repair()
    {
        if (unlockedLevels == null) unlockedLevels = new List<int>();
        unlockedLevels.RemoveAll(n => n < 1);
        if (!unlockedLevels.Contains(1)) unlockedLevels.Add(1);
        unlockedLevels.Sort();

        if (records == null) records = new List<LevelRecord>();
        records.RemoveAll(r => r == null || r.level < 1);
        foreach (LevelRecord r in records) r.bestScore = Mathf.Max(0, r.bestScore);

        bonusHearts = Mathf.Clamp(bonusHearts, 0, SaveSystem.MaxBonusHearts);
        if (settings == null) settings = new SettingsData();
        settings.Repair();
        version = CurrentVersion;
    }
}

[System.Serializable]
public class LevelRecord
{
    public int level;
    public int bestScore;
}

[System.Serializable]
public class SettingsData
{
    public float musicVolume = 0.8f;
    public float sfxVolume = 0.8f;
    public bool musicOn = true;
    public bool fullscreen = true;
    public string playerName = "";
    public int playerColor = 0;
    public string language = "";

    public void Repair()
    {
        musicVolume = float.IsNaN(musicVolume) ? 0.8f : Mathf.Clamp01(musicVolume);
        sfxVolume = float.IsNaN(sfxVolume) ? 0.8f : Mathf.Clamp01(sfxVolume);
        if (playerName == null) playerName = "";
        if (language == null) language = "";
        playerColor = Mathf.Max(0, playerColor);
    }
}
