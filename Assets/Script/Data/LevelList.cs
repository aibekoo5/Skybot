using UnityEngine;

[CreateAssetMenu(fileName = "LevelList", menuName = "Cloud Strike/Level List")]
public class LevelList : ScriptableObject
{
    public LevelData[] levels;

    static LevelList instance;

    public static LevelList Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<LevelList>("LevelList");
            if (instance == null) Debug.LogError("Assets/Resources/LevelList.asset not found");
            return instance;
        }
    }

    public LevelData First => levels != null && levels.Length > 0 ? levels[0] : null;

    public LevelData FindByScene(string sceneName) =>
        System.Array.Find(levels, l => l != null && l.sceneName == sceneName);

    public LevelData Next(LevelData current)
    {
        int i = System.Array.IndexOf(levels, current);
        return i >= 0 && i + 1 < levels.Length ? levels[i + 1] : null;
    }
}
