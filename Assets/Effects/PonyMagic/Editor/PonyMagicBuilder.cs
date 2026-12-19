using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PonyMagicBuilder
{
    private const string Root = "Assets/Effects/PonyMagic";
    private const string ShaderPath = Root + "/Shaders/PonyMagicEdgeTurbulence.shader";
    private const string ScreenShaderPath = Root + "/Shaders/PonyMagicScreenEdge.shader";
    private const string BillboardShaderPath = Root + "/Shaders/PonyMagicBillboard.shader";
    private const string RoBorgTransformShaderPath =
        "Assets/RoBorg/MlpMagic/Shaders/Transform.shader";
    private const string RoBorgGlowShaderPath =
        "Assets/RoBorg/MlpMagic/Shaders/Glow.shader";
    private const string RoBorgGlowCompatShaderPath =
        Root + "/Shaders/PonyMagicRoBorgGlowCompat.shader";
    private const string RoBorgBridgeShaderPath =
        Root + "/Shaders/PonyMagicRoBorgBridge.shader";
    private const string MaterialPath = Root + "/Materials/M_PonyMagic_EdgeTurbulence.mat";
    private const string ScreenMaterialPath = Root + "/Materials/M_PonyMagic_ScreenEdge.mat";
    private const string BillboardMaterialPath = Root + "/Materials/M_PonyMagic_Billboard.mat";
    private const string PedestalMaterialPath = Root + "/Materials/M_PonyMagic_Pedestal.mat";
    private const string PrefabPath = Root + "/Prefabs/PonyMagicEdge.prefab";
    private const string ScenePath = Root + "/Demo/PonyMagicEdgeDemo.unity";
    private const int EvidenceLayer = 31;

    public static void BuildFromBridge(string output)
    {
        Directory.CreateDirectory(output);
        var report = new PonyMagicBuildReport
        {
            output = output,
            started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            unity = Application.unityVersion,
            renderPipeline = GraphicsSettings.currentRenderPipeline == null
                ? "Built-in"
                : GraphicsSettings.currentRenderPipeline.GetType().FullName,
            colorSpace = QualitySettings.activeColorSpace.ToString()
        };

        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Refusing build while Play mode is active or changing.");

            Scene original = EditorSceneManager.GetActiveScene();
            string originalPath = original.path;
            bool originalDirty = original.isDirty;
            RenderSettingsSnapshot renderSettings = RenderSettingsSnapshot.Capture();
            report.activeSceneBefore = originalPath;
            report.activeSceneDirtyBefore = originalDirty;

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException("Shader asset not imported: " + ShaderPath);
            if (shader.name != PonyMagicEdgeEffect.ShaderName)
                throw new InvalidOperationException("Unexpected shader name: " + shader.name);

            Shader screenShader = AssetDatabase.LoadAssetAtPath<Shader>(ScreenShaderPath);
            if (screenShader == null)
                throw new InvalidOperationException("Shader asset not imported: " + ScreenShaderPath);
            if (screenShader.name != PonyMagicEdgeEffect.ScreenShaderName)
                throw new InvalidOperationException("Unexpected shader name: " + screenShader.name);

            Shader billboardShader = AssetDatabase.LoadAssetAtPath<Shader>(BillboardShaderPath);
            if (billboardShader == null)
                throw new InvalidOperationException("Shader asset not imported: " + BillboardShaderPath);
            if (billboardShader.name != PonyMagicEdgeEffect.BillboardShaderName)
                throw new InvalidOperationException("Unexpected shader name: " + billboardShader.name);

            Shader roBorgTransformShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgTransformShaderPath);
            if (roBorgTransformShader == null)
                throw new InvalidOperationException(
                    "Shader asset not imported: " + RoBorgTransformShaderPath);
            if (roBorgTransformShader.name != PonyMagicEdgeEffect.RoBorgTransformShaderName)
                throw new InvalidOperationException(
                    "Unexpected RoBorg Transform shader name: " + roBorgTransformShader.name);

            Shader roBorgGlowShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgGlowCompatShaderPath);
            if (roBorgGlowShader == null)
                throw new InvalidOperationException(
                    "Shader asset not imported: " + RoBorgGlowCompatShaderPath);
            if (roBorgGlowShader.name != PonyMagicEdgeEffect.RoBorgGlowCompatShaderName)
                throw new InvalidOperationException(
                    "Unexpected RoBorg Glow shader name: " + roBorgGlowShader.name);

            Shader roBorgBridgeShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgBridgeShaderPath);
            if (roBorgBridgeShader == null)
                throw new InvalidOperationException(
                    "Shader asset not imported: " + RoBorgBridgeShaderPath);
            if (roBorgBridgeShader.name != PonyMagicEdgeEffect.RoBorgBridgeShaderName)
                throw new InvalidOperationException(
                    "Unexpected RoBorg bridge shader name: " + roBorgBridgeShader.name);

            Material material = CreateOrUpdateMaterial(shader);
            Material screenMaterial = CreateOrUpdateScreenMaterial(screenShader);
            Material billboardMaterial = CreateOrUpdateBillboardMaterial(billboardShader);
            GameObject prefab = CreateOrUpdatePrefab(material, screenShader, screenMaterial,
                billboardShader, billboardMaterial, roBorgTransformShader, roBorgGlowShader,
                roBorgBridgeShader);
            report.prefabPath = PrefabPath;
            report.prefabGuid = AssetDatabase.AssetPathToGUID(PrefabPath);
            report.materialPath = MaterialPath;
            report.materialGuid = AssetDatabase.AssetPathToGUID(MaterialPath);
            report.screenMaterialPath = ScreenMaterialPath;
            report.screenMaterialGuid = AssetDatabase.AssetPathToGUID(ScreenMaterialPath);
            report.billboardMaterialPath = BillboardMaterialPath;
            report.billboardMaterialGuid = AssetDatabase.AssetPathToGUID(BillboardMaterialPath);
            report.roBorgTransformShaderPath = RoBorgTransformShaderPath;
            report.roBorgTransformShaderGuid =
                AssetDatabase.AssetPathToGUID(RoBorgTransformShaderPath);
            report.roBorgGlowShaderPath = RoBorgGlowCompatShaderPath;
            report.roBorgGlowShaderGuid =
                AssetDatabase.AssetPathToGUID(RoBorgGlowCompatShaderPath);
            report.roBorgGlowCompatShaderPath = RoBorgGlowCompatShaderPath;
            report.roBorgGlowCompatShaderGuid =
                AssetDatabase.AssetPathToGUID(RoBorgGlowCompatShaderPath);
            report.roBorgGlowCompatShaderName =
                PonyMagicEdgeEffect.RoBorgGlowCompatShaderName;
            report.vendorRoBorgGlowShaderPath = RoBorgGlowShaderPath;
            report.vendorRoBorgGlowShaderGuid =
                AssetDatabase.AssetPathToGUID(RoBorgGlowShaderPath);
            report.roBorgBridgeShaderPath = RoBorgBridgeShaderPath;
            report.roBorgBridgeShaderGuid =
                AssetDatabase.AssetPathToGUID(RoBorgBridgeShaderPath);

            CreateOrUpdateDemoScene(prefab);
            report.scenePath = ScenePath;
            report.sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            AssetDatabase.SaveAssetIfDirty(material);
            AssetDatabase.SaveAssetIfDirty(screenMaterial);
            AssetDatabase.SaveAssetIfDirty(billboardMaterial);
            Material pedestal = AssetDatabase.LoadAssetAtPath<Material>(PedestalMaterialPath);
            if (pedestal != null) AssetDatabase.SaveAssetIfDirty(pedestal);
            GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (savedPrefab != null) AssetDatabase.SaveAssetIfDirty(savedPrefab);

            renderSettings.Restore();

            report.runtime = ValidatePrefab(prefab);
            report.visual = RenderEvidence(output, prefab);
            RestoreActiveScene(originalPath, originalDirty);
            report.protectedFiles = ProtectedManifest();
            report.activeSceneAfter = EditorSceneManager.GetActiveScene().path;
            report.activeSceneDirtyAfter = EditorSceneManager.GetActiveScene().isDirty;
            report.pass = report.runtime.pass && report.visual.pass &&
                          report.activeSceneAfter == originalPath &&
                          report.activeSceneDirtyAfter == originalDirty &&
                          File.Exists(PrefabPath) && File.Exists(ScenePath) &&
                          File.Exists(MaterialPath) && File.Exists(ScreenMaterialPath) &&
                          File.Exists(BillboardMaterialPath) &&
                          File.Exists(RoBorgTransformShaderPath) &&
                          File.Exists(RoBorgGlowCompatShaderPath) &&
                          File.Exists(RoBorgGlowShaderPath) &&
                          File.Exists(RoBorgBridgeShaderPath);
        }
        catch (Exception exception)
        {
            report.pass = false;
            report.error = exception.ToString();
            Debug.LogException(exception);
            RenderSettingsSnapshot.TryEmergencyRestore();
        }
        finally
        {
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            File.WriteAllText(Path.Combine(output, "report.json"), JsonUtility.ToJson(report, true));
            Debug.Log("[PonyMagicBuilder] " + (report.pass ? "PASS" : "FAIL") +
                      " report=" + Path.Combine(output, "report.json"));
        }
    }

    private static Material CreateOrUpdateMaterial(Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_PonyMagic_EdgeTurbulence" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_MagicColor", new Color(0.92f, 0.20f, 1.0f, 1f));
        material.SetColor("_HotColor", new Color(1.0f, 0.68f, 0.95f, 1f));
        material.SetFloat("_Intensity", 2.8f);
        material.SetFloat("_EdgeWidth", 0.34f);
        material.SetFloat("_NoiseScale", 3.6f);
        material.SetFloat("_Speed", 1.25f);
        material.SetFloat("_Breakup", 0.46f);
        material.SetFloat("_FilamentWidth", 0.055f);
        material.SetFloat("_Spill", 0.24f);
        material.SetFloat("_Seed", 0.37f);
        material.SetFloat("_Alpha", 1f);
        material.SetVector("_BoundsCenter", Vector3.zero);
        material.SetVector("_BoundsSize", new Vector3(1.24f, 1.4f, 1.24f));
        Shader.SetGlobalFloat("_PonyMagicUsePreview", 0f);
        Shader.SetGlobalFloat("_PonyMagicPreviewTime", -1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateOrUpdateScreenMaterial(Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ScreenMaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_PonyMagic_ScreenEdge" };
            AssetDatabase.CreateAsset(material, ScreenMaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_MagicColor", new Color(0.92f, 0.20f, 1.0f, 1f));
        material.SetColor("_HotColor", new Color(1.0f, 0.68f, 0.95f, 1f));
        material.SetFloat("_Intensity", 2.8f);
        material.SetFloat("_EdgeWidth", 0.035f);
        material.SetFloat("_EdgeSoftness", 0.018f);
        material.SetFloat("_NoiseScale", 7f);
        material.SetFloat("_Speed", 1.25f);
        material.SetFloat("_Breakup", 0.52f);
        material.SetFloat("_FilamentWidth", 0.055f);
        material.SetFloat("_Spill", 0.28f);
        material.SetFloat("_Seed", 0.37f);
        material.SetFloat("_Alpha", 1f);
        material.SetFloat("_DepthBias", 0.0005f);
        material.SetFloat("_BodyOpacity", 0.28f);
        material.SetFloat("_BodyIntensity", 0.35f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateOrUpdateBillboardMaterial(Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(BillboardMaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_PonyMagic_Billboard" };
            AssetDatabase.CreateAsset(material, BillboardMaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_MagicColor", new Color(0.92f, 0.20f, 1.0f, 1f));
        material.SetColor("_HotColor", new Color(1.0f, 0.68f, 0.95f, 1f));
        material.SetFloat("_Intensity", 2.8f);
        material.SetFloat("_Seed", 0.37f);
        material.SetFloat("_Alpha", 1f);
        material.SetFloat("_Speed", 1.25f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateOrUpdatePrefab(Material material, Shader screenShader,
        Material screenMaterial, Shader billboardShader, Material billboardMaterial,
        Shader roBorgTransformShader, Shader roBorgGlowShader, Shader roBorgBridgeShader)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            PonyMagicEdgeEffect[] oldEffects = existing.GetComponentsInChildren<PonyMagicEdgeEffect>(true);
            for (int i = 0; i < oldEffects.Length; i++)
            {
                DestroyGeneratedChildren(oldEffects[i].transform);
            }
        }

        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = new GameObject("PonyMagicEdge");
            SceneManager.MoveGameObjectToScene(root, preview);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            GameObject anchor = new GameObject("Magic_Silhouette");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = Vector3.zero;
            anchor.transform.localScale = Vector3.one * 1.25f;

            PonyMagicEdgeEffect effect = anchor.AddComponent<PonyMagicEdgeEffect>();
            ConfigureSerialized(effect, new Color(0.92f, 0.20f, 1f, 1f),
                new Color(1f, 0.68f, 0.95f, 1f), 2.8f, 0.34f, 1.25f, 3.6f, 0.37f);
            SetPersistentAssets(effect, material, material.shader, screenShader, screenMaterial,
                billboardShader, billboardMaterial, roBorgTransformShader, roBorgGlowShader,
                roBorgBridgeShader);
            effect.Rebuild();

            GameObject created = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (created == null)
                throw new InvalidOperationException("SaveAsPrefabAsset returned null.");
            EditorUtility.SetDirty(created);
            return created;
        }
        finally
        {
            if (root != null) Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void CreateOrUpdateDemoScene(GameObject prefab)
    {
        Scene previousActive = EditorSceneManager.GetActiveScene();
        bool hadPrevious = previousActive.IsValid() && previousActive.isLoaded;
        bool unloadLoadedDemo = hadPrevious &&
            string.Equals(previousActive.path, ScenePath, StringComparison.Ordinal);
        if (unloadLoadedDemo && previousActive.isDirty)
            throw new InvalidOperationException(
                "Refusing to overwrite a dirty loaded demo scene: " + ScenePath);
        RenderSettingsSnapshot snapshot = RenderSettingsSnapshot.Capture();
        Scene demo = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        bool demoSaved = false;
        try
        {
            EditorSceneManager.SetActiveScene(demo);
            if (unloadLoadedDemo &&
                !EditorSceneManager.CloseScene(previousActive, true))
                throw new InvalidOperationException(
                    "Failed to temporarily unload loaded demo scene: " + ScenePath);
            GameObject environment = new GameObject("PonyMagic_Demo_Environment");
            SceneManager.MoveGameObjectToScene(environment, demo);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.055f, 0.025f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.fogColor = new Color(0.018f, 0.008f, 0.035f);
            RenderSettings.reflectionIntensity = 0.2f;

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            SceneManager.MoveGameObjectToScene(cameraObject, demo);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.006f, 0.026f);
            camera.allowHDR = true;
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            cameraObject.transform.position = new Vector3(0f, 1.7f, -7.1f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.25f, 0f));

            GameObject lightObject = new GameObject("Directional Light");
            SceneManager.MoveGameObjectToScene(lightObject, demo);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.82f, 0.95f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -34f, 0f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Pedestal";
            SceneManager.MoveGameObjectToScene(floor, demo);
            floor.transform.position = new Vector3(0f, -1.22f, 0f);
            floor.transform.localScale = new Vector3(2.7f, 0.11f, 2.7f);
            Material floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(PedestalMaterialPath);
            if (floorMaterial == null)
            {
                floorMaterial = new Material(Shader.Find("Standard")) { name = "M_PonyMagic_Pedestal" };
                AssetDatabase.CreateAsset(floorMaterial, PedestalMaterialPath);
            }
            floorMaterial.color = new Color(0.035f, 0.018f, 0.055f);
            EditorUtility.SetDirty(floorMaterial);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(prefab, demo);
            hero.name = "01_Hero_Purple_Pink";
            hero.transform.position = new Vector3(0f, 0.9f, 0f);
            hero.transform.localScale = Vector3.one * 1.55f;
            hero.AddComponent<PonyMagicDemoOrbit>();
            PonyMagicEdgeEffect heroEffect = hero.GetComponentInChildren<PonyMagicEdgeEffect>();
            if (heroEffect != null)
            {
                ConfigureSerialized(heroEffect, new Color(0.84f, 0.10f, 1f, 1f),
                    new Color(1f, 0.70f, 0.94f, 1f), 3.2f, 0.36f, 1.25f, 3.8f, 0.21f);
                heroEffect.Rebuild();
            }

            GameObject blue = (GameObject)PrefabUtility.InstantiatePrefab(prefab, demo);
            blue.name = "02_Blue_Sample";
            blue.transform.position = new Vector3(-2.3f, 0.2f, 0.55f);
            blue.transform.localScale = new Vector3(0.52f, 0.48f, 0.52f);
            PonyMagicEdgeEffect blueEffect = blue.GetComponentInChildren<PonyMagicEdgeEffect>();
            ConfigureSerialized(blueEffect, new Color(0.10f, 0.62f, 1f, 1f),
                new Color(0.64f, 0.96f, 1f, 1f), 2.5f, 0.30f, 1.65f, 4.7f, 1.17f);
            BindTargetMesh(blueEffect, "Target_Capsule", "Capsule.fbx",
                Quaternion.Euler(18f, 28f, 12f));

            GameObject gold = (GameObject)PrefabUtility.InstantiatePrefab(prefab, demo);
            gold.name = "03_Gold_Sample";
            gold.transform.position = new Vector3(2.35f, 0.35f, 0.35f);
            gold.transform.localScale = new Vector3(0.92f, 0.74f, 0.92f);
            PonyMagicEdgeEffect goldEffect = gold.GetComponentInChildren<PonyMagicEdgeEffect>();
            ConfigureSerialized(goldEffect, new Color(1f, 0.38f, 0.04f, 1f),
                new Color(1f, 0.94f, 0.48f, 1f), 2.6f, 0.31f, 1.0f, 3.1f, 2.43f);
            BindTargetMesh(goldEffect, "Target_Sphere", "Sphere.fbx",
                Quaternion.Euler(-12f, 16f, 24f));

            GameObject cube = (GameObject)PrefabUtility.InstantiatePrefab(prefab, demo);
            cube.name = "04_Cube_Sample";
            cube.transform.position = new Vector3(0.6f, 3.05f, 0f);
            cube.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            PonyMagicEdgeEffect cubeEffect = cube.GetComponentInChildren<PonyMagicEdgeEffect>();
            ConfigureSerialized(cubeEffect, new Color(0.16f, 1f, 0.62f, 1f),
                new Color(0.82f, 1f, 0.94f, 1f), 2.8f, 0.30f, 1.4f, 4.2f, 3.71f);
            BindTargetMesh(cubeEffect, "Target_Cube", "Cube.fbx",
                Quaternion.Euler(18f, 32f, 14f));
            MeshRenderer cubeTargetRenderer = cube.transform
                .Find("Magic_Silhouette/Target_Cube")
                .GetComponent<MeshRenderer>();
            if (cubeTargetRenderer == null)
                throw new InvalidOperationException("Cube target renderer missing.");
            cubeTargetRenderer.sharedMaterial = floorMaterial;
            cubeTargetRenderer.enabled = true;

            EditorSceneManager.MarkSceneDirty(demo);
            if (!EditorSceneManager.SaveScene(demo, ScenePath))
                throw new InvalidOperationException("Failed to save demo scene: " + ScenePath);
            demoSaved = true;
        }
        finally
        {
            if (unloadLoadedDemo && demoSaved)
            {
                // The rebuilt demo is already active and clean for render evidence.
            }
            else if (unloadLoadedDemo)
            {
                Scene fallback = EditorSceneManager.NewScene(
                    NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SetActiveScene(fallback);
                if (demo.IsValid() && demo.isLoaded)
                    EditorSceneManager.CloseScene(demo, true);
                Scene reopened = EditorSceneManager.OpenScene(
                    ScenePath, OpenSceneMode.Additive);
                EditorSceneManager.SetActiveScene(reopened);
                EditorSceneManager.CloseScene(fallback, true);
            }
            else
            {
                if (demo.IsValid() && demo.isLoaded)
                    EditorSceneManager.CloseScene(demo, true);
                if (hadPrevious && previousActive.IsValid() && previousActive.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActive);
            }
            snapshot.Restore();
        }
    }

    private static PonyMagicRuntimeResult ValidatePrefab(GameObject prefab)
    {
        var result = new PonyMagicRuntimeResult();
        var checks = new List<string>();
        var temp = new List<Object>();
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            temp.Add(a);
            temp.Add(b);
            PonyMagicEdgeEffect ea = a.GetComponentInChildren<PonyMagicEdgeEffect>();
            PonyMagicEdgeEffect eb = b.GetComponentInChildren<PonyMagicEdgeEffect>();
            if (ea == null || eb == null)
                throw new InvalidOperationException("Prefab instances are missing PonyMagicEdgeEffect.");

            Mesh cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (cubeMesh == null)
                throw new InvalidOperationException("Built-in Cube mesh unavailable.");

            Shader sourceShader = Shader.Find("Unlit/Color");
            if (sourceShader == null)
                sourceShader = Shader.Find("Standard");
            if (sourceShader == null)
                throw new InvalidOperationException("Validation source material shader unavailable.");

            Material sourceMaterialA = new Material(sourceShader) { name = "PonyMagic_Validation_Source_A" };
            Material sourceMaterialB = new Material(sourceShader) { name = "PonyMagic_Validation_Source_B" };
            sourceMaterialA.color = new Color(0.07f, 0.13f, 0.09f, 1f);
            sourceMaterialB.color = new Color(0.13f, 0.05f, 0.11f, 1f);
            temp.Add(sourceMaterialA);
            temp.Add(sourceMaterialB);

            MeshFilter sourceFilterA = CreateValidationTarget(a.transform, cubeMesh, sourceMaterialA);
            MeshFilter sourceFilterB = CreateValidationTarget(b.transform, cubeMesh, sourceMaterialB);
            Renderer sourceRendererA = sourceFilterA.GetComponent<Renderer>();
            Renderer sourceRendererB = sourceFilterB.GetComponent<Renderer>();
            Mesh sourceMeshA = sourceFilterA.sharedMesh;
            Mesh sourceMeshB = sourceFilterB.sharedMesh;
            Material sourceSharedMaterialA = sourceRendererA.sharedMaterial;
            Material sourceSharedMaterialB = sourceRendererB.sharedMaterial;
            Color sourceColorA = sourceMaterialA.color;
            Color sourceColorB = sourceMaterialB.color;

            ea.SetTarget(sourceFilterA, sourceRendererA);
            eb.SetTarget(sourceFilterB, sourceRendererB);
            ea.Configure(new Color(0.1f, 0.35f, 1f), new Color(0.55f, 0.9f, 1f),
                2.8f, 0.35f, 1f, 4f, 1f);
            eb.Configure(new Color(1f, 0.12f, 0.08f), new Color(1f, 0.72f, 0.2f),
                2.8f, 0.35f, 1.4f, 5f, 2f);
            ea.Rebuild();
            eb.Rebuild();

            string[] requiredProperties =
            {
                "IsBuilt", "ActiveLayerCount", "BoundTargetRenderer", "CurrentRenderMode",
                "UsesScreenSpace", "ActiveBillboardCount", "RegisteredCameraCount",
                "HasValidScreenResources", "UsesRoBorgGlow", "UsesRoBorgGlowCompat",
                "ActiveRoBorgTransformShaderName", "ActiveRoBorgGlowShaderName",
                "ActiveRoBorgBridgeShaderName"
            };
            string[] requiredMethods = { "SetTarget", "Configure", "SetIntensity", "Rebuild" };
            Type effectType = typeof(PonyMagicEdgeEffect);
            result.publicContract = requiredProperties.All(name => effectType.GetProperty(name) != null) &&
                                    requiredMethods.All(name => effectType.GetMethod(name) != null);

            result.screenMode = ea.CurrentRenderMode == PonyMagicEdgeEffect.RenderMode.ScreenSpace &&
                                ea.UsesScreenSpace;
            result.aBuilt = ea.IsBuilt;
            result.bBuilt = eb.IsBuilt;
            result.aLayers = ea.ActiveLayerCount;
            result.bLayers = eb.ActiveLayerCount;
            result.aBillboards = ea.ActiveBillboardCount;
            result.bBillboards = eb.ActiveBillboardCount;
            result.aRegisteredCameras = ea.RegisteredCameraCount;
            result.bRegisteredCameras = eb.RegisteredCameraCount;
            result.hasScreenResources = ea.HasValidScreenResources && eb.HasValidScreenResources;
            result.usesRoBorgGlow = ea.UsesRoBorgGlow && eb.UsesRoBorgGlow;
            result.usesRoBorgGlowCompat = ea.UsesRoBorgGlowCompat && eb.UsesRoBorgGlowCompat;
            result.roBorgTransformShaderName = ea.ActiveRoBorgTransformShaderName;
            result.roBorgGlowShaderName = ea.ActiveRoBorgGlowShaderName;
            result.roBorgBridgeShaderName = ea.ActiveRoBorgBridgeShaderName;
            result.roBorgShaderNamesMatch =
                ea.ActiveRoBorgTransformShaderName == PonyMagicEdgeEffect.RoBorgTransformShaderName &&
                ea.ActiveRoBorgGlowShaderName == PonyMagicEdgeEffect.RoBorgGlowCompatShaderName &&
                ea.ActiveRoBorgBridgeShaderName == PonyMagicEdgeEffect.RoBorgBridgeShaderName &&
                eb.ActiveRoBorgTransformShaderName == PonyMagicEdgeEffect.RoBorgTransformShaderName &&
                eb.ActiveRoBorgGlowShaderName == PonyMagicEdgeEffect.RoBorgGlowCompatShaderName &&
                eb.ActiveRoBorgBridgeShaderName == PonyMagicEdgeEffect.RoBorgBridgeShaderName;
            result.boundTargetRenderer = ea.BoundTargetRenderer == sourceRendererA &&
                                         eb.BoundTargetRenderer == sourceRendererB;
            result.noLegacyLayers = CountNamedObjects(ea.transform, "PonyMagic_Edge_Layer_") == 0 &&
                                    CountNamedObjects(eb.transform, "PonyMagic_Edge_Layer_") == 0;

            ea.SetIntensity(0f);
            result.intensityZeroApiState = ea.ActiveLayerCount == 0 &&
                                           CountNamedObjects(ea.transform, "PonyMagic_Edge_Layer_") == 0;
            ea.SetIntensity(2.8f);
            result.intensityRestored = ea.IsBuilt && ea.UsesScreenSpace && ea.ActiveLayerCount == 0;

            ea.gameObject.SetActive(false);
            ea.gameObject.SetActive(true);
            result.reenableLifecycle = ea.IsBuilt && ea.UsesScreenSpace && ea.ActiveLayerCount == 0;

            result.sourceAssetsUnchanged =
                sourceFilterA.sharedMesh == sourceMeshA &&
                sourceFilterB.sharedMesh == sourceMeshB &&
                sourceRendererA.sharedMaterial == sourceSharedMaterialA &&
                sourceRendererB.sharedMaterial == sourceSharedMaterialB &&
                sourceMaterialA.color == sourceColorA &&
                sourceMaterialB.color == sourceColorB;

            checks.Add(result.publicContract ? "public contract" : "public contract FAIL");
            checks.Add(result.screenMode ? "ScreenSpace mode" : "ScreenSpace mode FAIL");
            checks.Add(result.aBuilt && result.bBuilt ? "two instances built" : "two instances built FAIL");
            checks.Add(result.aLayers == 0 && result.bLayers == 0
                ? "screen ActiveLayerCount=0"
                : "screen ActiveLayerCount=0 FAIL");
            checks.Add(result.hasScreenResources ? "screen resources" : "screen resources FAIL");
            checks.Add(result.usesRoBorgGlow && result.usesRoBorgGlowCompat &&
                       result.roBorgShaderNamesMatch
                ? "RoBorg Transform/GlowCompat/Bridge shaders"
                : "RoBorg Transform/GlowCompat/Bridge shaders FAIL");
            checks.Add(result.boundTargetRenderer ? "bound target renderer" : "bound target renderer FAIL");
            checks.Add(result.noLegacyLayers ? "no legacy layers" : "no legacy layers FAIL");
            checks.Add(result.intensityZeroApiState
                ? "SetIntensity(0) API state (not pixel proof)"
                : "SetIntensity(0) API state FAIL");
            checks.Add(result.intensityRestored ? "restore intensity" : "restore intensity FAIL");
            checks.Add(result.reenableLifecycle ? "re-enable lifecycle" : "re-enable lifecycle FAIL");
            checks.Add(result.sourceAssetsUnchanged
                ? "source mesh/material unchanged"
                : "source mesh/material unchanged FAIL");
            result.checks = checks.ToArray();
            result.pass = result.publicContract && result.screenMode && result.aBuilt &&
                          result.bBuilt && result.aLayers == 0 && result.bLayers == 0 &&
                          result.hasScreenResources && result.boundTargetRenderer &&
                          result.usesRoBorgGlow && result.usesRoBorgGlowCompat &&
                          result.roBorgShaderNamesMatch &&
                          result.noLegacyLayers && result.intensityZeroApiState &&
                          result.intensityRestored && result.reenableLifecycle &&
                          result.sourceAssetsUnchanged;
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
        }
        finally
        {
            for (int i = 0; i < temp.Count; i++)
            {
                if (temp[i] != null) Object.DestroyImmediate(temp[i]);
            }
            if (preview.IsValid() && preview.isLoaded)
                EditorSceneManager.ClosePreviewScene(preview);
        }
        return result;
    }

    private static MeshFilter CreateValidationTarget(Transform parent, Mesh mesh, Material material)
    {
        var target = new GameObject("Validation_Source_Target");
        target.transform.SetParent(parent, false);
        MeshFilter filter = target.AddComponent<MeshFilter>();
        MeshRenderer renderer = target.AddComponent<MeshRenderer>();
        filter.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        return filter;
    }

    private static int CountNamedObjects(Transform root, string prefix)
    {
        return root.GetComponentsInChildren<Transform>(true)
            .Count(transform => transform.name.StartsWith(prefix));
    }

    private static PonyMagicVisualResult RenderEvidence(string output, GameObject prefab)
    {
        var result = new PonyMagicVisualResult();
        Scene previous = EditorSceneManager.GetActiveScene();
        string previousPath = previous.path;
        bool previousDirty = previous.isDirty;
        RenderSettingsSnapshot snapshot = RenderSettingsSnapshot.Capture();
        Scene source = SceneManager.GetSceneByPath(ScenePath);
        bool openedByUs = !source.IsValid() || !source.isLoaded;
        if (openedByUs)
            source = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        Scene preview = EditorSceneManager.NewPreviewScene();
        RenderTexture rt = null;
        Texture2D image = null;
        Camera camera = null;
        try
        {
            GameObject[] sourceRoots = source.GetRootGameObjects();
            for (int i = 0; i < sourceRoots.Length; i++)
            {
                GameObject clone = Object.Instantiate(sourceRoots[i]);
                clone.name = sourceRoots[i].name;
                SceneManager.MoveGameObjectToScene(clone, preview);
                SetLayerRecursively(clone, EvidenceLayer);
            }

            camera = preview.GetRootGameObjects()
                .Select(g => g.GetComponentInChildren<Camera>(true))
                .FirstOrDefault(c => c != null);
            if (camera == null) throw new InvalidOperationException("Demo camera missing.");
            camera.enabled = true;
            camera.cullingMask = 1 << EvidenceLayer;
            camera.scene = preview;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
            camera.allowHDR = true;
            rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            camera.targetTexture = rt;

            string[] sampleNames =
            {
                "01_Hero_Purple_Pink",
                "02_Blue_Sample",
                "03_Gold_Sample",
                "04_Cube_Sample"
            };
            GameObject[] sampleRoots = preview.GetRootGameObjects()
                .Where(root => sampleNames.Contains(root.name))
                .ToArray();
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            GameObject cubeRoot = sampleRoots.FirstOrDefault(root => root.name == "04_Cube_Sample");
            if (cubeRoot == null)
                throw new InvalidOperationException("Cube demo sample missing.");
            result.demoSampleCount = sampleRoots.Length;
            result.demoSamplesInFrustum = sampleRoots.Length == sampleNames.Length &&
                sampleRoots.All(root => RendererBoundsIntersect(root, planes));
            result.cubeFullyInDefaultViewport =
                RendererBoundsFullyInViewport(camera, cubeRoot, 0.02f);

            int[] frameTimes = { 1, 7 };
            var hashes = new List<string>();
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 1f);
            for (int i = 0; i < frameTimes.Length; i++)
            {
                float time = frameTimes[i];
                Shader.SetGlobalFloat("_PonyMagicPreviewTime", time);
                camera.Render();
                RenderTexture.active = rt;
                image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                image.Apply(false);
                string path = Path.Combine(output, "pony_magic_t" + time + ".png");
                File.WriteAllBytes(path, image.EncodeToPNG());
                hashes.Add(HashBytes(File.ReadAllBytes(path)));
                Object.DestroyImmediate(image);
                image = null;
            }

            MeshFilter cubeTarget = cubeRoot.GetComponentsInChildren<MeshFilter>(true)
                .FirstOrDefault(filter => filter.name == "Target_Cube");
            PonyMagicEdgeEffect cubeEffect = cubeRoot.GetComponentInChildren<PonyMagicEdgeEffect>(true);
            MeshRenderer cubeSourceRenderer = cubeTarget != null
                ? cubeTarget.GetComponent<MeshRenderer>()
                : null;
            Mesh builtinCube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            result.cubeMeshBound = cubeTarget != null && builtinCube != null &&
                                   cubeTarget.sharedMesh == builtinCube;
            if (cubeTarget == null || cubeSourceRenderer == null || cubeEffect == null)
                throw new InvalidOperationException("Cube target binding or screen effect missing.");

            Mesh sourceMesh = cubeTarget.sharedMesh;
            Material sourceMaterial = cubeSourceRenderer.sharedMaterial;
            Color sourceMaterialColor = sourceMaterial != null ? sourceMaterial.color : Color.clear;

            Vector3 cubeCenter = cubeTarget.transform.position;
            result.cubeAngles = RenderCubeAngles(camera, rt, cubeEffect, cubeTarget.transform,
                output);
            result.cubeAnglesPass = result.cubeAngles.Length == 3 &&
                                    result.cubeAngles.All(angle => angle.pass);

            result.occlusion = ValidateCubeOcclusion(camera, rt, preview, cubeEffect,
                cubeCenter, output);
            result.colorIsolation = ValidateColorIsolation(camera, rt, preview, output);
            result.dualCamera = ValidateDualCameraLifecycle(prefab, output);

            result.hashes = hashes.ToArray();
            result.framesDiffer = hashes.Distinct().Count() > 1;
            result.sourceAssetsUnchanged =
                cubeTarget.sharedMesh == sourceMesh &&
                cubeSourceRenderer.sharedMaterial == sourceMaterial &&
                (!object.ReferenceEquals(sourceMaterial, null)
                    ? sourceMaterial.color == sourceMaterialColor
                    : true);
            Shader screenShader = AssetDatabase.LoadAssetAtPath<Shader>(ScreenShaderPath);
            Shader billboardShader = AssetDatabase.LoadAssetAtPath<Shader>(BillboardShaderPath);
            Shader roBorgTransformShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgTransformShaderPath);
            Shader roBorgGlowShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgGlowCompatShaderPath);
            Shader roBorgBridgeShader =
                AssetDatabase.LoadAssetAtPath<Shader>(RoBorgBridgeShaderPath);
            result.shaderErrors = CollectShaderErrors(
                screenShader, billboardShader, roBorgTransformShader, roBorgGlowShader,
                roBorgBridgeShader);
            result.shaderErrorCount = result.shaderErrors.Length;
            result.demoSampleCount = sampleRoots.Length;
            result.demoSamplesInFrustum = sampleRoots.Length == 4 &&
                                          sampleRoots.All(root => RendererBoundsIntersect(root, planes));
            result.pass = result.framesDiffer && result.demoSampleCount == 4 &&
                          result.shaderErrorCount == 0 &&
                          result.demoSamplesInFrustum && result.cubeFullyInDefaultViewport &&
                          result.cubeMeshBound && result.cubeAnglesPass &&
                          result.occlusion != null && result.occlusion.pass &&
                          result.colorIsolation != null && result.colorIsolation.pass &&
                          result.dualCamera != null && result.dualCamera.pass &&
                          result.sourceAssetsUnchanged;
            result.mode = "isolated PreviewScene";
            result.note = "Camera.Render pixel tests cover two times, three Cube angles, " +
                          "foreground depth occlusion, color isolation and dual-camera cleanup.";
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
            result.pass = false;
        }
        finally
        {
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 0f);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", -1f);
            if (image != null) Object.DestroyImmediate(image);
            if (rt != null)
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = null;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            if (openedByUs && source.IsValid() && source.isLoaded)
                EditorSceneManager.CloseScene(source, true);
            if (preview.IsValid() && preview.isLoaded) EditorSceneManager.ClosePreviewScene(preview);
            snapshot.Restore();
            if (previous.IsValid() && previous.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previous);
                if (previousDirty) EditorSceneManager.MarkSceneDirty(previous);
            }
        }
        return result;
    }

    private static Texture2D ReadRenderTexture(RenderTexture rt)
    {
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        image.Apply(false);
        return image;
    }

    private static PonyMagicCubeAngleResult[] RenderCubeAngles(Camera camera, RenderTexture rt,
        PonyMagicEdgeEffect effect, Transform cubeTarget, string output)
    {
        Vector3 cubeCenter = cubeTarget.position;
        Quaternion[] orientations =
        {
            cubeTarget.rotation,
            cubeTarget.rotation * Quaternion.Euler(0f, 90f, 0f),
            cubeTarget.rotation * Quaternion.Euler(0f, 45f, 0f)
        };
        float cameraDistance = 3.4f;
        var results = new PonyMagicCubeAngleResult[orientations.Length];
        camera.fieldOfView = 32f;
        for (int i = 0; i < orientations.Length; i++)
        {
            Vector3 faceNormal = orientations[i] * Vector3.forward;
            Vector3 verticalOffset = i == 0 ? Vector3.zero : orientations[i] * Vector3.up * 0.55f;
            camera.transform.position = cubeCenter - faceNormal * cameraDistance + verticalOffset;
            camera.transform.LookAt(cubeCenter);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 3.1f + i * 1.7f);
            effect.SetIntensity(2.8f);
            camera.Render();
            Texture2D on = ReadRenderTexture(rt);
            effect.SetIntensity(0f);
            camera.Render();
            Texture2D off = ReadRenderTexture(rt);
            effect.SetIntensity(2.8f);
            int[] quadrantPixels = CountQuadrantChangedPixels(on, off, cubeCenter, camera);

            PixelDifference difference = ComparePixels(on, off, 8);
            string onPath = SaveTexture(on, output, "pony_magic_cube_angle" + i + "_on.png");
            string offPath = SaveTexture(off, output, "pony_magic_cube_angle" + i + "_off.png");
            results[i] = new PonyMagicCubeAngleResult
            {
                index = i,
                onPath = onPath,
                offPath = offPath,
                changedPixels = difference.changedPixels,
                meanDifference = difference.meanDifference,
                maxChannel = difference.maxOnChannel,
                activeLayerCount = effect.ActiveLayerCount,
                legacyLayerObjects = CountNamedObjects(effect.transform, "PonyMagic_Edge_Layer_"),
                quadrantChangedPixels = quadrantPixels,
                pass = difference.changedPixels >= 200 &&
                       difference.meanDifference >= 5f &&
                       difference.maxOnChannel >= 30 &&
                       quadrantPixels.All(count => count >= 8) &&
                       effect.ActiveLayerCount == 0 &&
                       CountNamedObjects(effect.transform, "PonyMagic_Edge_Layer_") == 0
            };
            Object.DestroyImmediate(on);
            Object.DestroyImmediate(off);
        }
        return results;
    }

    private static int[] CountQuadrantChangedPixels(Texture2D on, Texture2D off,
        Vector3 cubeCenter, Camera camera)
    {
        var quadrants = new int[4];
        Vector3 centerViewport = camera.WorldToViewportPoint(cubeCenter);
        int centerX = Mathf.Clamp(Mathf.RoundToInt(centerViewport.x * on.width), 0, on.width - 1);
        int centerY = Mathf.Clamp(Mathf.RoundToInt(centerViewport.y * on.height), 0, on.height - 1);
        Color32[] onPixels = on.GetPixels32();
        Color32[] offPixels = off.GetPixels32();
        int radius = Mathf.Clamp(Mathf.RoundToInt(on.height * 0.28f), 16, on.height / 2);
        int xMin = Mathf.Max(0, centerX - radius);
        int xMax = Mathf.Min(on.width - 1, centerX + radius);
        int yMin = Mathf.Max(0, centerY - radius);
        int yMax = Mathf.Min(on.height - 1, centerY + radius);
        for (int y = yMin; y <= yMax; y++)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                int index = y * on.width + x;
                if (MaxChannelDifference(onPixels[index], offPixels[index]) < 8)
                    continue;
                int quadrant = (y < centerY ? 2 : 0) + (x < centerX ? 1 : 0);
                quadrants[quadrant]++;
            }
        }
        return quadrants;
    }

    private static PonyMagicOcclusionResult ValidateCubeOcclusion(Camera camera,
        RenderTexture rt, Scene preview, PonyMagicEdgeEffect effect, Vector3 cubeCenter, string output)
    {
        var result = new PonyMagicOcclusionResult();
        GameObject occluder = null;
        Material occluderMaterial = null;
        Texture2D mask = null;
        Texture2D on = null;
        Texture2D off = null;
        Renderer[] renderers = null;
        bool[] enabledStates = null;
        try
        {
            camera.transform.position = cubeCenter + new Vector3(1.45f, 1.05f, -3.1f);
            camera.transform.LookAt(cubeCenter);
            camera.fieldOfView = 32f;
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 5.25f);

            occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            occluder.name = "PonyMagic_Foreground_Occluder";
            SceneManager.MoveGameObjectToScene(occluder, preview);
            SetLayerRecursively(occluder, EvidenceLayer);
            float distance = Vector3.Distance(camera.transform.position, cubeCenter);
            occluder.transform.position = camera.transform.position +
                                          camera.transform.forward * (distance * 0.43f) -
                                          camera.transform.right * 0.33f;
            occluder.transform.rotation = camera.transform.rotation;
            occluder.transform.localScale = new Vector3(0.48f, 0.82f, 0.12f);

            Shader occluderShader = Shader.Find("Standard");
            if (occluderShader == null)
                throw new InvalidOperationException("Foreground occluder shader unavailable.");
            occluderMaterial = new Material(occluderShader)
            {
                name = "PonyMagic_Occluder_Mask",
                color = new Color(0.02f, 0.95f, 0.03f, 1f)
            };
            MeshRenderer occluderRenderer = occluder.GetComponent<MeshRenderer>();
            occluderRenderer.sharedMaterial = occluderMaterial;

            renderers = preview.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                .ToArray();
            enabledStates = renderers.Select(renderer => renderer.enabled).ToArray();
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = false;
            occluderRenderer.enabled = true;
            effect.SetIntensity(0f);
            camera.Render();
            mask = ReadRenderTexture(rt);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = enabledStates[i];
            int depthOccluderPixels = CountMaskPixels(mask);
            bool[] occluderEnabledStates = renderers.Select(renderer => renderer.enabled).ToArray();
            occluderRenderer.enabled = false;
            camera.Render();
            Texture2D depthProbe = ReadRenderTexture(rt);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = occluderEnabledStates[i];
            int depthWithoutOccluderPixels = CountMaskPixels(depthProbe);
            Object.DestroyImmediate(depthProbe);
            result.occluderAffectsDepth = depthOccluderPixels >
                                          depthWithoutOccluderPixels + 100;

            effect.SetIntensity(2.8f);
            camera.Render();
            on = ReadRenderTexture(rt);
            effect.SetIntensity(0f);
            camera.Render();
            off = ReadRenderTexture(rt);
            effect.SetIntensity(2.8f);

            Color32[] maskPixels = mask.GetPixels32();
            Color32[] onPixels = on.GetPixels32();
            Color32[] offPixels = off.GetPixels32();
            int coveredPixels = 0;
            int leakedPixels = 0;
            int visibleChangedPixels = 0;
            for (int i = 0; i < maskPixels.Length; i++)
            {
                Color32 maskPixel = maskPixels[i];
                bool covered = maskPixel.g > 100 &&
                               maskPixel.g > maskPixel.r + 40 &&
                               maskPixel.g > maskPixel.b + 40;
                int difference = MaxChannelDifference(onPixels[i], offPixels[i]);
                if (covered)
                {
                    coveredPixels++;
                    if (difference >= 8)
                        leakedPixels++;
                }
                else if (difference >= 8)
                {
                    visibleChangedPixels++;
                }
            }

            result.maskPath = SaveTexture(mask, output, "pony_magic_occlusion_mask.png");
            result.onPath = SaveTexture(on, output, "pony_magic_occlusion_on.png");
            result.offPath = SaveTexture(off, output, "pony_magic_occlusion_off.png");
            result.coveredPixels = coveredPixels;
            result.leakedPixels = leakedPixels;
            result.visibleChangedPixels = visibleChangedPixels;
            result.occluderDepthPixels = depthOccluderPixels - depthWithoutOccluderPixels;
            result.partialCoverage = coveredPixels > maskPixels.Length / 100 &&
                                     coveredPixels < maskPixels.Length * 3 / 5;
            result.noLeak = leakedPixels <= Math.Max(8, coveredPixels / 500);
            result.pass = result.occluderAffectsDepth && result.partialCoverage && result.noLeak &&
                          visibleChangedPixels >= 100;
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
        }
        finally
        {
            if (renderers != null && enabledStates != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].enabled = enabledStates[i];
                }
            }
            if (occluder != null) Object.DestroyImmediate(occluder);
            if (occluderMaterial != null) Object.DestroyImmediate(occluderMaterial);
            if (mask != null) Object.DestroyImmediate(mask);
            if (on != null) Object.DestroyImmediate(on);
            if (off != null) Object.DestroyImmediate(off);
        }
        return result;
    }

    private static int CountMaskPixels(Texture2D mask)
    {
        Color32[] pixels = mask.GetPixels32();
        int count = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 pixel = pixels[i];
            if (pixel.g > 100 && pixel.g > pixel.r + 40 && pixel.g > pixel.b + 40)
                count++;
        }
        return count;
    }

    private static string[] CollectShaderErrors(params Shader[] shaders)
    {
        var errors = new List<string>();
        for (int shaderIndex = 0; shaderIndex < shaders.Length; shaderIndex++)
        {
            Shader shader = shaders[shaderIndex];
            if (shader == null)
                continue;
            var messages = ShaderUtil.GetShaderMessages(shader);
            for (int messageIndex = 0; messageIndex < messages.Length; messageIndex++)
            {
                var message = messages[messageIndex];
                if (message.severity.ToString() != "Error")
                    continue;
                errors.Add(shader.name + ":" + message.line + ": " + message.message);
            }
        }
        return errors.ToArray();
    }

    private static PonyMagicColorIsolationResult ValidateColorIsolation(Camera camera,
        RenderTexture rt, Scene preview, string output)
    {
        var result = new PonyMagicColorIsolationResult();
        try
        {
            GameObject blueRoot = preview.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "02_Blue_Sample");
            GameObject heroRoot = preview.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "01_Hero_Purple_Pink");
            PonyMagicEdgeEffect blue = blueRoot != null
                ? blueRoot.GetComponentInChildren<PonyMagicEdgeEffect>(true)
                : null;
            PonyMagicEdgeEffect hero = heroRoot != null
                ? heroRoot.GetComponentInChildren<PonyMagicEdgeEffect>(true)
                : null;
            if (blue == null || hero == null)
                throw new InvalidOperationException("Color isolation samples missing.");

            camera.transform.position = new Vector3(0f, 1.7f, -7.1f);
            camera.transform.LookAt(new Vector3(0f, 1.25f, 0f));
            camera.fieldOfView = 42f;
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 2.4f);
            blue.Configure(new Color(1f, 0.05f, 0.04f), new Color(1f, 0.68f, 0.18f),
                2.8f, 0.32f, 1.2f, 4f, 1.3f);
            hero.Configure(new Color(0.05f, 0.2f, 1f), new Color(0.48f, 0.86f, 1f),
                2.8f, 0.32f, 1.2f, 4f, 2.6f);

            PixelDifference blueDifference = RenderSingleColorPair(camera, rt, blue, output,
                "pony_magic_color_red", out result.redPath, out result.redOffPath);
            PixelDifference heroDifference = RenderSingleColorPair(camera, rt, hero, output,
                "pony_magic_color_blue", out result.bluePath, out result.blueOffPath);
            result.redChangedPixels = blueDifference.changedPixels;
            result.redMeanR = blueDifference.meanOnR;
            result.redMeanG = blueDifference.meanOnG;
            result.redMeanB = blueDifference.meanOnB;
            result.blueChangedPixels = heroDifference.changedPixels;
            result.blueMeanR = heroDifference.meanOnR;
            result.blueMeanG = heroDifference.meanOnG;
            result.blueMeanB = heroDifference.meanOnB;
            result.pass = result.redChangedPixels >= 20 && result.blueChangedPixels >= 20 &&
                          result.redMeanR > result.redMeanB + 5f &&
                          result.blueMeanB > result.blueMeanR + 5f;
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
        }
        return result;
    }

    private static PixelDifference RenderSingleColorPair(Camera camera, RenderTexture rt,
        PonyMagicEdgeEffect effect, string output, string prefix, out string onPath, out string offPath)
    {
        effect.SetIntensity(2.8f);
        camera.Render();
        Texture2D on = ReadRenderTexture(rt);
        effect.SetIntensity(0f);
        camera.Render();
        Texture2D off = ReadRenderTexture(rt);
        effect.SetIntensity(2.8f);
        PixelDifference difference = ComparePixels(on, off, 8);
        onPath = SaveTexture(on, output, prefix + "_on.png");
        offPath = SaveTexture(off, output, prefix + "_off.png");
        Object.DestroyImmediate(on);
        Object.DestroyImmediate(off);
        return difference;
    }

    private static PonyMagicDualCameraResult ValidateDualCameraLifecycle(GameObject prefab,
        string output)
    {
        var result = new PonyMagicDualCameraResult();
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        Camera cameraA = null;
        Camera cameraB = null;
        RenderTexture rtA = null;
        RenderTexture rtB = null;
        Material sourceMaterial = null;
        Texture2D onA = null;
        Texture2D offA = null;
        Texture2D onB = null;
        Texture2D offB = null;
        try
        {
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            root.name = "PonyMagic_DualCamera_Test";
            root.SetActive(false);
            PonyMagicEdgeEffect effect = root.GetComponentInChildren<PonyMagicEdgeEffect>(true);
            if (effect == null)
                throw new InvalidOperationException("Dual-camera test effect missing.");

            cameraA = CreateValidationCamera("PonyMagic_DualCamera_A", preview,
                new Vector3(1.3f, 1.0f, -3.1f), Vector3.zero);
            cameraB = CreateValidationCamera("PonyMagic_DualCamera_B", preview,
                new Vector3(-1.2f, 0.75f, -3.0f), Vector3.zero);
            rtA = new RenderTexture(320, 240, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            rtB = new RenderTexture(320, 240, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            rtA.Create();
            rtB.Create();
            cameraA.targetTexture = rtA;
            cameraB.targetTexture = rtB;

            Mesh cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Shader sourceShader = Shader.Find("Unlit/Color");
            if (sourceShader == null) sourceShader = Shader.Find("Standard");
            if (cubeMesh == null || sourceShader == null)
                throw new InvalidOperationException("Dual-camera validation assets missing.");
            sourceMaterial = new Material(sourceShader) { name = "PonyMagic_DualCamera_Source" };
            MeshFilter sourceFilter = CreateValidationTarget(root.transform, cubeMesh, sourceMaterial);
            SetLayerRecursively(root, EvidenceLayer);
            Renderer sourceRenderer = sourceFilter.GetComponent<Renderer>();
            Mesh sourceMesh = sourceFilter.sharedMesh;
            Material sourceSharedMaterial = sourceRenderer.sharedMaterial;
            Color sourceColor = sourceMaterial.color;

            int commandBufferBaseline = CountAttachedCommandBuffers(cameraA, cameraB);
            int renderTextureBaseline = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;
            int[] renderTextureBaselineIds = RenderTextureIds();

            root.SetActive(true);
            effect.SetTarget(sourceFilter, sourceRenderer);
            effect.Configure(new Color(0.1f, 0.3f, 1f), new Color(0.7f, 0.9f, 1f),
                2.8f, 0.34f, 1.2f, 4f, 4.1f);
            effect.Rebuild();
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 1f);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 3.6f);

            effect.SetIntensity(2.8f);
            cameraA.Render();
            onA = ReadRenderTexture(rtA);
            effect.SetIntensity(0f);
            cameraA.Render();
            offA = ReadRenderTexture(rtA);
            effect.SetIntensity(2.8f);
            cameraB.Render();
            onB = ReadRenderTexture(rtB);
            effect.SetIntensity(0f);
            cameraB.Render();
            offB = ReadRenderTexture(rtB);
            effect.SetIntensity(2.8f);
            cameraA.Render();
            cameraB.Render();

            PixelDifference differenceA = ComparePixels(onA, offA, 8);
            PixelDifference differenceB = ComparePixels(onB, offB, 8);
            result.cameraAPath = SaveTexture(onA, output, "pony_magic_dual_camera_a_on.png");
            result.cameraAOffPath = SaveTexture(offA, output, "pony_magic_dual_camera_a_off.png");
            result.cameraBPath = SaveTexture(onB, output, "pony_magic_dual_camera_b_on.png");
            result.cameraBOffPath = SaveTexture(offB, output, "pony_magic_dual_camera_b_off.png");
            result.cameraAChangedPixels = differenceA.changedPixels;
            result.cameraBChangedPixels = differenceB.changedPixels;
            result.registeredCameraCount = effect.RegisteredCameraCount;
            result.commandBuffersRegistered = CountAttachedCommandBuffers(cameraA, cameraB);
            result.effectId = effect.GetInstanceID();
            result.ownedMaskRenderTexturesActive =
                CountOwnedMaskRenderTextures(result.effectId);
            result.globalRenderTextureDeltaActive =
                Resources.FindObjectsOfTypeAll<RenderTexture>().Length -
                renderTextureBaseline;
            result.newRenderTexturesActive =
                NewRenderTextures(renderTextureBaselineIds);

            effect.gameObject.SetActive(false);
            result.commandBuffersAfterDisable = CountAttachedCommandBuffers(cameraA, cameraB);
            result.renderTexturesAfterDisable =
                Resources.FindObjectsOfTypeAll<RenderTexture>().Length - renderTextureBaseline;
            result.ownedMaskRenderTexturesAfterDisable =
                CountOwnedMaskRenderTextures(result.effectId);
            result.newRenderTexturesAfterDisable =
                NewRenderTextures(renderTextureBaselineIds);

            effect.gameObject.SetActive(true);
            effect.SetTarget(sourceFilter, sourceRenderer);
            effect.Rebuild();
            effect.SetIntensity(2.8f);
            cameraA.Render();
            cameraB.Render();
            RenderTexture.active = null;
            Object.DestroyImmediate(cameraB.gameObject);
            cameraB = null;
            result.commandBuffersAfterCameraDestroy = CountAttachedCommandBuffers(cameraA);

            Object.DestroyImmediate(effect.gameObject);
            result.commandBuffersAfterEffectDestroy = CountAttachedCommandBuffers(cameraA);
            result.renderTexturesAfterDestroy =
                Resources.FindObjectsOfTypeAll<RenderTexture>().Length - renderTextureBaseline;
            result.ownedMaskRenderTexturesAfterDestroy =
                CountOwnedMaskRenderTextures(result.effectId);
            result.newRenderTexturesAfterDestroy =
                NewRenderTextures(renderTextureBaselineIds);
            result.sourceAssetsUnchanged =
                sourceFilter.sharedMesh == sourceMesh &&
                sourceRenderer.sharedMaterial == sourceSharedMaterial &&
                sourceMaterial.color == sourceColor;
            result.commandBufferBaseline = commandBufferBaseline;
            result.pass = result.cameraAChangedPixels >= 20 &&
                          result.cameraBChangedPixels >= 20 &&
                          result.registeredCameraCount >= 2 &&
                          result.commandBuffersRegistered > commandBufferBaseline &&
                          result.commandBuffersAfterDisable == commandBufferBaseline &&
                          result.commandBuffersAfterEffectDestroy == commandBufferBaseline &&
                          result.ownedMaskRenderTexturesActive > 0 &&
                          result.ownedMaskRenderTexturesAfterDisable == 0 &&
                          result.ownedMaskRenderTexturesAfterDestroy == 0 &&
                          result.sourceAssetsUnchanged;
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
        }
        finally
        {
            RenderTexture.active = null;
            if (onA != null) Object.DestroyImmediate(onA);
            if (offA != null) Object.DestroyImmediate(offA);
            if (onB != null) Object.DestroyImmediate(onB);
            if (offB != null) Object.DestroyImmediate(offB);
            if (sourceMaterial != null) Object.DestroyImmediate(sourceMaterial);
            if (cameraA != null)
            {
                cameraA.targetTexture = null;
                Object.DestroyImmediate(cameraA.gameObject);
            }
            if (cameraB != null)
            {
                cameraB.targetTexture = null;
                Object.DestroyImmediate(cameraB.gameObject);
            }
            if (rtA != null)
            {
                rtA.Release();
                Object.DestroyImmediate(rtA);
            }
            if (rtB != null)
            {
                rtB.Release();
                Object.DestroyImmediate(rtB);
            }
            if (root != null) Object.DestroyImmediate(root);
            if (preview.IsValid() && preview.isLoaded)
                EditorSceneManager.ClosePreviewScene(preview);
        }
        return result;
    }

    private static Camera CreateValidationCamera(string name, Scene scene, Vector3 offset,
        Vector3 target)
    {
        var cameraObject = new GameObject(name);
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.012f, 0.006f, 0.026f);
        camera.allowHDR = true;
        camera.fieldOfView = 34f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 50f;
        camera.cullingMask = 1 << EvidenceLayer;
        camera.scene = scene;
        camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
        cameraObject.transform.position = offset;
        cameraObject.transform.LookAt(target);
        return camera;
    }

    private static int CountAttachedCommandBuffers(params Camera[] cameras)
    {
        int count = 0;
        Array events = Enum.GetValues(typeof(CameraEvent));
        for (int cameraIndex = 0; cameraIndex < cameras.Length; cameraIndex++)
        {
            Camera camera = cameras[cameraIndex];
            if (camera == null) continue;
            for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
            {
                CameraEvent cameraEvent = (CameraEvent)events.GetValue(eventIndex);
                count += camera.GetCommandBuffers(cameraEvent).Length;
            }
        }
        return count;
    }

    private static int[] RenderTextureIds()
    {
        return Resources.FindObjectsOfTypeAll<RenderTexture>()
            .Select(texture => texture.GetInstanceID())
            .OrderBy(id => id)
            .ToArray();
    }

    private static PonyMagicRenderTextureEvidence[] NewRenderTextures(int[] baselineIds)
    {
        var baseline = new HashSet<int>(baselineIds);
        return Resources.FindObjectsOfTypeAll<RenderTexture>()
            .Where(texture => !baseline.Contains(texture.GetInstanceID()))
            .OrderBy(texture => texture.GetInstanceID())
            .Select(texture => new PonyMagicRenderTextureEvidence
            {
                instanceId = texture.GetInstanceID(),
                name = texture.name ?? string.Empty,
                width = texture.width,
                height = texture.height,
                format = texture.format.ToString(),
                depth = texture.depth
            })
            .ToArray();
    }

    private static int CountOwnedMaskRenderTextures(int effectId)
    {
        string expectedName = "PonyMagic_Mask_" + effectId;
        return Resources.FindObjectsOfTypeAll<RenderTexture>()
            .Count(texture => texture != null && texture.name == expectedName);
    }

    private static PixelDifference ComparePixels(Texture2D on, Texture2D off, int threshold)
    {
        Color32[] onPixels = on.GetPixels32();
        Color32[] offPixels = off.GetPixels32();
        var difference = new PixelDifference();
        long red = 0;
        long green = 0;
        long blue = 0;
        long totalDifference = 0;
        for (int i = 0; i < onPixels.Length; i++)
        {
            Color32 onPixel = onPixels[i];
            int channelDifference = MaxChannelDifference(onPixel, offPixels[i]);
            if (channelDifference < threshold) continue;
            difference.changedPixels++;
            totalDifference += channelDifference;
            difference.maxOnChannel = Math.Max(difference.maxOnChannel,
                Math.Max(onPixel.r, Math.Max(onPixel.g, onPixel.b)));
            red += onPixel.r;
            green += onPixel.g;
            blue += onPixel.b;
        }
        if (difference.changedPixels > 0)
        {
            difference.meanDifference = (float)totalDifference / difference.changedPixels;
            difference.meanOnR = (float)red / difference.changedPixels;
            difference.meanOnG = (float)green / difference.changedPixels;
            difference.meanOnB = (float)blue / difference.changedPixels;
        }
        return difference;
    }

    private static int MaxChannelDifference(Color32 a, Color32 b)
    {
        return Math.Max(Math.Abs(a.r - b.r), Math.Max(Math.Abs(a.g - b.g), Math.Abs(a.b - b.b)));
    }

    private static string SaveTexture(Texture2D texture, string output, string fileName)
    {
        string path = Path.Combine(output, fileName);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        return path;
    }

    private static bool RendererBoundsIntersect(GameObject root, Plane[] planes)
    {
        if (!TryGetSourceTargetBounds(root, out Bounds bounds))
            return false;
        return GeometryUtility.TestPlanesAABB(planes, bounds);
    }

    private static bool RendererBoundsFullyInViewport(Camera camera, GameObject root,
        float margin)
    {
        if (!TryGetSourceTargetBounds(root, out Bounds bounds))
            return false;

        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3[] corners =
        {
            new Vector3(min.x, min.y, min.z),
            new Vector3(min.x, min.y, max.z),
            new Vector3(min.x, max.y, min.z),
            new Vector3(min.x, max.y, max.z),
            new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, min.y, max.z),
            new Vector3(max.x, max.y, min.z),
            new Vector3(max.x, max.y, max.z)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 viewport = camera.WorldToViewportPoint(corners[i]);
            if (viewport.z <= 0f ||
                viewport.x < margin || viewport.x > 1f - margin ||
                viewport.y < margin || viewport.y > 1f - margin)
                return false;
        }
        return true;
    }

    private static bool TryGetSourceTargetBounds(GameObject root, out Bounds bounds)
    {
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        bool found = false;
        bounds = default;
        for (int i = 0; i < filters.Length; i++)
        {
            Mesh mesh = filters[i].sharedMesh;
            if (mesh == null) continue;
            Bounds worldBounds = TransformBounds(mesh.bounds, filters[i].transform.localToWorldMatrix);
            if (found)
                bounds.Encapsulate(worldBounds);
            else
                bounds = worldBounds;
            found = true;
        }
        if (found) return true;

        PonyMagicEdgeEffect fallbackEffect =
            root.GetComponentInChildren<PonyMagicEdgeEffect>(true);
        if (fallbackEffect == null) return false;

        Bounds fallbackLocalBounds = new Bounds(
            new Vector3(0f, 0.02f, 0f),
            new Vector3(1.24f, 1.4f, 1.24f));
        bounds = TransformBounds(fallbackLocalBounds,
            fallbackEffect.transform.localToWorldMatrix);
        return true;
    }

    private static Bounds TransformBounds(Bounds localBounds, Matrix4x4 matrix)
    {
        Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
        Vector3 extents = localBounds.extents;
        var worldBounds = new Bounds(center, Vector3.zero);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = localBounds.center + Vector3.Scale(
                        extents, new Vector3(x, y, z));
                    worldBounds.Encapsulate(matrix.MultiplyPoint3x4(corner));
                }
            }
        }
        return worldBounds;
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;
        for (int i = 0; i < root.transform.childCount; i++)
            SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
    }

    private static void BindTargetMesh(PonyMagicEdgeEffect effect, string name,
        string builtinMesh, Quaternion localRotation)
    {
        Mesh mesh = Resources.GetBuiltinResource<Mesh>(builtinMesh);
        if (mesh == null)
            throw new InvalidOperationException("Built-in mesh unavailable: " + builtinMesh);

        GameObject target = new GameObject(name);
        target.transform.SetParent(effect.transform, false);
        target.transform.localPosition = Vector3.zero;
        target.transform.localRotation = localRotation;
        target.transform.localScale = Vector3.one;

        MeshFilter filter = target.AddComponent<MeshFilter>();
        MeshRenderer renderer = target.AddComponent<MeshRenderer>();
        filter.sharedMesh = mesh;
        Material pedestalMaterial =
            AssetDatabase.LoadAssetAtPath<Material>(PedestalMaterialPath);
        if (pedestalMaterial == null)
            throw new InvalidOperationException(
                "Pedestal material missing: " + PedestalMaterialPath);
        renderer.sharedMaterial = pedestalMaterial;
        renderer.enabled = true;
        effect.SetTarget(filter, renderer);
    }

    private static PonyMagicProtectedResult ProtectedManifest()
    {
        var result = new PonyMagicProtectedResult();
        string[] protectedPaths =
        {
            "Assets/Levels/Canterlot/Shaders/RoomMagicRim.shader",
            "Assets/Levels/Canterlot/Shaders/TailOutline.shader",
            "Assets/Levels/Canterlot/Shaders/SpiritFlat.shader",
            "Assets/Levels/Canterlot/Shaders/PhotoPrint.shader",
            "Assets/Levels/CanterlotFullCastle/Materials/Preview_PL_MagicEdge.mat"
        };
        result.files = protectedPaths.Select(path => new PonyMagicProtectedFile
        {
            path = path,
            exists = File.Exists(path),
            sha256 = File.Exists(path) ? HashBytes(File.ReadAllBytes(path)) : null
        }).ToArray();
        result.pass = result.files.All(f => f.exists);
        return result;
    }

    private static void ConfigureSerialized(PonyMagicEdgeEffect effect, Color primary,
        Color highlight, float strength, float width, float animationSpeed, float scale, float seedValue)
    {
        SerializedObject serialized = new SerializedObject(effect);
        serialized.FindProperty("magicColor").colorValue = primary;
        serialized.FindProperty("hotColor").colorValue = highlight;
        serialized.FindProperty("intensity").floatValue = strength;
        serialized.FindProperty("edgeWidth").floatValue = width;
        serialized.FindProperty("speed").floatValue = animationSpeed;
        serialized.FindProperty("noiseScale").floatValue = scale;
        serialized.FindProperty("seed").floatValue = seedValue;
        serialized.FindProperty("autoFindTarget").boolValue = true;
        serialized.FindProperty("useTargetMesh").boolValue = true;
        serialized.FindProperty("includeChildMeshes").boolValue = true;
        serialized.FindProperty("bodyOpacity").floatValue = 0.28f;
        serialized.FindProperty("bodyIntensity").floatValue = 0.35f;
        serialized.FindProperty("billboardCount").intValue = 6;
        serialized.FindProperty("billboardSize").floatValue = 0.09f;
        serialized.FindProperty("useRoBorgGlow").boolValue = true;
        serialized.FindProperty("renderMode").intValue = (int)PonyMagicEdgeEffect.RenderMode.ScreenSpace;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPersistentAssets(PonyMagicEdgeEffect effect, Material material, Shader shader,
        Shader screenShader, Material screenMaterial, Shader billboardShader, Material billboardMaterial,
        Shader roBorgTransformShader, Shader roBorgGlowShader, Shader roBorgBridgeShader)
    {
        SerializedObject serialized = new SerializedObject(effect);
        SetRequiredReference(serialized, "materialTemplate", material);
        SetRequiredReference(serialized, "shaderOverride", shader);
        SetRequiredReference(serialized, "screenShaderOverride", screenShader);
        SetRequiredReference(serialized, "screenMaterialTemplate", screenMaterial);
        SetRequiredReference(serialized, "maskShaderOverride", screenShader);
        SetRequiredReference(serialized, "maskMaterialTemplate", screenMaterial);
        SetRequiredReference(serialized, "billboardShaderOverride", billboardShader);
        SetRequiredReference(serialized, "billboardMaterialTemplate", billboardMaterial);
        SetRequiredReference(serialized, "roBorgTransformShader", roBorgTransformShader);
        SetRequiredReference(serialized, "roBorgGlowShader", roBorgGlowShader);
        SetRequiredReference(serialized, "roBorgBridgeShader", roBorgBridgeShader);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRequiredReference(SerializedObject serialized, string propertyName, Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Required serialized reference is missing: " + propertyName);
        property.objectReferenceValue = value;
    }

    private static void DestroyGeneratedChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("PonyMagic_Edge_Layer_"))
                Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void RestoreActiveScene(string path, bool dirty)
    {
        if (string.IsNullOrEmpty(path)) return;
        Scene scene = SceneManager.GetSceneByPath(path);
        if (!scene.IsValid() || !scene.isLoaded)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        if (scene.IsValid() && scene.isLoaded)
        {
            EditorSceneManager.SetActiveScene(scene);
            if (dirty) EditorSceneManager.MarkSceneDirty(scene);
        }
    }

    private static string HashBytes(byte[] bytes)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }
    }

    [Serializable]
    private class PonyMagicBuildReport
    {
        public string output;
        public string started;
        public string finished;
        public string unity;
        public string renderPipeline;
        public string colorSpace;
        public string activeSceneBefore;
        public bool activeSceneDirtyBefore;
        public string activeSceneAfter;
        public bool activeSceneDirtyAfter;
        public string prefabPath;
        public string prefabGuid;
        public string materialPath;
        public string materialGuid;
        public string screenMaterialPath;
        public string screenMaterialGuid;
        public string billboardMaterialPath;
        public string billboardMaterialGuid;
        public string roBorgTransformShaderPath;
        public string roBorgTransformShaderGuid;
        public string roBorgGlowShaderPath;
        public string roBorgGlowShaderGuid;
        public string roBorgGlowCompatShaderPath;
        public string roBorgGlowCompatShaderGuid;
        public string roBorgGlowCompatShaderName;
        public string vendorRoBorgGlowShaderPath;
        public string vendorRoBorgGlowShaderGuid;
        public string roBorgBridgeShaderPath;
        public string roBorgBridgeShaderGuid;
        public string scenePath;
        public string sceneGuid;
        public PonyMagicRuntimeResult runtime;
        public PonyMagicVisualResult visual;
        public PonyMagicProtectedResult protectedFiles;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicRuntimeResult
    {
        public bool publicContract;
        public bool screenMode;
        public bool aBuilt;
        public bool bBuilt;
        public int aLayers;
        public int bLayers;
        public int aBillboards;
        public int bBillboards;
        public int aRegisteredCameras;
        public int bRegisteredCameras;
        public bool hasScreenResources;
        public bool usesRoBorgGlow;
        public bool usesRoBorgGlowCompat;
        public bool roBorgShaderNamesMatch;
        public string roBorgTransformShaderName;
        public string roBorgGlowShaderName;
        public string roBorgBridgeShaderName;
        public bool boundTargetRenderer;
        public bool noLegacyLayers;
        public bool intensityZeroApiState;
        public bool intensityRestored;
        public bool reenableLifecycle;
        public bool sourceAssetsUnchanged;
        public string[] checks;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicVisualResult
    {
        public string[] hashes;
        public bool framesDiffer;
        public int shaderErrorCount;
        public string[] shaderErrors;
        public string mode;
        public int demoSampleCount;
        public bool demoSamplesInFrustum;
        public bool cubeFullyInDefaultViewport;
        public bool cubeMeshBound;
        public PonyMagicCubeAngleResult[] cubeAngles;
        public bool cubeAnglesPass;
        public PonyMagicOcclusionResult occlusion;
        public PonyMagicColorIsolationResult colorIsolation;
        public PonyMagicDualCameraResult dualCamera;
        public bool sourceAssetsUnchanged;
        public string note;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicCubeAngleResult
    {
        public int index;
        public string onPath;
        public string offPath;
        public int changedPixels;
        public float meanDifference;
        public int maxChannel;
        public int activeLayerCount;
        public int legacyLayerObjects;
        public int[] quadrantChangedPixels;
        public bool pass;
    }

    [Serializable]
    private class PonyMagicOcclusionResult
    {
        public string maskPath;
        public string onPath;
        public string offPath;
        public int coveredPixels;
        public int leakedPixels;
        public int visibleChangedPixels;
        public int occluderDepthPixels;
        public bool occluderAffectsDepth;
        public bool partialCoverage;
        public bool noLeak;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicColorIsolationResult
    {
        public string redPath;
        public string redOffPath;
        public string bluePath;
        public string blueOffPath;
        public int redChangedPixels;
        public int blueChangedPixels;
        public float redMeanR;
        public float redMeanG;
        public float redMeanB;
        public float blueMeanR;
        public float blueMeanG;
        public float blueMeanB;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicDualCameraResult
    {
        public string cameraAPath;
        public string cameraAOffPath;
        public string cameraBPath;
        public string cameraBOffPath;
        public int cameraAChangedPixels;
        public int cameraBChangedPixels;
        public int registeredCameraCount;
        public int commandBufferBaseline;
        public int commandBuffersRegistered;
        public int commandBuffersAfterDisable;
        public int commandBuffersAfterCameraDestroy;
        public int commandBuffersAfterEffectDestroy;
        public int renderTexturesAfterDisable;
        public int renderTexturesAfterDestroy;
        public int effectId;
        public int ownedMaskRenderTexturesActive;
        public int ownedMaskRenderTexturesAfterDisable;
        public int ownedMaskRenderTexturesAfterDestroy;
        public int globalRenderTextureDeltaActive;
        public PonyMagicRenderTextureEvidence[] newRenderTexturesActive;
        public PonyMagicRenderTextureEvidence[] newRenderTexturesAfterDisable;
        public PonyMagicRenderTextureEvidence[] newRenderTexturesAfterDestroy;
        public bool sourceAssetsUnchanged;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class PonyMagicRenderTextureEvidence
    {
        public int instanceId;
        public string name;
        public int width;
        public int height;
        public string format;
        public int depth;
    }

    private sealed class PixelDifference
    {
        public int changedPixels;
        public int maxOnChannel;
        public float meanDifference;
        public float meanOnR;
        public float meanOnG;
        public float meanOnB;
    }

    [Serializable]
    private class PonyMagicProtectedFile
    {
        public string path;
        public bool exists;
        public string sha256;
    }

    [Serializable]
    private class PonyMagicProtectedResult
    {
        public PonyMagicProtectedFile[] files;
        public bool pass;
    }

    private sealed class RenderSettingsSnapshot
    {
        private Material skybox;
        private AmbientMode ambientMode;
        private Color ambientLight;
        private bool fog;
        private FogMode fogMode;
        private float fogDensity;
        private Color fogColor;
        private float reflectionIntensity;
        private static RenderSettingsSnapshot emergency;

        public static RenderSettingsSnapshot Capture()
        {
            var value = new RenderSettingsSnapshot
            {
                skybox = RenderSettings.skybox,
                ambientMode = RenderSettings.ambientMode,
                ambientLight = RenderSettings.ambientLight,
                fog = RenderSettings.fog,
                fogMode = RenderSettings.fogMode,
                fogDensity = RenderSettings.fogDensity,
                fogColor = RenderSettings.fogColor,
                reflectionIntensity = RenderSettings.reflectionIntensity
            };
            emergency = value;
            return value;
        }

        public void Restore()
        {
            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = fogColor;
            RenderSettings.reflectionIntensity = reflectionIntensity;
        }

        public static void TryEmergencyRestore()
        {
            try { emergency?.Restore(); } catch { }
        }
    }
}
