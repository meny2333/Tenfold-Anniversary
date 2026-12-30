using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Driven by the Timeline track, so playback, scrubbing and seeks use the same clock.
[ExecuteAlways]
public class CanterlotSubtitles : MonoBehaviour
{
    [Serializable] public class SubtitleFile { public float fontSize = 40; public Entry[] entries; }
    [Serializable] public class Entry { public string key; public string text; public float[] color; }
    [Serializable] public class VisibilityFile { public float fps; public int frameStart; public Visibility[] objects; }
    [Serializable] public class Visibility { public string name; public Key[] keys; }
    [Serializable] public class Key { public float frame; public int visible; }

    // The opening titles are a separate presentation layer from the source M5
    // dialogue. Their clocks are timeline seconds, not Time.time, so a paused
    // PlayableDirector at t=0 cannot show the first title before StartGame.
    public const double OpeningRawClockOffset = 5d;
    public const double OpeningTitleStart = 90d / 60d; // raw f390 -> Unity f90; faint glyphs by raw f405
    public const double OpeningFirstCut = 305d / 60d;  // raw f605 -> Unity f305
    public const double OpeningSecondCut = 504d / 60d; // raw f804 -> Unity f504
    public const double OpeningThirdCut = 704d / 60d;  // raw f1004 -> Unity f704
    public const float OpeningTitleGlyphsIn = 3.2f;
    // Legacy play-review timing probe; opening display now uses per-line starts.
    public const float OpeningTitleFadeIn = 0.9f;
    public const float OpeningCreditsFadeIn = 0.5333f;
    // These are Unity timeline seconds: raw 16.3s -> U11.3s and raw 16.6s -> U11.6s.
    public const float OpeningTitleFinalFadeStart = 11.616667f;
    public const float OpeningTitleEnd = 11.733333f;
    public const float OpeningPmvAlphaStart = 1.75f;       // raw f405
    public const float OpeningTitleNameAlphaStart = 1.6f;  // raw f396
    // Measured from the 1200x540 source glyph bounds and sampled Palatino faces.
    public const float OpeningPmvFontSize = 78.4f;
    public const float OpeningTitleNameFontSize = 102f;
    public const float OpeningCreditNameFontSize = 76f;
    public const float OpeningCreditBylineFontSize = 68.7f;
    public const float OpeningLocationFontSize = 40f;
    // Text content restored to the pre-FONT2 opening cards; the four Palatino
    // font weights, sizes, anchors and fade timings stay as applied.
    public const string OpeningTitleOne = "Lose You Now";
    public const string OpeningTitleTwo = "Original\nLUMO_Xu";
    public const string OpeningTitleThree = "meny233\nPresents";
    public const string OpeningTitleCreditByline = "Presents";
    public const string OpeningTitleFour = "中心城 正午";
    public const string OpeningTitleCharacters =
        "Lose You NowOriginalLUMO_Xumeny233Presents中心城 正午";

    public TextAsset subtitles;
    public TextAsset visibility;
    public TMP_FontAsset font;
    // English opening cards use Palatino. Dialogue and the Chinese location
    // retain the SanJi font in `font`.
    public TMP_FontAsset openingTitleFont;
    public TMP_FontAsset openingTitleBoldFont;
    public TMP_FontAsset openingTitleItalicFont;
    public TMP_FontAsset openingTitleBoldItalicFont;
    public Camera outputCamera;
    // One world-space canvas follows whichever camera is currently active.
    public Canvas subtitleCanvas;
    public RectTransform safeArea;
    public TextMeshProUGUI label;
    public RectTransform openingTitleRoot;
    public TextMeshProUGUI openingTitle;
    public TextMeshProUGUI openingTitleSecondLine;
    // Chinese location uses the dialogue's SanJi face. The checked raw 0–16s
    // opening has no location card, so this label stays hidden in that span.
    public TextMeshProUGUI openingLocation;
    public string[] VisibleKeys { get; private set; } = Array.Empty<string>();
    public bool OpeningTitleActive { get; private set; }
    public float OpeningTitleAlpha { get; private set; }
    public string OpeningTitleText { get; private set; } = string.Empty;
    public bool OpeningLocationActive { get; private set; }
    public float OpeningLocationAlpha { get; private set; }
    public string OpeningLocationText { get; private set; } = string.Empty;
    // PostProcessLayer consumes the normal canvas in BeforeImageEffects and
    // replaces CameraTarget in OnRenderImage. The presenter suppresses only
    // the opening cards in the normal canvas, then composites their saved TMP
    // meshes in a late OnRenderImage component.
    public int LastPostProcessOverlayFrame { get; private set; } = -1;
    public int LastPostProcessOverlayVertices { get; private set; }
    public string LastPostProcessOverlayCamera { get; private set; } = string.Empty;
    public bool CanvasDeferredForPostProcess { get; private set; }
    public string LastPostProcessOverlayBuffer { get; private set; } = string.Empty;
    Material overlayMaterial;
    TMP_FontAsset overlayMaterialFont;
    Material openingTitleMaterial;
    TMP_FontAsset openingTitleMaterialFont;
    Material openingTitleItalicMaterial;
    TMP_FontAsset openingTitleItalicMaterialFont;
    Material openingTitleBoldMaterial;
    TMP_FontAsset openingTitleBoldMaterialFont;
    Material openingTitleBoldItalicMaterial;
    TMP_FontAsset openingTitleBoldItalicMaterialFont;
    Material openingLocationMaterial;
    TMP_FontAsset openingLocationMaterialFont;
    SubtitleFile textData;
    VisibilityFile timingData;
    Dictionary<string, Visibility> timings;
    TMP_FontAsset configuredFont;
    float configuredLegacyFontSize = -1f;
    bool openingTitleConfigured;
    bool openingLocationConfigured;
    bool restoreCanvasAfterPostProcess;
    CommandBuffer overlayCommand;
    CanterlotSubtitlePostProcessReceiver overlayReceiver;
    readonly List<OverlayDraw> overlayDraws = new List<OverlayDraw>();

    struct OverlayDraw
    {
        public Mesh mesh;
        public Material material;
        public Matrix4x4 matrix;
        public int subMesh;
        public int vertices;
    }

    void OnEnable()
    {
        Camera.onPreCull -= DeferCanvasUntilAfterPostProcess;
        Camera.onPreCull += DeferCanvasUntilAfterPostProcess;
        EnsureUI();
    }

    void OnDisable()
    {
        Camera.onPreCull -= DeferCanvasUntilAfterPostProcess;
        RestoreDeferredCanvas();
        DestroyOverlayReceiver();
    }

    void LateUpdate()
    {
        // OnRenderImage normally completes the overlay in the same camera pass.
        // If a review or an unsupported pipeline skips that callback, restore
        // the normal canvas before evaluating the next frame.
        if (restoreCanvasAfterPostProcess)
            CompletePostProcessOverlay();
        EnsureUI();
    }

    void OnDestroy()
    {
        Camera.onPreCull -= DeferCanvasUntilAfterPostProcess;
        DestroyOverlayReceiver();
        if (overlayCommand != null)
        {
            overlayCommand.Release();
            overlayCommand = null;
        }
        DestroyMaterial(overlayMaterial);
        DestroyMaterial(openingTitleMaterial);
        DestroyMaterial(openingTitleItalicMaterial);
        DestroyMaterial(openingLocationMaterial);
    }

    void DeferCanvasUntilAfterPostProcess(Camera camera)
    {
        // Dedicated UI camera already composites the canvas after post-processing.
        if (uiCamera && subtitleCanvas && subtitleCanvas.renderMode == RenderMode.ScreenSpaceCamera)
            return;
        if (!camera || camera != outputCamera || !subtitleCanvas ||
            !subtitleCanvas.enabled || !isActiveAndEnabled)
            return;
        if (!OverlayTexts().Any(text =>
                text && text.enabled && !string.IsNullOrEmpty(text.text)))
            return;

        // TMP can regenerate while the canvas is disabled, but generation is
        // most reliable while its normal CanvasRenderer path is still live.
        foreach (var text in OverlayTexts())
            if (text && text.enabled && !string.IsNullOrEmpty(text.text))
                text.ForceMeshUpdate(true, true);
        Canvas.ForceUpdateCanvases();

        if (!CaptureOverlayDraws()) return;
        EnsureOverlayReceiver(camera, true);
        restoreCanvasAfterPostProcess = true;
        CanvasDeferredForPostProcess = true;
        subtitleCanvas.enabled = false;
    }

    bool CaptureOverlayDraws()
    {
        overlayDraws.Clear();
        foreach (var text in OverlayTexts())
        {
            if (!text || !text.enabled || !text.gameObject.activeInHierarchy ||
                string.IsNullOrEmpty(text.text))
                continue;

            var info = text.textInfo;
            Matrix4x4 matrix = text.transform.localToWorldMatrix;
            int materialCount = Mathf.Min(info.materialCount, info.meshInfo.Length);
            for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
            {
                var meshInfo = info.meshInfo[materialIndex];
                if (meshInfo.mesh == null || meshInfo.vertexCount == 0) continue;

                Material material = materialIndex < text.canvasRenderer.materialCount
                    ? text.canvasRenderer.GetMaterial(materialIndex)
                    : null;
                if (!material) material = meshInfo.material;
                if (!material) continue;

                int subMeshCount = Mathf.Max(1, meshInfo.mesh.subMeshCount);
                for (int subMesh = 0; subMesh < subMeshCount; subMesh++)
                {
                    overlayDraws.Add(new OverlayDraw
                    {
                        mesh = meshInfo.mesh,
                        material = material,
                        matrix = matrix,
                        subMesh = subMesh,
                        vertices = meshInfo.vertexCount
                    });
                }
            }
        }
        return overlayDraws.Count > 0;
    }

    IEnumerable<TextMeshProUGUI> OverlayTexts()
    {
        // The later dialogue label keeps its established post-processed path.
        // Only the opening cards need to remain sharp above the opening blur.
        if (openingLocation) yield return openingLocation;
        if (openingTitle) yield return openingTitle;
        if (openingTitleSecondLine) yield return openingTitleSecondLine;
    }

    void RestoreDeferredCanvas()
    {
        if (restoreCanvasAfterPostProcess && subtitleCanvas)
            subtitleCanvas.enabled = true;
        restoreCanvasAfterPostProcess = false;
        CanvasDeferredForPostProcess = false;
    }

    internal void CompositeOpeningCards(RenderTexture destination, Camera camera)
    {
        if (!restoreCanvasAfterPostProcess || overlayDraws.Count == 0) return;
        if (overlayCommand == null)
            overlayCommand = new CommandBuffer { name = "Canterlot Subtitle PostProcess Overlay" };
        overlayCommand.Clear();
        overlayCommand.SetRenderTarget(destination);
        overlayCommand.SetViewProjectionMatrices(
            camera.worldToCameraMatrix, camera.projectionMatrix);
        int vertices = 0;
        foreach (var draw in overlayDraws)
        {
            overlayCommand.DrawMesh(
                draw.mesh, draw.matrix, draw.material, draw.subMesh);
            vertices += draw.vertices;
        }
        Graphics.ExecuteCommandBuffer(overlayCommand);

        LastPostProcessOverlayFrame = Time.frameCount;
        LastPostProcessOverlayVertices = vertices;
        LastPostProcessOverlayCamera = camera ? camera.name : string.Empty;
        LastPostProcessOverlayBuffer = "OnRenderImage after PostProcessLayer";
        CompletePostProcessOverlay();
    }

    internal void CompletePostProcessOverlay()
    {
        RestoreDeferredCanvas();
        overlayDraws.Clear();
        if (overlayReceiver) overlayReceiver.enabled = false;
    }

    void EnsureOverlayReceiver(Camera camera, bool activate)
    {
        if (!camera) return;
        if (overlayReceiver && overlayReceiver.gameObject != camera.gameObject)
            DestroyOverlayReceiver();
        if (!overlayReceiver)
        {
            overlayReceiver = camera.GetComponent<CanterlotSubtitlePostProcessReceiver>();
            if (!overlayReceiver)
                overlayReceiver = camera.gameObject.AddComponent<CanterlotSubtitlePostProcessReceiver>();
            overlayReceiver.hideFlags = HideFlags.HideAndDontSave;
        }
        overlayReceiver.presenter = this;
        if (activate || !restoreCanvasAfterPostProcess)
            overlayReceiver.enabled = activate;
    }

    void DestroyOverlayReceiver()
    {
        if (!overlayReceiver) return;
        overlayReceiver.enabled = false;
        overlayReceiver.presenter = null;
        if (Application.isPlaying) Destroy(overlayReceiver);
        else DestroyImmediate(overlayReceiver);
        overlayReceiver = null;
    }

    void DestroyMaterial(Material material)
    {
        if (!material) return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
    }

    public void EnsureUI()
    {
        if (!subtitles || !visibility || !font) return;
        var activeCamera = ResolveActiveCamera();
        if (activeCamera)
        {
            if (activeCamera != outputCamera || (transform.parent && transform.parent != activeCamera.transform))
                BindToCamera(activeCamera);
        }
        if (!outputCamera) return;
        if (textData == null)
            textData = JsonUtility.FromJson<SubtitleFile>(subtitles.text);
        if (timingData == null)
        {
            timingData = JsonUtility.FromJson<VisibilityFile>(visibility.text);
            timings = null;
        }
        // Dictionary fields are not serialized. A domain reload can restore
        // textData/timingData while leaving timings null, so rebuild it
        // independently of the serialized source data.
        if (timings == null)
            timings = timingData.objects.ToDictionary(v => v.name);
        if (!subtitleCanvas)
        {
            var canvasObject = new GameObject("Canterlot_SubtitleCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            subtitleCanvas = canvasObject.GetComponent<Canvas>();
        }
        if (subtitleCanvas.transform.parent != transform)
            subtitleCanvas.transform.SetParent(transform, false);
        subtitleCanvas.renderMode = RenderMode.WorldSpace;
        subtitleCanvas.overrideSorting = true;
        subtitleCanvas.sortingOrder = 1000;
        var canvasRect = (RectTransform)subtitleCanvas.transform;
        canvasRect.anchorMin = canvasRect.anchorMax = new Vector2(.5f, .5f);
        canvasRect.pivot = new Vector2(.5f, .5f);
        canvasRect.sizeDelta = new Vector2(1600f, 900f);
        if (!safeArea || safeArea.parent != canvasRect)
        {
            safeArea = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvasRect, false);
            safeArea.anchorMin = Vector2.zero;
            safeArea.anchorMax = Vector2.one;
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }
        if (!label)
        {
            label = new GameObject("Subtitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
        }
        // The dialogue row belongs to the canvas, not the SafeArea. The SafeArea
        // carries the user's title-card offset, and dialogue must stay bottom
        // centred on screen regardless of where the title card sits.
        if (label.transform.parent != canvasRect) label.transform.SetParent(canvasRect, false);
        if (!overlayMaterial || overlayMaterialFont != font)
        {
            var overlayShader = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (!overlayShader) throw new InvalidOperationException("TMP overlay shader is missing");
            Material previousOverlay = overlayMaterial;
            // The overlay copies the presenter font material, so it must be
            // rebuilt whenever the font asset changes; otherwise the label
            // keeps sampling the previous font's atlas.
            overlayMaterial = new Material(font.material) { shader = overlayShader, name = "Canterlot Subtitle Overlay" };
            overlayMaterialFont = font;
            if (previousOverlay && previousOverlay != overlayMaterial)
                DestroyMaterial(previousOverlay);
        }
        if (configuredFont != font || configuredLegacyFontSize != textData.fontSize)
            ConfigureLegacyLabel();
        EnsureOpeningTitle();
        EnsureOpeningLocation();
        RebindCanvas();
        EnsureOverlayReceiver(outputCamera, false);
    }

    void ConfigureLegacyLabel()
    {
        label.font = font;
        label.fontSharedMaterial = overlayMaterial;
        label.fontSize = textData.fontSize;
        label.alignment = TextAlignmentOptions.Bottom;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.richText = true;
        label.raycastTarget = false;
        label.color = Color.white;
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(.05f, 0f);
        rect.anchorMax = new Vector2(.95f, 0f);
        rect.pivot = new Vector2(.5f, 0f);
        // Keep rendered glyphs above the canvas bottom edge instead of letting
        // the text sit against the Camera.Render viewport boundary. These are
        // canvas-relative, so the SafeArea title offset never drags dialogue.
        rect.offsetMin = new Vector2(0f, 160f);
        rect.offsetMax = new Vector2(0f, 280f);
        configuredFont = font;
        configuredLegacyFontSize = textData.fontSize;
    }

    void EnsureOpeningTitle()
    {
        if (!openingTitleRoot)
        {
            openingTitleRoot = new GameObject("OpeningTitle", typeof(RectTransform)).GetComponent<RectTransform>();
            openingTitleRoot.SetParent(safeArea, false);
        }
        if (openingTitleRoot.parent != safeArea)
            openingTitleRoot.SetParent(safeArea, false);
        openingTitleRoot.anchorMin = Vector2.zero;
        openingTitleRoot.anchorMax = Vector2.one;
        openingTitleRoot.pivot = new Vector2(.5f, .5f);
        openingTitleRoot.offsetMin = openingTitleRoot.offsetMax = Vector2.zero;

        bool titleCreated = EnsureOpeningTitleLabel(ref openingTitle, "Title");
        bool secondLineCreated = EnsureOpeningTitleLabel(ref openingTitleSecondLine, "TitleSecondLine");
        if (!openingTitleConfigured || titleCreated || secondLineCreated ||
            openingTitle.font != (openingTitleFont ? openingTitleFont : font) ||
            openingTitleSecondLine.font != (openingTitleBoldItalicFont ? openingTitleBoldItalicFont :
                                            (openingTitleItalicFont ? openingTitleItalicFont : font)))
            ConfigureOpeningTitle(titleCreated || secondLineCreated ||
                                  (string.IsNullOrEmpty(openingTitle.text) &&
                                   string.IsNullOrEmpty(openingTitleSecondLine.text)));
    }

    bool EnsureOpeningTitleLabel(ref TextMeshProUGUI text, string objectName)
    {
        bool created = false;
        if (!text)
        {
            text = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            created = true;
        }
        if (text.transform.parent != openingTitleRoot)
            text.transform.SetParent(openingTitleRoot, false);
        var rect = text.rectTransform;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(1200f, 300f);
        return created;
    }

    void ConfigureOpeningTitle(bool resetPresentationState)
    {
        TMP_FontAsset titleFont = openingTitleFont ? openingTitleFont : font;
        TMP_FontAsset boldFont = openingTitleBoldFont ? openingTitleBoldFont : titleFont;
        TMP_FontAsset italicFont = openingTitleItalicFont ? openingTitleItalicFont : font;
        TMP_FontAsset boldItalicFont = openingTitleBoldItalicFont ? openingTitleBoldItalicFont : italicFont;
        Color previousColor = openingTitle.color;
        bool previousEnabled = openingTitle.enabled;
        string previousText = openingTitle.text;
        Material previousMaterial = openingTitleMaterial;
        Color previousSecondLineColor = openingTitleSecondLine.color;
        bool previousSecondLineEnabled = openingTitleSecondLine.enabled;
        string previousSecondLineText = openingTitleSecondLine.text;
        Material previousItalicMaterial = openingTitleItalicMaterial;
        Material previousBoldMaterial = openingTitleBoldMaterial;
        Material previousBoldItalicMaterial = openingTitleBoldItalicMaterial;
        EnsureOpeningMaterial(titleFont, ref openingTitleMaterial, ref openingTitleMaterialFont,
                              "Canterlot Opening Title Overlay");
        EnsureOpeningMaterial(boldFont, ref openingTitleBoldMaterial, ref openingTitleBoldMaterialFont,
                              "Canterlot Opening Title Bold Overlay");
        EnsureOpeningMaterial(italicFont, ref openingTitleItalicMaterial, ref openingTitleItalicMaterialFont,
                              "Canterlot Opening Title Italic Overlay");
        EnsureOpeningMaterial(boldItalicFont, ref openingTitleBoldItalicMaterial,
                              ref openingTitleBoldItalicMaterialFont,
                              "Canterlot Opening Title Bold Italic Overlay");
        openingTitle.font = titleFont;
        openingTitle.fontSharedMaterial = openingTitleMaterial;
        openingTitleSecondLine.font = boldItalicFont;
        openingTitleSecondLine.fontSharedMaterial = openingTitleBoldItalicMaterial;
        openingTitle.alignment = TextAlignmentOptions.Center;
        openingTitleSecondLine.alignment = TextAlignmentOptions.Center;
        openingTitle.textWrappingMode = TextWrappingModes.NoWrap;
        openingTitleSecondLine.textWrappingMode = TextWrappingModes.NoWrap;
        openingTitle.overflowMode = TextOverflowModes.Overflow;
        openingTitleSecondLine.overflowMode = TextOverflowModes.Overflow;
        openingTitle.richText = true;
        openingTitleSecondLine.richText = true;
        openingTitle.raycastTarget = false;
        openingTitleSecondLine.raycastTarget = false;
        if (resetPresentationState)
        {
            openingTitle.text = string.Empty;
            openingTitleSecondLine.text = string.Empty;
            openingTitle.color = new Color(1f, 1f, 1f, 0f);
            openingTitleSecondLine.color = new Color(1f, 1f, 1f, 0f);
            openingTitle.enabled = false;
            openingTitleSecondLine.enabled = false;
        }
        openingTitle.outlineWidth = .06f;
        openingTitle.outlineColor = new Color32(0, 0, 0, 175);
        openingTitleSecondLine.outlineWidth = .06f;
        openingTitleSecondLine.outlineColor = new Color32(0, 0, 0, 175);
        // OutlineWidth creates a per-label material instance. Keep that
        // instance for the presenter lifetime so repeated EnsureUI calls do
        // not allocate a new material every frame.
        openingTitleMaterial = openingTitle.fontMaterial;
        openingTitleItalicMaterial = openingTitleSecondLine.fontMaterial;
        openingTitleConfigured = true;
        if (!resetPresentationState)
        {
            // A domain reload clears non-serialized configuration flags while
            // the scene still holds a visible title. Restore the exact state
            // that DisplayAt/Timeline already applied after restyling.
            openingTitle.text = previousText;
            openingTitle.color = previousColor;
            openingTitle.enabled = previousEnabled;
            openingTitleSecondLine.text = previousSecondLineText;
            openingTitleSecondLine.color = previousSecondLineColor;
            openingTitleSecondLine.enabled = previousSecondLineEnabled;
        }
        if (previousMaterial && previousMaterial != openingTitleMaterial)
            DestroyMaterial(previousMaterial);
        if (previousItalicMaterial && previousItalicMaterial != openingTitleItalicMaterial)
            DestroyMaterial(previousItalicMaterial);
        if (previousBoldMaterial && previousBoldMaterial != openingTitleBoldMaterial)
            DestroyMaterial(previousBoldMaterial);
        if (previousBoldItalicMaterial && previousBoldItalicMaterial != openingTitleBoldItalicMaterial)
            DestroyMaterial(previousBoldItalicMaterial);
    }

    void EnsureOpeningMaterial(TMP_FontAsset face, ref Material material,
                               ref TMP_FontAsset materialFont, string name)
    {
        if (material && materialFont == face) return;
        var overlayShader = Shader.Find("TextMeshPro/Distance Field Overlay");
        if (!overlayShader) throw new InvalidOperationException("TMP overlay shader is missing");
        if (material) DestroyMaterial(material);
        material = new Material(face.material) { shader = overlayShader, name = name };
        materialFont = face;
    }

    void ApplyOpeningFace(TextMeshProUGUI text, string value)
    {
        if (!text) return;
        TMP_FontAsset expected = value == OpeningTitleThree
            ? (openingTitleBoldFont ? openingTitleBoldFont : openingTitleFont)
            : value == OpeningTitleTwo
                ? (openingTitleBoldItalicFont ? openingTitleBoldItalicFont : openingTitleItalicFont)
                : value == OpeningTitleCreditByline
                    ? (openingTitleItalicFont ? openingTitleItalicFont : font)
                    : (openingTitleFont ? openingTitleFont : font);
        Material material = expected == openingTitleBoldFont ? openingTitleBoldMaterial
            : expected == openingTitleBoldItalicFont ? openingTitleBoldItalicMaterial
            : expected == openingTitleItalicFont ? openingTitleItalicMaterial
            : openingTitleMaterial;
        if (text.font != expected || text.fontSharedMaterial != material)
        {
            text.font = expected;
            text.fontSharedMaterial = material;
        }
    }

    // User-requested left placement for the restored opening cards, relative
    // to the measured raw_CN anchors.
    public const float OpeningCardLeftShift = -0.28f;

    void SetOpeningCardLayout(bool credits, string text)
    {
        // Restored three sequential single-label cards, all left-aligned with
        // enough margin for the wider first line.
        float shift = OpeningCardLeftShift;
        if (text == OpeningTitleOne) shift += .10f;
        else if (text == OpeningTitleTwo) shift += .05f;
        float x = .4872f + shift;
        SetOpeningLine(openingTitle, new Vector2(x, .68f), credits ? OpeningCreditNameFontSize : 76f);
        SetOpeningLine(openingTitleSecondLine, new Vector2(x, .68f), OpeningCreditBylineFontSize);
    }

    static void SetOpeningLine(TextMeshProUGUI text, Vector2 position, float size)
    {
        if (!text) return;
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = position;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1200f, 300f);
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
    }

    // The location card is its own label under the canvas so the first beat can
    // show "Lose You Now" and "中心城 正午" together, and so it stays bottom
    // centred even though the title card is offset by the SafeArea move.
    void EnsureOpeningLocation()
    {
        if (!openingLocation)
        {
            var locationObject = new GameObject(
                "OpeningLocation", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            openingLocation = locationObject.GetComponent<TextMeshProUGUI>();
            openingLocation.transform.SetParent(subtitleCanvas.transform, false);
            var rect = openingLocation.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 96f);
            rect.sizeDelta = new Vector2(1400f, 80f);
            openingLocationConfigured = false;
        }
        if (openingLocation.transform.parent != subtitleCanvas.transform)
            openingLocation.transform.SetParent(subtitleCanvas.transform, false);
        if (!openingLocationConfigured || openingLocation.font != font)
            ConfigureOpeningLocation(string.IsNullOrEmpty(openingLocation.text));
    }

    void ConfigureOpeningLocation(bool resetPresentationState)
    {
        Color previousColor = openingLocation.color;
        bool previousEnabled = openingLocation.enabled;
        string previousText = openingLocation.text;
        Material previousMaterial = openingLocationMaterial;
        if (!openingLocationMaterial || openingLocationMaterialFont != font)
        {
            var overlayShader = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (!overlayShader) throw new InvalidOperationException("TMP overlay shader is missing");
            // Rebuild from the presenter font material so the label always
            // binds the same font and atlas as the rest of the subtitles.
            openingLocationMaterial = new Material(font.material)
            {
                shader = overlayShader,
                name = "Canterlot Opening Location Overlay"
            };
            openingLocationMaterialFont = font;
        }
        openingLocation.font = font;
        openingLocation.fontSharedMaterial = openingLocationMaterial;
        openingLocation.fontSize = OpeningLocationFontSize;
        openingLocation.alignment = TextAlignmentOptions.Center;
        openingLocation.textWrappingMode = TextWrappingModes.NoWrap;
        openingLocation.overflowMode = TextOverflowModes.Overflow;
        openingLocation.richText = true;
        openingLocation.raycastTarget = false;
        openingLocation.lineSpacing = 0f;
        if (resetPresentationState)
        {
            openingLocation.text = string.Empty;
            openingLocation.color = WarmWhite(0f);
            openingLocation.enabled = false;
        }
        openingLocationMaterial = openingLocation.fontMaterial;
        openingLocationConfigured = true;
        if (!resetPresentationState)
        {
            openingLocation.text = previousText;
            openingLocation.color = previousColor;
            openingLocation.enabled = previousEnabled;
        }
        if (previousMaterial && previousMaterial != openingLocationMaterial)
            DestroyMaterial(previousMaterial);
    }

    static Color WarmWhite(float alpha)
    {
        return new Color(1f, .9725f, .9059f, alpha);
    }

    static Color WithAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    static float SmoothStep01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    static bool TryGetOpeningTitle(double seconds, out string firstLine,
        out string secondLine, out float firstAlpha, out float secondAlpha, out bool credits)
    {
        // Restored original sequential cards: first "Lose You Now" only,
        // then "Original\nLUMO_Xu", then "meny233\nPresents".
        secondLine = string.Empty;
        secondAlpha = 0f;
        if (seconds >= OpeningTitleStart && seconds < OpeningFirstCut)
        {
            firstLine = OpeningTitleOne;
            firstAlpha = SmoothStep01((float)((seconds - OpeningPmvAlphaStart) / OpeningTitleGlyphsIn));
            credits = false;
            return true;
        }
        if (seconds >= OpeningFirstCut && seconds < OpeningSecondCut)
        {
            firstLine = OpeningTitleTwo;
            firstAlpha = SmoothStep01((float)((seconds - OpeningFirstCut) / OpeningCreditsFadeIn));
            credits = false;
            return true;
        }
        if (seconds >= OpeningSecondCut && seconds < OpeningThirdCut)
        {
            firstLine = OpeningTitleThree;
            float fadeIn = SmoothStep01((float)((seconds - OpeningSecondCut) / OpeningCreditsFadeIn));
            // OpeningTitleFinalFadeStart/End are Unity timeline seconds (raw f997..1004).
            float fadeOut = 1f - Mathf.Clamp01(
                (float)(seconds - OpeningTitleFinalFadeStart) /
                (OpeningTitleEnd - OpeningTitleFinalFadeStart));
            firstAlpha = Mathf.Min(fadeIn, fadeOut);
            credits = true;
            return true;
        }
        firstLine = string.Empty;
        firstAlpha = 0f;
        credits = false;
        return false;
    }

    Camera ResolveActiveCamera()
    {
        var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)
            .Where(c => c.enabled && c.gameObject.activeInHierarchy)
            .ToArray();
        var tagged = cameras.FirstOrDefault(c => c.CompareTag("MainCamera"));
        if (tagged) return tagged;
        if (outputCamera && cameras.Contains(outputCamera)) return outputCamera;
        return cameras.FirstOrDefault();
    }

    Camera boundCanvasCamera;
    [NonSerialized] public Camera uiCamera;
    const int UiLayer = 30;

    void RebindCanvas()
    {
        if (!subtitleCanvas || !outputCamera) return;
        if (!uiCamera)
        {
            var go = new GameObject("Canterlot_SubtitleUICamera", typeof(Camera));
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            uiCamera = go.GetComponent<Camera>();
            uiCamera.cullingMask = 1 << UiLayer;
            uiCamera.clearFlags = CameraClearFlags.Depth;
            uiCamera.depth = 100f;
            uiCamera.nearClipPlane = .1f;
            uiCamera.farClipPlane = 100f;
            uiCamera.allowHDR = false;
            uiCamera.allowMSAA = false;
        }
        uiCamera.fieldOfView = outputCamera.fieldOfView;
        uiCamera.aspect = outputCamera.aspect;
        // Keep the scene camera from drawing the subtitle canvas twice (once
        // blurred by post-processing, once sharp through the UI camera).
        outputCamera.cullingMask &= ~(1 << UiLayer);
        if (boundCanvasCamera == outputCamera &&
            subtitleCanvas.renderMode == RenderMode.ScreenSpaceCamera &&
            subtitleCanvas.worldCamera == uiCamera)
            return;
        boundCanvasCamera = outputCamera;
        // A dedicated UI-only camera renders the subtitle canvas AFTER the main
        // camera's post-processing, so the opening peripheral blur cannot wipe
        // out the sharp title cards.
        subtitleCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        subtitleCanvas.worldCamera = uiCamera;
        subtitleCanvas.planeDistance = 10f;
        subtitleCanvas.overrideSorting = true;
        subtitleCanvas.sortingOrder = 1000;
        subtitleCanvas.gameObject.layer = UiLayer;
        foreach (var child in subtitleCanvas.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = UiLayer;
        var canvasTransform = subtitleCanvas.transform;
        if (canvasTransform.parent)
        {
            canvasTransform.SetParent(null, true);
            canvasTransform.localPosition = Vector3.zero;
            canvasTransform.localRotation = Quaternion.identity;
        }
        canvasTransform.localScale = Vector3.one * .6f;
        Canvas.ForceUpdateCanvases();
    }

    void BindToCamera(Camera camera)
    {
        outputCamera = camera;
        if (transform.parent) transform.SetParent(null, true);
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
        RebindCanvas();
    }

    public void DisplayAt(double seconds)
    {
        EnsureUI();
        if (!label || textData == null) return;
        if (TryGetOpeningTitle(seconds, out string firstLine, out string secondLine,
                out float firstAlpha, out float secondAlpha, out bool credits))
        {
            OpeningTitleActive = true;
            OpeningTitleAlpha = firstAlpha;
            OpeningTitleText = firstLine;
            VisibleKeys = Array.Empty<string>();
            label.text = string.Empty;
            label.enabled = false;
            SetOpeningCardLayout(credits, firstLine);
            ApplyOpeningFace(openingTitle, firstLine);
            ApplyOpeningFace(openingTitleSecondLine, secondLine);
            if (openingTitle)
            {
                openingTitle.text = firstLine;
                openingTitle.color = WithAlpha(credits
                    ? new Color32(224, 254, 255, 255)
                    : new Color32(173, 204, 204, 255), firstAlpha);
                openingTitle.enabled = firstAlpha > .0001f;
                if (openingTitle.enabled) openingTitle.ForceMeshUpdate();
            }
            if (openingTitleSecondLine)
            {
                openingTitleSecondLine.text = secondLine;
                openingTitleSecondLine.color = WithAlpha(credits
                    ? new Color32(224, 254, 255, 255)
                    : new Color32(173, 204, 204, 255), secondAlpha);
                openingTitleSecondLine.enabled = secondAlpha > .0001f;
                if (openingTitleSecondLine.enabled) openingTitleSecondLine.ForceMeshUpdate();
            }
            OpeningLocationActive = false;
            OpeningLocationAlpha = 0f;
            OpeningLocationText = string.Empty;
            if (openingLocation)
            {
                openingLocation.text = string.Empty;
                openingLocation.color = WarmWhite(0f);
                openingLocation.enabled = false;
            }
            return;
        }
        OpeningTitleActive = false;
        OpeningTitleAlpha = 0f;
        OpeningTitleText = string.Empty;
        OpeningLocationActive = false;
        OpeningLocationAlpha = 0f;
        OpeningLocationText = string.Empty;
        if (openingTitle)
        {
            openingTitle.text = string.Empty;
            openingTitle.enabled = false;
        }
        if (openingTitleSecondLine)
        {
            openingTitleSecondLine.text = string.Empty;
            openingTitleSecondLine.enabled = false;
        }
        if (openingLocation)
        {
            openingLocation.text = string.Empty;
            openingLocation.enabled = false;
        }
        double frame = seconds * timingData.fps + timingData.frameStart;
        var visible = new List<Entry>();
        foreach (var entry in textData.entries)
        {
            if (!timings.TryGetValue(entry.key, out var timing)) continue;
            int state = 0;
            foreach (var key in timing.keys)
            {
                if (key.frame > frame + .0001) break;
                state = key.visible;
            }
            if (state == 1) visible.Add(entry);
        }
        VisibleKeys = visible.Select(e => e.key).ToArray();
        // Preserve overlapping source windows as separate lines, with each speaker's colour.
        label.text = string.Join("\n", visible.Select(e =>
        {
            var c = e.color;
            var color = new Color(c[0], c[1], c[2], c.Length > 3 ? c[3] : 1);
            return "<color=#" + ColorUtility.ToHtmlStringRGBA(color) + ">" + e.text + "</color>";
        }));
        label.enabled = visible.Count > 0;
        if (label.enabled) label.ForceMeshUpdate();
    }

    public void ApplySafeArea(Rect pixels, Vector2 screenSize)
    {
        if (!safeArea || screenSize.x <= 0f || screenSize.y <= 0f) return;
        var lo = pixels.min / screenSize;
        var hi = pixels.max / screenSize;
        safeArea.anchorMin = lo;
        safeArea.anchorMax = hi;
        safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
    }
}

// Added only while opening cards are visible and removed by CanterlotSubtitles.
// The late execution order places this image effect after PostProcessLayer's
// final Graphics.Blit, so the text never enters the opening blur chain.
[ExecuteAlways]
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class CanterlotSubtitlePostProcessReceiver : MonoBehaviour
{
    public CanterlotSubtitles presenter;

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        Graphics.Blit(source, destination);
        if (presenter) presenter.CompositeOpeningCards(destination, GetComponent<Camera>());
    }

}
