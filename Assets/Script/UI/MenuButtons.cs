using TMPro;
using UnityEngine;

public class MenuButtons : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject helpPanel;
    public LevelSelectMenu levelSelect;
    public TextMeshProUGUI saveStatusText;

    void Start()
    {
        Show(mainMenuPanel);
        if (levelSelect != null) levelSelect.gameObject.SetActive(false);
        ShowSaveStatus();
    }

    void ShowSaveStatus()
    {
        if (saveStatusText == null) return;
        saveStatusText.color = Color.white;
        switch (SaveSystem.LastLoad)
        {
            case SaveLoadResult.Loaded:
                saveStatusText.text = $"Progress loaded: {SaveSystem.Data.unlockedLevels.Count} level(s) unlocked, total best {SaveSystem.TotalBestScore}";
                break;
            case SaveLoadResult.NewGame:
                saveStatusText.text = "New game - no save file yet";
                break;
            case SaveLoadResult.BrokenFileReset:
                saveStatusText.text = "Save file was damaged - started with default values";
                saveStatusText.color = new Color(1f, 0.6f, 0.4f);
                break;
        }
    }

    void Show(GameObject panel)
    {
        mainMenuPanel.SetActive(panel == mainMenuPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        helpPanel.SetActive(panel == helpPanel);
    }

    public void Play()
    {
        if (levelSelect != null) levelSelect.Open();
        else GameSession.PlayFirst();
    }

    public void Settings() => Show(settingsPanel);
    public void OpenHelp() => Show(helpPanel);
    public void CloseHelp() => Show(mainMenuPanel);

    public void Back()
    {
        Show(mainMenuPanel);
        SaveSystem.Save();
    }

    public void Quit()
    {
        SaveSystem.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
