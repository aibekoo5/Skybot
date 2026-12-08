using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FpsCounter : MonoBehaviour
{
    const float Interval = 0.5f;

    Canvas canvas;
    TextMeshProUGUI label, poolLabel;
    int frames;
    float timer, fps, ms;

    void Start()
    {
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Juice.EnabledChanged += _ => Refresh();
        Pools.EnabledChanged += _ => Refresh();
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene s, LoadSceneMode m) => canvas.gameObject.SetActive(s.name != "Main menu");

    void Build()
    {
        GameObject cgo = new GameObject("FPS Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = cgo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        GameObject plate = new GameObject("FPS", typeof(RectTransform), typeof(Image), typeof(Button));
        plate.transform.SetParent(cgo.transform, false);
        RectTransform rt = (RectTransform)plate.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(-125f, 24f);
        rt.sizeDelta = new Vector2(470f, 64f);
        plate.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        plate.GetComponent<Button>().onClick.AddListener(Juice.Toggle);

        GameObject text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        text.transform.SetParent(plate.transform, false);
        RectTransform trt = (RectTransform)text.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        label = text.GetComponent<TextMeshProUGUI>();
        label.fontSize = 34;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = "-- FPS";

        GameObject poolPlate = Instantiate(plate, cgo.transform);
        poolPlate.name = "Pool";
        RectTransform prt = (RectTransform)poolPlate.transform;
        prt.anchoredPosition = new Vector2(250f, 24f);
        prt.sizeDelta = new Vector2(250f, 64f);
        Button pb = poolPlate.GetComponent<Button>();
        pb.onClick = new Button.ButtonClickedEvent();
        pb.onClick.AddListener(Pools.Toggle);
        poolLabel = poolPlate.GetComponentInChildren<TextMeshProUGUI>();
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f2Key.wasPressedThisFrame) Pools.Toggle();
        frames++;
        timer += Time.unscaledDeltaTime;
        if (timer < Interval) return;
        fps = frames / timer;
        ms = timer * 1000f / frames;
        Refresh();
        frames = 0;
        timer = 0f;
    }

    void Refresh()
    {
        if (label == null) return;
        label.SetText(Juice.Enabled ? "{0:0} FPS  {1:1} ms  FX ON" : "{0:0} FPS  {1:1} ms  FX OFF", fps, ms);
        label.color = fps >= 30f ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.45f, 0.4f);
        if (poolLabel == null) return;
        poolLabel.text = Pools.Enabled ? "POOL ON" : "POOL OFF";
        poolLabel.color = Pools.Enabled ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.45f, 0.4f);
    }
}
