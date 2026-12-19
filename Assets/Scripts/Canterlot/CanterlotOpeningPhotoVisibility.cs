using UnityEngine;
using UnityEngine.Playables;

// Opening-only gate for the memory photo gallery.
// The 13 prints are authored into the scene and are visible from the start so
// they read as physical objects the camera walks past; there is deliberately
// no "appear at 1220" gate (the old gate made the whole trail pop in). Only the
// back edge survives: everything is suppressed from the white-box entry
// (user 1720) onwards, where the memory scene takes over.
// Runs in edit mode and in play mode so Camera.Render / editor captures honour
// the same clock. It only toggles a forceRenderingOff flag; it never touches
// any Transform and never writes Renderer.enabled (a serialized field), so
// scrubbing cannot dirty the hand-edited scene.
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class CanterlotOpeningPhotoVisibility : MonoBehaviour
{
    // Legacy opening collage replacement window (user 1220 -> 1720) and the
    // gallery back edge at the white-box entry. Expressed as exact divisions so
    // the 1720 frame boundary is precise (a decimal literal can round slightly
    // above/below exact and mis-gate the last frame).
    public const double ShowTime = 1220d / 60d;
    public const double HideTime = 1720d / 60d;

    public PlayableDirector director;
    public Renderer legacyGallery;
    public Renderer[] legacyOpeningRenderers;
    public Renderer[] photoRenderers;
    // Renderers this gate must not touch (e.g. the last print, which is owned by
    // CanterlotLastPhotoMagic while it is lifted).
    public Renderer[] ignoredRenderers;

    bool _subscribed;
    bool _hasLegacyBaseline;
    bool _legacyBaselineForce;
    bool[] _legacyArrayBaseline;
    bool _hasLegacyArrayBaseline;
    bool[] _photoBaseline;
    bool _hasPhotoBaseline;
    Renderer[] _photoBaselineSource;

    void OnEnable()
    {
        CacheLegacyBaseline();
        CacheLegacyArrayBaseline();
        CachePhotoBaseline();
        if (!_subscribed)
        {
            Camera.onPreCull += HandlePreCull;
            _subscribed = true;
        }
        SyncNow();
    }

    void OnDisable()
    {
        if (_subscribed)
        {
            Camera.onPreCull -= HandlePreCull;
            _subscribed = false;
        }
        // Leave the scene in its authored state: restore the legacy renderer and
        // hide the opening cards.
        RestoreLegacy();
        RestoreLegacyArray();
        RestorePhotoBaseline();
    }

    void LateUpdate()
    {
        SyncNow();
    }

    void HandlePreCull(Camera cam)
    {
        SyncNow();
    }

    // Evaluates the current director time and applies the visibility state.
    // Safe to call from LateUpdate, Camera.onPreCull, or a reviewer.
    public void SyncNow()
    {
        double t = director ? director.time : -1d;
        bool hasClock = director != null;
        // Prints are physical props: visible until the white-box exit, no
        // start gate. With no director we leave the authored state alone.
        bool cardsVisible = !hasClock || t < HideTime;
        bool inWindow = hasClock && t >= ShowTime && t < HideTime;

        SetPhotoRenderers(cardsVisible);

        if (legacyGallery)
        {
            CacheLegacyBaseline();
            // Only override the dedicated force flag inside the window; never
            // stomp Renderer.enabled, which the Timeline visibility curve owns.
            legacyGallery.forceRenderingOff = inWindow ? true : _legacyBaselineForce;
        }

        if (legacyOpeningRenderers != null)
        {
            CacheLegacyArrayBaseline();
            for (int i = 0; i < legacyOpeningRenderers.Length; i++)
            {
                var r = legacyOpeningRenderers[i];
                if (!r) continue;
                bool baseline = (_legacyArrayBaseline != null && i < _legacyArrayBaseline.Length)
                    ? _legacyArrayBaseline[i]
                    : r.forceRenderingOff;
                // Same rule as legacyGallery: gate only forceRenderingOff, never
                // Renderer.enabled, so Timeline-owned visibility stays intact.
                r.forceRenderingOff = inWindow ? true : baseline;
            }
        }
    }

    void CacheLegacyBaseline()
    {
        if (legacyGallery == null || _hasLegacyBaseline) return;
        _legacyBaselineForce = legacyGallery.forceRenderingOff;
        _hasLegacyBaseline = true;
    }

    void RestoreLegacy()
    {
        if (legacyGallery && _hasLegacyBaseline)
            legacyGallery.forceRenderingOff = _legacyBaselineForce;
    }

    void CacheLegacyArrayBaseline()
    {
        if (legacyOpeningRenderers == null || _hasLegacyArrayBaseline) return;
        _legacyArrayBaseline = new bool[legacyOpeningRenderers.Length];
        for (int i = 0; i < legacyOpeningRenderers.Length; i++)
            _legacyArrayBaseline[i] = legacyOpeningRenderers[i] ? legacyOpeningRenderers[i].forceRenderingOff : false;
        _hasLegacyArrayBaseline = true;
    }

    void RestoreLegacyArray()
    {
        if (legacyOpeningRenderers == null || _legacyArrayBaseline == null) return;
        for (int i = 0; i < legacyOpeningRenderers.Length && i < _legacyArrayBaseline.Length; i++)
        {
            var r = legacyOpeningRenderers[i];
            if (r) r.forceRenderingOff = _legacyArrayBaseline[i];
        }
    }

    void CachePhotoBaseline()
    {
        if (photoRenderers == null || (_hasPhotoBaseline && _photoBaselineSource == photoRenderers)) return;
        _photoBaseline = new bool[photoRenderers.Length];
        for (int i = 0; i < photoRenderers.Length; i++)
            _photoBaseline[i] = photoRenderers[i] ? photoRenderers[i].forceRenderingOff : false;
        _photoBaselineSource = photoRenderers;
        _hasPhotoBaseline = true;
    }

    void RestorePhotoBaseline()
    {
        if (photoRenderers == null || _photoBaseline == null) return;
        for (int i = 0; i < photoRenderers.Length && i < _photoBaseline.Length; i++)
        {
            var r = photoRenderers[i];
            if (r && !IsIgnored(r)) r.forceRenderingOff = _photoBaseline[i];
        }
    }

    bool IsIgnored(Renderer r)
    {
        if (ignoredRenderers == null) return false;
        for (int i = 0; i < ignoredRenderers.Length; i++)
            if (ignoredRenderers[i] == r) return true;
        return false;
    }

    void SetPhotoRenderers(bool on)
    {
        if (photoRenderers == null) return;
        CachePhotoBaseline();
        for (int i = 0; i < photoRenderers.Length; i++)
        {
            var r = photoRenderers[i];
            if (!r || IsIgnored(r)) continue;
            bool baseline = (_photoBaseline != null && i < _photoBaseline.Length)
                ? _photoBaseline[i]
                : r.forceRenderingOff;
            r.forceRenderingOff = on ? baseline : true;
        }
    }
}
