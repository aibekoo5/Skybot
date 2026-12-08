using UnityEngine;

public class BannerSpot : MonoBehaviour
{
    void OnEnable() => AdsManager.SetBannerSpot(this, true);
    void OnDisable() => AdsManager.SetBannerSpot(this, false);
}
