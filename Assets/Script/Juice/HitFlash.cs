using UnityEngine;

public class HitFlash : MonoBehaviour
{
    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

    [SerializeField] Color flashColor = new Color(3f, 3f, 3f, 1f);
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
        float left = until - Time.unscaledTime;
        if (left <= 0f) until = -1f;
        Apply(Mathf.Max(left, 0f) / duration);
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
