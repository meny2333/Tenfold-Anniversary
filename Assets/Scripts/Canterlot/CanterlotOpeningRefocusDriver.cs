using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;

// Reads the authoritative PlayableDirector clock. A render-time lookup keeps
// arbitrary seeks and reverse seeks correct; no accumulated frame state.
public static class CanterlotOpeningCameraTime
{
    public static double Current
    {
        get
        {
            var driver = CanterlotOpeningRefocusDriver.Active;
            if (driver && driver.director) return driver.director.time;
            // FindFirstObjectByType can pick the empty Timeline_Holder director.
            // The authoritative clock is always the scene's named playback object.
            var director = FindAuthoritativeDirector();
            return director ? director.time : 0d;
        }
    }

    static PlayableDirector FindAuthoritativeDirector()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return null;
        var directors = Object.FindObjectsByType<PlayableDirector>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var director in directors)
        {
            if (!director || director.gameObject.scene != scene) continue;
            if (director.gameObject.name != "Canterlot_Playback") continue;
            return director;
        }
        return null;
    }
}

// Drives the opening refocus exclusively through the volume weight. The profile's
// own intensity is full strength, so this never writes to the shared profile
// asset. The weight is sampled before PostProcessLayer.OnPreCull builds its
// command buffers, including for a single Camera.Render seek probe.
[DefaultExecutionOrder(-1000)]
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class CanterlotOpeningRefocusDriver : MonoBehaviour
{
    // Source cut frames 150/250/350 use zero-based n/30 timing.
    public const double Cut1 = (150d - 1d) / 30d;
    public const double Cut2 = (250d - 1d) / 30d;
    public const double Cut3 = (350d - 1d) / 30d;
    public const float RefocusSeconds = 25f / 30f;

    public PlayableDirector director;
    public PostProcessVolume volume;

    // Runtime clone owned by the volume; not a serialized asset reference.
    public CanterlotOpeningRefocus settings { get; private set; }

    public static CanterlotOpeningRefocusDriver Active { get; private set; }

    public void Bind(PlayableDirector playableDirector, PostProcessVolume postVolume)
    {
        director = playableDirector;
        volume = postVolume;
        ResolveRuntimeProfile();
        Evaluate(CurrentTime());
    }

    public void Evaluate(double time)
    {
        if (volume) volume.weight = Envelope(time);
    }

    // c1/c2/c3 are hard cuts. The cut frame starts fully defocused and the
    // blur clears over the following 25 frames. The opening starts clear.
    public static float Envelope(double time)
    {
        float result = 0f;
        result = Mathf.Max(result, CutEnvelope(time, Cut1));
        result = Mathf.Max(result, CutEnvelope(time, Cut2));
        result = Mathf.Max(result, CutEnvelope(time, Cut3));
        return result;
    }

    static float CutEnvelope(double time, double cut)
    {
        double delta = time - cut;
        if (delta < 0d || delta >= RefocusSeconds) return 0f;
        float t = (float)(delta / RefocusSeconds);
        return 1f - Mathf.SmoothStep(0f, 1f, t);
    }

    void OnEnable()
    {
        Active = this;
        ResolveRuntimeProfile();
        Evaluate(CurrentTime());
    }

    void OnDisable()
    {
        if (Active == this) Active = null;
        if (volume) volume.weight = 0f;
    }

    void OnPreCull()
    {
        Evaluate(CurrentTime());
    }

    void LateUpdate()
    {
        Evaluate(CurrentTime());
    }

    double CurrentTime()
    {
        // Absolute director time on every call; no per-frame accumulation, so
        // arbitrary and reverse seeks stay correct.
        return director ? director.time : CanterlotOpeningCameraTime.Current;
    }

    void ResolveRuntimeProfile()
    {
        if (!volume) return;
        // The getter clones sharedProfile into this volume once. All runtime
        // writes then stay on the clone, never on the project asset.
        var profile = volume.profile;
        CanterlotOpeningRefocus found = null;
        if (profile) profile.TryGetSettings(out found);
        settings = found;
    }
}
