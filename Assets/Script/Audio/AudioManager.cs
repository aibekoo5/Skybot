using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    SoundBank bank;
    readonly AudioSource[] music = new AudioSource[2];
    int active;
    AudioSource ui;
    Coroutine fade;
    bool paused;

    public SoundBank Bank => bank;
    public AudioClip CurrentMusic => music[active] != null ? music[active].clip : null;
    public bool IsPaused => paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        SoundBank b = Resources.Load<SoundBank>("SoundBank");
        if (b == null) { Debug.LogWarning("Resources/SoundBank not found"); return; }
        GameObject go = new GameObject("[AudioManager]");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>().Init(b);
    }

    void Init(SoundBank b)
    {
        Instance = this;
        bank = b;
        for (int i = 0; i < 2; i++)
        {
            music[i] = NewSource(bank.musicGroup);
            music[i].loop = true;
            music[i].volume = 0f;
            music[i].priority = 0;
        }
        ui = NewSource(bank.sfxGroup);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    AudioSource NewSource(UnityEngine.Audio.AudioMixerGroup group)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.outputAudioMixerGroup = group;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        return s;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void Start() => ApplyVolumes();

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetPaused(false);
        RouteSceneSources(scene);
        HookUiClicks(scene);
        bool menu = System.Array.IndexOf(bank.menuScenes, scene.name) >= 0;
        PlayMusic(menu ? bank.menuMusic : bank.levelMusic);
        ApplyVolumes();
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        AudioSource cur = music[active];
        if (cur.clip == clip && cur.isPlaying) return;

        AudioSource next = music[1 - active];
        if (next.clip != clip || !next.isPlaying)
        {
            next.clip = clip;
            next.volume = 0f;
            next.Play();
        }
        active = 1 - active;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Crossfade(cur, next, bank.crossfadeTime));
    }

    IEnumerator Crossfade(AudioSource from, AudioSource to, float time)
    {
        float fromStart = from.volume, toStart = to.volume;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time * Mathf.PI * 0.5f;
            from.volume = fromStart * Mathf.Cos(k);
            to.volume = Mathf.Lerp(toStart, 1f, Mathf.Sin(k));
            yield return null;
        }
        from.volume = 0f;
        from.Stop();
        to.volume = 1f;
        fade = null;
    }

    public static float ToDecibels(float linear) => linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;

    public void ApplyVolumes()
    {
        if (bank == null || bank.mixer == null) return;
        SettingsData s = SaveSystem.Settings;
        bank.mixer.SetFloat(bank.musicParam, s.musicOn ? ToDecibels(s.musicVolume) : -80f);
        bank.mixer.SetFloat(bank.sfxParam, ToDecibels(s.sfxVolume));
    }

    public void SetPaused(bool value)
    {
        if (bank == null || paused == value) return;
        paused = value;
        var snapshot = value ? bank.pausedSnapshot : bank.normalSnapshot;
        if (snapshot != null) snapshot.TransitionTo(value ? 0.3f : 0.2f);
    }

    public void PlayClick()
    {
        if (bank.uiClick == null || bank.uiClick.Length == 0) return;
        ui.pitch = RandomPitch();
        ui.PlayOneShot(bank.uiClick[Random.Range(0, bank.uiClick.Length)], bank.uiVolume);
    }

    public void PlayWin(AudioClip fallback = null) => PlayUi(bank.win != null ? bank.win : fallback);
    public void PlayLose() => PlayUi(bank.lose);

    void PlayUi(AudioClip clip)
    {
        if (clip == null) return;
        ui.pitch = 1f;
        ui.PlayOneShot(clip);
    }

    public static void PlayAt(AudioClip clip, Vector3 pos, float volume = 1f)
    {
        if (clip == null) return;
        GameObject go = new GameObject("OneShot " + clip.name);
        go.transform.position = pos;
        AudioSource s = go.AddComponent<AudioSource>();
        if (Instance != null) s.outputAudioMixerGroup = Instance.bank.sfxGroup;
        s.spatialBlend = 0.8f;
        s.minDistance = 6f;
        s.maxDistance = 60f;
        s.pitch = RandomPitch();
        s.PlayOneShot(clip, volume);
        Destroy(go, clip.length / s.pitch + 0.2f);
    }

    public static float RandomPitch() =>
        Instance == null ? Random.Range(0.92f, 1.08f) : Random.Range(Instance.bank.pitchMin, Instance.bank.pitchMax);

    public static void PlayVaried(AudioSource src, AudioClip a, AudioClip b = null, float volume = 1f)
    {
        AudioClip clip = b != null && (a == null || Random.value < 0.5f) ? b : a;
        if (src == null || clip == null) return;
        src.pitch = RandomPitch();
        src.PlayOneShot(clip, volume);
    }

    void RouteSceneSources(Scene scene)
    {
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (s.gameObject.scene != scene) continue;
            if (s.loop && s.clip != null && (s.clip == bank.menuMusic || s.clip == bank.levelMusic))
            {
                s.Stop();
                s.enabled = false;
            }
            else if (s.outputAudioMixerGroup == null) s.outputAudioMixerGroup = bank.sfxGroup;
        }
    }

    void HookUiClicks(Scene scene)
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            if (b.gameObject.scene == scene) b.onClick.AddListener(PlayClick);
        foreach (Toggle t in FindObjectsByType<Toggle>(FindObjectsInactive.Include))
            if (t.gameObject.scene == scene) t.onValueChanged.AddListener(_ => PlayClick());
    }
}
