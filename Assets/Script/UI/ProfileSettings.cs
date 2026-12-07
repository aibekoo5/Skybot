using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileSettings : MonoBehaviour
{
    public TMP_InputField nameField;
    public TMP_Dropdown colorDropdown;
    public Toggle fullscreenToggle;
    public Toggle musicToggle;
    public Slider volumeSlider;
    public Slider sfxSlider;
    public TextMeshProUGUI musicDbText;
    public TextMeshProUGUI sfxDbText;

    float nextPreview;
    SettingsData S => SaveSystem.Settings;

    void Start()
    {
        nameField.SetTextWithoutNotify(S.playerName);
        colorDropdown.SetValueWithoutNotify(S.playerColor);
        fullscreenToggle.SetIsOnWithoutNotify(S.fullscreen);
        musicToggle.SetIsOnWithoutNotify(S.musicOn);
        volumeSlider.SetValueWithoutNotify(S.musicVolume);
        volumeSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.SetValueWithoutNotify(S.sfxVolume);
        sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        ShowDb();
    }

    public void SaveName(string value) { S.playerName = value; Changed(); }
    public void SaveColor(int index) { S.playerColor = index; Changed(); }
    public void SetMusic(bool isOn) { S.musicOn = isOn; Changed(); }
    public void SetMusicVolume(float value) { S.musicVolume = value; Changed(); }

    public void SetFullscreen(bool isOn)
    {
        S.fullscreen = isOn;
        SaveSystem.ApplyScreen();
        Changed();
    }

    public void SetSfxVolume(float value)
    {
        S.sfxVolume = value;
        Changed();
        if (AudioManager.Instance == null || Time.unscaledTime < nextPreview) return;
        AudioManager.Instance.PlayClick();
        nextPreview = Time.unscaledTime + 0.12f;
    }

    void Changed()
    {
        SaveSystem.ApplyAudio();
        SaveSystem.SaveSoon();
        ShowDb();
    }

    void ShowDb()
    {
        musicDbText.text = S.musicOn ? FormatDb(S.musicVolume) : "OFF";
        sfxDbText.text = FormatDb(S.sfxVolume);
    }

    static string FormatDb(float linear)
    {
        float db = AudioManager.ToDecibels(linear);
        return db <= -79.9f ? "MUTE" : db.ToString("0") + " dB";
    }
}
