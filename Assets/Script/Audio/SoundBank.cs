using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "Cloud Strike/Sound Bank", fileName = "SoundBank")]
public class SoundBank : ScriptableObject
{
    [Header("Mixer")]
    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;
    public AudioMixerSnapshot normalSnapshot;
    public AudioMixerSnapshot pausedSnapshot;
    public string masterParam = "MasterVolume";
    public string musicParam = "MusicVolume";
    public string sfxParam = "SfxVolume";

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip levelMusic;
    [Min(0.1f)] public float crossfadeTime = 1f;
    public string[] menuScenes = { "Main menu", "Win" };

    [Header("2D sounds")]
    public AudioClip[] uiClick;
    public AudioClip win;
    public AudioClip lose;
    [Range(0f, 1f)] public float uiVolume = 0.7f;

    [Header("Variation")]
    public float pitchMin = 0.92f;
    public float pitchMax = 1.08f;
}
