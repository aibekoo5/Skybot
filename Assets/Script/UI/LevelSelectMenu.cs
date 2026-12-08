using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelSelectMenu : MonoBehaviour
{
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] Transform cardRow;
    [SerializeField] Button cardTemplate;
    [SerializeField] TextMeshProUGUI totalText;
    [SerializeField] GameObject confirmPanel;

    readonly List<GameObject> cards = new List<GameObject>();

    void OnEnable() => Loc.Changed += Refresh;
    void OnDisable() => Loc.Changed -= Refresh;

    public void Open()
    {
        mainMenuPanel.SetActive(false);
        gameObject.SetActive(true);
        confirmPanel.SetActive(false);
        Refresh();
    }

    public void Close()
    {
        confirmPanel.SetActive(false);
        gameObject.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    public void AskReset() => confirmPanel.SetActive(true);

    public void CancelReset() => confirmPanel.SetActive(false);

    public void ConfirmReset()
    {
        SaveSystem.ResetProgress();
        confirmPanel.SetActive(false);
        Refresh();
    }

    void Refresh()
    {
        foreach (GameObject c in cards) Destroy(c);
        cards.Clear();
        cardTemplate.gameObject.SetActive(false);
        if (LevelList.Instance == null) return;

        foreach (LevelData level in LevelList.Instance.levels)
            if (level != null) cards.Add(MakeCard(level));

        totalText.text = Loc.F("Total best score: {0}", SaveSystem.TotalBestScore);
    }

    GameObject MakeCard(LevelData level)
    {
        Button card = Instantiate(cardTemplate, cardRow);
        card.gameObject.SetActive(true);
        card.name = "Card " + level.levelNumber;

        bool open = SaveSystem.IsUnlocked(level.levelNumber);
        int best = SaveSystem.BestScore(level.levelNumber);
        string status = !open ? $"<color=#8A93A8>{Loc.T("LOCKED")}</color>"
                      : best > 0 ? $"<color=#FFB021>{Loc.F("BEST {0}", best)}</color>"
                      : $"<color=#7CE0FF>{Loc.T("NEW")}</color>";
        card.GetComponentInChildren<TextMeshProUGUI>(true).text =
            $"<size=150%><b>{level.levelNumber}</b></size>\n{Loc.T(level.displayName)}\n<size=75%>{status}</size>";

        card.interactable = open;
        card.onClick.AddListener(() => GameSession.Play(level));
        return card.gameObject;
    }
}
