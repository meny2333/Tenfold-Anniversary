using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

// Owns the handoff from the animation-driven, non-rendering source cameras to
// the single Unity camera driven by CinemachineBrain. The source transforms and
// lenses remain on the original Cast / CamFollow_Base animation tracks.
[ExecuteAlways]
[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public sealed class CanterlotCinemachineCameraBridge : MonoBehaviour
{
    public PlayableDirector director;
    public CinemachineBrain brain;
    public Camera outputCamera;
    public Camera camFollow;
    public Camera baseCamera;
    public CanterlotOpeningRefocusDriver refocusDriver;
    public CanterlotSubtitles subtitlePresenter;

    int updateFrame;
    int lastLateUpdateFrame = -1;

    // Exactly one applied bridge exists in Canterlot. Post-process effect
    // settings are ScriptableObjects and cannot hold scene references, so the
    // opening refocus asks this live bridge whether a camera is its output.
    public static CanterlotCinemachineCameraBridge Active { get; private set; }

    public CinemachineVirtualCameraBase ActiveSource =>
        brain ? brain.ActiveVirtualCamera as CinemachineVirtualCameraBase : null;

    public string ActiveSourceName => ActiveSource ? ActiveSource.Name : string.Empty;

    public bool IsBoundOutputCamera(Camera camera)
    {
        return camera && camera == outputCamera && outputCamera.enabled &&
               refocusDriver && camFollow;
    }

    public void Bind(PlayableDirector playableDirector, CinemachineBrain outputBrain,
        Camera output, Camera sourceFollow, Camera sourceBase,
        CanterlotOpeningRefocusDriver driver, CanterlotSubtitles presenter)
    {
        SubscribeDirector(playableDirector);
        brain = outputBrain;
        outputCamera = output;
        camFollow = sourceFollow;
        baseCamera = sourceBase;
        refocusDriver = driver;
        subtitlePresenter = presenter;
        PrioritizeFallbackSources();
        RegisterPreCullFirst();
        EnforceRouting();
        EvaluateRefocus();
    }

    // Timeline graph evaluation, scripted seeks, and Camera.Render all pass
    // through this method so the output cannot lag one editor frame behind the
    // source animation.
    public void SyncNow()
    {
        SyncCameraNow(true);
    }

    // Normal Brain updates run only after OnEnable initialization is complete.
    // The bridge's very low execution order would otherwise make ManualUpdate
    // invoke CinemachinePostProcessing before PostProcessLayer.InitBundles.
    void SyncCameraNow(bool bindUI)
    {
        if (!brain || !director) return;
        EnforceRouting();
        EvaluateRefocus();
        if (brain.UpdateMethod != CinemachineBrain.UpdateMethods.ManualUpdate)
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
        brain.ManualUpdate(++updateFrame, -1f);
        SyncActiveSourceCameraSettings();
        if (bindUI && subtitlePresenter)
        {
            subtitlePresenter.outputCamera = outputCamera;
            subtitlePresenter.EnsureUI();
        }
    }

    // A first frame after every OnEnable, but after PostProcessLayer and TMP
    // components have completed their own OnEnable initialization.
    void Start()
    {
        SyncNow();
    }

    void LateUpdate()
    {
        if (lastLateUpdateFrame == Time.frameCount) return;
        lastLateUpdateFrame = Time.frameCount;
        SyncNow();
    }

    void OnEnable()
    {
        Active = this;
        SubscribeDirector(director);
        PrioritizeFallbackSources();
        RegisterPreCullFirst();
        // CanterlotOpeningEnvironment.Awake creates its sky sphere and surface
        // materials from the first active MainCamera pose. Script execution
        // order runs this bridge first, but Brain.ManualUpdate here would hit
        // PostProcessLayer before its OnEnable has initialized effect bundles.
        // Bootstrap the opening pose directly for this initialization window;
        // Start and every later update are owned by the normal Brain path.
        EnforceRouting();
        EvaluateRefocus();
        ApplyOpeningSourcePose();
    }

    void OnDisable()
    {
        if (Active == this) Active = null;
        if (director) director.stopped -= OnDirectorStopped;
        Camera.onPreCull -= HandleCameraPreCull;
    }

    void SubscribeDirector(PlayableDirector value)
    {
        if (director && director != value) director.stopped -= OnDirectorStopped;
        director = value;
        if (!director) return;
        director.stopped -= OnDirectorStopped;
        director.stopped += OnDirectorStopped;
    }

    bool rebuildingOnStop;

    void OnDirectorStopped(PlayableDirector stoppedDirector)
    {
        if (rebuildingOnStop || !isActiveAndEnabled || !director ||
            stoppedDirector != director) return;
        rebuildingOnStop = true;
        try
        {
            // Stop() may either retain or invalidate the PlayableGraph in Unity
            // 6000.3, but the Cinemachine track mixer still retains its last
            // camera override. Rebuild unconditionally to release that override;
            // the next Brain update then falls back by priority to CamFollow.
            director.RebuildGraph();
            director.time = 0d;
            SyncNow();
        }
        finally
        {
            rebuildingOnStop = false;
        }
    }

    void PrioritizeFallbackSources()
    {
        // Cinemachine only re-sorts the virtual-camera pool from Update() when
        // Priority.Value changes. Bind can run before that Update, so force the
        // sort now; otherwise a prestart Brain update may still see the old
        // Base-first queue even though CamFollow has the higher serialized value.
        var followExternal = camFollow
            ? camFollow.GetComponent<CinemachineExternalCamera>() : null;
        if (followExternal) followExternal.Prioritize();
        var baseExternal = baseCamera
            ? baseCamera.GetComponent<CinemachineExternalCamera>() : null;
        if (baseExternal) baseExternal.Prioritize();
    }

    void HandleCameraPreCull(Camera camera)
    {
        // Camera.Render and editor previews invoke this after the Timeline graph
        // and animation tracks have evaluated. This bridge registers before the
        // subtitle presenter, so the output pose and FOV are current before TMP
        // captures its canvas matrices.
        if (camera == outputCamera)
            SyncNow();
    }

    void RegisterPreCullFirst()
    {
        // Component execution order does not order Camera.onPreCull delegates.
        // Prepend explicitly so the Brain updates the output pose before the
        // subtitle presenter captures its world-space canvas for that camera.
        Camera.onPreCull -= HandleCameraPreCull;
        Camera.onPreCull = HandleCameraPreCull + Camera.onPreCull;
    }

    void ApplyOpeningSourcePose()
    {
        if (!outputCamera || !camFollow) return;
        outputCamera.transform.SetPositionAndRotation(
            camFollow.transform.position, camFollow.transform.rotation);
        outputCamera.fieldOfView = camFollow.fieldOfView;
        outputCamera.orthographic = camFollow.orthographic;
        outputCamera.orthographicSize = camFollow.orthographicSize;
        outputCamera.nearClipPlane = camFollow.nearClipPlane;
        outputCamera.farClipPlane = camFollow.farClipPlane;
    }

    void EvaluateRefocus()
    {
        if (!refocusDriver) return;
        refocusDriver.Evaluate(director ? director.time : 0d);
    }

    void EnforceRouting()
    {
        SetSource(camFollow, false);
        SetSource(baseCamera, false);
        if (outputCamera)
        {
            outputCamera.enabled = true;
            outputCamera.tag = "MainCamera";
        }
    }

    static void SetSource(Camera camera, bool enabled)
    {
        if (!camera) return;
        camera.enabled = enabled;
        camera.tag = "Untagged";
    }

    void SyncActiveSourceCameraSettings()
    {
        var source = ActiveSource ? ActiveSource.GetComponent<Camera>() : null;
        if (!source || !outputCamera) return;

        // Brain owns pose and lens. These clear/background settings are authored
        // on the source camera, so mirror them onto the actual render camera.
        outputCamera.clearFlags = source.clearFlags;
        outputCamera.backgroundColor = source.backgroundColor;
        outputCamera.cullingMask = source.cullingMask;
        outputCamera.rect = source.rect;
        outputCamera.targetDisplay = source.targetDisplay;
        outputCamera.allowHDR = source.allowHDR;
        outputCamera.allowMSAA = source.allowMSAA;
        outputCamera.allowDynamicResolution = source.allowDynamicResolution;
        outputCamera.forceIntoRenderTexture = source.forceIntoRenderTexture;
        outputCamera.useOcclusionCulling = source.useOcclusionCulling;
        outputCamera.layerCullDistances = source.layerCullDistances;
        outputCamera.layerCullSpherical = source.layerCullSpherical;
    }
}
