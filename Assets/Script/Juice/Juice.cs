using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }
    public static bool Enabled { get; private set; } = true;
    public static event System.Action<bool> EnabledChanged;

    public JuiceSettings Settings { get; private set; }

    readonly Dictionary<FxKind, ParticleSystem[]> pools = new Dictionary<FxKind, ParticleSystem[]>();
    readonly Dictionary<FxKind, int> next = new Dictionary<FxKind, int>();

    float trauma, shakeRoll, hitStopUntil = -1f;
    Vector3 shakeOffset;

    public static JuiceSettings S => Instance != null ? Instance.Settings : null;
    public static Vector3 ShakeOffset => Instance != null ? Instance.shakeOffset : Vector3.zero;
    public static float ShakeRoll => Instance != null ? Instance.shakeRoll : 0f;
    public static bool IsHitStopped => Instance != null && Instance.hitStopUntil > 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        Enabled = true;
        EnabledChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("[Juice]");
        DontDestroyOnLoad(go);
        go.AddComponent<Juice>();
        go.AddComponent<FpsCounter>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Settings = Resources.Load<JuiceSettings>("JuiceSettings");
        if (Settings == null) Debug.LogWarning("Resources/JuiceSettings not found");

        foreach (FxKind k in System.Enum.GetValues(typeof(FxKind))) CreatePool(k);

        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RestoreTime();
        if (Instance == this) Instance = null;
    }

    void OnDisable() => RestoreTime();

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        StopAll();
        trauma = 0f;
        RestoreTime();
    }

    public static void Play(FxKind kind, Vector3 position, float scale = 1f) => Play(kind, position, Vector3.zero, scale);

    public static void Play(FxKind kind, Vector3 position, Vector3 normal, float scale = 1f)
    {
        if (!Enabled || Instance == null) return;
        ParticleSystem ps = Instance.Take(kind);
        if (ps == null) return;

        Vector3 dir = normal.sqrMagnitude > 0.0001f ? normal : Vector3.up;
        ps.transform.SetPositionAndRotation(position, Quaternion.LookRotation(dir));
        ps.transform.localScale = Vector3.one * scale;
        ps.Clear(true);
        ps.Play(true);
    }

    public static void Shake(float amount)
    {
        if (!Enabled || Instance == null) return;
        Instance.trauma = Mathf.Clamp01(Instance.trauma + amount);
    }

    public static void HitStop(float seconds)
    {
        if (!Enabled || Instance == null || seconds <= 0f) return;
        if (PauseMenu.IsPaused || Time.timeScale == 0f) return;
        Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + seconds);
        Time.timeScale = Instance.Settings != null ? Instance.Settings.hitStopScale : 0.05f;
    }

    public static void Toggle() => SetEnabled(!Enabled);

    public static void SetEnabled(bool on)
    {
        if (Enabled == on) return;
        Enabled = on;
        if (Instance != null)
        {
            Instance.trauma = 0f;
            Instance.RestoreTime();
            if (!on) Instance.StopAll();
        }
        EnabledChanged?.Invoke(on);
    }

    void CreatePool(FxKind kind)
    {
        JuiceSettings.FxEntry e = Settings != null ? Settings.Get(kind) : null;
        ParticleSystem[] pool = new ParticleSystem[e == null || e.prefab == null ? 0 : Mathf.Max(1, e.poolSize)];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = Instantiate(e.prefab, transform);
            pool[i].name = e.prefab.name + " #" + i;
        }
        pools[kind] = pool;
        next[kind] = 0;
    }

    ParticleSystem Take(FxKind kind)
    {
        ParticleSystem[] pool = pools[kind];
        if (pool.Length == 0) return null;

        int start = next[kind];
        for (int i = 0; i < pool.Length; i++)
        {
            int k = (start + i) % pool.Length;
            if (!pool[k].IsAlive(true)) { next[kind] = (k + 1) % pool.Length; return pool[k]; }
        }
        next[kind] = (start + 1) % pool.Length;
        return pool[start];
    }

    void StopAll()
    {
        foreach (ParticleSystem[] pool in pools.Values)
            foreach (ParticleSystem ps in pool)
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) Toggle();
        if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil) RestoreTime();
        UpdateShake();
    }

    void UpdateShake()
    {
        JuiceSettings s = Settings;
        if (s == null || trauma <= 0f || Time.timeScale == 0f)
        {
            shakeOffset = Vector3.zero;
            shakeRoll = 0f;
            if (Time.timeScale != 0f) trauma = 0f;
            return;
        }
        float t = Time.unscaledTime * s.shakeFrequency;
        float k = trauma * trauma;
        shakeOffset = new Vector3(Noise(t, 0.1f), Noise(0.7f, t), 0f) * (s.shakeMaxOffset * k);
        shakeRoll = Noise(t, 3.3f) * s.shakeMaxRoll * k;
        trauma = Mathf.Max(0f, trauma - s.traumaDecay * Time.unscaledDeltaTime);
    }

    static float Noise(float x, float y) => Mathf.PerlinNoise(x, y) * 2f - 1f;

    void RestoreTime()
    {
        if (hitStopUntil <= 0f) return;
        hitStopUntil = -1f;
        if (!PauseMenu.IsPaused) Time.timeScale = 1f;
    }
}
