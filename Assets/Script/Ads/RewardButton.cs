using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardButton : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text label;

    void Awake() => button.onClick.AddListener(Watch);

    void OnEnable()
    {
        AdsManager.StateChanged += Refresh;
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        AdsManager.StateChanged -= Refresh;
        Loc.Changed -= Refresh;
    }

    float nextCheck;

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1f;
        Refresh();
    }

    void Watch()
    {
        if (SaveSystem.Data.bonusHearts >= SaveSystem.MaxBonusHearts) return;
        AdsManager.ShowRewarded(GiveReward);
        Refresh();
    }

    void GiveReward()
    {
        SaveSystem.AddBonusHeart();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        Refresh();
    }

    void Refresh()
    {
        bool full = SaveSystem.Data.bonusHearts >= SaveSystem.MaxBonusHearts;
        bool ready = AdsManager.RewardedReady;
        button.interactable = !full && ready;
        label.text = full ? Loc.T("BONUS HEART READY") : ready ? Loc.T("WATCH AD: +1 HEART") : Loc.T("Ad is loading...");
    }
}
