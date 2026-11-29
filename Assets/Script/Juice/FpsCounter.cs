using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Экрандағы FPS санағыш (тапсырма: телефонда 30+ FPS скриншоты).
// Juice өзі қосады, өз Canvas-ы бар (HUD-қа тимейді), төменгі ортада — джойстик пен батырмалардың арасында.
// Жазуды бассаң — эффектілер on/off (before/after бейнесі үшін). Мәзірде көрінбейді.
public class FpsCounter : MonoBehaviour
{
    const float Interval = 0.5f;          // жарты секундта бір рет жаңартамыз (әр кадр емес)
    static readonly string[] Hidden = { "Main menu" };

    Canvas canvas;
    TextMeshProUGUI label;
    Image plate;
    int frames;
    float timer, fps, ms;

    void Start()
    {
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Juice.EnabledChanged += _ => Refresh();
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        bool show = System.Array.IndexOf(Hidden, s.name) < 0;
        if (canvas != null) canvas.gameObject.SetActive(show);
    }

    void Build()
    {
        var cgo = new GameObject("FPS Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = cgo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;   // HUD-пен бірдей: 1920×1080, Match = 1
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        var pgo = new GameObject("FPS", typeof(RectTransform), typeof(Image), typeof(Button));
        pgo.transform.SetParent(cgo.transform, false);
        var rt = (RectTransform)pgo.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 24f);
        rt.sizeDelta = new Vector2(470f, 64f);
        plate = pgo.GetComponent<Image>();
        plate.color = new Color(0f, 0f, 0f, 0.45f);
        pgo.GetComponent<Button>().onClick.AddListener(Juice.Toggle);

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(pgo.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
        label = tgo.GetComponent<TextMeshProUGUI>();
        label.fontSize = 34;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = "-- FPS";
    }

    void Update()
    {
        // unscaled: пауза мен hit stop кезінде де дұрыс санайды
        float dt = Time.unscaledDeltaTime;
        frames++;
        timer += dt;
        if (timer < Interval) return;

        fps = frames / timer;
        ms = timer * 1000f / frames;
        Refresh();
        frames = 0; timer = 0f;
    }

    void Refresh()
    {
        if (label == null) return;
        // TMP SetText: {0:0} = 0 үтірден кейін, {1:1} = 1 таңба; жаңа string жасалмайды (GC жоқ)
        label.SetText(Juice.Enabled ? "{0:0} FPS  {1:1} ms  FX ON" : "{0:0} FPS  {1:1} ms  FX OFF", fps, ms);
        label.color = fps >= 30f ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.45f, 0.4f);
    }
}
