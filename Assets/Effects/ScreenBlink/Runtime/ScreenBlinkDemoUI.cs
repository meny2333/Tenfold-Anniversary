using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small demo-only control panel. It exercises the public controller API
/// through normal UGUI events; no OS-level input is synthesized.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScreenBlinkDemoUI : MonoBehaviour
{
    [SerializeField] private ScreenBlinkController controller;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Button autoButton;
    [SerializeField] private Button blinkButton;
    [SerializeField] private Button slowButton;
    [SerializeField] private Slider closureSlider;
    [SerializeField] private Text autoLabel;
    [SerializeField] private Text slowLabel;
    [SerializeField] private Text statusLabel;
    [SerializeField] private Text closureLabel;
    [SerializeField, Min(1f)] private float fadeSpeed = 10f;
    [SerializeField] private bool buildRuntimeControlsIfUnassigned = true;

    private bool bound;
    private GameObject runtimeControls;

    public ScreenBlinkController Controller => controller;
    public Slider ClosureSlider => closureSlider;
    public Button AutoButton => autoButton;
    public Button BlinkButton => blinkButton;
    public Button SlowButton => slowButton;

    private void Awake()
    {
        if (controller == null)
            controller = FindAnyObjectByType<ScreenBlinkController>();
        if (buildRuntimeControlsIfUnassigned && panelGroup == null && controller != null)
            BuildRuntimeControls();
        Bind();
        Sync(0f);
    }

    /// <summary>
    /// The hand-authored demo scene keeps its UI out of serialized UGUI so the
    /// scene remains small. The editor builder supplies references instead and
    /// this path is skipped. Both paths use the same UGUI event handlers.
    /// </summary>
    public void BuildRuntimeControls()
    {
        if (panelGroup != null)
            return;
        runtimeControls = new GameObject("ScreenBlinkRuntimeUI", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = runtimeControls.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = runtimeControls.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 540f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform panel = MakeRect("ControlPanel", runtimeControls.transform,
            Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(28f, 28f),
            new Vector2(420f, 160f));
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.025f, 0.035f, 0.05f, 0.86f);
        panelGroup = panel.gameObject.AddComponent<CanvasGroup>();

        Image accent = MakeImage(panel, "Accent", new Color(0.95f, 0.58f, 0.18f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 3f));
        accent.raycastTarget = false;

        MakeText(panel, "Title", "SCREEN BLINK / TEST RIG", 14,
            new Color(0.98f, 0.72f, 0.30f), TextAnchor.MiddleLeft,
            new Vector2(16f, -13f), new Vector2(230f, 20f));
        statusLabel = MakeText(panel, "Status", "OPEN   CLOSURE 0.00", 10,
            new Color(0.55f, 0.68f, 0.82f), TextAnchor.MiddleRight,
            new Vector2(-16f, -14f), new Vector2(150f, 18f));
        SetTopRight(statusLabel.rectTransform);

        autoButton = MakeButton(panel, "AutoButton", "AUTO CYCLE: ON",
            new Vector2(16f, -44f), new Vector2(124f, 30f));
        blinkButton = MakeButton(panel, "BlinkButton", "BLINK ONCE",
            new Vector2(148f, -44f), new Vector2(124f, 30f));
        slowButton = MakeButton(panel, "SlowButton", "SLOW-MO: OFF",
            new Vector2(280f, -44f), new Vector2(124f, 30f));
        autoLabel = autoButton.GetComponentInChildren<Text>();
        slowLabel = slowButton.GetComponentInChildren<Text>();

        MakeText(panel, "ClosureCaption", "CLOSURE", 11,
            new Color(0.65f, 0.74f, 0.84f), TextAnchor.MiddleLeft,
            new Vector2(16f, -90f), new Vector2(64f, 18f));
        closureSlider = MakeSlider(panel, "ClosureSlider",
            new Vector2(84f, -90f), new Vector2(250f, 22f));
        closureLabel = MakeText(panel, "ClosureValue", "0.000", 11,
            new Color(0.95f, 0.78f, 0.42f), TextAnchor.MiddleRight,
            new Vector2(342f, -90f), new Vector2(62f, 18f));
        SetTopRight(closureLabel.rectTransform);
        closureLabel.rectTransform.anchoredPosition = new Vector2(-16f, -90f);
        MakeText(panel, "Hint", "SLIDER = MANUAL  /  FAST CLOSE, SLOW OPEN", 10,
            new Color(0.42f, 0.52f, 0.62f), TextAnchor.MiddleLeft,
            new Vector2(16f, -126f), new Vector2(388f, 14f));

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static Image MakeImage(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax, pivot,
            anchoredPosition, sizeDelta);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static Text MakeText(Transform parent, string name, string content, int fontSize,
        Color color, TextAnchor alignment, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = MakeRect(name, parent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPosition, sizeDelta);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.text = content;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string label,
        Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = MakeRect(name, parent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPosition, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.10f, 0.14f, 0.18f, 1f);
        colors.highlightedColor = new Color(0.18f, 0.24f, 0.30f, 1f);
        colors.pressedColor = new Color(0.95f, 0.58f, 0.18f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.08f, 0.09f, 0.11f, 0.6f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        MakeText(rect, "Label", label, 12, new Color(0.82f, 0.90f, 1f),
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
        RectTransform labelRect = rect.Find("Label") as RectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = Vector2.zero;
        return button;
    }

    private static void SetTopRight(RectTransform rect)
    {
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
    }

    private static Slider MakeSlider(Transform parent, string name, Vector2 anchoredPosition,
        Vector2 size)
    {
        RectTransform rect = MakeRect(name, parent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPosition, size);
        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0f;

        MakeImage(rect, "Background", new Color(0.10f, 0.14f, 0.18f, 1f),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(0f, 6f));
        RectTransform fillArea = MakeRect("Fill Area", rect, new Vector2(0f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(-16f, 8f));
        Image fill = MakeImage(fillArea, "Fill", new Color(0.95f, 0.58f, 0.18f, 1f),
            Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        slider.fillRect = fill.rectTransform;

        RectTransform handleArea = MakeRect("Handle Slide Area", rect,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-16f, 0f));
        Image handle = MakeImage(handleArea, "Handle", new Color(0.98f, 0.78f, 0.38f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(14f, 18f));
        handle.raycastTarget = true;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        return slider;
    }

    public void Bind()
    {
        if (bound)
            return;
        if (controller == null)
            controller = FindAnyObjectByType<ScreenBlinkController>();
        if (controller == null)
            return;

        bound = true;
        if (autoButton != null)
            autoButton.onClick.AddListener(OnAutoClicked);
        if (blinkButton != null)
            blinkButton.onClick.AddListener(OnBlinkClicked);
        if (slowButton != null)
            slowButton.onClick.AddListener(OnSlowClicked);
        if (closureSlider != null)
            closureSlider.onValueChanged.AddListener(OnClosureChanged);
    }

    private void OnDestroy()
    {
        if (!bound)
            return;
        if (autoButton != null)
            autoButton.onClick.RemoveListener(OnAutoClicked);
        if (blinkButton != null)
            blinkButton.onClick.RemoveListener(OnBlinkClicked);
        if (slowButton != null)
            slowButton.onClick.RemoveListener(OnSlowClicked);
        if (closureSlider != null)
            closureSlider.onValueChanged.RemoveListener(OnClosureChanged);
    }

    private void Update()
    {
        Sync(Time.unscaledDeltaTime);
    }

    public void Sync(float deltaTime)
    {
        if (controller == null)
            return;

        if (autoLabel != null)
            autoLabel.text = controller.AutoCycle ? "AUTO CYCLE: ON" : "AUTO CYCLE: OFF";
        if (slowLabel != null)
            slowLabel.text = controller.SlowMotion
                ? "SLOW-MO: 0.25x"
                : "SLOW-MO: OFF";
        if (statusLabel != null)
            statusLabel.text = controller.Phase.ToString().ToUpperInvariant()
                + "   CLOSURE " + controller.Closure.ToString("0.00");
        if (closureLabel != null)
            closureLabel.text = controller.Closure.ToString("0.000");
        if (closureSlider != null)
            closureSlider.SetValueWithoutNotify(controller.Closure);

        if (panelGroup != null)
        {
            bool manual = controller.Phase == ScreenBlinkPhase.Manual;
            bool hideForBlink = !manual && controller.Closure > 0.97f
                && (controller.AutoCycle || controller.IsBlinking);
            if (hideForBlink && controller.Closure >= 0.999f)
                panelGroup.alpha = 0f;
            else
                panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha,
                    hideForBlink ? 0f : 1f,
                    fadeSpeed * Mathf.Max(0f, deltaTime));
            panelGroup.blocksRaycasts = panelGroup.alpha > 0.35f;
            panelGroup.interactable = panelGroup.alpha > 0.35f;
        }
    }

    private void OnAutoClicked()
    {
        controller.SetAutoCycle(!controller.AutoCycle);
        Sync(0f);
    }

    private void OnBlinkClicked()
    {
        controller.BlinkOnce();
        Sync(0f);
    }

    private void OnSlowClicked()
    {
        controller.SetSlowMotion(!controller.SlowMotion);
        Sync(0f);
    }

    private void OnClosureChanged(float value)
    {
        controller.SetManualClosure(value);
        Sync(0f);
    }
}
