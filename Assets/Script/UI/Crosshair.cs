using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CameraFollow))]
public class Crosshair : MonoBehaviour
{
    public float size = 26f;
    public float thickness = 3f;
    public float gap = 6f;
    public Color normalColor = new Color(1f, 1f, 1f, 0.9f);
    public Color enemyColor = new Color(1f, 0.25f, 0.2f, 1f);

    CameraFollow follow;
    RectTransform root;
    Image[] parts;
    Canvas canvas;

    void Start()
    {
        follow = GetComponent<CameraFollow>();
        Build();
    }

    void Build()
    {
        GameObject go = new GameObject("CrosshairCanvas");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        root = new GameObject("Crosshair", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(go.transform, false);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;

        float len = (size - gap) * 0.5f;
        float off = gap * 0.5f + len * 0.5f;
        parts = new[]
        {
            Bar(new Vector2(0, off), new Vector2(thickness, len)),
            Bar(new Vector2(0, -off), new Vector2(thickness, len)),
            Bar(new Vector2(-off, 0), new Vector2(len, thickness)),
            Bar(new Vector2(off, 0), new Vector2(len, thickness)),
            Bar(Vector2.zero, new Vector2(thickness, thickness)),
        };
    }

    Image Bar(Vector2 pos, Vector2 sz)
    {
        RectTransform rt = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(root, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = normalColor;
        img.raycastTarget = false;
        Shadow sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.6f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
        return img;
    }

    void LateUpdate()
    {
        if (follow == null || follow.target == null || root == null) return;
        canvas.enabled = Time.timeScale > 0f;
        if (!canvas.enabled) return;

        follow.GetAimPoint(out Collider hit);
        bool onEnemy = hit != null && (hit.CompareTag("Enemy") || hit.GetComponentInParent<Boss>() != null || hit.GetComponentInParent<EnemyBase>() != null);
        foreach (Image p in parts) p.color = onEnemy ? enemyColor : normalColor;
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
