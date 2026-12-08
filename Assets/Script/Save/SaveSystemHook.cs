using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveSystemHook : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        GameObject go = new GameObject("[SaveSystem]") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        go.AddComponent<SaveSystemHook>();
        SaveSystem.Load();
        SaveSystem.ApplyScreen();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SaveSystem.ApplyAudio();
    void Update() => SaveSystem.Tick();
    void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(); }
    void OnApplicationQuit() => SaveSystem.Save();
}
