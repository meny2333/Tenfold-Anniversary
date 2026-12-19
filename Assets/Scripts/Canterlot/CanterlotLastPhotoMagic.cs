using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Playables;

// Opening beat: the last floor print (OpeningPhoto_13_table01) is peeled off
// the ground by magic, flies to the lens as a simulated sheet of photo paper,
// flattens to fill the frame, and hands over to the existing white memory
// scene through a short white flash at user 1720 (28.666668s).
//
// The authored card transform and material are never modified. The lift is a
// transient HideAndDontSave copy (subdivided grid, same material/texture) so
// the scene keeps its hand-tuned pose and nothing is serialised.
//
// Physics is a deterministic XPBD sheet (CanterlotLastPhotoCloth) in world
// space with one hand-held corner (inverse mass 0), gravity, wind, drag and a
// table plane. The magic also shrinks the sheet to the lens; that scale is fed
// into the solver so rest lengths, flatten targets and the contraction of the
// positions all use the same number and never fight each other.
//
// PlayableDirector.time is the only clock. The camera moves ~7 m/s through
// this beat, and the sheet is pinned/flattened in front of the lens, so the
// camera pose of every substep is sampled once by the editor Apply step into
// trackPos/trackRot/trackFov/trackAspect. Replays use those samples and never
// the live camera, which makes the sheet at time t independent of the order in
// which frames were rendered (scrubbing, reverse seeks, re-render).
//
// Flight order follows the printed image, not the world: the source mesh has
// uv.y = 1 on local +Z, and the cover rotation maps local +Z to screen up, so
// uv.y = 1 is the top of the photograph. The top row is pulled to the lens
// first while the bottom row hangs and follows; both then flatten into the
// frame. Motion is ease-in-out cubic (4u^3 below the midpoint, then
// 1 - (-2u+2)^3 / 2 above it).
[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(20000)]
public sealed class CanterlotLastPhotoMagic : MonoBehaviour
{
    public const double ChargeStart = 25.40;
    public const double PickupStart = 1540d / 60d;   // 25.6666667
    public const double PickupEnd = 26.2166667;
    public const double CarryEnd = 27.90;   // quad is exactly the camera plane
    public const double FlatEnd = 28.15;
    // The print is full-frame at FlatEnd. Start the flash on that contact
    // frame instead of waiting 0.35 s on the finished picture; reach full
    // white quickly and hold it across the card cut and the 1720 white-scene
    // entry so the old cut stays hidden.
    public const double FlashIn = FlatEnd;
    public const double FlashPeak = 28.32;
    public const double FlashHoldEnd = 28.78;
    public const double FlashOut = 29.25;
    public const double SupportStart = 26.45;   // corners pick up, staggered
    public const double CarryStart = 26.50;     // quad leaves the table for the lens
    public const double FlightStart = 25.95;    // lift first, then an unhurried two-second approach
    public const double FlightDur = 1.95;       // ease-in-out flight, not the old 0.48 s dash
    public const double FlightSpread = 0.48;    // image top leads; bottom follows
    public const double CardCut = 28.635;
    public const double HideTime = 1720d / 60d;
    // The rendered mesh is blended from the simulated sheet to the exact
    // frame cover over the last 0.35 s, so the handover at FlatEnd is a
    // continuous move instead of a snap.
    public const double CoverBlendStart = FlatEnd - 0.35;
    // Pale-pink surface veil hand-over: starts at the measured first contact
    // of the photo's top-right corner (last round's pixel-verified arrival)
    // and reaches exact zero on the full-frame contact at FlatEnd.
    public const double SurfaceFadeStart = 27.733333;

    public PlayableDirector director;
    public Transform sourcePose;      // OpeningPhoto_13_table01 (read only)
    public Renderer sourceRenderer;
    public Camera outputCamera;

    [Header("Hand path, sampled by Apply at the pickup frame")]
    public Vector3 handStartWorld;
    public Vector3 handLiftWorld;
    public Vector3 handApproachWorld;
    public Vector3 handCornerLocal;   // (x, 0, z) inside the card's local frame

    [Header("Presentation")]
    public float planeDistance = 1.9f;   // metres in front of the lens
    public float planeMargin = 1.02f;    // >1 covers the frame

    // Optional per-substep bake of the sheet's XPBD history (see
    // CanterlotLastPhotoBake). When this asset is present and valid, playback
    // reads the state belonging to the frame and never runs the solver, so the
    // picture at time t is the same for forward play, scrubbing and reverse
    // seeks. When it is empty the original live-simulation path is used.
    public TextAsset bakedClip;

    // One entry per physics substep from PickupStart, sampled by Apply by
    // seeking the director and syncing the Cinemachine bridge, then saved with
    // the scene so a plain play-through reproduces the same sheet. Only when
    // the arrays are empty (fresh component in a scene never applied) does the
    // replay fall back to the live camera.
    public Vector3[] trackPos;
    public Quaternion[] trackRot;
    public float[] trackFov;
    public float[] trackAspect;

    const int Nx = 29, Ny = 19;
    const float CardW = 6f;
    const float CardH = 683f / 1024f * 6f;   // 4.001953

    CanterlotLastPhotoCloth _cloth;
    Mesh _mesh;
    MeshRenderer _clothRenderer;
    Transform _clothT;
    Mesh _wispMesh;
    MeshRenderer _wispRenderer;
    Transform _wispT;
    Material _wispMat;
    Mesh _surfaceMesh;
    MeshRenderer _surfaceRenderer;
    Transform _surfaceT;
    Material _surfaceMat;
    Mesh _flashMesh;
    MeshRenderer _flashRenderer;
    Transform _flashT;
    Material _flashMat;
    Camera _flashCamera;
    GameObject _rootGo;
    MaterialPropertyBlock _mpb;
    bool _built;
    bool _subscribed;
    bool _hasBaseline;
    bool _baselineForce;
    Renderer _baselineRenderer;
    Vector3 _restCentroid;
    float _restFloor;
    readonly int[] _pinIdx = new int[9];
    readonly Vector3[] _pinPos = new Vector3[9];
    readonly int[] _cornerIndex = new int[4];
    int _pinCount;
    float _lastScale = 1f;
    float _lastFlat;
    Vector3[] _renderPos;      // mesh positions actually rendered (blend)

    // ---- baked sheet state -------------------------------------------------
    // One flat Vector3 array indexed [step * Nx * Ny + vertex]; _bakedFrame is
    // the slice the renderer currently shows. No XPBD object is created on
    // this path, so SolverStepCalls stays 0 no matter how the timeline is read.
    Vector3[] _bakedPos;
    float[] _bakedScale;
    Vector3[] _bakedFrame;
    int _bakedSteps;
    int _bakedIndex = -1;
    float _bakedScaleNow = 1f;
    float _bakedSimTime;
    bool _bakedResolved;

    // Support slots: 0 = hand corner, 1-3 = the other corners, 4-7 = edge
    // midpoints, 8 = centre. They switch on one after another so the sheet is
    // held by more and more of its surface while it flies to the lens.
    readonly int[] _pinVert = new int[9];
    Vector3[] _restVerts;   // world rest pose, one per grid vertex
    Vector3[] _local;       // (lx, 0, lz) at scale 1
    float[] _delay;         // 0 at the final screen top-right, 1 at bottom-left
    float[] _targetW;       // per-vertex target weight from the last substep
    float _cardDepth = 32f; // camera axis distance of the authored card
    Vector3 _lastCenter;
    Quaternion _lastRot = Quaternion.identity;
    float _lastCoverScale = 1f;

    void OnEnable()
    {
        if (!_subscribed)
        {
            Camera.onPreCull += HandlePreCull;
            _subscribed = true;
        }
        SyncAt(director ? director.time : -1d);
    }

    void OnDisable()
    {
        if (_subscribed)
        {
            Camera.onPreCull -= HandlePreCull;
            _subscribed = false;
        }
        Restore();
        DestroyRuntime();
    }

    void OnDestroy()
    {
        Restore();
        DestroyRuntime();
    }

    void LateUpdate() => SyncAt(director ? director.time : -1d);

    void HandlePreCull(Camera cam)
    {
        double t = director ? director.time : -1d;
        SyncAt(t);
        // The baked camera track is sampled at 1/120 s: enough to simulate the
        // paper, not to keep the closing cover on the exact frame edge. Over
        // the last 0.35 s the rendered mesh is therefore blended into the
        // cover of the camera that is actually rendering this frame, so the
        // handover at FlatEnd is a continuous move instead of a snap.
        if (cam && cam == LastCamera && t >= CoverBlendStart && t < CardCut)
            SnapCover(cam, CoverWeightAt(t));
    }

    // ---- public state for the editor diagnostics -------------------------
    public CanterlotLastPhotoCloth Cloth => _cloth;
    public MeshRenderer ClothRenderer => _clothRenderer;
    public MeshRenderer WispRenderer => _wispRenderer;
    public MeshRenderer SurfaceRenderer => _surfaceRenderer;
    public Camera LastCamera { get; private set; }
    public bool ClothVisible => _clothRenderer && _clothRenderer.enabled;
    public bool FlashVisible => _flashT && _flashT.gameObject.activeSelf;
    public bool NearWispVisible => _wispRenderer && _wispRenderer.enabled;
    public bool SurfaceVisible => _surfaceRenderer && _surfaceRenderer.enabled;
    public float CurrentFlatWeight { get; private set; }
    public float CurrentScale { get; private set; }
    public float CoverWeight { get; private set; }
    public float CurrentSurfaceFade { get; private set; } = 1f;
    public float CurrentSurfaceIntensity { get; private set; }
    public float CurrentSurfaceAlpha { get; private set; }
    public float CurrentWispIntensity { get; private set; }
    public int TrackSteps => trackPos != null ? trackPos.Length : 0;
    public bool BakedActive => _bakedPos != null;
    public int BakedSteps => _bakedSteps;
    public int BakedStepIndex => _bakedIndex;
    // Counts StepOnce calls: the acceptance probe asserts this stays 0 on the
    // baked path, which is the one thing a "baked" claim has to prove.
    public int SolverStepCalls { get; private set; }
    public float CurrentFlatnessRms
    {
        get
        {
            var pos = RawPos;
            return pos != null ? CanterlotLastPhotoCloth.FlatnessRmsOf(pos, Nx, Ny, out _) : 0f;
        }
    }
    // Positions the renderer is using: the blended mesh near the end of the
    // beat, the simulated sheet everywhere else.
    public Vector3[] DisplayPos =>
        _renderPos != null && CoverWeight > 0f ? _renderPos : RawPos;

    // The sheet's current world positions, from whichever path owns them.
    Vector3[] RawPos => BakedActive
        ? _bakedFrame
        : (_cloth != null ? _cloth.Pos : _restVerts);

    // Scale and clock the wisp band is built from. Both are the same numbers
    // the live solver reports after the substep that produced this state.
    float CurrentMagicScale => BakedActive ? _bakedScaleNow : (_cloth != null ? _cloth.Scale : 1f);
    float CurrentMagicSimTime => BakedActive ? _bakedSimTime : (_cloth != null ? _cloth.SimTime : 0f);

    // Where a grid vertex lands on the final camera plane at the current
    // scale. Used by the motion-order diagnostic; it never writes physics.
    public Vector3 CoverPoint(int index) =>
        _lastCenter + _lastRot * (_local[index] * _lastCoverScale);

    // Live cover target for a grid vertex, built from the camera that is
    // being rendered at this moment. Same plane, cover rotation and scale
    // SnapCover uses, so a diagnostic can compare the rendered DisplayPos
    // against the plane it is actually flying to instead of the moving
    // QuadFrame the sheet is carried on.
    public Vector3 LiveCoverPoint(Camera cam, int index)
    {
        if (!cam || _local == null || index < 0 || index >= _local.Length)
            return Vector3.zero;
        Vector3 fwd = cam.transform.forward;
        Vector3 up = cam.transform.up;
        Quaternion rot = Quaternion.LookRotation(up, -fwd);
        Vector3 center = cam.transform.position + fwd * planeDistance;
        float vh = 2f * planeDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float vw = vh * cam.aspect;
        float scale = planeMargin * Mathf.Max(vw / CardW, vh / CardH);
        return center + rot * (_local[index] * scale);
    }

    // Travel delay in the final cover frame: 0 at the screen top-right corner,
    // 1 at the opposite bottom-left corner.
    public float DelayOf(int index) => _delay != null && index >= 0 && index < _delay.Length
        ? _delay[index] : 0f;

    // 0 before the blend window, 1 at FlatEnd.
    public static float CoverWeightAt(double t) =>
        S01((float)((t - CoverBlendStart) / (FlatEnd - CoverBlendStart)));

    // 1 before the top-right contact, exactly 0 at FlatEnd: the existing
    // EaseInOutCubic applied as one uniform alpha multiplier on the whole
    // surface. Never touches the outer wisp.
    public static float SurfaceFadeAt(double t) =>
        1f - EaseInOutCubic((float)((t - SurfaceFadeStart) /
            (FlatEnd - SurfaceFadeStart)));

    // Substeps the replay needs for [PickupStart, FlashOut].
    public static int RequiredSteps() =>
        (int)System.Math.Floor((FlashOut - PickupStart) / CanterlotLastPhotoCloth.Dt + 1e-9) + 1;

    // Layout written by Assets/Editor/CanterlotLastPhotoBake.cs. Header values
    // are there to reject a stale asset: same grid, same substep, same plane,
    // same pickup time. Anything else would silently bend the picture.
    const string BakedMagicGzip = "LPHBAKE1";
    const string BakedMagicRaw = "LPHRAW1";
    const int BakedVersion = 1;

    bool ResolveBakedSheet()
    {
        if (_bakedResolved) return _bakedPos != null;
        _bakedResolved = true;
        if (!bakedClip || bakedClip.bytes == null || bakedClip.bytes.Length == 0) return false;
        byte[] raw = bakedClip.bytes;
        try
        {
            if (raw.Length < 24) throw new InvalidDataException("header shorter than 24 bytes");
            string magic = Encoding.ASCII.GetString(raw, 0, 8);
            byte[] payload;
            if (magic == BakedMagicGzip)
            {
                using (var input = new MemoryStream(raw, 8, raw.Length - 8, false))
                using (var gzip = new GZipStream(input, CompressionMode.Decompress))
                using (var expanded = new MemoryStream(raw.Length * 2))
                {
                    gzip.CopyTo(expanded);
                    payload = expanded.ToArray();
                }
            }
            else if (magic == BakedMagicRaw)
            {
                payload = new byte[raw.Length - 8];
                System.Buffer.BlockCopy(raw, 8, payload, 0, payload.Length);
            }
            else
            {
                throw new InvalidDataException("unknown magic '" + magic + "'");
            }

            using (var stream = new MemoryStream(payload, false))
            using (var reader = new BinaryReader(stream, Encoding.UTF8))
            {
                int version = reader.ReadInt32();
                if (version != BakedVersion)
                    throw new InvalidDataException("version " + version + " != " + BakedVersion);
                double pickupStart = reader.ReadDouble();
                float dt = reader.ReadSingle();
                int nx = reader.ReadInt32();
                int ny = reader.ReadInt32();
                int firstStep = reader.ReadInt32();
                int stepCount = reader.ReadInt32();
                float cardW = reader.ReadSingle();
                float cardH = reader.ReadSingle();
                float bakedDistance = reader.ReadSingle();
                float bakedMargin = reader.ReadSingle();
                int stride = reader.ReadInt32();
                if (nx != Nx || ny != Ny)
                    throw new InvalidDataException("grid " + nx + "x" + ny + " != " + Nx + "x" + Ny);
                if (stride != 3) throw new InvalidDataException("stride " + stride);
                if (firstStep != 0) throw new InvalidDataException("first step " + firstStep);
                if (stepCount < 1) throw new InvalidDataException("no steps");
                if (System.Math.Abs(pickupStart - PickupStart) > 1e-6)
                    throw new InvalidDataException("pickup " + pickupStart.ToString("R"));
                if (System.Math.Abs(dt - CanterlotLastPhotoCloth.Dt) > 1e-7f)
                    throw new InvalidDataException("dt " + dt.ToString("R"));
                if (System.Math.Abs(cardW - CardW) > 1e-4f || System.Math.Abs(cardH - CardH) > 1e-4f)
                    throw new InvalidDataException("card " + cardW + "x" + cardH);
                if (System.Math.Abs(bakedDistance - planeDistance) > 1e-4f ||
                    System.Math.Abs(bakedMargin - planeMargin) > 1e-4f)
                    throw new InvalidDataException("plane " + bakedDistance + "/" + bakedMargin);

                int count = nx * ny;
                long need = (long)stepCount * (1 + count * 3) * 4;
                if (stream.Length - stream.Position < need)
                    throw new InvalidDataException("truncated body: need " + need);
                var pos = new Vector3[stepCount * count];
                var scales = new float[stepCount];
                for (int s = 0; s < stepCount; s++)
                {
                    scales[s] = reader.ReadSingle();
                    int o = s * count;
                    for (int i = 0; i < count; i++)
                        pos[o + i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                _bakedPos = pos;
                _bakedScale = scales;
                _bakedSteps = stepCount;
                _bakedFrame = new Vector3[count];
                _bakedIndex = 0;
                System.Array.Copy(pos, 0, _bakedFrame, 0, count);
            }
            Debug.Log("[LastPhotoMagic] baked sheet ready: " + _bakedSteps + " steps x " +
                      (Nx * Ny) + " verts from '" + bakedClip.name + "'");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("[LastPhotoMagic] baked sheet rejected ('" + bakedClip.name + "'): " +
                           e.Message + " - using live XPBD");
            _bakedPos = null;
            _bakedScale = null;
            _bakedFrame = null;
            _bakedSteps = 0;
            return false;
        }
    }

    // Drops the transient HideAndDontSave mesh/wisp/flash objects and restores
    // the source renderer flag, so the scene can be saved without runtime state.
    public void ReleaseRuntime()
    {
        Restore();
        DestroyRuntime();
    }

    // Called by Apply with the camera pose sampled at every substep time.
    public void SetCameraTrack(Vector3[] pos, Quaternion[] rot, float[] fov, float[] aspect)
    {
        trackPos = pos; trackRot = rot; trackFov = fov; trackAspect = aspect;
        if (_cloth != null) _cloth.Reset();
    }

    public void SyncAt(double t)
    {
        if (!ResolveRefs()) { Restore(); return; }
        // Every entry recomputes the displayed positions from scratch; the
        // blended cover mesh only lives for the frames that ask for it.
        CoverWeight = 0f;
        CacheBaseline();
        bool window = t >= ChargeStart && t < FlashOut;
        if (!window) { IdleAt(t); return; }
        ResolveBakedSheet();
        if (!EnsureBuilt()) { Restore(); return; }

        Camera cam = ResolveCamera();
        if (!cam) { Restore(); return; }
        LastCamera = cam;
        BindFlash(cam);

        if (t < PickupStart)
        {
            if (BakedActive)
            {
                // State 0 is the authored rest pose, so the pre-pickup frame
                // is read from the same cache instead of re-simulating.
                SetBakedStep(0);
                _bakedScaleNow = 1f;
                _bakedSimTime = 0f;
            }
            else if (_cloth != null) _cloth.Reset();
            WriteClothMesh(RawPos);
            _clothRenderer.enabled = true;
            _wispRenderer.enabled = false;
            _surfaceRenderer.enabled = false;
            CurrentFlatWeight = 0f;
            CurrentScale = 1f;
        }
        else
        {
            AdvanceCloth(t, cam);
            WriteClothMesh(RawPos);
            _clothRenderer.enabled = t < CardCut;
            UpdateMagic(t);
        }

        sourceRenderer.forceRenderingOff = true;
        ApplyFlash(t, cam);
    }

    void AdvanceCloth(double t, Camera cam)
    {
        if (BakedActive) { AdvanceBaked(t, cam); return; }
        int target = (int)System.Math.Floor((t - PickupStart) / CanterlotLastPhotoCloth.Dt + 1e-9);
        int lastStep = RequiredSteps() - 1;
        if (lastStep < 0) lastStep = 0;
        if (target > lastStep) target = lastStep;
        if (_cloth.HeldSteps > target || _cloth.HeldSteps == 0) _cloth.Reset();
        while (_cloth.HeldSteps < target)
            StepOnce(_cloth.HeldSteps, cam);
        CurrentFlatWeight = _lastFlat;
        CurrentScale = _lastScale;
    }

    // Baked playback: pick the substep that belongs to this time and copy its
    // 551 vertices out. The index is a pure function of t, so the state does
    // not depend on which frames were visited before (no reset, no catching up).
    void AdvanceBaked(double t, Camera cam)
    {
        int lastStep = _bakedSteps - 1;
        if (lastStep < 0) lastStep = 0;
        int target = (int)System.Math.Floor((t - PickupStart) / CanterlotLastPhotoCloth.Dt + 1e-9);
        if (target < 0) target = 0;
        if (target > lastStep) target = lastStep;
        SetBakedStep(target);

        _bakedScaleNow = _bakedScale[target];
        // Same float expression the solver path reports (HeldSteps * Dt), so
        // the wisp wave phase is identical to the live render.
        _bakedSimTime = target * CanterlotLastPhotoCloth.Dt;
        CurrentScale = _bakedScaleNow;
        _lastScale = _bakedScaleNow;
        // The live path reports the flatten/travel state of the substep that
        // produced this snapshot, i.e. one substep earlier than the index.
        _lastFlat = target == 0
            ? 0f
            : Attraction(PickupStart + (target - 1) * CanterlotLastPhotoCloth.Dt);
        CurrentFlatWeight = _lastFlat;
        if (target > 0)
        {
            double ts = PickupStart + (target - 1) * CanterlotLastPhotoCloth.Dt;
            QuadFrame(target - 1, ts, cam, out Vector3 c, out Quaternion r, out float s);
            _lastCenter = c;
            _lastRot = r;
            _lastCoverScale = s;
        }
    }

    void SetBakedStep(int index)
    {
        int count = Nx * Ny;
        if (_bakedFrame == null || _bakedFrame.Length != count) _bakedFrame = new Vector3[count];
        System.Array.Copy(_bakedPos, index * count, _bakedFrame, 0, count);
        _bakedIndex = index;
    }

    // One fixed substep. k indexes the sampled camera track; the live camera
    // is only a fallback when no track was baked (normal play).
    //
    // The sheet is carried by a quad that starts exactly on the authored card,
    // pulls into the lens axis, then closes on the camera plane. Because the
    // quad always sits inside the frame, the paper stays readable: it is not
    // dragged out of shot by a single corner, and it does not have to shrink
    // in place to fit at the end.
    void StepOnce(int k, Camera liveCam)
    {
        SolverStepCalls++;
        double ts = PickupStart + k * CanterlotLastPhotoCloth.Dt;
        QuadFrame(k, ts, liveCam, out Vector3 center, out Quaternion rot, out float scale);
        BuildTargets(ts, center, rot, scale);
        BuildPins(ts);

        Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        Vector3 wind = new Vector3(
            Mathf.Sin((float)(ts * 2.7) + 1.3f) * 0.55f,
            Mathf.Sin((float)(ts * 3.9) + 0.4f) * 0.35f,
            Mathf.Cos((float)(ts * 2.1) + 2.2f) * 0.55f);
        float flat = Attraction(ts);
        _cloth.Step(gravity, wind, flat, scale, flat >= 1f,
            _pinIdx, _pinPos, _pinCount);
        ClampAboveFloor();
        _lastScale = scale;
        _lastFlat = flat;
        _lastCenter = center;
        _lastRot = rot;
        _lastCoverScale = scale;
    }

    // The frame the print is carried in: a quad square to the lens, placed on
    // the camera axis so the sheet can never be dragged out of shot. Its
    // distance closes from the authored card to planeDistance, and its size is
    // the largest the card can be at that distance without cropping (0.82 of
    // the frame), so the print keeps a constant apparent size while it flies
    // in, then grows into the full-frame cover over the last half second.
    void QuadFrame(int k, double ts, Camera liveCam, out Vector3 center,
        out Quaternion rot, out float scale)
    {
        CamAt(k, liveCam, out Vector3 camPos, out Vector3 camUp, out Vector3 camFwd,
            out float fov, out float aspect);
        rot = Quaternion.LookRotation(camUp, -camFwd);

        // One long ease-in-out approach replaces the three short depth legs.
        // Both the carry frame and the vertex migration share the same clock;
        // changing only the latter would still leave a fast quad flying ahead.
        float flight = EaseInOutCubic((float)((ts - FlightStart) / FlightDur));
        float depth = Mathf.Lerp(_cardDepth, planeDistance, flight);
        center = camPos + camFwd * Mathf.Max(depth, 0.5f);

        float vh = 2f * depth * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float vw = vh * aspect;
        float sFit = Mathf.Min(1f, 0.82f * Mathf.Min(vw / CardW, vh / CardH));
        float sCover = planeMargin * Mathf.Max(vw / CardW, vh / CardH);
        // Spread the final size change as well: no late scale burst to undo
        // the slower travel. The exact live-camera cover blend stays separate.
        // Let the sheet finish its top-first bend before growing into the
        // frame; the final cover blend still closes on the live camera.
        float fill = EaseInOutCubic((float)((ts - 27.10) / (CarryEnd - 27.10)));
        scale = Mathf.Lerp(Mathf.Lerp(1f, sFit, flight), sCover, fill);
    }

    // Magic hold strength: nothing at first, then the pull that carries the
    // sheet along the quad, then the flatten that ends on the frame.
    static float Attraction(double t)
    {
        if (t < FlightStart) return 0f;
        float carry = 0.85f * EaseInOutCubic((float)((t - FlightStart) / FlightDur));
        float settle = S01((float)((t - 27.55) / (FlatEnd - 27.55)));
        return Mathf.Max(carry, settle);
    }

    void CamAt(int k, Camera liveCam, out Vector3 pos, out Vector3 up, out Vector3 fwd,
        out float fov, out float aspect)
    {
        if (trackPos != null && trackRot != null && trackFov != null && trackAspect != null &&
            k >= 0 && k < trackPos.Length && k < trackRot.Length && k < trackFov.Length && k < trackAspect.Length)
        {
            pos = trackPos[k];
            up = trackRot[k] * Vector3.up;
            fwd = trackRot[k] * Vector3.forward;
            fov = trackFov[k];
            aspect = trackAspect[k];
            return;
        }
        fov = liveCam.fieldOfView;
        aspect = liveCam.aspect;
        pos = liveCam.transform.position;
        up = liveCam.transform.up;
        fwd = liveCam.transform.forward;
    }

    // Every vertex has one target that migrates from its authored spot on the
    // floor print to the carried quad. The delay follows the printed image:
    // uv.y = 1 is the top row, which leads; uv.y = 0 is the bottom row, which
    // hangs and follows. The solver pulls the sheet towards those targets, so
    // the paper travels as one sheet while the trailing bottom still reads as
    // paper in flight, then both rows flatten into the frame.
    void BuildTargets(double ts, Vector3 center, Quaternion rot, float scale)
    {
        var targets = _cloth.FlatTargets;
        for (int i = 0; i < targets.Length; i++)
        {
            float w = EaseInOutCubic((float)((ts - (FlightStart + _delay[i] * FlightSpread)) / FlightDur));
            _targetW[i] = w;
            Vector3 from = i == _cloth.HandIndex ? HandPath(ts) : _restVerts[i];
            targets[i] = Vector3.Lerp(from, center + rot * (_local[i] * scale), w);
        }
    }

    // The hand lifts one corner off the floor before the print leaves.
    Vector3 HandPath(double ts)
    {
        float u = S01((float)((ts - PickupStart) / 0.30));
        return Vector3.Lerp(handStartWorld, handLiftWorld, u);
    }

    // Support points: the hand corner from the pickup, then every other
    // support only after its own target has essentially arrived. With the
    // UV-based delay this pins the top edge first, then the middle, then the
    // bottom, so a support can never pull the hanging edge forward early.
    void BuildPins(double ts)
    {
        _pinCount = 0;
        if (ts < PickupStart) return;
        _pinIdx[0] = _pinVert[0];
        _pinPos[0] = _cloth.FlatTargets[_pinVert[0]];
        _pinCount = 1;
        for (int s = 1; s < _pinVert.Length; s++)
        {
            if (_targetW[_pinVert[s]] < 0.97f) continue;
            _pinIdx[_pinCount] = _pinVert[s];
            _pinPos[_pinCount] = _cloth.FlatTargets[_pinVert[s]];
            _pinCount++;
        }
    }

    // Final frame: project the whole sheet from the camera that is actually
    // rendering this image, so no 1/120 s track step can leave a gap at the
    // frame edge. w blends from the simulated sheet (0) to that cover (1).
    // Render positions only: _cloth.Pos and the solver state are untouched, so
    // scrubbing back out of the window restores the simulated sheet exactly.
    public void SnapCover(Camera cam, float w = 1f)
    {
        var raw = RawPos;
        if (raw == null) return;
        Vector3 fwd = cam.transform.forward;
        Vector3 up = cam.transform.up;
        Quaternion rot = Quaternion.LookRotation(up, -fwd);
        Vector3 center = cam.transform.position + fwd * planeDistance;
        float vh = 2f * planeDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float vw = vh * cam.aspect;
        float scale = planeMargin * Mathf.Max(vw / CardW, vh / CardH);
        w = Mathf.Clamp01(w);
        if (_renderPos == null || _renderPos.Length != raw.Length)
            _renderPos = (Vector3[])raw.Clone();
        for (int j = 0; j < Ny; j++)
            for (int i = 0; i < Nx; i++)
            {
                float lx = (i / (float)(Nx - 1) - 0.5f) * CardW * scale;
                float lz = (j / (float)(Ny - 1) - 0.5f) * CardH * scale;
                int k = j * Nx + i;
                _renderPos[k] = Vector3.Lerp(raw[k], center + rot * new Vector3(lx, 0f, lz), w);
            }
        CoverWeight = w;
        _lastScale = scale;
        _lastFlat = Mathf.Lerp(_lastFlat, 1f, w);
        _lastCenter = center;
        _lastRot = rot;
        _lastCoverScale = scale;
        if (_clothRenderer && _clothRenderer.enabled) WriteClothMesh(_renderPos);
        if (_wispRenderer && _wispRenderer.enabled) WriteWispMesh();
        if (_surfaceRenderer && _surfaceRenderer.enabled) WriteSurfaceMesh();
    }

    void ClampAboveFloor()
    {
        var pos = _cloth.Pos;
        for (int i = 0; i < pos.Length; i++)
            if (pos[i].y < _restFloor) pos[i].y = _restFloor;
    }

    void UpdateMagic(double t)
    {
        bool on = t < CardCut;
        _wispRenderer.enabled = on;
        _surfaceRenderer.enabled = on;
        if (!on) return;
        float charge = FlatWeightSoft(t);
        float pulse = 0.9f + 0.1f * Mathf.Sin((float)t * 15.7f);
        // Photo-specific energy: the ribbon shader turns this into alpha over
        // a wide screen-space band, so 0.8..1.15 is already a solid pink
        // outline. The material colour stays exactly #FF80BF.
        float wispIntensity = (0.95f + 0.40f * charge) * pulse;
        CurrentWispIntensity = wispIntensity;
        _mpb.Clear();
        _mpb.SetFloat("_Intensity", wispIntensity);
        _mpb.SetFloat("_Time01", (float)t);
        _wispRenderer.SetPropertyBlock(_mpb);

        // The veil keeps its existing intensity/colour mapping unchanged;
        // the separate fade envelope only scales the final alpha from the
        // top-right contact to exact zero at FlatEnd, exactly once (inside
        // the shader), never on _Intensity itself.
        float surfaceFade = SurfaceFadeAt(t);
        float surfaceIntensity = (0.95f + 0.45f * charge) *
                                 (0.92f + 0.08f * Mathf.Sin((float)t * 9.3f));
        CurrentSurfaceFade = surfaceFade;
        CurrentSurfaceIntensity = surfaceIntensity;
        CurrentSurfaceAlpha = Mathf.Lerp(0.20f, 0.28f,
            Mathf.Clamp01((surfaceIntensity - 0.80f) / 0.60f)) * surfaceFade;
        _mpb.Clear();
        _mpb.SetFloat("_Intensity", surfaceIntensity);
        _mpb.SetFloat("_Fade", surfaceFade);
        _mpb.SetFloat("_Time01", (float)t);
        _surfaceRenderer.SetPropertyBlock(_mpb);

        WriteWispMesh();
        WriteSurfaceMesh();
    }

    static float FlatWeightSoft(double t) =>
        (float)Mathf.Clamp01((float)((t - ChargeStart) / (PickupEnd - ChargeStart)));

    // ---- transient objects -------------------------------------------------
    bool EnsureBuilt()
    {
        if (_built) return true;
        var mf = sourceRenderer.GetComponent<MeshFilter>();
        if (!mf || !mf.sharedMesh) { Debug.LogError("[LastPhotoMagic] source mesh missing"); return false; }
        if (!Shader.Find("DLMTP/OpeningPhotoMagicWisp")) { Debug.LogError("[LastPhotoMagic] wisp shader missing"); return false; }
        if (!Shader.Find("DLMTP/OpeningPhotoMagicSurface")) { Debug.LogError("[LastPhotoMagic] surface shader missing"); return false; }
        if (!Shader.Find("DLMTP/OpeningPhotoMagicFlash")) { Debug.LogError("[LastPhotoMagic] flash shader missing"); return false; }
        if (handCornerLocal.sqrMagnitude < 1e-6f) handCornerLocal = new Vector3(CardW * 0.5f, 0f, CardH * 0.5f);

        _rootGo = new GameObject("_LastPhotoMagic_Runtime") { hideFlags = HideFlags.HideAndDontSave };
        _rootGo.transform.SetParent(transform, false);

        var verts = new Vector3[Nx * Ny];
        var uvs = new Vector2[Nx * Ny];
        _local = new Vector3[Nx * Ny];
        _delay = new float[Nx * Ny];
        _targetW = new float[Nx * Ny];
        Vector3 sum = Vector3.zero;
        for (int j = 0; j < Ny; j++)
            for (int i = 0; i < Nx; i++)
            {
                float lx = (i / (float)(Nx - 1) - 0.5f) * CardW;
                float lz = (j / (float)(Ny - 1) - 0.5f) * CardH;
                Vector3 w = sourcePose.TransformPoint(new Vector3(lx, 0f, lz));
                verts[j * Nx + i] = w;
                _local[j * Nx + i] = new Vector3(lx, 0f, lz);
                uvs[j * Nx + i] = new Vector2(i / (float)(Nx - 1), j / (float)(Ny - 1));
                sum += w;
            }
        _restVerts = (Vector3[])verts.Clone();
        _restCentroid = sum / verts.Length;
        _restFloor = _restCentroid.y - 0.02f;

        if (trackPos != null && trackRot != null && trackPos.Length > 0 && trackRot.Length > 0)
            _cardDepth = Mathf.Max(2f,
                Vector3.Dot(_restCentroid - trackPos[0], trackRot[0] * Vector3.forward));

        int hi = handCornerLocal.x >= 0f ? Nx - 1 : 0;
        int hj = handCornerLocal.z >= 0f ? Ny - 1 : 0;
        _cornerIndex[0] = 0;
        _cornerIndex[1] = Nx - 1;
        _cornerIndex[2] = Ny * Nx - 1;
        _cornerIndex[3] = (Ny - 1) * Nx;

        // Travel delay measured on the screen, in the final cover frame.
        // Build the exact cover the sheet ends on (camera pose sampled at
        // FlatEnd, plane at planeDistance, cover scale), place every vertex
        // there, and project it through that same camera. The delay is the
        // normalised screen distance from whichever corner lands top-right.
        // One coordinate system end to end: vertex -> cover world -> camera
        // screen. Nothing here needs an assumed UV or a card-local axis.
        Vector3 cPos; Quaternion cRot; float cFov, cAspect;
        if (trackPos != null && trackRot != null && trackFov != null && trackAspect != null &&
            trackPos.Length > 0 && trackRot.Length > 0 && trackFov.Length > 0 && trackAspect.Length > 0)
        {
            int kEnd = Mathf.Clamp(Mathf.RoundToInt(
                (float)((FlatEnd - PickupStart) / CanterlotLastPhotoCloth.Dt)),
                0, Mathf.Min(trackPos.Length, Mathf.Min(trackRot.Length,
                    Mathf.Min(trackFov.Length, trackAspect.Length))) - 1);
            cPos = trackPos[kEnd];
            cRot = trackRot[kEnd];
            cFov = trackFov[kEnd];
            cAspect = trackAspect[kEnd];
        }
        else
        {
            var camNow = ResolveCamera();
            cPos = camNow ? camNow.transform.position : Vector3.zero;
            cRot = camNow ? camNow.transform.rotation : Quaternion.identity;
            cFov = camNow ? camNow.fieldOfView : 60f;
            cAspect = camNow ? camNow.aspect : 16f / 9f;
        }
        Vector3 cFwd = cRot * Vector3.forward;
        Vector3 cRight = cRot * Vector3.right;
        Vector3 cUp = cRot * Vector3.up;
        // The photo's local X/Z are laid out by the cover rotation, exactly
        // like SnapCover and QuadFrame: local +X is screen right and local
        // +Z is screen up. Using the raw camera rotation here would push
        // local +Z into view depth and collapse the projected corners onto
        // the middle line.
        Quaternion coverRot = Quaternion.LookRotation(cUp, -cFwd);
        Vector3 cCenter = cPos + cFwd * planeDistance;
        float cTan = Mathf.Tan(cFov * 0.5f * Mathf.Deg2Rad);
        float cVh = 2f * planeDistance * cTan;
        float cVw = cVh * cAspect;
        float cScale = planeMargin * Mathf.Max(cVw / CardW, cVh / CardH);
        var screen = new Vector2[Nx * Ny];
        float sMinX = float.MaxValue, sMaxX = float.MinValue;
        float sMinY = float.MaxValue, sMaxY = float.MinValue;
        for (int v = 0; v < screen.Length; v++)
        {
            Vector3 w = cCenter + coverRot * (_local[v] * cScale);
            Vector3 d = w - cPos;
            float z = Mathf.Max(1e-4f, Vector3.Dot(d, cFwd));
            float sx = Vector3.Dot(d, cRight) / (z * cTan * cAspect);
            float sy = Vector3.Dot(d, cUp) / (z * cTan);
            screen[v] = new Vector2(sx, sy);
            if (sx < sMinX) sMinX = sx;
            if (sx > sMaxX) sMaxX = sx;
            if (sy < sMinY) sMinY = sy;
            if (sy > sMaxY) sMaxY = sy;
        }
        int trCorner = _cornerIndex[0];
        for (int c = 1; c < 4; c++)
        {
            int cv = _cornerIndex[c];
            if (screen[cv].x + screen[cv].y > screen[trCorner].x + screen[trCorner].y)
                trCorner = cv;
        }
        Vector2 tr = screen[trCorner];
        float diag = Mathf.Max(1e-4f, new Vector2(sMaxX - sMinX, sMaxY - sMinY).magnitude);
        for (int v = 0; v < screen.Length; v++)
            _delay[v] = Mathf.Clamp01((screen[v] - tr).magnitude / diag);

        // Support points: hand corner, the other corners nearest first, then
        // the four edge midpoints, then the centre.
        int handVert = hj * Nx + hi;
        _pinVert[0] = handVert;
        int pinN = 1;
        for (int c = 0; c < 4; c++)
        {
            int cv = _cornerIndex[c];
            if (cv == handVert) continue;
            int slot = pinN++;
            while (slot > 1 && _delay[_pinVert[slot - 1]] > _delay[cv])
            {
                _pinVert[slot] = _pinVert[slot - 1];
                slot--;
            }
            _pinVert[slot] = cv;
        }
        _pinVert[4] = (Ny - 1) * Nx + (Nx - 1) / 2;
        _pinVert[5] = (Nx - 1) / 2;
        _pinVert[6] = ((Ny - 1) / 2) * Nx;
        _pinVert[7] = ((Ny - 1) / 2) * Nx + Nx - 1;
        _pinVert[8] = ((Ny - 1) / 2) * Nx + (Nx - 1) / 2;

        // On the baked path the sheet is read from the cache; no XPBD state is
        // created at all, so there is nothing that could drift between seeks.
        if (!BakedActive)
            _cloth = new CanterlotLastPhotoCloth(Nx, Ny, verts, uvs, hj * Nx + hi,
                stretchCompliance: 0f, shearCompliance: 2e-7f,
                bendCompliance: 2.5e-4f, drag: 3.2f);

        _mesh = new Mesh { name = "LastPhotoMagicCloth", hideFlags = HideFlags.HideAndDontSave };
        _mesh.MarkDynamic();
        var tris = new int[(Nx - 1) * (Ny - 1) * 6];
        int t0 = 0;
        for (int j = 0; j < Ny - 1; j++)
            for (int i = 0; i < Nx - 1; i++)
            {
                int p = j * Nx + i;
                tris[t0++] = p; tris[t0++] = p + Nx; tris[t0++] = p + 1;
                tris[t0++] = p + 1; tris[t0++] = p + Nx; tris[t0++] = p + Nx + 1;
            }
        _mesh.vertices = verts;
        _mesh.uv = uvs;
        _mesh.triangles = tris;
        _mesh.RecalculateBounds();

        var go = new GameObject("LastPhoto_Cloth") { hideFlags = HideFlags.HideAndDontSave };
        go.transform.SetParent(_rootGo.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _clothRenderer = go.AddComponent<MeshRenderer>();
        _clothRenderer.sharedMaterial = sourceRenderer.sharedMaterial;
        _clothRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _clothRenderer.receiveShadows = false;
        _clothRenderer.enabled = false;
        _clothT = go.transform;

        _wispMesh = new Mesh { name = "LastPhotoMagicWisp", hideFlags = HideFlags.HideAndDontSave };
        _wispMesh.MarkDynamic();
        _wispMesh.vertices = new Vector3[BorderCount() * 2];
        _wispMesh.uv = new Vector2[BorderCount() * 2];
        _wispMesh.triangles = BuildWispTris();
        var wispGo = new GameObject("LastPhoto_Wisp") { hideFlags = HideFlags.HideAndDontSave };
        wispGo.transform.SetParent(_rootGo.transform, false);
        wispGo.AddComponent<MeshFilter>().sharedMesh = _wispMesh;
        _wispRenderer = wispGo.AddComponent<MeshRenderer>();
        _wispMat = new Material(Shader.Find("DLMTP/OpeningPhotoMagicWisp"))
        { name = "LastPhotoMagicWisp_Runtime", hideFlags = HideFlags.HideAndDontSave };
        _wispMat.SetColor("_Color", CanterlotMagicPalette.Pink);
        _wispRenderer.sharedMaterial = _wispMat;
        _wispRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _wispRenderer.receiveShadows = false;
        _wispRenderer.enabled = false;
        _wispT = wispGo.transform;

        _surfaceMesh = new Mesh { name = "LastPhotoMagicSurface", hideFlags = HideFlags.HideAndDontSave };
        _surfaceMesh.MarkDynamic();
        _surfaceMesh.vertices = new Vector3[Nx * Ny];
        _surfaceMesh.uv = (Vector2[])uvs.Clone();
        _surfaceMesh.triangles = (int[])tris.Clone();
        var surfaceGo = new GameObject("LastPhoto_SurfaceMagic") { hideFlags = HideFlags.HideAndDontSave };
        surfaceGo.transform.SetParent(_rootGo.transform, false);
        surfaceGo.AddComponent<MeshFilter>().sharedMesh = _surfaceMesh;
        _surfaceRenderer = surfaceGo.AddComponent<MeshRenderer>();
        _surfaceMat = new Material(Shader.Find("DLMTP/OpeningPhotoMagicSurface"))
        { name = "LastPhotoMagicSurface_Runtime", hideFlags = HideFlags.HideAndDontSave };
        _surfaceMat.SetColor("_Color", CanterlotMagicPalette.Pink);
        _surfaceRenderer.sharedMaterial = _surfaceMat;
        _surfaceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _surfaceRenderer.receiveShadows = false;
        _surfaceRenderer.enabled = false;
        _surfaceT = surfaceGo.transform;

        _flashMat = new Material(Shader.Find("DLMTP/OpeningPhotoMagicFlash"))
        { name = "LastPhotoMagicFlash_Runtime", hideFlags = HideFlags.HideAndDontSave };
        _mpb = new MaterialPropertyBlock();
        _lastCenter = _restCentroid;
        _lastRot = sourcePose.rotation;
        _lastCoverScale = 1f;
        _built = true;
        return true;
    }

    static int BorderCount() => 2 * Nx + 2 * Ny - 4;

    static int[] BorderIndices()
    {
        var list = new int[BorderCount()];
        int k = 0;
        for (int i = 0; i < Nx; i++) list[k++] = i;                          // bottom row
        for (int j = 1; j < Ny; j++) list[k++] = j * Nx + (Nx - 1);          // right column
        for (int i = Nx - 2; i >= 0; i--) list[k++] = (Ny - 1) * Nx + i;     // top row
        for (int j = Ny - 2; j >= 1; j--) list[k++] = j * Nx;                // left column
        return list;
    }

    static int[] BuildWispTris()
    {
        int n = BorderCount();
        var tris = new int[n * 6];
        int t = 0;
        for (int k = 0; k < n; k++)
        {
            int a = k * 2, b = a + 1;
            int c = ((k + 1) % n) * 2, d = c + 1;
            tris[t++] = a; tris[t++] = b; tris[t++] = c;
            tris[t++] = c; tris[t++] = b; tris[t++] = d;
        }
        return tris;
    }

    void WriteClothMesh(Vector3[] pos)
    {
        _mesh.vertices = pos;
        _mesh.RecalculateBounds();
    }

    void WriteWispMesh()
    {
        var border = BorderIndices();
        var pos = DisplayPos;
        if (pos == null) return;
        int n = border.Length;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        Vector3 centroid = Vector3.zero;
        for (int i = 0; i < pos.Length; i++) centroid += pos[i];
        centroid /= pos.Length;

        // The reference ribbon (RoBorg MlpMagic Glow) is a solid band about
        // 4-5% of the object's projected size, not a filament: it keeps a
        // readable thickness at every distance, floats a little clear of the
        // body and swells with a large, smooth, low-frequency wave.
        var cam = LastCamera;
        Vector3 camPos = cam ? cam.transform.position : centroid + Vector3.up * 2f;
        Vector3 camFwd = cam ? cam.transform.forward : Vector3.forward;
        float pixelH = cam ? Mathf.Max(1, cam.pixelHeight) : 506;
        float tanHalf = cam ? Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) : 0.5f;
        float scale = Mathf.Max(1e-3f, CurrentMagicScale);
        float time = CurrentMagicSimTime;

        float depthC = Mathf.Max(0.05f, Vector3.Dot(centroid - camPos, camFwd));
        float wppC = 2f * depthC * tanHalf / pixelH;
        float sheetPx = CardW * scale / wppC;
        float bandPx = Mathf.Clamp(0.05f * sheetPx, 7f, 34f);
        Vector3 lift = -camFwd * 0.010f;   // stay just in front of the sheet

        // Smooth the silhouette before offsetting it. The cloth border is a
        // raw grid outline, so a band built straight off it inherits every
        // corner of the sheet and reads as a hard stroke. A cyclic 1-2-3-2-1
        // pass plus tangent normals gives the detached, rounded shell the
        // reference glow has, without adding any texture or noise.
        var bp = new Vector3[n];
        for (int k = 0; k < n; k++) bp[k] = pos[border[k]];
        var sp = new Vector3[n];
        for (int k = 0; k < n; k++)
            sp[k] = (bp[(k + n - 2) % n] + 2f * bp[(k + n - 1) % n] + 3f * bp[k] +
                     2f * bp[(k + 1) % n] + bp[(k + 2) % n]) / 9f;

        for (int k = 0; k < n; k++)
        {
            Vector3 p = sp[k];
            // Outward direction taken from the smoothed silhouette against the
            // sheet centre, projected into the screen plane. A local tangent
            // normal is noisier here: the border samples are ~24 px apart, so
            // the tangent estimate made the outer edge lumpy instead of a
            // continuous swell.
            Vector3 dir = p - centroid;
            dir -= Vector3.Dot(dir, camFwd) * camFwd;
            if (dir.sqrMagnitude < 1e-10f) dir = p - camPos;
            if (dir.sqrMagnitude < 1e-10f) dir = Vector3.up;
            dir.Normalize();

            // Two large lobes plus one smaller one: a big, slow swell with no
            // fine detail. Seam-free because u wraps around the closed border.
            float u = k / (float)n;
            float wave = 0.68f * Mathf.Sin(u * 6.2831853f * 2f + time * 0.50f)
                       + 0.32f * Mathf.Sin(u * 6.2831853f * 3f - time * 0.80f);

            float depth = Mathf.Max(0.05f, Vector3.Dot(p - camPos, camFwd));
            float wpp = 2f * depth * tanHalf / pixelH;
            float outer = bandPx * wpp * (1f + 0.45f * wave);

            // The shell floats clear of the silhouette instead of tracing it;
            // the shader also ramps its inner side, so there is a visible gap
            // but no second hard outline.
            verts[k * 2] = p + dir * (0.08f * outer) + lift;
            verts[k * 2 + 1] = p + dir * outer + lift;
            uvs[k * 2] = new Vector2(0f, u);
            uvs[k * 2 + 1] = new Vector2(1f, u);
        }
        _wispMesh.vertices = verts;
        _wispMesh.uv = uvs;
        _wispMesh.RecalculateBounds();
    }

    // The surface mask is the same deformed grid as the photo, shifted a few
    // millimetres toward the rendering camera so it hugs the cloth instead of
    // floating in front of it. The shader confines itself to the border band
    // and moving filigree, so the printed image stays readable.
    void WriteSurfaceMesh()
    {
        var pos = DisplayPos;
        if (pos == null) return;
        Vector3 shift = LastCamera ? -LastCamera.transform.forward * 0.018f : Vector3.zero;
        var verts = new Vector3[pos.Length];
        for (int i = 0; i < pos.Length; i++) verts[i] = pos[i] + shift;
        _surfaceMesh.vertices = verts;
        _surfaceMesh.RecalculateBounds();
    }

    void BindFlash(Camera cam)
    {
        if (!_flashT)
        {
            var go = new GameObject("LastPhoto_Flash") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(cam.transform, false);
            _flashMesh = BuildOverlayQuad();
            go.AddComponent<MeshFilter>().sharedMesh = _flashMesh;
            _flashRenderer = go.AddComponent<MeshRenderer>();
            _flashRenderer.sharedMaterial = _flashMat;
            _flashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flashRenderer.receiveShadows = false;
            _flashT = go.transform;
            go.SetActive(false);
        }
        if (_flashCamera != cam)
        {
            _flashT.SetParent(cam.transform, false);
            _flashCamera = cam;
        }
    }

    void ApplyFlash(double t, Camera cam)
    {
        float a = FlashAlphaAt(t);
        bool on = a > 0.001f;
        if (_flashT.gameObject.activeSelf != on) _flashT.gameObject.SetActive(on);
        if (!on) return;
        float d = Mathf.Max(cam.nearClipPlane, 0.03f) + 0.05f;
        float halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfW = halfH * cam.aspect;
        _flashT.localPosition = new Vector3(0f, 0f, d);
        _flashT.localRotation = Quaternion.identity;
        _flashT.localScale = new Vector3(halfW, halfH, 1f);
        _mpb.Clear();
        _mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
        _flashRenderer.SetPropertyBlock(_mpb);
    }

    // White-flash opacity. The flash starts on the contact frame (FlatEnd),
    // reaches full white at FlashPeak and holds it across the card cut and the
    // 1720 white-scene entry. Public so the evidence pass reports the exact
    // curve the render uses instead of re-deriving it.
    public static float FlashAlphaAt(double t)
    {
        if (t < FlashIn) return 0f;
        if (t < FlashPeak) return S01((float)((t - FlashIn) / (FlashPeak - FlashIn)));
        if (t < FlashHoldEnd) return 1f;
        if (t < FlashOut) return 1f - S01((float)((t - FlashHoldEnd) / (FlashOut - FlashHoldEnd)));
        return 0f;
    }

    static Mesh _overlay;

    static Mesh BuildOverlayQuad()
    {
        if (_overlay) return _overlay;
        var m = new Mesh { name = "LastPhotoMagicOverlay", hideFlags = HideFlags.HideAndDontSave };
        m.vertices = new[]
        {
            new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
            new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f)
        };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
        _overlay = m;
        return m;
    }

    // ---- restore ------------------------------------------------------------
    public void Restore()
    {
        if (_hasBaseline && _baselineRenderer) _baselineRenderer.forceRenderingOff = _baselineForce;
        if (_clothRenderer) _clothRenderer.enabled = false;
        if (_wispRenderer) _wispRenderer.enabled = false;
        if (_surfaceRenderer) _surfaceRenderer.enabled = false;
        if (_flashT) _flashT.gameObject.SetActive(false);
    }

    void IdleAt(double t)
    {
        if (_cloth != null) _cloth.Reset();
        if (_clothRenderer) _clothRenderer.enabled = false;
        if (_wispRenderer) _wispRenderer.enabled = false;
        if (_surfaceRenderer) _surfaceRenderer.enabled = false;
        if (_flashT) _flashT.gameObject.SetActive(false);
        if (sourceRenderer)
            sourceRenderer.forceRenderingOff = t >= HideTime
                ? true
                : (_hasBaseline ? _baselineForce : sourceRenderer.forceRenderingOff);
    }

    bool ResolveRefs() => director && sourceRenderer && sourcePose;

    void CacheBaseline()
    {
        if (!sourceRenderer) return;
        if (_hasBaseline && _baselineRenderer == sourceRenderer) return;
        if (_baselineRenderer && _hasBaseline)
            _baselineRenderer.forceRenderingOff = _baselineForce;
        _baselineRenderer = sourceRenderer;
        _baselineForce = sourceRenderer.forceRenderingOff;
        _hasBaseline = true;
    }

    Camera ResolveCamera()
    {
        if (outputCamera && outputCamera.isActiveAndEnabled) return outputCamera;
        var bridge = CanterlotCinemachineCameraBridge.Active;
        if (bridge && bridge.outputCamera && bridge.outputCamera.isActiveAndEnabled)
            return bridge.outputCamera;
        if (Camera.main) return Camera.main;
        foreach (var c in Camera.allCameras)
            if (c.enabled && c.isActiveAndEnabled) return c;
        return null;
    }

    void DestroyRuntime()
    {
        if (_rootGo) { DestroySafe(_rootGo); _rootGo = null; }
        if (_flashT) { DestroySafe(_flashT.gameObject); _flashT = null; }
        if (_mesh) { DestroySafe(_mesh); _mesh = null; }
        if (_wispMesh) { DestroySafe(_wispMesh); _wispMesh = null; }
        if (_surfaceMesh) { DestroySafe(_surfaceMesh); _surfaceMesh = null; }
        if (_wispMat) { DestroySafe(_wispMat); _wispMat = null; }
        if (_surfaceMat) { DestroySafe(_surfaceMat); _surfaceMat = null; }
        if (_flashMat) { DestroySafe(_flashMat); _flashMat = null; }
        _cloth = null; _clothRenderer = null; _wispRenderer = null; _surfaceRenderer = null;
        _flashRenderer = null; _flashCamera = null; _clothT = null; _wispT = null; _surfaceT = null;
        _mpb = null; _built = false;
        // Re-resolve the asset next time: a caller that swaps bakedClip (the
        // A/B review) must be able to switch paths without reloading the scene.
        _bakedPos = null;
        _bakedScale = null;
        _bakedFrame = null;
        _bakedSteps = 0;
        _bakedIndex = -1;
        _bakedResolved = false;
        SolverStepCalls = 0;
    }

    static void DestroySafe(Object o)
    {
        if (!o) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    // Ease-in-out cubic: 4u^3 below the midpoint, then
    // 1 - (-2u+2)^3 / 2 above it. Starts and ends at rest, with the fastest
    // travel at the midpoint of each vertex's own delayed schedule.
    static float EaseInOutCubic(float u)
    {
        u = Mathf.Clamp01(u);
        return u < 0.5f
            ? 4f * u * u * u
            : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
    }

    static float S01(float x) => x <= 0f ? 0f : x >= 1f ? 1f : x * x * (3f - 2f * x);
}
