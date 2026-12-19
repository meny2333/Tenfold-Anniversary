using System;
using UnityEngine;

public enum ScreenBlinkPhase
{
    Open,
    Closing,
    Closed,
    Opening,
    Manual
}

/// <summary>
/// Camera image effect and test timeline for the screen-blink eyelid mask.
/// Add this component to a camera; the full-screen mask is produced in
/// OnRenderImage and is therefore included in Camera.Render evidence.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ScreenBlinkController : MonoBehaviour
{
    [Header("Effect")]
    [SerializeField] private Shader eyelidShader;
    [SerializeField] private Material eyelidMaterial;
    [SerializeField, Range(0f, 1f)] private float closure;
    [SerializeField, Range(0.001f, 0.2f)] private float softness = 0.035f;
    [SerializeField, Range(0f, 0.2f)] private float upperArc = 0.06f;
    [SerializeField, Range(0f, 0.2f)] private float lowerArc = 0.05f;
    [SerializeField, Range(0f, 8f)] private float blurPixels = 2.5f;
    [SerializeField, Range(0f, 1f)] private float vignette = 0.35f;

    [Header("Timing (seconds, unscaled)")]
    [SerializeField, Min(0.01f)] private float closeSeconds = 0.10f;
    [SerializeField, Min(0f)] private float closedHoldSeconds = 0.035f;
    [SerializeField, Min(0.01f)] private float openSeconds = 0.34f;
    [SerializeField, Min(0.1f)] private float autoIntervalSeconds = 3.2f;
    [SerializeField, Min(0.01f)] private float slowMotionScale = 0.25f;
    [SerializeField, Min(0f)] private float initialAutoDelaySeconds = 1.2f;

    [Header("Playback")]
    [SerializeField] private bool autoCycle = true;
    [SerializeField] private bool slowMotion;
    [Tooltip("When on, the auto-cycler and manual slider are only a fallback: a Timeline " +
             "driver supplies closure through SetTimelineClosure. The demo scene leaves this off.")]
    [SerializeField] private bool timelineDriven;

    [Header("Runtime state (read-only in inspector)")]
    [SerializeField] private ScreenBlinkPhase phase = ScreenBlinkPhase.Open;
    [SerializeField] private float phaseTime;
    [SerializeField] private float autoIdle;
    [SerializeField] private float closingStartClosure = 1f;
    [SerializeField] private float openingStartClosure = 1f;

    private Material runtimeMaterial;

    public event Action<float> ClosureChanged;

    public float Closure => closure;
    public bool AutoCycle => autoCycle;
    public bool SlowMotion => slowMotion;
    public bool IsBlinking => phase == ScreenBlinkPhase.Closing
        || phase == ScreenBlinkPhase.Closed
        || phase == ScreenBlinkPhase.Opening;
    public ScreenBlinkPhase Phase => phase;
    public float CloseSeconds => closeSeconds;
    public float OpenSeconds => openSeconds;
    public float SlowMotionScale => slowMotionScale;
    public float AutoIntervalSeconds => autoIntervalSeconds;
    public float TimeUntilNextAutoBlink => autoCycle && phase == ScreenBlinkPhase.Open
        ? Mathf.Max(0f, autoIntervalSeconds - autoIdle)
        : 0f;

    private void OnEnable()
    {
        EnsureMaterial();
        if (Application.isPlaying)
            ResetTimeline();
        else
            ApplyClosureToMaterial();
    }

    private void OnDisable()
    {
        if (runtimeMaterial == null)
            return;

        if (Application.isPlaying)
            Destroy(runtimeMaterial);
        else
            DestroyImmediate(runtimeMaterial);
        runtimeMaterial = null;
    }

    private void Update()
    {
        if (Application.isPlaying && !timelineDriven)
            Tick(Time.unscaledDeltaTime);
    }

    private void OnValidate()
    {
        closure = Mathf.Clamp01(closure);
        softness = Mathf.Clamp(softness, 0.001f, 0.2f);
        upperArc = Mathf.Clamp(upperArc, 0f, 0.2f);
        lowerArc = Mathf.Clamp(lowerArc, 0f, 0.2f);
        blurPixels = Mathf.Clamp(blurPixels, 0f, 8f);
        vignette = Mathf.Clamp01(vignette);
        closeSeconds = Mathf.Max(0.01f, closeSeconds);
        closedHoldSeconds = Mathf.Max(0f, closedHoldSeconds);
        openSeconds = Mathf.Max(0.01f, openSeconds);
        autoIntervalSeconds = Mathf.Max(0.1f, autoIntervalSeconds);
        slowMotionScale = Mathf.Max(0.01f, slowMotionScale);
        initialAutoDelaySeconds = Mathf.Max(0f, initialAutoDelaySeconds);
        ApplyClosureToMaterial();
    }

    /// <summary>Deterministic timeline step; Update supplies unscaled time at runtime.</summary>
    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        float remaining = deltaTime;
        int guard = 0;
        while (remaining > 1e-7f && guard++ < 12)
        {
            if (phase == ScreenBlinkPhase.Manual)
                return;

            float timeScale = slowMotion ? slowMotionScale : 1f;
            float effective = remaining * timeScale;

            if (phase == ScreenBlinkPhase.Open)
            {
                if (!autoCycle)
                    return;

                float until = autoIntervalSeconds - autoIdle;
                float consume = Mathf.Min(remaining, Mathf.Max(0f, until));
                autoIdle += consume;
                remaining -= consume;
                if (autoIdle >= autoIntervalSeconds - 1e-6f)
                {
                    BeginBlink();
                    continue;
                }
                return;
            }

            if (phase == ScreenBlinkPhase.Closing)
            {
                float duration = Mathf.Max(0.001f, closeSeconds);
                float left = duration - phaseTime;
                float consume = Mathf.Min(effective, left);
                phaseTime += consume;
                SetClosureInternal(Mathf.Lerp(closingStartClosure, 1f,
                    Smooth01(phaseTime / duration)));
                remaining -= consume / timeScale;
                if (phaseTime >= duration - 1e-6f)
                {
                    SetClosureInternal(1f);
                    phase = ScreenBlinkPhase.Closed;
                    phaseTime = 0f;
                    continue;
                }
                return;
            }

            if (phase == ScreenBlinkPhase.Closed)
            {
                float duration = Mathf.Max(0f, closedHoldSeconds);
                float left = duration - phaseTime;
                float consume = Mathf.Min(effective, left);
                phaseTime += consume;
                remaining -= consume / timeScale;
                if (phaseTime >= duration - 1e-6f)
                {
                    phase = ScreenBlinkPhase.Opening;
                    phaseTime = 0f;
                    openingStartClosure = 1f;
                    continue;
                }
                return;
            }

            if (phase == ScreenBlinkPhase.Opening)
            {
                float duration = Mathf.Max(0.001f, openSeconds);
                float left = duration - phaseTime;
                float consume = Mathf.Min(effective, left);
                phaseTime += consume;
                SetClosureInternal(Mathf.Lerp(openingStartClosure, 0f,
                    Smooth01(phaseTime / duration)));
                remaining -= consume / timeScale;
                if (phaseTime >= duration - 1e-6f)
                {
                    SetClosureInternal(0f);
                    phase = ScreenBlinkPhase.Open;
                    phaseTime = 0f;
                    autoIdle = 0f;
                    continue;
                }
                return;
            }

            return;
        }
    }

    /// <summary>Immediate manual control; also used by the closure slider.</summary>
    public void SetManualClosure(float value)
    {
        autoCycle = false;
        phase = ScreenBlinkPhase.Manual;
        phaseTime = 0f;
        SetClosureInternal(value);
    }

    public void SetClosure(float value)
    {
        SetManualClosure(value);
    }

    /// <summary>
    /// Timeline-owned closure. Unlike SetClosure this leaves autoCycle and the
    /// phase machine untouched, so a playable can drive the mask frame by frame
    /// (including scrubbing) without re-arming the demo auto cycle.
    /// </summary>
    public void SetTimelineClosure(float value)
    {
        timelineDriven = true;
        SetClosureInternal(value);
    }

    /// <summary>
    /// Returns control to the authored auto cycle and clears the mask. Used when
    /// the driving Timeline track is muted, stops, or is destroyed.
    /// </summary>
    public void ClearTimelineClosure()
    {
        timelineDriven = false;
        if (phase == ScreenBlinkPhase.Manual)
            phase = ScreenBlinkPhase.Open;
        SetClosureInternal(0f);
    }

    public bool TimelineDriven => timelineDriven;

    public void SetAutoCycle(bool enabled)
    {
        autoCycle = enabled;
        if (!enabled)
            return;

        if (phase == ScreenBlinkPhase.Manual)
        {
            if (closure > 0.0005f)
            {
                phase = ScreenBlinkPhase.Opening;
                phaseTime = 0f;
                openingStartClosure = closure;
            }
            else
            {
                phase = ScreenBlinkPhase.Open;
                autoIdle = Mathf.Max(0f, autoIntervalSeconds - initialAutoDelaySeconds);
            }
        }
        else if (phase == ScreenBlinkPhase.Open && autoIdle < 0f)
        {
            autoIdle = 0f;
        }
    }

    public void SetSlowMotion(bool enabled)
    {
        slowMotion = enabled;
    }

    public void BlinkOnce()
    {
        if (IsBlinking)
            return;
        BeginBlink();
    }

    /// <summary>Restores the scene's default: open eyes, auto cycle armed.</summary>
    public void ResetTimeline()
    {
        phase = ScreenBlinkPhase.Open;
        phaseTime = 0f;
        autoIdle = Mathf.Max(0f, autoIntervalSeconds - initialAutoDelaySeconds);
        closingStartClosure = 1f;
        openingStartClosure = 1f;
        SetClosureInternal(0f);
    }

    private void BeginBlink()
    {
        if (closure >= 0.999f)
        {
            phase = ScreenBlinkPhase.Closed;
            phaseTime = 0f;
            autoIdle = 0f;
            openingStartClosure = 1f;
            return;
        }

        phase = ScreenBlinkPhase.Closing;
        phaseTime = 0f;
        autoIdle = 0f;
        closingStartClosure = closure;
        openingStartClosure = 1f;
    }

    private void SetClosureInternal(float value)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Abs(value - closure) < 0.000001f)
            return;

        closure = value;
        ApplyClosureToMaterial();
        ClosureChanged?.Invoke(closure);
    }

    private void ApplyClosureToMaterial()
    {
        Material material = EnsureMaterial();
        if (material == null)
            return;

        material.SetFloat("_Closure", closure);
        material.SetFloat("_Softness", softness);
        material.SetFloat("_UpperArc", upperArc);
        material.SetFloat("_LowerArc", lowerArc);
        material.SetFloat("_BlurPixels", blurPixels);
        material.SetFloat("_Vignette", vignette);
    }

    private Material EnsureMaterial()
    {
        if (runtimeMaterial != null)
            return runtimeMaterial;

        if (eyelidMaterial != null)
        {
            runtimeMaterial = new Material(eyelidMaterial)
            {
                name = "M_ScreenBlink_Eyelid_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
            return runtimeMaterial;
        }

        Shader shader = eyelidShader != null
            ? eyelidShader
            : Shader.Find("Hidden/ScreenBlink/WirlAdapted");
        if (shader == null)
            return null;

        runtimeMaterial = new Material(shader)
        {
            name = "M_ScreenBlink_Eyelid_Runtime",
            hideFlags = HideFlags.HideAndDontSave
        };
        return runtimeMaterial;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (closure <= 0.00005f)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Material material = EnsureMaterial();
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        ApplyClosureToMaterial();
        Graphics.Blit(source, destination, material);
    }

    private static float Smooth01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }
}
