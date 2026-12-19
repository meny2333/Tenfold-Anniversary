using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[ExecuteAlways]
public sealed class PonyMagicEdgeEffect : MonoBehaviour
{
    public const string ShaderName = "DLMTP/PonyMagic/EdgeTurbulence";
    public const string ScreenShaderName = "DLMTP/PonyMagic/ScreenEdge";
    public const string BillboardShaderName = "DLMTP/PonyMagic/Billboard";
    public const string RoBorgTransformShaderName = "Hidden/MlpMagic/Transform";
    public const string RoBorgGlowShaderName = "Hidden/MlpMagic/Glow";
    public const string RoBorgGlowCompatShaderName = "DLMTP/PonyMagic/RoBorgGlowCompat";
    public const string RoBorgBridgeShaderName = "DLMTP/PonyMagic/RoBorgBridge";
    private const string GeneratedLayerPrefix = "PonyMagic_Edge_Layer_";
    private const string GeneratedBillboardName = "PonyMagic_Edge_Billboard_";
    private const int ScreenShaderPass = 1;
    private const int BillboardPass = 0;
    private const int RoBorgBinaryMaskPass = 0;
    private const int RoBorgRawDepthPass = 1;
    private const int RoBorgSceneDepthPass = 2;
    private const int RoBorgCompositePass = 3;

    public enum RenderMode
    {
        ScreenSpace = 0,
        LegacyFresnel = 1
    }

    [Header("Target")]
    [SerializeField] private Transform targetRoot;
    [SerializeField] private MeshFilter targetMeshFilter;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private bool includeChildMeshes = true;
    [SerializeField, HideInInspector] private bool explicitSingleTarget;
    [SerializeField] private Shader shaderOverride;
    [SerializeField] private Material materialTemplate;
    [SerializeField] private bool autoFindTarget = true;
    [SerializeField] private bool useTargetMesh = true;
    [SerializeField] private RenderMode renderMode = RenderMode.ScreenSpace;
    [SerializeField] private Shader screenShaderOverride;
    [SerializeField] private Material screenMaterialTemplate;
    [SerializeField] private Shader maskShaderOverride;
    [SerializeField] private Material maskMaterialTemplate;
    [SerializeField] private Shader billboardShaderOverride;
    [SerializeField] private Material billboardMaterialTemplate;
    [SerializeField] private bool useRoBorgGlow = true;
    [SerializeField] private Shader roBorgTransformShader;
    [SerializeField] private Shader roBorgGlowShader;
    [SerializeField] private Shader roBorgBridgeShader;

    [Header("Magic")]
    [ColorUsage(true, true)]
    [SerializeField] private Color magicColor = new Color(0.92f, 0.20f, 1.0f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color hotColor = new Color(1.0f, 0.68f, 0.95f, 1f);
    [Range(0f, 8f)] [SerializeField] private float intensity = 2.8f;
    [Range(0.01f, 1f)] [SerializeField] private float edgeWidth = 0.34f;
    [Range(0f, 8f)] [SerializeField] private float speed = 1.25f;
    [Range(0.2f, 12f)] [SerializeField] private float noiseScale = 3.6f;
    [Range(0f, 1f)] [SerializeField] private float breakup = 0.46f;
    [Range(0.005f, 0.3f)] [SerializeField] private float filamentWidth = 0.055f;
    [Range(0f, 1f)] [SerializeField] private float spill = 0.24f;
    [Range(0f, 1f)] [SerializeField] private float opacity = 1f;
    [SerializeField] private float seed;

    [Header("Layers")]
    [Range(1, 4)] [SerializeField] private int layerCount = 3;
    [Range(1f, 1.25f)] [SerializeField] private float layerExpansion = 1.065f;
    [Range(0f, 2f)] [SerializeField] private float layerIntensityFalloff = 0.34f;

    [Header("Screen Space")]
    [Range(0.002f, 0.12f)] [SerializeField] private float screenEdgeWidth = 0.035f;
    [Range(0.001f, 0.08f)] [SerializeField] private float screenEdgeSoftness = 0.018f;
    [Range(0.2f, 20f)] [SerializeField] private float screenNoiseScale = 7f;
    [Range(0f, 1f)] [SerializeField] private float screenBreakup = 0.52f;
    [Range(1f, 32f)] [SerializeField] private float screenFilamentDensity = 8f;
    [Range(0.005f, 0.3f)] [SerializeField] private float screenFilamentWidth = 0.055f;
    [Range(0f, 1f)] [SerializeField] private float billboardSpill = 0.28f;
    [Range(0f, 64f)] [SerializeField] private int billboardCount = 18;
    [Range(0.01f, 1f)] [SerializeField] private float billboardSize = 0.18f;
    [Range(0f, 0.1f)] [SerializeField] private float maskDepthBias = 0.0005f;
    [Range(0f, 1f)] [SerializeField] private float bodyOpacity = 0.28f;
    [Range(0f, 2f)] [SerializeField] private float bodyIntensity = 0.35f;

    private readonly List<Layer> layers = new List<Layer>(4);
    private readonly List<CameraRegistration> cameras = new List<CameraRegistration>();
    private readonly List<Billboard> billboards = new List<Billboard>();
    private readonly List<MeshDraw> screenMeshCandidate = new List<MeshDraw>();
    private static readonly Dictionary<Camera, CameraDepthLease> depthLeases =
        new Dictionary<Camera, CameraDepthLease>();
    private Mesh fallbackMesh;
    private Material runtimeMaterial;
    private Material screenMaterial;
    private Material maskMaterial;
    private Material billboardMaterial;
    private Shader resolvedRoBorgTransformShader;
    private Shader resolvedRoBorgGlowShader;
    private Shader resolvedRoBorgBridgeShader;
    private Texture2D magicGradientTexture;
    private Color cachedGradientMagicColor;
    private Color cachedGradientHotColor;
    private Mesh screenMesh;
    private Transform screenMeshTransform;
    private MeshDraw[] screenMeshDraws = Array.Empty<MeshDraw>();
    private Mesh lastScreenSourceMesh;
    private Transform lastScreenSourceTransform;
    private Mesh billboardMesh;
    private bool built;
    private bool rebuilding;
    private sealed class Layer
    {
        public GameObject gameObject;
        public MeshFilter filter;
        public MeshRenderer renderer;
    }

    private sealed class MeshDraw
    {
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Mesh mesh;
        public Transform transform;
    }

    private sealed class CameraRegistration
    {
        public Camera camera;
        public CommandBuffer commandBuffer;
        public RenderTexture maskTexture;
        public Material compositeMaterial;
        public RenderTexture binaryMaskTexture;
        public RenderTexture distortedMaskTexture;
        public RenderTexture maskDepthTexture;
        public RenderTexture distortedMaskDepthTexture;
        public RenderTexture sceneDepthTexture;
        public RenderTexture glowTexture;
        public Material roBorgTransformMaterial;
        public Material roBorgGlowMaterial;
        public Material roBorgBridgeMaterial;
        public int width;
        public int height;
        public bool built;
    }

    private sealed class CameraDepthLease
    {
        public int referenceCount;
        public DepthTextureMode addedMode;
    }

    private sealed class Billboard
    {
        public Vector3 localCenter;
        public float sizeVariation;
    }

    public bool IsBuilt => built;
    public int ActiveLayerCount { get; private set; }
    public Renderer BoundTargetRenderer => targetRenderer;
    public RenderMode CurrentRenderMode => renderMode;
    public bool UsesScreenSpace => renderMode == RenderMode.ScreenSpace;
    public int ActiveBillboardCount => billboards.Count;
    public int RegisteredCameraCount => cameras.Count;
    public int BoundTargetMeshCount => screenMeshDraws.Length;
    public bool UsesRoBorgGlow => useRoBorgGlow &&
                                  HasExpectedShader(resolvedRoBorgTransformShader,
                                      RoBorgTransformShaderName) &&
                                  HasExpectedRoBorgGlowShader(resolvedRoBorgGlowShader) &&
                                  HasExpectedShader(resolvedRoBorgBridgeShader,
                                      RoBorgBridgeShaderName);
    public bool UsesRoBorgGlowCompat => useRoBorgGlow &&
                                        HasExpectedShader(resolvedRoBorgGlowShader,
                                            RoBorgGlowCompatShaderName);
    public string ActiveRoBorgTransformShaderName =>
        resolvedRoBorgTransformShader != null ? resolvedRoBorgTransformShader.name : string.Empty;
    public string ActiveRoBorgGlowShaderName =>
        resolvedRoBorgGlowShader != null ? resolvedRoBorgGlowShader.name : string.Empty;
    public string ActiveRoBorgBridgeShaderName =>
        resolvedRoBorgBridgeShader != null ? resolvedRoBorgBridgeShader.name : string.Empty;
    public bool HasValidScreenResources => screenMaterial != null && maskMaterial != null &&
                                          billboardMaterial != null && screenMesh != null &&
                                          screenMeshTransform != null && billboardMesh != null &&
                                          (!useRoBorgGlow || UsesRoBorgGlow);

    private void Reset()
    {
        targetRoot = null;
        explicitSingleTarget = false;
        autoFindTarget = true;
        useTargetMesh = true;
        includeChildMeshes = true;
    }

    private void OnEnable()
    {
        Rebuild();
    }

    private void OnDisable()
    {
        ReleaseResources();
    }

    private void OnDestroy()
    {
        ReleaseResources();
    }

    private void OnValidate()
    {
        if (isActiveAndEnabled && !rebuilding)
        {
            EditorSafeRebuild();
        }
    }

    public void Configure(Color primary, Color highlight, float strength, float width, float animationSpeed, float scale, float seedValue)
    {
        magicColor = primary;
        hotColor = highlight;
        intensity = Mathf.Max(0f, strength);
        edgeWidth = Mathf.Clamp(width, 0.01f, 1f);
        speed = Mathf.Clamp(animationSpeed, 0f, 8f);
        noiseScale = Mathf.Clamp(scale, 0.2f, 12f);
        seed = seedValue;
        screenEdgeWidth = Mathf.Clamp(width * 0.10f, 0.002f, 0.12f);
        screenNoiseScale = Mathf.Clamp(scale * 1.8f, 0.2f, 20f);
        ApplyMaterialProperties();
        if (intensity > 0.0001f && !built)
        {
            Rebuild();
            return;
        }
        UpdateVisibility();
    }

    public void SetTarget(MeshFilter filter, Renderer sourceRenderer)
    {
        targetRoot = null;
        targetMeshFilter = filter;
        targetRenderer = sourceRenderer;
        useTargetMesh = true;
        autoFindTarget = false;
        explicitSingleTarget = true;
        Rebuild();
    }

    public void SetTargetRoot(Transform root)
    {
        targetRoot = root;
        targetMeshFilter = null;
        targetRenderer = null;
        useTargetMesh = true;
        autoFindTarget = root != null;
        explicitSingleTarget = false;
        Rebuild();
    }

    public void Rebuild()
    {
        if (rebuilding)
        {
            return;
        }
        rebuilding = true;
        try
        {
        ReleaseGeneratedLayers();
        ReleaseScreenResources();
        ResolveTarget();
        if (intensity <= 0.0001f || opacity <= 0.0001f)
        {
            built = true;
            ActiveLayerCount = 0;
            return;
        }

        if (renderMode == RenderMode.ScreenSpace)
        {
            built = BuildScreenSpace();
            ActiveLayerCount = 0;
            return;
        }

        if (!EnsureMaterial())
        {
            built = false;
            ActiveLayerCount = 0;
            return;
        }

        int wanted = Mathf.Clamp(layerCount, 1, 4);
        Mesh baseMesh = ResolveBaseMesh();
        if (baseMesh == null)
        {
            built = false;
            ActiveLayerCount = 0;
            return;
        }

        Transform layerParent = useTargetMesh && targetMeshFilter != null
            ? targetMeshFilter.transform
            : transform;

        for (int i = 0; i < wanted; i++)
        {
            GameObject go = new GameObject(GeneratedLayerPrefix + i);
            go.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            go.transform.SetParent(layerParent, false);
            float layerScale = Mathf.Pow(layerExpansion, i);
            go.transform.localPosition = baseMesh.bounds.center * (1f - layerScale);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * layerScale;

            MeshFilter filter = go.AddComponent<MeshFilter>();
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = baseMesh;
            renderer.sharedMaterial = runtimeMaterial;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Intensity", Mathf.Max(0f, intensity - i * layerIntensityFalloff));
            properties.SetFloat("_Seed", seed + i * 3.17f);
            properties.SetFloat("_EdgeWidth", edgeWidth);
            properties.SetFloat("_Breakup", breakup);
            properties.SetFloat("_FilamentWidth", filamentWidth);
            properties.SetFloat("_Spill", spill);
            renderer.SetPropertyBlock(properties);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderer.sortingOrder = 20 + i;
            layers.Add(new Layer { gameObject = go, filter = filter, renderer = renderer });
        }

        built = true;
        ActiveLayerCount = layers.Count;
        ApplyMaterialProperties();
        UpdateVisibility();
        }
        finally
        {
            rebuilding = false;
        }
    }

    public void SetIntensity(float value)
    {
        intensity = Mathf.Max(0f, value);
        if (intensity <= 0.0001f)
        {
            ReleaseScreenResources();
            built = false;
            ActiveLayerCount = 0;
            UpdateVisibility();
            return;
        }

        ApplyMaterialProperties();
        if (!built || (UsesScreenSpace && !HasValidScreenResources))
        {
            Rebuild();
            return;
        }
        UpdateVisibility();
    }

    private void LateUpdate()
    {
        if (renderMode == RenderMode.ScreenSpace)
            EnsureScreenSpace();
    }

    private void EnsureScreenSpace()
    {
        if (rebuilding || !isActiveAndEnabled || !gameObject.activeInHierarchy ||
            renderMode != RenderMode.ScreenSpace || intensity <= 0.0001f || opacity <= 0.0001f)
        {
            return;
        }

        if (autoFindTarget && targetMeshFilter == null && !explicitSingleTarget &&
            targetRoot == null)
            ResolveTarget();

        CollectScreenMeshDraws(screenMeshCandidate);
        if (!ScreenMeshDrawsMatch(screenMeshDraws, screenMeshCandidate))
        {
            Rebuild();
            return;
        }

        if (!HasValidScreenResources)
        {
            Rebuild();
            return;
        }

        for (int i = cameras.Count - 1; i >= 0; i--)
        {
            if (cameras[i].camera == null)
            {
                ReleaseCameraRegistration(cameras[i]);
                cameras.RemoveAt(i);
            }
        }

    }

    private void ResolveTarget()
    {
        if (!autoFindTarget || explicitSingleTarget || targetRoot != null)
        {
            return;
        }

        if (targetMeshFilter == null)
        {
            targetMeshFilter = GetComponent<MeshFilter>();
        }
        if (targetMeshFilter == null)
        {
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (!filters[i].name.StartsWith(GeneratedLayerPrefix))
                {
                    targetMeshFilter = filters[i];
                    break;
                }
            }
        }
        if (targetRenderer == null)
        {
            if (targetMeshFilter != null)
            {
                targetRenderer = targetMeshFilter.GetComponent<Renderer>();
            }
            else
            {
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (!renderers[i].name.StartsWith(GeneratedLayerPrefix))
                    {
                        targetRenderer = renderers[i];
                        break;
                    }
                }
            }
        }
    }

    private void CollectScreenMeshDraws(List<MeshDraw> destination)
    {
        destination.Clear();
        if (!useTargetMesh)
            return;

        bool useAssignedSingleTarget = explicitSingleTarget ||
            (targetRoot == null && !autoFindTarget && targetMeshFilter != null);
        if (useAssignedSingleTarget)
        {
            AddMeshDraw(destination, targetMeshFilter, targetRenderer);
            return;
        }

        if (targetRoot != null && !includeChildMeshes)
        {
            AddMeshDraw(destination, targetRoot.GetComponent<MeshFilter>(),
                targetRoot.GetComponent<MeshRenderer>());
            return;
        }

        Transform searchRoot = targetRoot != null ? targetRoot : transform;
        if (includeChildMeshes)
        {
            MeshFilter[] filters = searchRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter filter = filters[i];
                if (filter == null || filter.name.StartsWith(GeneratedLayerPrefix))
                    continue;
                AddMeshDraw(destination, filter, filter.GetComponent<MeshRenderer>());
            }
            return;
        }

        MeshFilter ownFilter = searchRoot.GetComponent<MeshFilter>();
        AddMeshDraw(destination, ownFilter, searchRoot.GetComponent<MeshRenderer>());
        if (targetRoot == null && destination.Count == 0 && targetMeshFilter != null)
            AddMeshDraw(destination, targetMeshFilter, targetRenderer);
    }

    private static void AddMeshDraw(List<MeshDraw> destination, MeshFilter filter,
        Renderer sourceRenderer)
    {
        if (filter == null || filter.sharedMesh == null ||
            filter.name.StartsWith(GeneratedLayerPrefix))
        {
            return;
        }

        MeshRenderer meshRenderer = sourceRenderer as MeshRenderer;
        if (meshRenderer == null)
            meshRenderer = filter.GetComponent<MeshRenderer>();
        if (meshRenderer == null)
            return;

        destination.Add(new MeshDraw
        {
            filter = filter,
            renderer = meshRenderer,
            mesh = filter.sharedMesh,
            transform = filter.transform
        });
    }

    private static bool ScreenMeshDrawsMatch(MeshDraw[] current, List<MeshDraw> candidate)
    {
        if (current.Length != candidate.Count)
            return false;

        for (int i = 0; i < current.Length; i++)
        {
            MeshDraw a = current[i];
            MeshDraw b = candidate[i];
            if (!ReferenceEquals(a.filter, b.filter) ||
                !ReferenceEquals(a.renderer, b.renderer) ||
                !ReferenceEquals(a.mesh, b.mesh) ||
                !ReferenceEquals(a.transform, b.transform))
            {
                return false;
            }
        }
        return true;
    }

    private Mesh ResolveBaseMesh()
    {
        if (useTargetMesh && targetMeshFilter != null && targetMeshFilter.sharedMesh != null)
        {
            return targetMeshFilter.sharedMesh;
        }
        if (useTargetMesh && targetRenderer is SkinnedMeshRenderer)
        {
            Debug.LogError("[PonyMagicEdgeEffect] SkinnedMeshRenderer is not supported. " +
                           "Assign a MeshFilter with a baked mesh instead.", this);
            return null;
        }

        if (fallbackMesh == null)
        {
            fallbackMesh = BuildGemMesh();
            fallbackMesh.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            fallbackMesh.name = "PonyMagic_Default_Gem_Mesh";
        }
        return fallbackMesh;
    }

    private bool EnsureMaterial()
    {
        if (runtimeMaterial != null)
        {
            return true;
        }

        Shader shader = Shader.Find(ShaderName);
        if (shaderOverride != null)
        {
            shader = shaderOverride;
        }
        if (shader == null && materialTemplate != null)
        {
            shader = materialTemplate.shader;
        }
        if (shader == null)
        {
            Debug.LogError("[PonyMagicEdgeEffect] Shader not found: " + ShaderName, this);
            return false;
        }

        runtimeMaterial = new Material(shader)
        {
            name = "PonyMagic_Edge_Runtime",
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        return true;
    }

    private bool BuildScreenSpace()
    {
        CollectScreenMeshDraws(screenMeshCandidate);
        Bounds bounds;
        if (screenMeshCandidate.Count > 0)
        {
            screenMeshDraws = screenMeshCandidate.ToArray();
            MeshDraw first = screenMeshDraws[0];
            screenMesh = first.mesh;
            screenMeshTransform = targetRoot != null ? targetRoot : first.transform;
            lastScreenSourceMesh = first.mesh;
            lastScreenSourceTransform = first.transform;
            bounds = CalculateCombinedLocalBounds(screenMeshTransform, screenMeshDraws);
        }
        else if (targetRoot != null)
        {
            screenMeshDraws = Array.Empty<MeshDraw>();
            Debug.LogError("[PonyMagicEdgeEffect] Target root has no active MeshFilter/MeshRenderer sources.", this);
            return false;
        }
        else
        {
            Mesh fallback = ResolveBaseMesh();
            if (fallback == null)
            {
                screenMeshDraws = Array.Empty<MeshDraw>();
                Debug.LogError("[PonyMagicEdgeEffect] No mesh available for screen-space magic.", this);
                return false;
            }
            screenMeshDraws = Array.Empty<MeshDraw>();
            screenMesh = fallback;
            screenMeshTransform = transform;
            lastScreenSourceMesh = fallback;
            lastScreenSourceTransform = transform;
            bounds = fallback.bounds;
        }

        if (!EnsureScreenMaterials())
        {
            return false;
        }

        if (billboardMesh == null)
        {
            billboardMesh = BuildBillboardMesh();
        }

        billboards.Clear();
        int wanted = Mathf.Clamp(billboardCount, 0, 64);
        for (int i = 0; i < wanted; i++)
        {
            float normalized = (i + 0.5f) / Mathf.Max(1, wanted);
            float y = 1f - normalized * 2f;
            float radius = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float angle = i * 2.39996323f + seed * 0.071f;
            Vector3 direction = new Vector3(
                Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            float boxDenominator = Mathf.Max(0.0001f,
                Mathf.Max(Mathf.Abs(direction.x),
                    Mathf.Max(Mathf.Abs(direction.y), Mathf.Abs(direction.z))));
            Vector3 boxDirection = direction / boxDenominator;
            Vector3 surface = bounds.center + Vector3.Scale(boxDirection, bounds.extents);
            surface += direction.normalized * (bounds.extents.magnitude * 0.035f);
            float variation = 0.55f + Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + seed) * 43758.5453f, 1f) * 0.8f;
            billboards.Add(new Billboard
            {
                localCenter = surface,
                sizeVariation = variation
            });
        }

        ApplyMaterialProperties();
        UpdateVisibility();
        Camera.onPreCull -= HandleCameraPreCull;
        Camera.onPreCull += HandleCameraPreCull;
        return true;
    }

    private static Bounds CalculateCombinedLocalBounds(Transform reference, MeshDraw[] draws)
    {
        bool hasBounds = false;
        Bounds combined = default;
        for (int i = 0; i < draws.Length; i++)
        {
            MeshDraw draw = draws[i];
            if (draw == null || draw.mesh == null || draw.transform == null)
                continue;

            Matrix4x4 relative = reference.worldToLocalMatrix *
                                 draw.transform.localToWorldMatrix;
            Bounds localBounds = TransformBounds(draw.mesh.bounds, relative);
            if (hasBounds)
                combined.Encapsulate(localBounds);
            else
            {
                combined = localBounds;
                hasBounds = true;
            }
        }
        return hasBounds ? combined : new Bounds(Vector3.zero, Vector3.one);
    }

    private static Bounds TransformBounds(Bounds source, Matrix4x4 matrix)
    {
        Vector3 center = matrix.MultiplyPoint3x4(source.center);
        Bounds transformed = new Bounds(center, Vector3.zero);
        Vector3 extents = source.extents;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = source.center + Vector3.Scale(
                        extents, new Vector3(x, y, z));
                    transformed.Encapsulate(matrix.MultiplyPoint3x4(corner));
                }
            }
        }
        return transformed;
    }

    private bool EnsureScreenMaterials()
    {
        Shader screenShader = ResolveShader(
            screenMaterialTemplate, screenShaderOverride, ScreenShaderName);
        Shader maskShader = ResolveShader(
            maskMaterialTemplate, maskShaderOverride, ScreenShaderName);
        Shader billboardShader = ResolveShader(
            billboardMaterialTemplate, billboardShaderOverride, BillboardShaderName);
        resolvedRoBorgTransformShader = ResolveRoBorgShader(
            roBorgTransformShader, RoBorgTransformShaderName);
        resolvedRoBorgGlowShader = ResolveRoBorgGlowShader(roBorgGlowShader);
        resolvedRoBorgBridgeShader = ResolveRoBorgShader(
            roBorgBridgeShader, RoBorgBridgeShaderName);
        if (screenShader == null || maskShader == null || billboardShader == null)
        {
            Debug.LogError("[PonyMagicEdgeEffect] Screen-space shader not found. Assign the persistent " +
                           "screen and billboard material references or include both shaders in the build.", this);
            return false;
        }
        if (useRoBorgGlow && !UsesRoBorgGlow)
        {
            Debug.LogError("[PonyMagicEdgeEffect] RoBorg Glow mode is enabled, but the required " +
                           "Transform/Glow/RoBorgBridge shaders are missing. Assign the three shader " +
                           "references or disable useRoBorgGlow for legacy mode.", this);
            return false;
        }

        screenMaterial = new Material(screenShader)
        {
            name = "PonyMagic_ScreenEdge_Runtime",
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        maskMaterial = new Material(maskShader)
        {
            name = "PonyMagic_ScreenMask_Runtime",
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        billboardMaterial = new Material(billboardShader)
        {
            name = "PonyMagic_Billboard_Runtime",
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        return true;
    }

    private static Shader ResolveRoBorgShader(Shader assignedShader, string shaderName)
    {
        return assignedShader != null ? assignedShader : Shader.Find(shaderName);
    }

    private static Shader ResolveRoBorgGlowShader(Shader assignedShader)
    {
        if (assignedShader != null)
            return assignedShader;
        return Shader.Find(RoBorgGlowCompatShaderName) ??
               Shader.Find(RoBorgGlowShaderName);
    }

    private static bool HasExpectedRoBorgGlowShader(Shader shader)
    {
        return HasExpectedShader(shader, RoBorgGlowShaderName) ||
               HasExpectedShader(shader, RoBorgGlowCompatShaderName);
    }

    private static bool HasExpectedShader(Shader shader, string shaderName)
    {
        return shader != null && shader.name == shaderName;
    }

    private static Shader ResolveShader(Material template, Shader shaderOverrideValue, string shaderName)
    {
        if (template != null && template.shader != null)
        {
            return template.shader;
        }
        if (shaderOverrideValue != null)
        {
            return shaderOverrideValue;
        }
        return Shader.Find(shaderName);
    }

    private static Mesh BuildBillboardMesh()
    {
        Mesh mesh = new Mesh
        {
            name = "PonyMagic_Billboard_Quad",
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        mesh.SetVertices(new List<Vector3>
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f)
        });
        mesh.SetUVs(0, new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private void ApplyMaterialProperties()
    {
        if (useRoBorgGlow)
            EnsureMagicGradientTexture();

        if (runtimeMaterial != null)
        {
            runtimeMaterial.SetColor("_MagicColor", magicColor);
            runtimeMaterial.SetColor("_HotColor", hotColor);
            runtimeMaterial.SetFloat("_Intensity", intensity);
            runtimeMaterial.SetFloat("_EdgeWidth", edgeWidth);
            runtimeMaterial.SetFloat("_Speed", speed);
            runtimeMaterial.SetFloat("_NoiseScale", noiseScale);
            runtimeMaterial.SetFloat("_Breakup", breakup);
            runtimeMaterial.SetFloat("_FilamentWidth", filamentWidth);
            runtimeMaterial.SetFloat("_Spill", spill);
            runtimeMaterial.SetFloat("_Seed", seed);
            runtimeMaterial.SetFloat("_Alpha", opacity);
            Mesh mesh = ResolveBaseMesh();
            if (mesh != null)
            {
                runtimeMaterial.SetVector("_BoundsCenter", mesh.bounds.center);
                runtimeMaterial.SetVector("_BoundsSize", mesh.bounds.size);
            }
        }

        if (screenMaterial != null)
        {
            screenMaterial.SetColor("_MagicColor", magicColor);
            screenMaterial.SetColor("_HotColor", hotColor);
            screenMaterial.SetFloat("_Intensity", intensity);
            screenMaterial.SetFloat("_Alpha", opacity);
            screenMaterial.SetFloat("_Seed", seed);
            screenMaterial.SetFloat("_Speed", speed);
            screenMaterial.SetFloat("_EdgeWidth", screenEdgeWidth);
            screenMaterial.SetFloat("_EdgeSoftness", screenEdgeSoftness);
            screenMaterial.SetFloat("_NoiseScale", screenNoiseScale);
            screenMaterial.SetFloat("_Breakup", screenBreakup);
            screenMaterial.SetFloat("_FilamentWidth", screenFilamentWidth);
            screenMaterial.SetFloat("_FilamentDensity", screenFilamentDensity);
            screenMaterial.SetFloat("_Spill", billboardSpill);
            screenMaterial.SetFloat("_DepthBias", maskDepthBias);
            screenMaterial.SetFloat("_BodyOpacity", bodyOpacity);
            screenMaterial.SetFloat("_BodyIntensity", bodyIntensity);
        }

        if (billboardMaterial != null)
        {
            billboardMaterial.SetColor("_MagicColor", magicColor);
            billboardMaterial.SetColor("_HotColor", hotColor);
            billboardMaterial.SetFloat("_Intensity", intensity);
            billboardMaterial.SetFloat("_Seed", seed);
            billboardMaterial.SetFloat("_Alpha", opacity);
            billboardMaterial.SetFloat("_Speed", speed);
            billboardMaterial.SetFloat("_BillboardSpill", billboardSpill);
            billboardMaterial.SetFloat("_DepthBias", maskDepthBias);
        }
    }

    private void EnsureMagicGradientTexture()
    {
        bool dirty = magicGradientTexture == null ||
                     cachedGradientMagicColor != magicColor ||
                     cachedGradientHotColor != hotColor;
        if (!dirty)
            return;

        const int width = 2;
        const int height = 128;
        if (magicGradientTexture == null)
        {
            magicGradientTexture = new Texture2D(
                width, height, TextureFormat.RGBA32, false, true)
            {
                name = "PonyMagic_RoBorg_Gradient_" + GetInstanceID(),
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };
        }

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float distance = (float)y / (height - 1);
            Color gradient = Color.Lerp(hotColor, magicColor, distance);
            gradient.a = Mathf.Pow(1f - distance, 1.45f);
            pixels[y * width] = gradient;
            pixels[y * width + 1] = Color.clear;
        }
        magicGradientTexture.SetPixels(pixels);
        magicGradientTexture.Apply(false, false);
        cachedGradientMagicColor = magicColor;
        cachedGradientHotColor = hotColor;
    }

    private void UpdateVisibility()
    {
        bool visible = isActiveAndEnabled && intensity > 0.0001f && opacity > 0.0001f;
        if (UsesScreenSpace)
        {
            if (!visible)
            {
                for (int i = 0; i < cameras.Count; i++)
                {
                    if (cameras[i].commandBuffer != null)
                        cameras[i].commandBuffer.Clear();
                }
            }
            else if (!HasValidScreenResources)
            {
                Rebuild();
                return;
            }
        }

        for (int i = 0; i < layers.Count; i++)
        {
            Layer layer = layers[i];
            if (layer.renderer == null)
            {
                continue;
            }

            layer.renderer.enabled = visible;
            var properties = new MaterialPropertyBlock();
            layer.renderer.GetPropertyBlock(properties);
            properties.SetFloat("_Intensity", Mathf.Max(0f, intensity - i * layerIntensityFalloff));
            properties.SetFloat("_Seed", seed + i * 3.17f);
            properties.SetFloat("_EdgeWidth", edgeWidth);
            properties.SetFloat("_Breakup", breakup);
            properties.SetFloat("_FilamentWidth", filamentWidth);
            properties.SetFloat("_Spill", spill);
            layer.renderer.SetPropertyBlock(properties);
        }
    }

    private void SetLayerVisibility(bool visible)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i].renderer != null)
                layers[i].renderer.enabled = visible;
        }
    }

    private void EditorSafeRebuild()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && isActiveAndEnabled && !Application.isPlaying)
                {
                    Rebuild();
                }
            };
            return;
        }
#endif
        Rebuild();
    }

    private void ReleaseGeneratedLayers()
    {
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            Layer layer = layers[i];
            if (layer.gameObject != null)
            {
                if (layer.renderer != null)
                    layer.renderer.enabled = false;
                if (Application.isPlaying) Destroy(layer.gameObject);
                else DestroyImmediate(layer.gameObject);
            }
        }
        layers.Clear();
        ActiveLayerCount = 0;
        built = false;
    }

    private void ReleaseResources()
    {
        ReleaseScreenResources();
        ReleaseGeneratedLayers();
        if (runtimeMaterial != null)
        {
            if (Application.isPlaying) Destroy(runtimeMaterial);
            else DestroyImmediate(runtimeMaterial);
            runtimeMaterial = null;
        }
        if (fallbackMesh != null)
        {
            if (Application.isPlaying) Destroy(fallbackMesh);
            else DestroyImmediate(fallbackMesh);
            fallbackMesh = null;
        }
    }

    private void ReleaseScreenResources()
    {
        Camera.onPreCull -= HandleCameraPreCull;

        for (int i = cameras.Count - 1; i >= 0; i--)
            ReleaseCameraRegistration(cameras[i]);
        cameras.Clear();

        billboards.Clear();
        screenMeshCandidate.Clear();
        screenMeshDraws = Array.Empty<MeshDraw>();
        screenMesh = null;
        screenMeshTransform = null;
        lastScreenSourceMesh = null;
        lastScreenSourceTransform = null;

        if (billboardMesh != null)
        {
            if (Application.isPlaying) Destroy(billboardMesh);
            else DestroyImmediate(billboardMesh);
            billboardMesh = null;
        }

        if (screenMaterial != null)
        {
            if (Application.isPlaying) Destroy(screenMaterial);
            else DestroyImmediate(screenMaterial);
            screenMaterial = null;
        }
        if (maskMaterial != null)
        {
            if (Application.isPlaying) Destroy(maskMaterial);
            else DestroyImmediate(maskMaterial);
            maskMaterial = null;
        }
        if (billboardMaterial != null)
        {
            if (Application.isPlaying) Destroy(billboardMaterial);
            else DestroyImmediate(billboardMaterial);
            billboardMaterial = null;
        }
        if (magicGradientTexture != null)
        {
            if (Application.isPlaying) Destroy(magicGradientTexture);
            else DestroyImmediate(magicGradientTexture);
            magicGradientTexture = null;
        }
        resolvedRoBorgTransformShader = null;
        resolvedRoBorgGlowShader = null;
        resolvedRoBorgBridgeShader = null;
        built = false;
    }

    private CameraRegistration FindCameraRegistration(Camera sourceCamera)
    {
        for (int i = 0; i < cameras.Count; i++)
        {
            if (cameras[i].camera == sourceCamera)
                return cameras[i];
        }
        return null;
    }

    private CameraRegistration EnsureCameraRegistration(Camera sourceCamera)
    {
        if (sourceCamera == null)
            return null;

        CameraRegistration registration = new CameraRegistration { camera = sourceCamera };
        cameras.Add(registration);
        AcquireCameraDepth(sourceCamera);
        if (!RebuildCameraRegistration(registration))
        {
            ReleaseCameraRegistration(registration);
            cameras.Remove(registration);
            return null;
        }
        return registration;
    }

    private bool RebuildCameraRegistration(CameraRegistration registration)
    {
        if (registration == null || registration.camera == null || screenMaterial == null ||
            maskMaterial == null || billboardMaterial == null || screenMesh == null ||
            screenMeshTransform == null || billboardMesh == null ||
            (useRoBorgGlow && !UsesRoBorgGlow))
        {
            return false;
        }

        ReleaseCameraCommandBuffer(registration);
        GetCameraSize(registration.camera, out int width, out int height);
        RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
            ? RenderTextureFormat.ARGBHalf
            : RenderTextureFormat.ARGBFloat;
        if (!SystemInfo.SupportsRenderTextureFormat(format))
            return false;

        registration.maskTexture = new RenderTexture(
            width, height, 24, format, RenderTextureReadWrite.Linear)
        {
            name = "PonyMagic_Mask_" + GetInstanceID(),
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
            antiAliasing = 1,
            useMipMap = false,
            autoGenerateMips = false,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        if (!registration.maskTexture.Create())
        {
            ReleaseCameraCommandBuffer(registration);
            return false;
        }

        if (useRoBorgGlow)
        {
            if (!CreateRoBorgRenderTextures(registration, width, height))
            {
                ReleaseCameraCommandBuffer(registration);
                return false;
            }
            registration.roBorgTransformMaterial = new Material(resolvedRoBorgTransformShader)
            {
                name = "PonyMagic_RoBorgTransform_" + GetInstanceID(),
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            registration.roBorgGlowMaterial = new Material(resolvedRoBorgGlowShader)
            {
                name = "PonyMagic_RoBorgGlow_" + GetInstanceID(),
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            registration.roBorgBridgeMaterial = new Material(resolvedRoBorgBridgeShader)
            {
                name = "PonyMagic_RoBorgBridge_" + GetInstanceID(),
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
        }

        registration.width = width;
        registration.height = height;
        registration.compositeMaterial = new Material(screenMaterial)
        {
            name = "PonyMagic_ScreenComposite_" + GetInstanceID(),
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
        };
        registration.commandBuffer = new CommandBuffer
        {
            name = "PonyMagic_Screen_" + GetInstanceID()
        };
        registration.built = true;
        PopulateCameraCommandBuffer(registration);
        registration.camera.AddCommandBuffer(
            CameraEvent.AfterForwardAlpha, registration.commandBuffer);
        return true;
    }

    private bool CreateRoBorgRenderTextures(
        CameraRegistration registration, int width, int height)
    {
        if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32) ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat))
        {
            Debug.LogError("[PonyMagicEdgeEffect] RoBorg Glow requires ARGB32 and RFloat " +
                           "render textures.", this);
            return false;
        }

        registration.binaryMaskTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgBinaryMask_" + GetInstanceID(), width, height,
            RenderTextureFormat.ARGB32, true);
        registration.distortedMaskTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgDistortedMask_" + GetInstanceID(), width, height,
            RenderTextureFormat.ARGB32, true);
        registration.maskDepthTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgMaskDepth_" + GetInstanceID(), width, height,
            RenderTextureFormat.RFloat, false);
        registration.distortedMaskDepthTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgDistortedMaskDepth_" + GetInstanceID(), width, height,
            RenderTextureFormat.RFloat, false);
        registration.sceneDepthTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgSceneDepth_" + GetInstanceID(), width, height,
            RenderTextureFormat.RFloat, false);
        registration.glowTexture = CreateRoBorgRenderTexture(
            "PonyMagic_RoBorgGlow_" + GetInstanceID(), width, height,
            RenderTextureFormat.ARGBHalf, false);

        return registration.binaryMaskTexture != null &&
               registration.distortedMaskTexture != null &&
               registration.maskDepthTexture != null &&
               registration.distortedMaskDepthTexture != null &&
               registration.sceneDepthTexture != null &&
               registration.glowTexture != null;
    }

    private RenderTexture CreateRoBorgRenderTexture(
        string name, int width, int height, RenderTextureFormat format, bool mipChain)
    {
        var texture = new RenderTexture(
            width, height, 0, format, RenderTextureReadWrite.Linear)
        {
            name = name,
            hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
            antiAliasing = 1,
            useMipMap = mipChain,
            autoGenerateMips = false,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        if (texture.Create())
            return texture;

        texture.Release();
        if (Application.isPlaying) Destroy(texture);
        else DestroyImmediate(texture);
        return null;
    }

    private void PopulateCameraCommandBuffer(CameraRegistration registration)
    {
        Camera sourceCamera = registration.camera;
        CommandBuffer commandBuffer = registration.commandBuffer;
        if (sourceCamera == null || commandBuffer == null || registration.compositeMaterial == null)
            return;

        commandBuffer.Clear();

        commandBuffer.SetRenderTarget(registration.maskTexture);
        commandBuffer.ClearRenderTarget(true, true, Color.clear, 1f);
        commandBuffer.SetViewProjectionMatrices(
            sourceCamera.worldToCameraMatrix,
            GL.GetGPUProjectionMatrix(sourceCamera.projectionMatrix, true));
        if (screenMeshDraws.Length > 0)
        {
            for (int drawIndex = 0; drawIndex < screenMeshDraws.Length; drawIndex++)
            {
                MeshDraw draw = screenMeshDraws[drawIndex];
                if (!IsScreenMeshVisible(sourceCamera, draw))
                    continue;

                for (int subMesh = 0; subMesh < draw.mesh.subMeshCount; subMesh++)
                {
                    commandBuffer.DrawMesh(
                        draw.mesh, draw.transform.localToWorldMatrix,
                        maskMaterial, subMesh, 0);
                }
            }
        }
        else if (screenMesh != null)
        {
            for (int subMesh = 0; subMesh < screenMesh.subMeshCount; subMesh++)
            {
                commandBuffer.DrawMesh(
                    screenMesh, screenMeshTransform.localToWorldMatrix,
                    maskMaterial, subMesh, 0);
            }
        }

        if (useRoBorgGlow)
        {
            PopulateRoBorgCommandBuffer(registration);
            PopulateBillboardCommandBuffer(registration);
            return;
        }

        commandBuffer.SetRenderTarget(
            BuiltinRenderTextureType.CameraTarget, BuiltinRenderTextureType.Depth);
        SyncScreenMaterial(registration.compositeMaterial);
        registration.compositeMaterial.SetTexture("_MagicMask", registration.maskTexture);
        registration.compositeMaterial.SetVector(
            "_MagicMask_TexelSize",
            new Vector4(1f / registration.width, 1f / registration.height,
                        registration.width, registration.height));

        commandBuffer.SetGlobalFloat("_DepthBias", maskDepthBias);
        commandBuffer.Blit(
            registration.maskTexture,
            BuiltinRenderTextureType.CameraTarget,
            registration.compositeMaterial,
            ScreenShaderPass);

        PopulateBillboardCommandBuffer(registration);
    }

    private void PopulateRoBorgCommandBuffer(CameraRegistration registration)
    {
        CommandBuffer commandBuffer = registration.commandBuffer;
        if (registration.roBorgTransformMaterial == null ||
            registration.roBorgGlowMaterial == null ||
            registration.roBorgBridgeMaterial == null ||
            registration.binaryMaskTexture == null ||
            registration.distortedMaskTexture == null ||
            registration.maskDepthTexture == null ||
            registration.distortedMaskDepthTexture == null ||
            registration.sceneDepthTexture == null ||
            registration.glowTexture == null)
        {
            return;
        }

        EnsureMagicGradientTexture();
        Material bridge = registration.roBorgBridgeMaterial;
        Material glow = registration.roBorgGlowMaterial;
        Material transform = registration.roBorgTransformMaterial;

        bridge.SetTexture("_MagicMask", registration.maskTexture);
        bridge.SetFloat("_UseMainTex", 0f);
        bridge.SetFloat("_MaskThreshold", 0.5f);
        bridge.SetColor("_MagicColor", magicColor);
        bridge.SetColor("_HotColor", hotColor);
        bridge.SetFloat("_BodyOpacity", bodyOpacity);
        bridge.SetFloat("_BodyIntensity", bodyIntensity);
        bridge.SetFloat("_Intensity", intensity);
        bridge.SetFloat("_Alpha", opacity);
        bridge.SetFloat("_DepthBias", maskDepthBias);
        bridge.SetTexture("_GlowTex", registration.glowTexture);

        glow.SetTexture("_MagicGradientTex", magicGradientTexture);
        glow.SetTexture("_MaskDepthBuffer", registration.distortedMaskDepthTexture);
        glow.SetTexture("_SceneDepthBuffer", registration.sceneDepthTexture);
        glow.SetFloat("_UseInnerGradient", 0f);
        transform.SetFloat("_Speed", speed * 12f);
        transform.SetFloat("_Frequency", noiseScale * 10f);
        transform.SetFloat("_Amplitude", screenBreakup * 0.01f);

        bool freezeTime = Shader.GetGlobalFloat("_PonyMagicUsePreview") > 0.5f;
        Vector4 previousTime = Shader.GetGlobalVector("_Time");
        if (freezeTime)
        {
            float previewTime = Shader.GetGlobalFloat("_PonyMagicPreviewTime");
            commandBuffer.SetGlobalVector("_Time", BuildUnityTimeVector(previewTime));
        }

        commandBuffer.Blit(
            registration.maskTexture,
            registration.binaryMaskTexture,
            bridge,
            RoBorgBinaryMaskPass);
        commandBuffer.GenerateMips(registration.binaryMaskTexture);

        commandBuffer.Blit(
            registration.maskTexture,
            registration.maskDepthTexture,
            bridge,
            RoBorgRawDepthPass);

        commandBuffer.Blit(
            registration.binaryMaskTexture,
            registration.distortedMaskTexture,
            transform,
            0);
        commandBuffer.GenerateMips(registration.distortedMaskTexture);
        commandBuffer.Blit(
            registration.maskDepthTexture,
            registration.distortedMaskDepthTexture,
            transform,
            0);

        commandBuffer.Blit(
            registration.maskTexture,
            registration.sceneDepthTexture,
            bridge,
            RoBorgSceneDepthPass);

        commandBuffer.Blit(
            registration.distortedMaskTexture,
            registration.glowTexture,
            glow,
            0);

        commandBuffer.Blit(
            registration.glowTexture,
            BuiltinRenderTextureType.CameraTarget,
            bridge,
            RoBorgCompositePass);

        if (freezeTime)
            commandBuffer.SetGlobalVector("_Time", previousTime);
    }

    private static Vector4 BuildUnityTimeVector(float time)
    {
        return new Vector4(time / 20f, time, time * 2f, time * 3f);
    }

    private void PopulateBillboardCommandBuffer(CameraRegistration registration)
    {
        Camera sourceCamera = registration.camera;
        CommandBuffer commandBuffer = registration.commandBuffer;
        if (sourceCamera == null || commandBuffer == null)
            return;

        commandBuffer.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        commandBuffer.SetViewport(new Rect(0f, 0f, registration.width, registration.height));
        commandBuffer.SetViewProjectionMatrices(
            sourceCamera.worldToCameraMatrix,
            GL.GetGPUProjectionMatrix(sourceCamera.projectionMatrix, true));
        Matrix4x4 billboardViewProjection =
            GL.GetGPUProjectionMatrix(sourceCamera.projectionMatrix, true) *
            sourceCamera.worldToCameraMatrix;
        Matrix4x4 billboardWorldToCamera = sourceCamera.worldToCameraMatrix;
        for (int i = 0; i < billboards.Count; i++)
        {
            Billboard billboard = billboards[i];
            float size = billboardSize * billboard.sizeVariation;
            Vector3 center = screenMeshTransform.TransformPoint(billboard.localCenter);
            Vector3 right = sourceCamera.transform.right * size;
            Vector3 up = sourceCamera.transform.up * size;
            var properties = new MaterialPropertyBlock();
            properties.SetVector("_BillboardCenter", new Vector4(center.x, center.y, center.z, 0f));
            properties.SetVector("_BillboardRight", new Vector4(right.x, right.y, right.z, 0f));
            properties.SetVector("_BillboardUp", new Vector4(up.x, up.y, up.z, 0f));
            properties.SetMatrix("_PonyMagicViewProjection", billboardViewProjection);
            properties.SetMatrix("_PonyMagicWorldToCamera", billboardWorldToCamera);
            properties.SetFloat("_Seed", seed + i * 3.17f);
            commandBuffer.DrawMesh(
                billboardMesh, Matrix4x4.identity, billboardMaterial, 0,
                BillboardPass, properties);
        }
    }

    private static bool IsScreenMeshVisible(Camera sourceCamera, MeshDraw draw)
    {
        if (sourceCamera == null || draw == null || draw.filter == null ||
            draw.renderer == null || draw.mesh == null || draw.transform == null ||
            !draw.filter.gameObject.activeInHierarchy || !draw.renderer.enabled)
        {
            return false;
        }

        int layer = draw.renderer.gameObject.layer;
        return (sourceCamera.cullingMask & (1 << layer)) != 0;
    }

    private void SyncScreenMaterial(Material material)
    {
        if (material == null || screenMaterial == null)
            return;

        material.CopyPropertiesFromMaterial(screenMaterial);
    }

    private bool IsCameraValid(Camera sourceCamera)
    {
        if (sourceCamera == null || !sourceCamera.isActiveAndEnabled ||
            !isActiveAndEnabled || !gameObject.activeInHierarchy ||
            renderMode != RenderMode.ScreenSpace)
        {
            return false;
        }

#if UNITY_EDITOR
        bool isSceneView = sourceCamera.cameraType == CameraType.SceneView;
        bool hasPreviewMask = sourceCamera.cameraType == CameraType.Preview &&
                              sourceCamera.overrideSceneCullingMask != 0;
        if (!isSceneView && !hasPreviewMask && sourceCamera.scene.IsValid() &&
            sourceCamera.scene != gameObject.scene)
        {
            return false;
        }
        if (hasPreviewMask && gameObject.scene.IsValid())
        {
            ulong effectSceneMask =
                UnityEditor.SceneManagement.EditorSceneManager.GetSceneCullingMask(gameObject.scene);
            if ((sourceCamera.overrideSceneCullingMask & effectSceneMask) == 0)
                return false;
        }
#else
        if (sourceCamera.scene.IsValid() && sourceCamera.scene != gameObject.scene)
            return false;
#endif

        if (screenMeshDraws.Length > 0)
        {
            for (int i = 0; i < screenMeshDraws.Length; i++)
            {
                if (IsScreenMeshVisible(sourceCamera, screenMeshDraws[i]))
                    return true;
            }
            return false;
        }

        int targetLayer = targetRenderer != null
            ? targetRenderer.gameObject.layer
            : (targetMeshFilter != null ? targetMeshFilter.gameObject.layer : gameObject.layer);
        if ((sourceCamera.cullingMask & (1 << targetLayer)) == 0)
            return false;
        return true;
    }

    private static void GetCameraSize(Camera sourceCamera, out int width, out int height)
    {
        width = sourceCamera.targetTexture != null
            ? sourceCamera.targetTexture.width
            : sourceCamera.pixelWidth;
        height = sourceCamera.targetTexture != null
            ? sourceCamera.targetTexture.height
            : sourceCamera.pixelHeight;
        width = Mathf.Max(1, width);
        height = Mathf.Max(1, height);
    }

    private void ReleaseCameraRegistration(CameraRegistration registration)
    {
        if (registration == null)
            return;
        ReleaseCameraCommandBuffer(registration);
        ReleaseCameraDepth(registration.camera);
        registration.built = false;
    }

    private void ReleaseCameraCommandBuffer(CameraRegistration registration)
    {
        if (registration == null)
            return;

        if (registration.camera != null && registration.commandBuffer != null)
        {
            registration.camera.RemoveCommandBuffer(
                CameraEvent.AfterForwardAlpha, registration.commandBuffer);
        }
        if (registration.commandBuffer != null)
        {
            registration.commandBuffer.Dispose();
            registration.commandBuffer = null;
        }
        if (registration.maskTexture != null)
        {
            registration.maskTexture.Release();
            if (Application.isPlaying) Destroy(registration.maskTexture);
            else DestroyImmediate(registration.maskTexture);
            registration.maskTexture = null;
        }
        ReleaseRenderTexture(ref registration.binaryMaskTexture);
        ReleaseRenderTexture(ref registration.distortedMaskTexture);
        ReleaseRenderTexture(ref registration.maskDepthTexture);
        ReleaseRenderTexture(ref registration.distortedMaskDepthTexture);
        ReleaseRenderTexture(ref registration.sceneDepthTexture);
        ReleaseRenderTexture(ref registration.glowTexture);
        if (registration.compositeMaterial != null)
        {
            if (Application.isPlaying) Destroy(registration.compositeMaterial);
            else DestroyImmediate(registration.compositeMaterial);
            registration.compositeMaterial = null;
        }
        ReleaseMaterial(ref registration.roBorgTransformMaterial);
        ReleaseMaterial(ref registration.roBorgGlowMaterial);
        ReleaseMaterial(ref registration.roBorgBridgeMaterial);
    }

    private void ReleaseRenderTexture(ref RenderTexture texture)
    {
        if (texture == null)
            return;
        texture.Release();
        if (Application.isPlaying) Destroy(texture);
        else DestroyImmediate(texture);
        texture = null;
    }

    private void ReleaseMaterial(ref Material material)
    {
        if (material == null)
            return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
        material = null;
    }

    private static void AcquireCameraDepth(Camera sourceCamera)
    {
        if (sourceCamera == null)
            return;
        if (depthLeases.TryGetValue(sourceCamera, out CameraDepthLease lease))
        {
            lease.referenceCount++;
            return;
        }

        DepthTextureMode original = sourceCamera.depthTextureMode;
        DepthTextureMode added = DepthTextureMode.Depth & ~original;
        sourceCamera.depthTextureMode = original | added;
        depthLeases.Add(sourceCamera, new CameraDepthLease
        {
            referenceCount = 1,
            addedMode = added
        });
    }

    private static void ReleaseCameraDepth(Camera sourceCamera)
    {
        if (ReferenceEquals(sourceCamera, null) ||
            !depthLeases.TryGetValue(sourceCamera, out CameraDepthLease lease))
        {
            return;
        }
        lease.referenceCount--;
        if (lease.referenceCount > 0)
            return;

        if (sourceCamera != null)
            sourceCamera.depthTextureMode &= ~lease.addedMode;
        depthLeases.Remove(sourceCamera);
    }

    private void HandleCameraPreCull(Camera sourceCamera)
    {
        EnsureScreenSpace();

        if (!isActiveAndEnabled || !gameObject.activeInHierarchy ||
            renderMode != RenderMode.ScreenSpace || intensity <= 0.0001f || opacity <= 0.0001f ||
            !HasValidScreenResources)
        {
            return;
        }

        CameraRegistration registration = FindCameraRegistration(sourceCamera);
        if (!IsCameraValid(sourceCamera))
        {
            if (registration != null && registration.commandBuffer != null)
            {
                registration.commandBuffer.Clear();
                registration.built = false;
            }
            return;
        }

        if (registration == null)
            registration = EnsureCameraRegistration(sourceCamera);
        if (registration == null)
            return;

        GetCameraSize(sourceCamera, out int width, out int height);
        if (!registration.built || width != registration.width ||
            height != registration.height)
        {
            if (!RebuildCameraRegistration(registration))
                return;
        }

        ApplyMaterialProperties();
        PopulateCameraCommandBuffer(registration);
    }

    private static Mesh BuildGemMesh()
    {
        const int segments = 10;
        List<Vector3> vertices = new List<Vector3>(segments * 5 + 2);
        List<Vector3> normals = new List<Vector3>(segments * 5 + 2);
        List<Vector2> uvs = new List<Vector2>(segments * 5 + 2);
        List<int> triangles = new List<int>(segments * 12);

        vertices.Add(new Vector3(0f, 0.72f, 0f));
        normals.Add(Vector3.up);
        uvs.Add(new Vector2(0.5f, 1f));

        for (int ring = 0; ring < 3; ring++)
        {
            float radius = ring == 0 ? 0.52f : ring == 1 ? 0.62f : 0.48f;
            float y = ring == 0 ? 0.18f : ring == 1 ? -0.12f : -0.42f;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i + (ring & 1) * 0.5f) * Mathf.PI * 2f / segments;
                Vector3 point = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                vertices.Add(point);
                normals.Add(point.normalized);
                uvs.Add(new Vector2((float)i / segments, 0.78f - ring * 0.24f));
            }
        }

        vertices.Add(new Vector3(0f, -0.68f, 0f));
        normals.Add(Vector3.down);
        uvs.Add(new Vector2(0.5f, 0f));
        int bottom = vertices.Count - 1;

        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            triangles.Add(0);
            triangles.Add(1 + i);
            triangles.Add(1 + next);
        }

        for (int ring = 0; ring < 2; ring++)
        {
            int a = 1 + ring * segments;
            int b = a + segments;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles.Add(a + i);
                triangles.Add(b + i);
                triangles.Add(a + next);
                triangles.Add(a + next);
                triangles.Add(b + i);
                triangles.Add(b + next);
            }
        }

        int lower = 1 + segments * 2;
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            triangles.Add(lower + i);
            triangles.Add(bottom);
            triangles.Add(lower + next);
        }

        Mesh mesh = new Mesh();
        mesh.name = "PonyMagic_Default_Gem";
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
