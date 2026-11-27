using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Week 13 — Juice Pass. Ойынның «сезімі» бір жерде:
//   Juice.Play(FxKind, позиция)  — бөлшектер (пул: әр түрге бірнеше дайын ParticleSystem, Instantiate жоқ)
//   Juice.Shake(trauma)          — экран шайқалуы (CameraFollow оффсетті қосады)
//   Juice.HitStop(секунд)        — 0.05 с «қатып қалу», сосын timeScale ӘРҚАШАН 1-ге қайтады
//   Juice.Enabled                — эффектілерді өшіру/қосу (бейнедегі before/after үшін: F1 немесе FPS жазуын бас)
//
// Кім шақырады: Bullet (Hit), Shooter (Muzzle), Movement (Pickup, Land), Health (Hurt, Heal),
//               EnemyBase / Boss (Death + Shake + HitStop), LevelRunner (Win).
// Барлық сандар — Resources/JuiceSettings asset-те.
public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }
    public static bool Enabled { get; private set; } = true;
    public static event System.Action<bool> EnabledChanged;

    public JuiceSettings Settings { get; private set; }

    readonly Dictionary<FxKind, ParticleSystem[]> pools = new Dictionary<FxKind, ParticleSystem[]>();
    readonly Dictionary<FxKind, int> next = new Dictionary<FxKind, int>();
    Transform poolRoot;

    float trauma;
    Vector3 shakeOffset;
    float shakeRoll;
    float hitStopUntil = -1f;           // unscaled уақыт; −1 = hit stop жоқ

    public static Vector3 ShakeOffset => Instance != null ? Instance.shakeOffset : Vector3.zero;   // камераның өз осінде
    public static float ShakeRoll => Instance != null ? Instance.shakeRoll : 0f;
    public static bool IsHitStopped => Instance != null && Instance.hitStopUntil > 0f;
    public static JuiceSettings S => Instance != null ? Instance.Settings : null;

    // Domain reload өшірулі болса да (Enter Play Mode Options) static мәндер тазарады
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
        var go = new GameObject("[Juice]");
        DontDestroyOnLoad(go);
        go.AddComponent<Juice>();
        go.AddComponent<FpsCounter>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Settings = Resources.Load<JuiceSettings>("JuiceSettings");
        if (Settings == null) Debug.LogWarning("[Cloud Strike] Resources/JuiceSettings not found — run Tools → Cloud Strike → Build Juice Pass");

        poolRoot = new GameObject("FX Pool").transform;
        poolRoot.SetParent(transform, false);
        // пулдарды бірден жасаймыз: бірінші оқ тигенде Instantiate «кідірісі» болмайды
        foreach (FxKind k in System.Enum.GetValues(typeof(FxKind))) PoolOf(k);

        // Android әдепкіде 30 кадрмен шектейді — 60-қа рұқсат береміз (FPS санағыш шын мәнді көрсетеді)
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
        // жаңа сахна: ескі бөлшектер, шайқалу, hit stop қалмайды
        StopAll();
        trauma = 0f;
        RestoreTime();
    }

    // ================= API =================

    public static void Play(FxKind kind, Vector3 position, float scale = 1f) => Play(kind, position, Vector3.zero, scale);

    // normal — бөлшектер қай жаққа шашырайды (мысалы, оқ тиген беттің нормалі). zero = жоғары.
    public static void Play(FxKind kind, Vector3 position, Vector3 normal, float scale = 1f)
    {
        if (!Enabled || Instance == null) return;
        ParticleSystem ps = Instance.Take(kind);
        if (ps == null) return;

        Transform t = ps.transform;
        t.SetPositionAndRotation(position, normal.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(normal) : Quaternion.LookRotation(Vector3.up));
        t.localScale = Vector3.one * scale;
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
        // пауза кезінде (timeScale 0) hit stop бастамаймыз — пауза өзі басқарады
        if (PauseMenu.IsPaused || Time.timeScale == 0f) return;
        Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + seconds);   // қатарынан келсе — ұзартамыз, қосылмайды
        Time.timeScale = Instance.Settings != null ? Instance.Settings.hitStopScale : 0.05f;
    }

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
        Debug.Log("[Cloud Strike] Juice " + (on ? "ON" : "OFF"));
    }

    public static void Toggle() => SetEnabled(!Enabled);

    // ================= ішкі =================

    void StopAll()
    {
        foreach (var pool in pools.Values)
            foreach (ParticleSystem ps in pool)
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    ParticleSystem[] PoolOf(FxKind kind)
    {
        if (!pools.TryGetValue(kind, out ParticleSystem[] pool))
        {
            JuiceSettings.FxEntry e = Settings != null ? Settings.Get(kind) : null;
            if (e == null || e.prefab == null) { pools[kind] = pool = new ParticleSystem[0]; }
            else
            {
                pool = new ParticleSystem[Mathf.Max(1, e.poolSize)];
                for (int i = 0; i < pool.Length; i++)
                {
                    pool[i] = Instantiate(e.prefab, poolRoot);
                    pool[i].name = e.prefab.name + " #" + i;
                }
                pools[kind] = pool;
            }
            next[kind] = 0;
        }
        return pool;
    }

    ParticleSystem Take(FxKind kind)
    {
        ParticleSystem[] pool = PoolOf(kind);
        if (pool.Length == 0) return null;

        // кезекпен: бос дананы іздейміз, бәрі ойнап жатса — ең ескісін қайта қолданамыз
        int start = next[kind];
        for (int i = 0; i < pool.Length; i++)
        {
            int k = (start + i) % pool.Length;
            if (!pool[k].IsAlive(true)) { next[kind] = (k + 1) % pool.Length; return pool[k]; }
        }
        next[kind] = (start + 1) % pool.Length;
        return pool[start];
    }

    void Update()
    {
        // F1 — эффектілер on/off (компьютерде бейне түсіргенде; телефонда FPS жазуын басу)
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) Toggle();

        // hit stop бітті ме — нақты (unscaled) уақытпен
        if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil) RestoreTime();

        UpdateShake();
    }

    void UpdateShake()
    {
        JuiceSettings s = Settings;
        if (s == null || trauma <= 0f || Time.timeScale == 0f)   // паузада камера тыныш
        {
            shakeOffset = Vector3.zero; shakeRoll = 0f;
            if (Time.timeScale != 0f) trauma = 0f;
            return;
        }
        // unscaled: hit stop кезінде де шайқалады (соққы «салмақты» сезіледі)
        float t = Time.unscaledTime * s.shakeFrequency;
        float k = trauma * trauma;
        shakeOffset = new Vector3(Mathf.PerlinNoise(t, 0.1f) * 2f - 1f, Mathf.PerlinNoise(0.7f, t) * 2f - 1f, 0f) * (s.shakeMaxOffset * k);
        shakeRoll = (Mathf.PerlinNoise(t, 3.3f) * 2f - 1f) * s.shakeMaxRoll * k;
        trauma = Mathf.Max(0f, trauma - s.traumaDecay * Time.unscaledDeltaTime);
    }

    // hit stop-ты аяқтайды. Пауза болса — timeScale-ге тимейміз (оны PauseMenu қайтарады).
    void RestoreTime()
    {
        if (hitStopUntil <= 0f) return;
        hitStopUntil = -1f;
        if (!PauseMenu.IsPaused) Time.timeScale = 1f;
    }
}
