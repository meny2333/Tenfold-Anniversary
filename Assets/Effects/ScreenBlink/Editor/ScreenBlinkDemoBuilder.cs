using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ScreenBlinkDemoBuilder
{
    private const string Root = "Assets/Effects/ScreenBlink";
    private const string ShaderPath = Root + "/Shaders/ScreenBlinkEyelid.shader";
    private const string MaterialPath = Root + "/Materials/M_ScreenBlink_Eyelid.mat";
    private const string CheckerPath = Root + "/Textures/T_ScreenBlink_Checker.png";
    private const string ScenePath = Root + "/Demo/ScreenBlinkDemo.unity";
    private const string ShaderName = "Hidden/ScreenBlink/WirlAdapted";

    private static Font cachedFont;

    [MenuItem("Tools/Screen Blink/Build Demo Scene")]
    public static void BuildMenu()
    {
        bool pass = Build();
        EditorUtility.DisplayDialog("Screen Blink",
            pass ? "Demo scene built successfully." : "Build failed. See the console and report.",
            "OK");
    }

    public static void BuildFromCommandLine()
    {
        bool pass = Build();
        EditorApplication.Exit(pass ? 0 : 1);
    }

    public static bool Build()
    {
        string evidenceDir = GetEvidenceDirectory("build");
        Directory.CreateDirectory(evidenceDir);

        var report = new ScreenBlinkBuildReport
        {
            started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            projectRoot = Directory.GetCurrentDirectory(),
            unityVersion = Application.unityVersion,
            renderPipeline = GraphicsSettings.currentRenderPipeline == null
                ? "Built-in"
                : GraphicsSettings.currentRenderPipeline.GetType().FullName,
            colorSpace = QualitySettings.activeColorSpace.ToString(),
            scenePath = ScenePath,
            evidenceDirectory = evidenceDir
        };

        Scene originalScene = EditorSceneManager.GetActiveScene();
        bool originalWasDemo = originalScene.IsValid() && originalScene.path == ScenePath;
        Scene holdScene = default;
        RenderSettingsSnapshot settings = RenderSettingsSnapshot.Capture();

        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Refusing build while Play mode is active or changing.");

            report.activeSceneBefore = originalScene.IsValid() ? originalScene.path : "<none>";
            report.activeSceneDirtyBefore = originalScene.IsValid() && originalScene.isDirty;

            if (originalWasDemo && originalScene.isDirty)
                throw new InvalidOperationException("Refusing to overwrite a dirty loaded demo scene: " + ScenePath);

            EnsureFolders();

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException("Shader asset was not imported: " + ShaderPath);
            if (shader.name != ShaderName)
                throw new InvalidOperationException("Unexpected shader name: " + shader.name);

            Material eyelidMaterial = CreateOrUpdateEyelidMaterial(shader);
            Texture2D checker = CreateOrUpdateCheckerTexture();
            Material floorMaterial = CreateOrUpdateMaterial("M_ScreenBlink_FloorCheck.mat",
                "M_ScreenBlink_FloorCheck", material =>
                {
                    material.mainTexture = checker;
                    material.mainTextureScale = new Vector2(2.2f, 11f);
                    material.color = Color.white;
                    material.SetFloat("_Metallic", 0.08f);
                    material.SetFloat("_Glossiness", 0.66f);
                });

            Material wall = CreateOrUpdateMaterial("M_ScreenBlink_Wall.mat",
                "M_ScreenBlink_Wall", material =>
                {
                    material.color = new Color(0.045f, 0.055f, 0.075f);
                    material.SetFloat("_Metallic", 0.15f);
                    material.SetFloat("_Glossiness", 0.32f);
                });
            Material rib = CreateOrUpdateMaterial("M_ScreenBlink_Rib.mat",
                "M_ScreenBlink_Rib", material =>
                {
                    material.color = new Color(0.10f, 0.075f, 0.055f);
                    material.SetFloat("_Metallic", 0.30f);
                    material.SetFloat("_Glossiness", 0.52f);
                });
            Material pedestal = CreateOrUpdateMaterial("M_ScreenBlink_Pedestal.mat",
                "M_ScreenBlink_Pedestal", material =>
                {
                    material.color = new Color(0.030f, 0.036f, 0.052f);
                    material.SetFloat("_Metallic", 0.55f);
                    material.SetFloat("_Glossiness", 0.72f);
                });
            Material metal = CreateOrUpdateMaterial("M_ScreenBlink_Metal.mat",
                "M_ScreenBlink_Metal", material =>
                {
                    material.color = new Color(0.13f, 0.15f, 0.18f);
                    material.SetFloat("_Metallic", 0.88f);
                    material.SetFloat("_Glossiness", 0.86f);
                });
            Material amber = CreateOrUpdateMaterial("M_ScreenBlink_EmissiveAmber.mat",
                "M_ScreenBlink_EmissiveAmber", material =>
                {
                    material.color = Color.black;
                    ConfigureEmission(material, new Color(1f, 0.42f, 0.10f) * 2.4f);
                });
            Material cyan = CreateOrUpdateMaterial("M_ScreenBlink_EmissiveCyan.mat",
                "M_ScreenBlink_EmissiveCyan", material =>
                {
                    material.color = Color.black;
                    ConfigureEmission(material, new Color(0.10f, 0.68f, 1f) * 2.0f);
                });
            Material portal = CreateOrUpdateMaterial("M_ScreenBlink_Portal.mat",
                "M_ScreenBlink_Portal", material =>
                {
                    material.color = Color.black;
                    ConfigureEmission(material, new Color(1f, 0.78f, 0.46f) * 3.4f);
                });
            Material warmSphere = CreateOrUpdateMaterial("M_ScreenBlink_WarmSphere.mat",
                "M_ScreenBlink_WarmSphere", material =>
                {
                    material.color = new Color(0.32f, 0.16f, 0.07f);
                    material.SetFloat("_Metallic", 0.65f);
                    material.SetFloat("_Glossiness", 0.78f);
                    ConfigureEmission(material, new Color(1f, 0.28f, 0.04f) * 0.35f);
                });

            if (originalWasDemo)
            {
                holdScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SetActiveScene(holdScene);
                if (!EditorSceneManager.CloseScene(originalScene, true))
                    throw new InvalidOperationException("Failed to unload the clean demo scene before rebuild.");
            }

            CreateDemoScene(shader, eyelidMaterial, floorMaterial, wall, rib, pedestal, metal,
                amber, cyan, portal, warmSphere);

            report.sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            report.shaderGuid = AssetDatabase.AssetPathToGUID(ShaderPath);
            report.materialGuid = AssetDatabase.AssetPathToGUID(MaterialPath);
            report.pass = true;
        }
        catch (Exception exception)
        {
            report.pass = false;
            report.error = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath)
            {
                Scene active = EditorSceneManager.GetActiveScene();
                if (active.IsValid() && active.isLoaded)
                    EditorSceneManager.CloseScene(active, true);
            }

            if (holdScene.IsValid() && holdScene.isLoaded)
            {
                Scene reopened = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                EditorSceneManager.SetActiveScene(reopened);
                EditorSceneManager.CloseScene(holdScene, true);
            }
            else if (originalScene.IsValid() && originalScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(originalScene);
            }

            settings.Restore();
            report.activeSceneAfter = EditorSceneManager.GetActiveScene().path;
            report.activeSceneDirtyAfter = EditorSceneManager.GetActiveScene().isDirty;

            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            string reportPath = Path.Combine(evidenceDir, "build_report.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            Debug.Log("[ScreenBlinkDemoBuilder] " + (report.pass ? "PASS" : "FAIL")
                + " report=" + reportPath);
        }

        return report.pass;
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Effects");
        EnsureFolder(Root);
        EnsureFolder(Root + "/Runtime");
        EnsureFolder(Root + "/Editor");
        EnsureFolder(Root + "/Shaders");
        EnsureFolder(Root + "/Materials");
        EnsureFolder(Root + "/Textures");
        EnsureFolder(Root + "/Demo");
        EnsureFolder(Root + "/ThirdParty");
        EnsureFolder(Root + "/ThirdParty/Eye-Shader");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            throw new InvalidOperationException("Invalid folder path: " + path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material CreateOrUpdateEyelidMaterial(Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_ScreenBlink_Eyelid" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetFloat("_Closure", 0f);
        material.SetFloat("_Softness", 0.035f);
        material.SetFloat("_UpperArc", 0.06f);
        material.SetFloat("_LowerArc", 0.05f);
        material.SetFloat("_BlurPixels", 2.5f);
        material.SetFloat("_Vignette", 0.35f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static Material CreateOrUpdateMaterial(string fileName, string materialName,
        Action<Material> configure)
    {
        string path = Root + "/Materials/" + fileName;
        Shader standard = Shader.Find("Standard");
        if (standard == null)
            throw new InvalidOperationException("Built-in Standard shader is unavailable.");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(standard) { name = materialName };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != standard)
        {
            material.shader = standard;
        }

        configure(material);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void ConfigureEmission(Material material, Color emission)
    {
        material.SetColor("_EmissionColor", emission);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    private static Texture2D CreateOrUpdateCheckerTexture()
    {
        const int size = 512;
        const int tile = 64;
        Color dark = new Color(0.035f, 0.042f, 0.055f, 1f);
        Color warm = new Color(0.145f, 0.098f, 0.058f, 1f);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
        {
            name = "T_ScreenBlink_Checker",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 8
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool mortar = x % tile < 3 || y % tile < 3;
                bool light = ((x / tile) + (y / tile)) % 2 == 0;
                Color color = light ? warm : dark;
                if (mortar)
                    color = new Color(0.012f, 0.014f, 0.020f, 1f);
                float noise = Hash01(x, y) * 0.016f - 0.008f;
                color.r = Mathf.Clamp01(color.r + noise);
                color.g = Mathf.Clamp01(color.g + noise);
                color.b = Mathf.Clamp01(color.b + noise);
                pixels[y * size + x] = color;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(true, false);

        Directory.CreateDirectory(Path.GetDirectoryName(CheckerPath) ?? Root);
        File.WriteAllBytes(CheckerPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(CheckerPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(CheckerPath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("Checker texture importer missing: " + CheckerPath);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 8;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = size;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(CheckerPath);
        if (imported == null)
            throw new InvalidOperationException("Checker texture was not imported: " + CheckerPath);
        return imported;
    }

    private static float Hash01(int x, int y)
    {
        unchecked
        {
            uint value = (uint)(x * 374761393 + y * 668265263);
            value = (value ^ (value >> 13)) * 1274126177u;
            return (value & 0xFFFF) / 65535f;
        }
    }

    private static void CreateDemoScene(Shader shader, Material eyelidMaterial,
        Material floorMaterial, Material wall, Material rib, Material pedestal, Material metal,
        Material amber, Material cyan, Material portal, Material warmSphere)
    {
        Scene previous = EditorSceneManager.GetActiveScene();
        Scene demo = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            EditorSceneManager.SetActiveScene(demo);
            ConfigureRenderSettings();

            GameObject environment = new GameObject("Demo Environment");
            SceneManager.MoveGameObjectToScene(environment, demo);
            Transform env = environment.transform;

            AddCube(env, "Floor", new Vector3(0f, -0.1f, 5f),
                new Vector3(11f, 0.2f, 32f), floorMaterial);
            AddCube(env, "Ceiling", new Vector3(0f, 5.05f, 5f),
                new Vector3(11f, 0.15f, 32f), wall);
            AddCube(env, "Wall_L", new Vector3(-5.5f, 2.5f, 5f),
                new Vector3(0.25f, 5.2f, 32f), wall);
            AddCube(env, "Wall_R", new Vector3(5.5f, 2.5f, 5f),
                new Vector3(0.25f, 5.2f, 32f), wall);

            for (int i = 0; i < 8; i++)
            {
                float z = -7f + i * 3.6f;
                AddCube(env, "Column_L_" + i, new Vector3(-5.14f, 2.5f, z),
                    new Vector3(0.5f, 5.1f, 0.45f), rib);
                AddCube(env, "Column_R_" + i, new Vector3(5.14f, 2.5f, z),
                    new Vector3(0.5f, 5.1f, 0.45f), rib);
                AddCube(env, "ColumnLight_L_" + i, new Vector3(-4.87f, 2.5f, z),
                    new Vector3(0.04f, 3.8f, 0.055f), amber);
                AddCube(env, "ColumnLight_R_" + i, new Vector3(4.87f, 2.5f, z),
                    new Vector3(0.04f, 3.8f, 0.055f), amber);
            }

            for (int i = 0; i < 9; i++)
            {
                float z = -8.8f + i * 3.6f;
                AddCube(env, "CeilingBeam_" + i, new Vector3(0f, 4.8f, z),
                    new Vector3(10.2f, 0.18f, 0.28f), rib);
            }

            AddCube(env, "WallLight_L_Low", new Vector3(-5.26f, 1.15f, 5f),
                new Vector3(0.06f, 0.06f, 31.5f), amber);
            AddCube(env, "WallLight_L_High", new Vector3(-5.26f, 3.95f, 5f),
                new Vector3(0.06f, 0.06f, 31.5f), amber);
            AddCube(env, "WallLight_R_Low", new Vector3(5.26f, 1.15f, 5f),
                new Vector3(0.06f, 0.06f, 31.5f), amber);
            AddCube(env, "WallLight_R_High", new Vector3(5.26f, 3.95f, 5f),
                new Vector3(0.06f, 0.06f, 31.5f), amber);
            AddCube(env, "CeilingLight_L", new Vector3(-4.2f, 4.94f, 5f),
                new Vector3(0.06f, 0.04f, 31.5f), amber);
            AddCube(env, "CeilingLight_R", new Vector3(4.2f, 4.94f, 5f),
                new Vector3(0.06f, 0.04f, 31.5f), amber);

            AddCube(env, "FloorGuide_L", new Vector3(-0.85f, 0.012f, 5f),
                new Vector3(0.055f, 0.02f, 31.5f), cyan);
            AddCube(env, "FloorGuide_R", new Vector3(0.85f, 0.012f, 5f),
                new Vector3(0.055f, 0.02f, 31.5f), cyan);

            AddCube(env, "EndWall", new Vector3(0f, 2.5f, 21.1f),
                new Vector3(11.2f, 5.2f, 0.4f), wall);
            AddCylinder(env, "PortalRim", new Vector3(0f, 2.5f, 20.86f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(5.2f, 0.06f, 5.2f), pedestal);
            AddCylinder(env, "PortalDisk", new Vector3(0f, 2.5f, 20.72f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(4.6f, 0.04f, 4.6f), portal);

            AddCube(env, "PedestalBase", new Vector3(0f, 0.16f, 0f),
                new Vector3(1.8f, 0.32f, 1.8f), pedestal);
            AddCube(env, "PedestalStem", new Vector3(0f, 0.92f, 0f),
                new Vector3(0.72f, 1.15f, 0.72f), pedestal);
            AddCube(env, "PedestalTop", new Vector3(0f, 1.56f, 0f),
                new Vector3(2.05f, 0.12f, 2.05f), pedestal);
            AddCylinder(env, "PedestalRing", new Vector3(0f, 1.64f, 0f),
                Quaternion.identity, new Vector3(1.55f, 0.025f, 1.55f), cyan);
            GameObject hero = AddCube(env, "HeroCube", new Vector3(0f, 2.08f, 0f),
                new Vector3(0.62f, 0.62f, 0.62f), metal);
            hero.AddComponent<ScreenBlinkDemoOrbit>();

            AddSphere(env, "FloatSphere_Warm_A", new Vector3(-3.8f, 2.8f, 4.5f),
                Vector3.one * 0.55f, warmSphere);
            AddSphere(env, "FloatSphere_Metal_B", new Vector3(3.9f, 3.3f, 9f),
                Vector3.one * 0.7f, metal);
            AddSphere(env, "FloatSphere_Warm_C", new Vector3(-4.0f, 1.4f, 14f),
                Vector3.one * 0.5f, warmSphere);
            AddSphere(env, "FloatSphere_Metal_D", new Vector3(4.0f, 2.0f, 17f),
                Vector3.one * 0.6f, metal);

            AddDirectionalLight(demo, "Key Light", new Color(0.55f, 0.68f, 1f), 0.35f,
                Quaternion.Euler(42f, -28f, 0f));
            AddPointLight(env, "Warm Light Entry", new Vector3(0f, 3.7f, -3.5f),
                new Color(1f, 0.55f, 0.25f), 4f, 11f);
            AddPointLight(env, "Cool Light Mid", new Vector3(0f, 3.7f, 4.5f),
                new Color(0.18f, 0.62f, 1f), 3f, 10f);
            AddPointLight(env, "Warm Light Far", new Vector3(0f, 3.7f, 12f),
                new Color(1f, 0.5f, 0.22f), 4f, 11f);
            AddPointLight(env, "Portal Light", new Vector3(0f, 2.6f, 19f),
                new Color(1f, 0.66f, 0.35f), 6f, 10f);
            AddPointLight(env, "Pedestal Light", new Vector3(0f, 2.8f, 0f),
                new Color(0.2f, 0.75f, 1f), 2.5f, 6f);

            Camera camera = CreateCamera(demo);
            ScreenBlinkController controller = camera.gameObject.AddComponent<ScreenBlinkController>();
            AssignController(controller, shader, eyelidMaterial);
            controller.ResetTimeline();

            CreateUI(demo, controller);

            EditorSceneManager.MarkSceneDirty(demo);
            if (!EditorSceneManager.SaveScene(demo, ScenePath))
                throw new InvalidOperationException("Failed to save demo scene: " + ScenePath);
        }
        finally
        {
            if (demo.IsValid() && demo.isLoaded)
                EditorSceneManager.CloseScene(demo, true);
            if (previous.IsValid() && previous.isLoaded)
                EditorSceneManager.SetActiveScene(previous);
        }
    }

    private static void ConfigureRenderSettings()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.035f, 0.045f, 0.075f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 38f;
        RenderSettings.fogColor = new Color(0.015f, 0.02f, 0.035f);
        RenderSettings.reflectionIntensity = 0.38f;
    }

    private static Camera CreateCamera(Scene demo)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        SceneManager.MoveGameObjectToScene(cameraObject, demo);
        cameraObject.transform.position = new Vector3(0f, 1.7f, -9f);
        cameraObject.transform.rotation = Quaternion.identity;

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.008f, 0.012f, 0.022f);
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 80f;
        camera.allowHDR = false;
        camera.allowMSAA = true;
        camera.renderingPath = RenderingPath.Forward;
        cameraObject.AddComponent<AudioListener>();
        return camera;
    }

    private static void AssignController(ScreenBlinkController controller, Shader shader,
        Material eyelidMaterial)
    {
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("eyelidShader").objectReferenceValue = shader;
        serialized.FindProperty("eyelidMaterial").objectReferenceValue = eyelidMaterial;
        serialized.FindProperty("closure").floatValue = 0f;
        serialized.FindProperty("softness").floatValue = 0.035f;
        serialized.FindProperty("upperArc").floatValue = 0.06f;
        serialized.FindProperty("lowerArc").floatValue = 0.05f;
        serialized.FindProperty("blurPixels").floatValue = 2.5f;
        serialized.FindProperty("vignette").floatValue = 0.35f;
        serialized.FindProperty("closeSeconds").floatValue = 0.10f;
        serialized.FindProperty("closedHoldSeconds").floatValue = 0.035f;
        serialized.FindProperty("openSeconds").floatValue = 0.34f;
        serialized.FindProperty("autoIntervalSeconds").floatValue = 3.2f;
        serialized.FindProperty("slowMotionScale").floatValue = 0.25f;
        serialized.FindProperty("initialAutoDelaySeconds").floatValue = 1.2f;
        serialized.FindProperty("autoCycle").boolValue = true;
        serialized.FindProperty("slowMotion").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);
    }

    private static GameObject AddCube(Transform parent, string name, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        PrepareRenderer(go, material);
        return go;
    }

    private static GameObject AddCylinder(Transform parent, string name, Vector3 position,
        Quaternion rotation, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        PrepareRenderer(go, material);
        return go;
    }

    private static GameObject AddSphere(Transform parent, string name, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        PrepareRenderer(go, material);
        return go;
    }

    private static void PrepareRenderer(GameObject go, Material material)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
            Object.DestroyImmediate(collider);
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null)
            throw new InvalidOperationException("Primitive renderer missing: " + go.name);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static void AddDirectionalLight(Scene demo, string name, Color color,
        float intensity, Quaternion rotation)
    {
        GameObject go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, demo);
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.Soft;
        go.transform.rotation = rotation;
    }

    private static void AddPointLight(Transform parent, string name, Vector3 position,
        Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    private static void CreateUI(Scene demo, ScreenBlinkController controller)
    {
        GameObject canvasObject = new GameObject("ScreenBlinkDemoUI",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasObject, demo);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 540f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform panel = CreateRect("ControlPanel", canvasObject.transform,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(28f, 28f), new Vector2(420f, 160f));
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.025f, 0.035f, 0.05f, 0.86f);
        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();

        Image accent = CreateImage(panel, "Accent", new Color(0.95f, 0.58f, 0.18f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 3f));
        accent.raycastTarget = false;

        CreateText(panel, "Title", "SCREEN BLINK / TEST RIG", 14,
            new Color(0.98f, 0.72f, 0.30f), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(16f, -13f), new Vector2(230f, 20f));

        Text status = CreateText(panel, "Status", "OPEN   CLOSURE 0.00", 10,
            new Color(0.55f, 0.68f, 0.82f), TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-16f, -14f), new Vector2(150f, 18f));

        Button autoButton = CreateButton(panel, "AutoButton", "AUTO: ON",
            new Vector2(16f, -44f), new Vector2(124f, 30f));
        Button blinkButton = CreateButton(panel, "BlinkButton", "BLINK ONCE",
            new Vector2(148f, -44f), new Vector2(124f, 30f));
        Button slowButton = CreateButton(panel, "SlowButton", "SLOW: OFF",
            new Vector2(280f, -44f), new Vector2(124f, 30f));

        CreateText(panel, "ClosureCaption", "CLOSURE", 11,
            new Color(0.65f, 0.74f, 0.84f), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(16f, -90f), new Vector2(64f, 18f));
        Slider slider = CreateSlider(panel, "ClosureSlider",
            new Vector2(84f, -90f), new Vector2(250f, 22f));
        Text closureLabel = CreateText(panel, "ClosureValue", "0.000", 11,
            new Color(0.95f, 0.78f, 0.42f), TextAnchor.MiddleRight,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(342f, -90f), new Vector2(62f, 18f));
        CreateText(panel, "Hint", "SLIDER = MANUAL  /  FAST CLOSE, SLOW OPEN", 10,
            new Color(0.42f, 0.52f, 0.62f), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(16f, -126f), new Vector2(388f, 14f));

        ScreenBlinkDemoUI ui = canvasObject.AddComponent<ScreenBlinkDemoUI>();
        SerializedObject serialized = new SerializedObject(ui);
        serialized.FindProperty("controller").objectReferenceValue = controller;
        serialized.FindProperty("panelGroup").objectReferenceValue = group;
        serialized.FindProperty("autoButton").objectReferenceValue = autoButton;
        serialized.FindProperty("blinkButton").objectReferenceValue = blinkButton;
        serialized.FindProperty("slowButton").objectReferenceValue = slowButton;
        serialized.FindProperty("closureSlider").objectReferenceValue = slider;
        serialized.FindProperty("autoLabel").objectReferenceValue =
            autoButton.GetComponentInChildren<Text>();
        serialized.FindProperty("slowLabel").objectReferenceValue =
            slowButton.GetComponentInChildren<Text>();
        serialized.FindProperty("statusLabel").objectReferenceValue = status;
        serialized.FindProperty("closureLabel").objectReferenceValue = closureLabel;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ui);

        GameObject eventSystem = new GameObject("EventSystem",
            typeof(EventSystem), typeof(StandaloneInputModule));
        SceneManager.MoveGameObjectToScene(eventSystem, demo);
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static Image CreateImage(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot,
            anchoredPosition, sizeDelta);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string content, int fontSize,
        Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot,
            anchoredPosition, sizeDelta);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = GetFont();
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.text = content;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label,
        Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), anchoredPosition, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.10f, 0.14f, 0.18f, 1f);
        colors.highlightedColor = new Color(0.18f, 0.24f, 0.30f, 1f);
        colors.pressedColor = new Color(0.95f, 0.58f, 0.18f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.08f, 0.09f, 0.11f, 0.6f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        CreateText(rect, "Label", label, 12, new Color(0.82f, 0.90f, 1f),
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        return button;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPosition,
        Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), anchoredPosition, size);
        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0f;

        CreateImage(rect, "Background", new Color(0.10f, 0.14f, 0.18f, 1f),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(0f, 6f));

        RectTransform fillArea = CreateRect("Fill Area", rect, new Vector2(0f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(-16f, 8f));
        Image fill = CreateImage(fillArea, "Fill", new Color(0.95f, 0.58f, 0.18f, 1f),
            Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        slider.fillRect = fill.rectTransform;

        RectTransform handleArea = CreateRect("Handle Slide Area", rect,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-16f, 0f));
        Image handle = CreateImage(handleArea, "Handle", new Color(0.98f, 0.78f, 0.38f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(14f, 18f));
        handle.raycastTarget = true;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        return slider;
    }

    private static Font GetFont()
    {
        if (cachedFont != null)
            return cachedFont;
        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (cachedFont == null)
            cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "DejaVu Sans", "Liberation Sans" }, 14);
        return cachedFont;
    }

    private static string GetEvidenceDirectory(string label)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-screenBlinkEvidence")
                return args[i + 1];
        }
        return Path.Combine("/tmp/opencode", "screen_blink_demo_20261129_" + label + "_"
            + DateTime.Now.ToString("HHmmss"));
    }

    private sealed class RenderSettingsSnapshot
    {
        private Material skybox;
        private AmbientMode ambientMode;
        private Color ambientLight;
        private bool fog;
        private FogMode fogMode;
        private float fogStart;
        private float fogEnd;
        private Color fogColor;
        private float reflectionIntensity;

        public static RenderSettingsSnapshot Capture()
        {
            return new RenderSettingsSnapshot
            {
                skybox = RenderSettings.skybox,
                ambientMode = RenderSettings.ambientMode,
                ambientLight = RenderSettings.ambientLight,
                fog = RenderSettings.fog,
                fogMode = RenderSettings.fogMode,
                fogStart = RenderSettings.fogStartDistance,
                fogEnd = RenderSettings.fogEndDistance,
                fogColor = RenderSettings.fogColor,
                reflectionIntensity = RenderSettings.reflectionIntensity
            };
        }

        public void Restore()
        {
            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.fogColor = fogColor;
            RenderSettings.reflectionIntensity = reflectionIntensity;
        }
    }

    [Serializable]
    private sealed class ScreenBlinkBuildReport
    {
        public bool pass;
        public string error;
        public string started;
        public string finished;
        public string projectRoot;
        public string unityVersion;
        public string renderPipeline;
        public string colorSpace;
        public string evidenceDirectory;
        public string scenePath;
        public string sceneGuid;
        public string shaderGuid;
        public string materialGuid;
        public string activeSceneBefore;
        public bool activeSceneDirtyBefore;
        public string activeSceneAfter;
        public bool activeSceneDirtyAfter;
    }
}
