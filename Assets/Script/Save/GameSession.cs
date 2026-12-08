using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameSession
{
    public static LevelData Current { get; private set; }

    public static void Play(LevelData level)
    {
        if (level == null) { Debug.LogError("GameSession.Play: level is null"); return; }
        Current = level;
        SceneManager.LoadScene(level.sceneName);
    }

    public static void PlayFirst()
    {
        if (LevelList.Instance != null) Play(LevelList.Instance.First);
    }

    public static LevelData ResolveForActiveScene()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (Current != null && Current.sceneName == scene) return Current;
        Current = LevelList.Instance != null ? LevelList.Instance.FindByScene(scene) : null;
        return Current;
    }
}
