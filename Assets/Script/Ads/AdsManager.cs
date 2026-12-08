using System;
using GoogleMobileAds.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AdsManager : MonoBehaviour
{
    public const string AndroidAppId   = "ca-app-pub-3940256099942544~3347511713";
    public const string BannerId       = "ca-app-pub-3940256099942544/6300978111";
    public const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
    public const string RewardedId     = "ca-app-pub-3940256099942544/5224354917";

    public const float InterstitialGap = 180f;
    const float RetryDelay = 30f;
    static readonly string[] MenuScenes = { "Main menu", "Win" };

    public static AdsManager Instance { get; private set; }
    public static bool Simulate;
    public static event Action StateChanged;

    public static bool BannerVisible { get; private set; }
    static readonly System.Collections.Generic.HashSet<BannerSpot> spots = new System.Collections.Generic.HashSet<BannerSpot>();
    public static float LastInterstitialTime { get; private set; } = float.NegativeInfinity;
    public static float Now => Time.realtimeSinceStartup;

    BannerView banner;
    InterstitialAd interstitial;
    RewardedAd rewarded;
    bool ready, loadingInterstitial, loadingRewarded;
    float retryInterstitialAt = -1f, retryRewardedAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        BannerVisible = false;
        spots.Clear();
        LastInterstitialTime = float.NegativeInfinity;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("[AdsManager]");
        DontDestroyOnLoad(go);
        go.AddComponent<AdsManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (Simulate) { ready = true; OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); return; }

        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(_ =>
        {
            ready = true;
            LoadInterstitial();
            LoadRewarded();
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        });
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance != this) return;
        Instance = null;
        banner?.Destroy();
        interstitial?.Destroy();
        rewarded?.Destroy();
    }

    void Update()
    {
        if (!ready || Simulate) return;
        if (retryInterstitialAt > 0f && Now >= retryInterstitialAt) LoadInterstitial();
        if (retryRewardedAt > 0f && Now >= retryRewardedAt) LoadRewarded();
    }

    public static bool IsMenuScene(string scene) => Array.IndexOf(MenuScenes, scene) >= 0;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshBanner();

    public static void SetBannerSpot(BannerSpot spot, bool on)
    {
        if (on) spots.Add(spot); else spots.Remove(spot);
        if (Instance != null) Instance.RefreshBanner();
    }

    void RefreshBanner()
    {
        spots.RemoveWhere(s => s == null);
        bool want = ready && spots.Count > 0 && IsMenuScene(SceneManager.GetActiveScene().name);
        if (want == BannerVisible) return;
        if (want) ShowBanner(); else HideBanner();
    }

    void ShowBanner()
    {
        if (!Simulate)
        {
            if (banner == null)
            {
                banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                banner.OnBannerAdLoadFailed += e => Debug.LogWarning("[Ads] banner failed: " + e.GetMessage());
                banner.LoadAd(new AdRequest());
            }
            banner.Show();
        }
        BannerVisible = true;
        StateChanged?.Invoke();
    }

    void HideBanner()
    {
        banner?.Hide();
        BannerVisible = false;
        StateChanged?.Invoke();
    }

    public static float InterstitialCooldownLeft => Mathf.Max(0f, LastInterstitialTime + InterstitialGap - Now);

    public static bool InterstitialReady =>
        Instance != null && InterstitialCooldownLeft <= 0f &&
        (Simulate || (Instance.interstitial != null && Instance.interstitial.CanShowAd()));

    public static void BetweenLevels(Action next)
    {
        if (!InterstitialReady) { next(); return; }

        LastInterstitialTime = Now;
        bool done = false;
        void Continue()
        {
            if (done) return;
            done = true;
            AudioListener.pause = false;
            next();
        }

        if (Simulate) { Continue(); return; }

        InterstitialAd ad = Instance.interstitial;
        Instance.interstitial = null;
        ad.OnAdFullScreenContentClosed += () => { ad.Destroy(); Instance?.LoadInterstitial(); Continue(); };
        ad.OnAdFullScreenContentFailed += e => { ad.Destroy(); Instance?.LoadInterstitial(); Continue(); };
        AudioListener.pause = true;
        ad.Show();
    }

    void LoadInterstitial()
    {
        if (loadingInterstitial || interstitial != null) return;
        loadingInterstitial = true;
        retryInterstitialAt = -1f;
        InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
        {
            loadingInterstitial = false;
            if (error != null || ad == null) { retryInterstitialAt = Now + RetryDelay; return; }
            interstitial = ad;
            StateChanged?.Invoke();
        });
    }

    public static bool RewardedReady =>
        Instance != null && (Simulate || (Instance.rewarded != null && Instance.rewarded.CanShowAd()));

    public static bool ShowRewarded(Action onReward)
    {
        if (!RewardedReady) return false;
        if (Simulate) { onReward(); StateChanged?.Invoke(); return true; }

        RewardedAd ad = Instance.rewarded;
        Instance.rewarded = null;
        ad.OnAdFullScreenContentClosed += () => { AudioListener.pause = false; ad.Destroy(); Instance?.LoadRewarded(); };
        ad.OnAdFullScreenContentFailed += e => { AudioListener.pause = false; ad.Destroy(); Instance?.LoadRewarded(); };
        AudioListener.pause = true;
        ad.Show(reward => onReward());
        StateChanged?.Invoke();
        return true;
    }

    void LoadRewarded()
    {
        if (loadingRewarded || rewarded != null) return;
        loadingRewarded = true;
        retryRewardedAt = -1f;
        RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
        {
            loadingRewarded = false;
            if (error != null || ad == null) { retryRewardedAt = Now + RetryDelay; return; }
            rewarded = ad;
            StateChanged?.Invoke();
        });
    }
}
