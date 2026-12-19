using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ScreenBlinkReview
{
    private const string ScenePath = "Assets/Effects/ScreenBlink/Demo/ScreenBlinkDemo.unity";

    [MenuItem("Tools/Screen Blink/Render Verification")]
    public static void RunMenu()
    {
        bool pass = Run();
        EditorUtility.DisplayDialog("Screen Blink Verification",
            pass ? "PASS. Evidence was written to the console path."
                 : "FAIL. Inspect the console and review_report.json.", "OK");
    }

    public static void RunFromCommandLine()
    {
        bool pass = Run();
        EditorApplication.Exit(pass ? 0 : 1);
    }

    public static bool Run()
    {
        string evidence = Path.Combine("/tmp/opencode",
            "screen_blink_demo_20261129_review_" + DateTime.Now.ToString("HHmmss"));
        Directory.CreateDirectory(evidence);
        var report = new ReviewReport { evidenceDirectory = evidence };

        Scene previous = EditorSceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = false;
        try
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                openedHere = true;
            }
            EditorSceneManager.SetActiveScene(scene);

            Camera camera = FindInScene<Camera>(scene);
            ScreenBlinkController controller = camera != null
                ? camera.GetComponent<ScreenBlinkController>()
                : null;
            Check(report, "scene.camera", camera != null, "Main camera found in demo scene.");
            Check(report, "scene.controller", controller != null,
                "ScreenBlinkController found on the demo camera.");
            if (camera == null || controller == null)
                throw new InvalidOperationException("Demo scene is missing its camera or controller.");

            ScreenBlinkDemoBootstrap bootstrap = FindInScene<ScreenBlinkDemoBootstrap>(scene);
            if (bootstrap != null)
                bootstrap.BuildNow();
            Check(report, "scene.environment", GameObject.Find("Demo Environment") != null,
                "Runtime demo environment was constructed before rendering.");

            Texture2D open = Capture(camera, controller, 0f, Path.Combine(evidence, "01_open.png"));
            Texture2D half = Capture(camera, controller, 0.5f, Path.Combine(evidence, "02_half.png"));
            Texture2D closed = Capture(camera, controller, 1f, Path.Combine(evidence, "03_closed.png"));
            Texture2D reopened = Capture(camera, controller, 0f,
                Path.Combine(evidence, "04_reopened.png"));

            float openMean = MeanLuma(open);
            float halfCenter = MeanLumaBand(half, 0.35f, 0.65f);
            float halfTop = MeanLumaBand(half, 0.82f, 1f);
            float halfBottom = MeanLumaBand(half, 0f, 0.18f);
            float closedDark = DarkFraction(closed, 0.002f);
            float reopenDelta = MeanAbsDiff(open, reopened);

            Check(report, "pixels.open", openMean > 0.012f && DarkFraction(open, 0.002f) < 0.92f,
                "Open frame is visible; mean luma=" + openMean.ToString("0.0000"));
            Check(report, "pixels.half", halfCenter > halfTop + 0.006f
                && halfCenter > halfBottom + 0.006f,
                "Half-closed frame is dark at top/bottom and brighter through the lid gap.");
            report.halfTopLuma = halfTop;
            report.halfCenterLuma = halfCenter;
            report.halfBottomLuma = halfBottom;
            Check(report, "pixels.closed", closedDark >= 0.995f,
                "Closed frame is >=99.5% opaque black; dark fraction="
                + closedDark.ToString("0.0000"));
            Check(report, "pixels.reopened", reopenDelta < 0.002f,
                "Reopened frame matches open; mean abs diff=" + reopenDelta.ToString("0.00000"));
            report.openMeanLuma = openMean;
            report.closedDarkFraction = closedDark;
            report.reopenMeanAbsDiff = reopenDelta;

            ScreenBlinkDemoUI ui = FindInScene<ScreenBlinkDemoUI>(scene);
            if (ui != null)
            {
                ui.BuildRuntimeControls();
                ui.Bind();
            }
            Check(report, "ui.references", ui != null && ui.AutoButton != null &&
                ui.BlinkButton != null && ui.SlowButton != null && ui.ClosureSlider != null,
                "UGUI controls exist and are bound to the controller.");

            if (ui != null && ui.AutoButton != null)
            {
                controller.ResetTimeline();
                controller.SetAutoCycle(false);
                bool autoClicked = ClickButton(ui.AutoButton);
                Check(report, "control.auto", autoClicked && controller.AutoCycle,
                    "Auto button toggles auto cycling through GraphicRaycaster + PointerEventData.");

                controller.SetSlowMotion(false);
                bool slowClicked = ClickButton(ui.SlowButton);
                Check(report, "control.slow", slowClicked && controller.SlowMotion,
                    "Slow-mo button toggles 0.25x timing through the same pointer path.");

                controller.ResetTimeline();
                bool sliderClicked = ClickSlider(ui.ClosureSlider, 0.37f);
                Check(report, "control.slider", sliderClicked
                    && Mathf.Abs(controller.Closure - 0.37f) < 0.03f
                    && !controller.AutoCycle,
                    "Closure slider drives manual closure through a raycast pointer press.");

                controller.SetManualClosure(0.4f);
                controller.SetSlowMotion(false);
                bool blinkClicked = ClickButton(ui.BlinkButton);
                controller.Tick(0.001f);
                Check(report, "control.blinkFromManual", blinkClicked && controller.IsBlinking
                    && controller.Closure >= 0.399f && controller.Closure < 0.6f,
                    "Blink Once starts from the current half-closed value through the pointer path.");
            }

            controller.ResetTimeline();
            controller.SetAutoCycle(false);
            controller.SetSlowMotion(false);
            controller.BlinkOnce();
            controller.Tick(0.05f);
            float closeHalf = controller.Closure;
            controller.Tick(0.05f);
            bool closedAtCloseDuration = controller.Closure >= 0.999f;
            controller.Tick(0.035f);
            controller.Tick(0.17f);
            float openHalf = controller.Closure;
            controller.Tick(0.17f);
            bool fullyOpen = controller.Closure <= 0.0001f;
            Check(report, "timing.close", closeHalf > 0.4f && closeHalf < 0.6f
                && closedAtCloseDuration,
                "Close reaches half at 0.05s and fully closed at 0.10s.");
            Check(report, "timing.open", openHalf > 0.4f && openHalf < 0.6f && fullyOpen,
                "Open reaches half at 0.17s and fully open at 0.34s.");
            report.closeHalfClosure = closeHalf;
            report.openHalfClosure = openHalf;

            controller.ResetTimeline();
            controller.SetSlowMotion(true);
            controller.BlinkOnce();
            controller.Tick(0.2f);
            Check(report, "timing.slowMotion", controller.Closure > 0.4f
                && controller.Closure < 0.6f && controller.IsBlinking,
                "At 0.25x, 0.20s advances only 0.05s of close animation.");
            report.slowMotionClosureAfter02 = controller.Closure;

            controller.ResetTimeline();
            controller.SetSlowMotion(false);
            controller.SetAutoCycle(true);
            float autoDelay = controller.TimeUntilNextAutoBlink;
            controller.Tick(Mathf.Max(0f, autoDelay - 0.001f));
            bool waiting = !controller.IsBlinking;
            controller.Tick(0.002f);
            Check(report, "timing.autoCycle", Mathf.Abs(autoDelay - 1.2f) < 0.01f
                && waiting && controller.IsBlinking,
                "Auto cycle waits " + autoDelay.ToString("0.000")
                + "s, then starts a blink just after that delay.");

            UnityEngine.Object.DestroyImmediate(open);
            UnityEngine.Object.DestroyImmediate(half);
            UnityEngine.Object.DestroyImmediate(closed);
            UnityEngine.Object.DestroyImmediate(reopened);

            report.pass = report.checks.TrueForAll(check => check.pass);
        }
        catch (Exception exception)
        {
            report.pass = false;
            report.error = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
            if (previous.IsValid() && previous.isLoaded)
                EditorSceneManager.SetActiveScene(previous);
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            File.WriteAllText(Path.Combine(evidence, "review_report.json"),
                JsonUtility.ToJson(report, true));
            Debug.Log("[ScreenBlinkReview] " + (report.pass ? "PASS" : "FAIL")
                + " evidence=" + evidence);
        }
        return report.pass;
    }

    private static Texture2D Capture(Camera camera, ScreenBlinkController controller,
        float closure, string path)
    {
        controller.SetManualClosure(closure);
        const int width = 960;
        const int height = 540;
        RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previous = camera.targetTexture;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply(false, false);
        RenderTexture.active = null;
        camera.targetTexture = previous;
        File.WriteAllBytes(path, texture.EncodeToPNG());
        target.Release();
        UnityEngine.Object.DestroyImmediate(target);
        return texture;
    }

    private static float MeanLuma(Texture2D texture)
    {
        Color[] pixels = texture.GetPixels();
        double sum = 0;
        for (int i = 0; i < pixels.Length; i++)
            sum += pixels[i].grayscale;
        return (float)(sum / pixels.Length);
    }

    private static float MeanLumaBand(Texture2D texture, float yMin, float yMax)
    {
        int first = Mathf.Clamp(Mathf.FloorToInt(texture.height * yMin), 0, texture.height - 1);
        int last = Mathf.Clamp(Mathf.CeilToInt(texture.height * yMax), first + 1, texture.height);
        double sum = 0;
        int count = 0;
        for (int y = first; y < last; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                sum += texture.GetPixel(x, y).grayscale;
                count++;
            }
        }
        return count == 0 ? 0f : (float)(sum / count);
    }

    private static float DarkFraction(Texture2D texture, float threshold)
    {
        Color[] pixels = texture.GetPixels();
        int dark = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].grayscale <= threshold)
                dark++;
        }
        return pixels.Length == 0 ? 0f : dark / (float)pixels.Length;
    }

    private static float MeanAbsDiff(Texture2D a, Texture2D b)
    {
        Color[] pa = a.GetPixels();
        Color[] pb = b.GetPixels();
        double sum = 0;
        int count = Mathf.Min(pa.Length, pb.Length);
        for (int i = 0; i < count; i++)
        {
            sum += Mathf.Abs(pa[i].r - pb[i].r);
            sum += Mathf.Abs(pa[i].g - pb[i].g);
            sum += Mathf.Abs(pa[i].b - pb[i].b);
        }
        return count == 0 ? 1f : (float)(sum / (count * 3.0));
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null)
                return found;
        }
        return null;
    }

    private static bool ClickButton(Button button)
    {
        GraphicRaycaster raycaster = GetRaycaster(button);
        EventSystem eventSystem = GetEventSystem();
        if (raycaster == null || eventSystem == null || !(button.transform is RectTransform rect))
            return false;

        PointerEventData data = PointerAt(rect.TransformPoint(rect.rect.center), eventSystem);
        List<RaycastResult> hits = Raycast(raycaster, data);
        if (!hits.Exists(hit => hit.gameObject == button.gameObject
            || hit.gameObject.transform.IsChildOf(button.transform)))
            return false;

        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        return true;
    }

    private static bool ClickSlider(Slider slider, float normalized)
    {
        GraphicRaycaster raycaster = GetRaycaster(slider);
        EventSystem eventSystem = GetEventSystem();
        if (raycaster == null || eventSystem == null || !(slider.transform is RectTransform rect))
            return false;

        Vector3 local = new Vector3(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, normalized),
            rect.rect.center.y, 0f);
        PointerEventData data = PointerAt(rect.TransformPoint(local), eventSystem);
        List<RaycastResult> hits = Raycast(raycaster, data);
        if (!hits.Exists(hit => hit.gameObject.transform.IsChildOf(slider.transform)))
            return false;

        data.pressPosition = data.position;
        ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerUpHandler);
        return true;
    }

    private static GraphicRaycaster GetRaycaster(Component target)
    {
        if (target == null)
            return null;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        return canvas != null ? canvas.GetComponent<GraphicRaycaster>() : null;
    }

    private static EventSystem GetEventSystem()
    {
        return EventSystem.current != null
            ? EventSystem.current
            : UnityEngine.Object.FindAnyObjectByType<EventSystem>();
    }

    private static PointerEventData PointerAt(Vector3 worldPoint, EventSystem eventSystem)
    {
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldPoint);
        return new PointerEventData(eventSystem)
        {
            position = screenPoint,
            pressPosition = screenPoint,
            button = PointerEventData.InputButton.Left,
            clickCount = 1
        };
    }

    private static List<RaycastResult> Raycast(GraphicRaycaster raycaster, PointerEventData data)
    {
        List<RaycastResult> hits = new List<RaycastResult>();
        raycaster.Raycast(data, hits);
        return hits;
    }

    private static void Check(ReviewReport report, string name, bool pass, string detail)
    {
        report.checks.Add(new ReviewCheck { name = name, pass = pass, detail = detail });
        if (!pass)
            Debug.LogError("[ScreenBlinkReview] FAIL " + name + ": " + detail);
    }

    [Serializable]
    private sealed class ReviewCheck
    {
        public string name;
        public bool pass;
        public string detail;
    }

    [Serializable]
    private sealed class ReviewReport
    {
        public bool pass;
        public string error;
        public string finished;
        public string evidenceDirectory;
        public float openMeanLuma;
        public float halfTopLuma;
        public float halfCenterLuma;
        public float halfBottomLuma;
        public float closedDarkFraction;
        public float reopenMeanAbsDiff;
        public float closeHalfClosure;
        public float openHalfClosure;
        public float slowMotionClosureAfter02;
        public List<ReviewCheck> checks = new List<ReviewCheck>();
    }
}
