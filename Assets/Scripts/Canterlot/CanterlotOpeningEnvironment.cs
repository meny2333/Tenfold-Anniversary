using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;

// Opening-night environment for source frames [1, 421), i.e. [0, 14) seconds.
// The scene owns this component. Every generated object/material is DontSave and
// RestoreBeforeSave() removes all temporary state before a scene save.
public sealed class CanterlotOpeningEnvironment : MonoBehaviour
{
    public const float OpeningEndSeconds = 14.0f;

    public PlayableDirector director;
    public Shader skyShader;
    public Shader surfaceShader;
    public Shader openingPeripheralShader;

    public bool IsExteriorActive { get; private set; }

    enum SurfaceProfile
    {
        Castle = 0,
        Cloud = 1,
        Environment = 2,
        Cliff = 3
    }

    sealed class RendererState
    {
        public Renderer renderer;
        public Material[] materials;
        public SurfaceProfile profile;
    }

    readonly List<RendererState> rendererStates = new List<RendererState>();
    GameObject generatedRoot;
    GameObject skySphere;
    Material skyMaterial;
    readonly List<Material> temporaryMaterials = new List<Material>();
    PostProcessVolume peripheralVolume;
    PostProcessProfile peripheralProfile;
    CanterlotOpeningPeripheral peripheralSettings;
    bool prepared;

    void Awake()
    {
        EnsureSetup();
    }

    void OnEnable()
    {
        Camera.onPreCull += BeforeCameraRender;
        EnsureSetup();
    }

    void OnDisable()
    {
        Camera.onPreCull -= BeforeCameraRender;
        RestoreBeforeSave();
    }

    void OnDestroy()
    {
        Camera.onPreCull -= BeforeCameraRender;
        RestoreBeforeSave();
    }

    void LateUpdate()
    {
        SyncNow();
    }

    void BeforeCameraRender(Camera camera)
    {
        if (camera && camera.cameraType == CameraType.Game &&
            camera.gameObject.scene == gameObject.scene)
            SyncNow();
    }

    bool ResolveFields()
    {
        if (!director)
        {
            var playback = GameObject.Find("Canterlot_Playback");
            if (playback) director = playback.GetComponent<PlayableDirector>();
        }
        if (!skyShader) skyShader = Shader.Find("Hidden/Canterlot/OpeningNightSky");
        if (!surfaceShader) surfaceShader = Shader.Find("Hidden/Canterlot/OpeningCastleSurface");
        if (!openingPeripheralShader)
            openingPeripheralShader = Shader.Find("Hidden/Canterlot/OpeningPeripheralMoon");
        return director && skyShader && surfaceShader;
    }

    void Prepare()
    {
        if (prepared || !ResolveFields()) return;
        CaptureRenderers();
        CreateSkySphere();
        prepared = true;
    }

    public void EnsureSetup()
    {
        if (!ResolveFields()) return;
        if (!prepared) Prepare();
        SyncNow();
    }

    public void SyncNow()
    {
        if (!isActiveAndEnabled || !ResolveFields())
        {
            RestoreVisuals();
            return;
        }
        if (!prepared) Prepare();
        bool shouldApply = prepared && director &&
                           director.time >= 0d && director.time < OpeningEndSeconds;
        if (shouldApply) ApplyVisuals();
        else RestoreVisuals();
    }

    // Public save boundary for editor builders. Restores original sharedMaterials,
    // destroys every DontSave object/material, and leaves the scene reference-clean.
    public void RestoreBeforeSave()
    {
        RestoreVisuals();
        if (skySphere)
        {
            DestroyNow(skySphere);
            skySphere = null;
        }
        if (generatedRoot)
        {
            DestroyNow(generatedRoot);
            generatedRoot = null;
        }
        if (skyMaterial)
        {
            DestroyNow(skyMaterial);
            skyMaterial = null;
        }
        foreach (var material in temporaryMaterials)
            if (material) DestroyNow(material);
        temporaryMaterials.Clear();
        rendererStates.Clear();
        DestroyPeripheralEffect();
        prepared = false;
    }

    void ApplyVisuals()
    {
        if (IsExteriorActive) return;
        foreach (var state in rendererStates)
        {
            if (!state.renderer) continue;
            var replaced = new Material[state.materials.Length];
            for (int i = 0; i < replaced.Length; i++)
                replaced[i] = CreateSurfaceMaterial(state.materials[i],
                    state.profile);
            state.renderer.sharedMaterials = replaced;
        }
        if (skySphere) skySphere.SetActive(true);
        SetPeripheralActive(true);
        IsExteriorActive = true;
    }

    void RestoreVisuals()
    {
        SetPeripheralActive(false);
        if (!IsExteriorActive && temporaryMaterials.Count == 0)
        {
            if (skySphere) skySphere.SetActive(false);
            return;
        }
        foreach (var state in rendererStates)
        {
            if (!state.renderer) continue;
            state.renderer.sharedMaterials = state.materials;
        }
        foreach (var material in temporaryMaterials)
            if (material) DestroyNow(material);
        temporaryMaterials.Clear();
        if (skySphere) skySphere.SetActive(false);
        IsExteriorActive = false;
    }

    void SetPeripheralActive(bool active)
    {
        if (!active)
        {
            if (peripheralSettings)
                peripheralSettings.intensity.Override(0f);
            if (peripheralVolume) peripheralVolume.weight = 0f;
            if (peripheralVolume) peripheralVolume.enabled = false;
            return;
        }
        EnsurePeripheralEffect();
        if (!peripheralVolume) return;
        if (peripheralSettings)
            peripheralSettings.intensity.Override(1f);
        peripheralVolume.enabled = true;
        peripheralVolume.weight = 1f;
    }

    void EnsurePeripheralEffect()
    {
        if (peripheralVolume || !openingPeripheralShader) return;
        var camera = FindOpeningCamera();
        var postProcessLayer = camera
            ? camera.GetComponent<PostProcessLayer>()
            : null;
        if (!camera || !postProcessLayer)
        {
            Debug.LogWarning(
                "CanterlotOpeningEnvironment: active camera has no PostProcessLayer; " +
                "peripheral opening effect was not created.", this);
            return;
        }

        int volumeLayer = ResolveVolumeLayer(postProcessLayer, camera);
        if (volumeLayer < 0)
        {
            Debug.LogWarning(
                "CanterlotOpeningEnvironment: PostProcessLayer.volumeLayer is empty; " +
                "the opening peripheral volume was not created.", this);
            return;
        }

        var volumeObject = new GameObject("Canterlot_OpeningPeripheralVolume");
        volumeObject.hideFlags = HideFlags.DontSave;
        volumeObject.layer = volumeLayer;
        if (volumeObject.scene != gameObject.scene)
            SceneManager.MoveGameObjectToScene(volumeObject, gameObject.scene);

        peripheralVolume = volumeObject.AddComponent<PostProcessVolume>();
        peripheralVolume.isGlobal = true;
        peripheralVolume.priority = 1000f;
        peripheralVolume.weight = 0f;

        peripheralProfile = ScriptableObject.CreateInstance<PostProcessProfile>();
        peripheralProfile.name = "Canterlot_OpeningPeripheralProfile";
        peripheralProfile.hideFlags = HideFlags.DontSave;
        peripheralSettings =
            peripheralProfile.AddSettings<CanterlotOpeningPeripheral>();
        peripheralSettings.enabled.Override(true);
        peripheralSettings.shader.Override(openingPeripheralShader);
        peripheralSettings.intensity.Override(1f);
        peripheralSettings.moonRim.Override(0.52f);
        peripheralSettings.debugMode.Override(0f);
        peripheralSettings.cameraInstanceId.Override(camera.GetInstanceID());
        peripheralSettings.cameraSceneHandle.Override(
            camera.gameObject.scene.handle);
        peripheralVolume.profile = peripheralProfile;
    }

    int ResolveVolumeLayer(PostProcessLayer postProcessLayer, Camera camera)
    {
        int cameraLayer = camera.gameObject.layer;
        int mask = postProcessLayer.volumeLayer.value;
        if ((mask & (1 << cameraLayer)) != 0) return cameraLayer;

        for (int i = 0; i < 32; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            Debug.LogWarning(
                "CanterlotOpeningEnvironment: camera layer " + cameraLayer +
                " is excluded by PostProcessLayer.volumeLayer; using layer " + i +
                " for the opening peripheral volume.", this);
            return i;
        }

        Debug.LogWarning(
            "CanterlotOpeningEnvironment: PostProcessLayer.volumeLayer was empty; " +
            "the opening peripheral volume cannot be scoped.", this);
        return -1;
    }

    void DestroyPeripheralEffect()
    {
        if (peripheralVolume)
        {
            peripheralVolume.weight = 0f;
            DestroyNow(peripheralVolume.gameObject);
        }
        peripheralVolume = null;
        if (peripheralSettings)
        {
            DestroyNow(peripheralSettings);
            peripheralSettings = null;
        }
        if (peripheralProfile)
        {
            DestroyNow(peripheralProfile);
            peripheralProfile = null;
        }
    }

    void CaptureRenderers()
    {
        rendererStates.Clear();
        CaptureRenderer("tripo_7bc14331_7e24_48ba_a2ab_a86c679bc484", SurfaceProfile.Environment);
        CaptureRenderer("CHECK_castle_gpt", SurfaceProfile.Castle);
        CaptureRenderer("node_0", SurfaceProfile.Cliff);
        CaptureRenderer("NightCloud_L1", SurfaceProfile.Cloud);
        CaptureRenderer("NightCloud_L2", SurfaceProfile.Cloud);
        CaptureRenderer("NightCloud_Near", SurfaceProfile.Cloud);
        CaptureRightReplacementRenderers();
    }

    // Right-half replacement roots installed by CanterlotRightMainInstaller.
    // They replace old right castle/background geometry, so they take the same
    // environment surface profile as the old tripo renderer they replace.
    void CaptureRightReplacementRenderers()
    {
        if (!gameObject.scene.IsValid()) return;
        var seen = new HashSet<int>();
        foreach (var state in rendererStates)
            if (state.renderer) seen.Add(state.renderer.GetInstanceID());
        foreach (var rootName in new[]
                 {
                     "CanterlotRightReplacementRoot",
                     "CanterlotRightSeamBridge"
                 })
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!string.Equals(candidate.name, rootName,
                            System.StringComparison.Ordinal))
                        continue;
                    foreach (var renderer in
                             candidate.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!renderer) continue;
                        if (!seen.Add(renderer.GetInstanceID())) continue;
                        rendererStates.Add(new RendererState
                        {
                            renderer = renderer,
                            materials = renderer.sharedMaterials,
                            profile = SurfaceProfile.Environment
                        });
                    }
                }
            }
        }
    }

    void CaptureRenderer(string objectName, SurfaceProfile profile)
    {
        var renderer = FindUniqueRenderer(objectName);
        if (!renderer)
        {
            Debug.LogWarning("CanterlotOpeningEnvironment: missing renderer '" + objectName + "'.", this);
            return;
        }
        rendererStates.Add(new RendererState
        {
            renderer = renderer,
            materials = renderer.sharedMaterials,
            profile = profile
        });
    }

    Renderer FindUniqueRenderer(string objectName)
    {
        if (!gameObject.scene.IsValid()) return null;
        Renderer match = null;
        int matchCount = 0;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (!string.Equals(candidate.name, objectName, System.StringComparison.Ordinal))
                    continue;
                var renderer = candidate.GetComponent<Renderer>();
                if (!renderer) continue;
                match = renderer;
                matchCount++;
            }
        }
        if (matchCount == 1) return match;
        if (matchCount > 1)
            Debug.LogError("CanterlotOpeningEnvironment: renderer name '" + objectName +
                           "' is not unique in the scene; refusing to replace it.", this);
        return null;
    }

    void CreateSkySphere()
    {
        generatedRoot = new GameObject("Canterlot_OpeningGenerated");
        generatedRoot.hideFlags = HideFlags.DontSave;
        skySphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        skySphere.name = "Opening_NightSkySphere";
        skySphere.hideFlags = HideFlags.DontSave;
        skySphere.transform.SetParent(generatedRoot.transform, false);
        var collider = skySphere.GetComponent<Collider>();
        if (collider) DestroyNow(collider);

        var camera = FindOpeningCamera();
        Vector3 center = camera ? camera.transform.position : Vector3.zero;
        float far = camera ? camera.farClipPlane : 5000f;
        float radius = Mathf.Clamp(far * 0.4f, 100f, 2000f);
        skySphere.transform.position = center;
        skySphere.transform.rotation = Quaternion.identity;
        skySphere.transform.localScale = Vector3.one * (radius * 2f);

        skyMaterial = new Material(skyShader);
        skyMaterial.name = "Opening_NightSky_Temp";
        skyMaterial.hideFlags = HideFlags.DontSave;
        skyMaterial.SetVector("_WorldCenter", center);
        skyMaterial.SetFloat("_Radius", radius);
        var renderer = skySphere.GetComponent<Renderer>();
        renderer.sharedMaterial = skyMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        skySphere.SetActive(false);
    }

    Material CreateSurfaceMaterial(Material source, SurfaceProfile profile)
    {
        var material = new Material(surfaceShader);
        material.name = "Opening_" + profile + "_Temp_" + temporaryMaterials.Count;
        material.hideFlags = HideFlags.DontSave;
        if (source)
        {
            if (source.HasProperty("_MainTex") && source.GetTexture("_MainTex"))
                material.SetTexture("_MainTex", source.GetTexture("_MainTex"));
            if (source.HasProperty("_MainTex"))
            {
                material.SetTextureScale("_MainTex", source.GetTextureScale("_MainTex"));
                material.SetTextureOffset("_MainTex", source.GetTextureOffset("_MainTex"));
            }
            if (source.HasProperty("_Color"))
                material.SetColor("_Color", source.GetColor("_Color"));
            // Recovered original ground albedo (right-castle ground mesh only):
            // copy the ground texture with its Tiling/Offset plus the UV channel
            // marker so OpeningCastleSurface blends it over UV3. Materials
            // without a ground binding keep _GroundEnabled at its default 0.
            if (source.HasProperty("_GroundTex") && source.GetTexture("_GroundTex"))
            {
                material.SetTexture("_GroundTex", source.GetTexture("_GroundTex"));
                material.SetTextureScale("_GroundTex",
                    source.GetTextureScale("_GroundTex"));
                material.SetTextureOffset("_GroundTex",
                    source.GetTextureOffset("_GroundTex"));
                material.SetFloat("_GroundEnabled",
                    source.HasProperty("_GroundEnabled")
                        ? source.GetFloat("_GroundEnabled") : 0f);
                material.SetFloat("_GroundUVChannel",
                    source.HasProperty("_GroundUVChannel")
                        ? source.GetFloat("_GroundUVChannel") : 3f);
            }
        }
        material.SetFloat("_SurfaceMode", (float)profile);
        var camera = FindOpeningCamera();
        Vector3 moonDirection = camera
            ? camera.transform.TransformDirection(
                new Vector3(-0.42f, 0.62f, 0.66f))
            : new Vector3(-0.42f, 0.62f, 0.66f);
        material.SetVector("_MoonDirection", moonDirection);
        material.SetFloat("_MoonRimPower", 4f);
        switch (profile)
        {
            case SurfaceProfile.Castle:
                material.SetColor("_Tint", new Color(.23f, .30f, .54f, 1f));
                material.SetColor("_RimColor", new Color(.10f, .26f, .52f, 1f));
                material.SetColor("_WarmColor", new Color(.50f, .34f, .10f, 1f));
                material.SetFloat("_RimStrength", .12f);
                material.SetFloat("_WarmStrength", .055f);
                material.SetFloat("_Ambient", .24f);
                material.SetColor("_MoonRimColor",
                    new Color(.11f, .42f, .60f, 1f));
                material.SetFloat("_MoonRimStrength", .30f);
                material.SetFloat("_MoonTopBias", .24f);
                break;
            case SurfaceProfile.Cliff:
                material.SetColor("_Tint", new Color(.10f, .11f, .15f, 1f));
                material.SetColor("_RimColor", new Color(.04f, .18f, .25f, 1f));
                material.SetFloat("_RimStrength", .14f);
                material.SetFloat("_WarmStrength", .0f);
                material.SetFloat("_Ambient", .18f);
                material.SetColor("_MoonRimColor",
                    new Color(.04f, .16f, .23f, 1f));
                material.SetFloat("_MoonRimStrength", .06f);
                material.SetFloat("_MoonTopBias", .08f);
                break;
            case SurfaceProfile.Cloud:
                material.SetColor("_Tint", new Color(.025f, .055f, .11f, 1f));
                material.SetColor("_RimColor", new Color(.04f, .16f, .24f, 1f));
                material.SetFloat("_RimStrength", .16f);
                material.SetFloat("_Ambient", .08f);
                material.SetColor("_MoonRimColor",
                    new Color(.11f, .47f, .64f, 1f));
                material.SetFloat("_MoonRimStrength", .40f);
                material.SetFloat("_MoonTopBias", .10f);
                break;
            default:
                material.SetColor("_Tint", new Color(.10f, .13f, .24f, 1f));
                material.SetColor("_RimColor", new Color(.04f, .20f, .30f, 1f));
                material.SetFloat("_RimStrength", .16f);
                material.SetFloat("_WarmStrength", .0f);
                material.SetFloat("_Ambient", .18f);
                material.SetColor("_MoonRimColor",
                    new Color(.10f, .46f, .62f, 1f));
                material.SetFloat("_MoonRimStrength", .36f);
                material.SetFloat("_MoonTopBias", .10f);
                break;
        }
        float sourceAlpha = source && source.HasProperty("_Color")
            ? source.GetColor("_Color").a : 1f;
        material.SetFloat("_Opacity", sourceAlpha);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
        material.SetFloat("_ZWrite", 1f);
        material.renderQueue = source ? source.renderQueue : 2000;
        temporaryMaterials.Add(material);
        return material;
    }

    Camera FindOpeningCamera()
    {
        var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var camera in cameras)
        {
            if (!IsOpeningCamera(camera)) continue;
            if (camera.CompareTag("MainCamera")) return camera;
        }
        foreach (var camera in cameras)
            if (IsOpeningCamera(camera)) return camera;
        return null;
    }

    bool IsOpeningCamera(Camera camera)
    {
        return camera &&
               camera.isActiveAndEnabled &&
               camera.cameraType == CameraType.Game &&
               camera.gameObject.scene == gameObject.scene;
    }

    static void DestroyNow(Object target)
    {
        if (!target) return;
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
