using UnityEngine;

// Shader Graph CS_HitFlash-тың жарқылы (бастыққа және жаусыз заттарға).
// Материалды өзгертпейміз — MaterialPropertyBlock арқылы тек _FlashAmount / _FlashColor береміз,
// сондықтан жаңа материал жасалмайды және барлығы бір материалды бөліседі.
// (Жаулардың жарқылы EnemyBase-те: онда ескерту-жыпылықтау да сол арнамен жүреді.)
public class HitFlash : MonoBehaviour
{
    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

    [SerializeField] Color flashColor = new Color(3f, 3f, 3f, 1f);   // HDR: bloom ұстайды
    [SerializeField] float duration = 0.1f;

    Renderer[] renderers;
    MaterialPropertyBlock mpb;
    float until = -1f;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    public void Flash()
    {
        if (!Juice.Enabled) return;
        until = Time.unscaledTime + duration;
        Apply(1f);
    }

    void LateUpdate()
    {
        if (until < 0f) return;
        float left = until - Time.unscaledTime;          // unscaled: hit stop кезінде де сөнеді
        if (left <= 0f) { until = -1f; Apply(0f); return; }
        Apply(left / duration);
    }

    void Apply(float amount)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetFloat(FlashAmountId, amount);
            mpb.SetColor(FlashColorId, flashColor);
            r.SetPropertyBlock(mpb);
        }
    }
}
