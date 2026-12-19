using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PonyMagicReuseReview
{
    private const string PrefabPath = "Assets/Effects/PonyMagic/Prefabs/PonyMagicEdge.prefab";
    private const int EvidenceLayer = 31;

    public static void RunCli()
    {
        string output = null;
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == "-ponyMagicOutput" && i + 1 < arguments.Length)
            {
                output = arguments[i + 1];
                break;
            }
        }

        var cli = new CliResult
        {
            output = output,
            started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")
        };
        try
        {
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException(
                    "Missing -ponyMagicOutput <directory>.");
            Directory.CreateDirectory(output);
            string buildOutput = Path.Combine(output, "build");
            string reuseOutput = Path.Combine(output, "reuse");
            Directory.CreateDirectory(buildOutput);
            Directory.CreateDirectory(reuseOutput);

            EditorSceneManager.OpenScene(
                "Assets/Effects/PonyMagic/Demo/PonyMagicEdgeDemo.unity",
                OpenSceneMode.Single);
            PonyMagicBuilder.BuildFromBridge(buildOutput);
            Run(reuseOutput);
            cli.buildReport = Path.Combine(buildOutput, "report.json");
            cli.reuseReport = Path.Combine(reuseOutput, "report.json");
            cli.buildPass = ReportPass(cli.buildReport);
            cli.reusePass = ReportPass(cli.reuseReport);
            cli.pass = cli.buildPass && cli.reusePass;
        }
        catch (Exception exception)
        {
            cli.error = exception.ToString();
            cli.pass = false;
        }
        finally
        {
            cli.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "cli_result.json"),
                    JsonUtility.ToJson(cli, true));
            }
            EditorApplication.Exit(cli.pass ? 0 : 1);
        }
    }

    public static void Run(string output)
    {
        Directory.CreateDirectory(output);
        var report = new ReuseReport
        {
            output = output,
            started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            note = "Editor Camera.Render only; Play mode was not used."
        };
        Scene active = EditorSceneManager.GetActiveScene();
        report.activeSceneBefore = active.path;
        report.activeSceneDirtyBefore = active.isDirty;

        Scene preview = default;
        GameObject root = null;
        Camera camera = null;
        RenderTexture rt = null;
        Material sourceMaterial = null;
        Texture2D firstCube = null;
        Texture2D sphere = null;
        Texture2D returnCube = null;
        Texture2D billboard0 = null;
        Texture2D billboard18 = null;
        PonyMagicEdgeEffect effect = null;
        int originalBillboardCount = 0;
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Prefab missing: " + PrefabPath);

            preview = EditorSceneManager.NewPreviewScene();
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            effect = root.GetComponentInChildren<PonyMagicEdgeEffect>(true);
            if (effect == null) throw new InvalidOperationException("PonyMagicEdgeEffect missing.");

            SerializedObject effectSerialized = new SerializedObject(effect);
            report.defaultAutoFindTarget =
                effectSerialized.FindProperty("autoFindTarget").boolValue;
            report.defaultUseTargetMesh =
                effectSerialized.FindProperty("useTargetMesh").boolValue;
            originalBillboardCount =
                effectSerialized.FindProperty("billboardCount").intValue;

            Transform silhouette = root.transform.Find("Magic_Silhouette");
            if (silhouette == null)
                throw new InvalidOperationException("Magic_Silhouette missing.");

            Mesh cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Mesh sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Shader sourceShader = Shader.Find("Standard");
            if (cubeMesh == null || sphereMesh == null || sourceShader == null)
                throw new InvalidOperationException("Built-in mesh or Standard shader missing.");

            sourceMaterial = new Material(sourceShader)
            {
                name = "PonyMagic_ReuseReview_Source",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                color = new Color(0.055f, 0.035f, 0.075f, 1f)
            };
            GameObject targetObject = new GameObject("AutoDetectedTarget");
            targetObject.transform.SetParent(silhouette, false);
            MeshFilter targetFilter = targetObject.AddComponent<MeshFilter>();
            MeshRenderer targetRenderer = targetObject.AddComponent<MeshRenderer>();
            targetFilter.sharedMesh = cubeMesh;
            targetRenderer.sharedMaterial = sourceMaterial;

            SetLayerRecursively(root, EvidenceLayer);

            GameObject cameraObject = new GameObject("PonyMagic_ReuseReview_Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.006f, 0.026f);
            camera.allowHDR = true;
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 50f;
            camera.cullingMask = 1 << EvidenceLayer;
            camera.scene = preview;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
            cameraObject.transform.position = new Vector3(0f, 0.2f, -3.5f);
            cameraObject.transform.LookAt(Vector3.zero);

            rt = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            rt.Create();
            camera.targetTexture = rt;
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 1f);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 2.5f);
            effectSerialized.FindProperty("speed").floatValue = 0f;
            effectSerialized.ApplyModifiedPropertiesWithoutUndo();
            effect.Rebuild();
            report.animationSpeed = 0f;

            firstCube = Render(camera, rt, output, "reuse_cube.png");
            PonyMagicRoBorgPixelProbe.CaptureBuffers(effect, output, "firstCube");
            report.boundTargetAfterFirstRender =
                ReferenceEquals(effect.BoundTargetRenderer, targetRenderer);

            targetFilter.sharedMesh = sphereMesh;
            sphere = Render(camera, rt, output, "reuse_sphere.png");
            report.screenMeshAfterSphere =
                ReferenceEquals(ReadPrivateScreenMesh(effect), sphereMesh);
            targetFilter.sharedMesh = cubeMesh;
            returnCube = Render(camera, rt, output, "reuse_cube_return.png");
            PonyMagicRoBorgPixelProbe.CaptureBuffers(effect, output, "returnCube");
            report.screenMeshAfterCubeReturn =
                ReferenceEquals(ReadPrivateScreenMesh(effect), cubeMesh);

            report.cubePath = Path.Combine(output, "reuse_cube.png");
            report.spherePath = Path.Combine(output, "reuse_sphere.png");
            report.returnCubePath = Path.Combine(output, "reuse_cube_return.png");
            report.sphereVsCubeChangedPixels = ComparePixels(firstCube, sphere, 8);
            report.returnVsCubeChangedPixels = ComparePixels(firstCube, returnCube, 1);
            report.autoDetectPass = report.boundTargetAfterFirstRender &&
                report.screenMeshAfterSphere &&
                report.screenMeshAfterCubeReturn &&
                targetFilter.sharedMesh == cubeMesh &&
                report.sphereVsCubeChangedPixels >= 20 &&
                report.returnVsCubeChangedPixels == 0;

            effectSerialized.Update();
            SerializedProperty billboardCount =
                effectSerialized.FindProperty("billboardCount");
            billboardCount.intValue = 0;
            effectSerialized.ApplyModifiedPropertiesWithoutUndo();
            effect.Rebuild();
            billboard0 = Render(camera, rt, output, "reuse_billboard_00.png");
            report.billboardActiveCount0 = effect.ActiveBillboardCount;

            effectSerialized.Update();
            billboardCount = effectSerialized.FindProperty("billboardCount");
            billboardCount.intValue = 18;
            effectSerialized.ApplyModifiedPropertiesWithoutUndo();
            effect.Rebuild();
            billboard18 = Render(camera, rt, output, "reuse_billboard_18.png");
            report.billboardActiveCount18 = effect.ActiveBillboardCount;
            report.registeredCameraCount = effect.RegisteredCameraCount;

            report.billboard0Path = Path.Combine(output, "reuse_billboard_00.png");
            report.billboard18Path = Path.Combine(output, "reuse_billboard_18.png");
            report.billboardChangedPixels = ComparePixels(billboard0, billboard18, 8);
            report.billboardPass =
                report.billboardActiveCount0 == 0 &&
                report.billboardActiveCount18 == 18 &&
                report.registeredCameraCount >= 1 &&
                report.billboardChangedPixels >= 10;
            AddBillboardDiagnostics(effect, camera, output, report, billboard0);

            report.sourceMeshUnchanged = targetFilter.sharedMesh == cubeMesh;
            report.sourceMaterialUnchanged =
                ReferenceEquals(targetRenderer.sharedMaterial, sourceMaterial) &&
                sourceMaterial.color == new Color(0.055f, 0.035f, 0.075f, 1f);

            effectSerialized.Update();
            effectSerialized.FindProperty("billboardCount").intValue =
                originalBillboardCount;
            effectSerialized.ApplyModifiedPropertiesWithoutUndo();
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
        }
        finally
        {
            try
            {
                Shader.SetGlobalFloat("_PonyMagicUsePreview", 0f);
                Shader.SetGlobalFloat("_PonyMagicPreviewTime", -1f);
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = null;
                DestroyTexture(firstCube);
                DestroyTexture(sphere);
                DestroyTexture(returnCube);
                DestroyTexture(billboard0);
                DestroyTexture(billboard18);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (sourceMaterial != null) Object.DestroyImmediate(sourceMaterial);
                if (camera != null) Object.DestroyImmediate(camera.gameObject);
                if (root != null) Object.DestroyImmediate(root);
                if (preview.IsValid() && preview.isLoaded)
                    EditorSceneManager.ClosePreviewScene(preview);
                report.cleanupComplete = true;
            }
            catch (Exception cleanupException)
            {
                report.cleanupComplete = false;
                report.error += (report.error.Length > 0 ? "\n" : "") +
                    cleanupException;
            }

            Scene after = EditorSceneManager.GetActiveScene();
            report.activeSceneAfter = after.path;
            report.activeSceneDirtyAfter = after.isDirty;
            report.activeScenePreserved =
                report.activeSceneBefore == report.activeSceneAfter &&
                report.activeSceneDirtyBefore == report.activeSceneDirtyAfter;
            report.pass = report.defaultAutoFindTarget && report.defaultUseTargetMesh &&
                report.autoDetectPass && report.billboardPass &&
                report.sourceMeshUnchanged && report.sourceMaterialUnchanged &&
                report.activeScenePreserved && report.cleanupComplete &&
                string.IsNullOrEmpty(report.error);
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            File.WriteAllText(Path.Combine(output, "report.json"),
                JsonUtility.ToJson(report, true));
        }
    }

    private static Texture2D Render(Camera camera, RenderTexture rt, string output, string name)
    {
        camera.Render();
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        texture.Apply(false);
        File.WriteAllBytes(Path.Combine(output, name), texture.EncodeToPNG());
        return texture;
    }

    private static int ComparePixels(Texture2D a, Texture2D b, int threshold)
    {
        if (a == null || b == null || a.width != b.width || a.height != b.height)
            return -1;
        Color32[] pa = a.GetPixels32();
        Color32[] pb = b.GetPixels32();
        int changed = 0;
        for (int i = 0; i < pa.Length; i++)
        {
            int difference = Math.Max(
                Math.Abs(pa[i].r - pb[i].r),
                Math.Max(Math.Abs(pa[i].g - pb[i].g), Math.Abs(pa[i].b - pb[i].b)));
            if (difference >= threshold) changed++;
        }
        return changed;
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;
        for (int i = 0; i < root.transform.childCount; i++)
            SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
    }

    private static void DestroyTexture(Texture2D texture)
    {
        if (texture != null) Object.DestroyImmediate(texture);
    }

    private static void AddBillboardDiagnostics(PonyMagicEdgeEffect effect, Camera camera,
        string output, ReuseReport report, Texture2D billboard0)
    {
        FieldInfo billboardMaterialField = typeof(PonyMagicEdgeEffect).GetField(
            "billboardMaterial", BindingFlags.Instance | BindingFlags.NonPublic);
        Material material = billboardMaterialField != null
            ? billboardMaterialField.GetValue(effect) as Material
            : null;
        if (material == null)
        {
            report.billboardShaderName = "<missing material>";
            return;
        }

        report.billboardShaderName = material.shader != null ? material.shader.name : "<null shader>";
        report.billboardPassCount = material.passCount;
        report.billboardHasCenter = material.HasProperty("_BillboardCenter");
        report.billboardHasRight = material.HasProperty("_BillboardRight");
        report.billboardHasUp = material.HasProperty("_BillboardUp");
        report.billboardIntensity =
            material.HasProperty("_Intensity") ? material.GetFloat("_Intensity") : float.NaN;
        report.billboardAlpha =
            material.HasProperty("_Alpha") ? material.GetFloat("_Alpha") : float.NaN;
        report.billboardDepthBias =
            material.HasProperty("_DepthBias") ? material.GetFloat("_DepthBias") : float.NaN;

        FieldInfo billboardMeshField = typeof(PonyMagicEdgeEffect).GetField(
            "billboardMesh", BindingFlags.Instance | BindingFlags.NonPublic);
        Mesh mesh = billboardMeshField != null
            ? billboardMeshField.GetValue(effect) as Mesh
            : null;
        report.billboardMeshVertexCount = mesh != null ? mesh.vertexCount : -1;

        FieldInfo billboardsField = typeof(PonyMagicEdgeEffect).GetField(
            "billboards", BindingFlags.Instance | BindingFlags.NonPublic);
        IList billboards = billboardsField != null
            ? billboardsField.GetValue(effect) as IList
            : null;
        FieldInfo screenTransformField = typeof(PonyMagicEdgeEffect).GetField(
            "screenMeshTransform", BindingFlags.Instance | BindingFlags.NonPublic);
        Transform screenTransform = screenTransformField != null
            ? screenTransformField.GetValue(effect) as Transform
            : null;
        if (billboards != null && billboards.Count > 0 && screenTransform != null)
        {
            object first = billboards[0];
            FieldInfo centerField = first.GetType().GetField(
                "localCenter", BindingFlags.Instance | BindingFlags.Public);
            Vector3 localCenter = centerField != null
                ? (Vector3)centerField.GetValue(first)
                : Vector3.zero;
            Vector3 worldCenter = screenTransform.TransformPoint(localCenter);
            Vector3 viewport = camera.WorldToViewportPoint(worldCenter);
            report.billboardFirstViewportPoint =
                string.Format("{0:F5},{1:F5},{2:F5}", viewport.x, viewport.y, viewport.z);
        }
        else
        {
            report.billboardFirstViewportPoint = "<unavailable>";
        }

        SerializedObject serialized = new SerializedObject(effect);
        SerializedProperty depthBias = serialized.FindProperty("maskDepthBias");
        float originalDepthBias = depthBias != null ? depthBias.floatValue : report.billboardDepthBias;
        Texture2D bypass = null;
        try
        {
            if (depthBias != null)
            {
                depthBias.floatValue = 1000f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            material.SetFloat("_DepthBias", 1000f);
            bypass = Render(camera, camera.targetTexture as RenderTexture, output,
                "reuse_billboard_depth_bypass.png");
            report.billboardDepthBypassPath =
                Path.Combine(output, "reuse_billboard_depth_bypass.png");
            report.billboardDepthBypassChangedPixels = ComparePixels(billboard0, bypass, 8);
        }
        finally
        {
            if (depthBias != null)
            {
                serialized.Update();
                depthBias = serialized.FindProperty("maskDepthBias");
                depthBias.floatValue = originalDepthBias;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            material.SetFloat("_DepthBias", originalDepthBias);
            DestroyTexture(bypass);
        }
    }

    private static Mesh ReadPrivateScreenMesh(PonyMagicEdgeEffect effect)
    {
        FieldInfo field = typeof(PonyMagicEdgeEffect).GetField(
            "screenMesh", BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null ? field.GetValue(effect) as Mesh : null;
    }

    private static bool ReportPass(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            CliReportHeader report =
                JsonUtility.FromJson<CliReportHeader>(File.ReadAllText(path));
            return report != null && report.pass;
        }
        catch
        {
            return false;
        }
    }

    [Serializable]
    private class CliReportHeader
    {
        public bool pass;
    }

    [Serializable]
    private class CliResult
    {
        public string output;
        public string started;
        public string finished;
        public string buildReport;
        public string reuseReport;
        public bool buildPass;
        public bool reusePass;
        public bool pass;
        public string error;
    }

    [Serializable]
    private class ReuseReport
    {
        public string output;
        public string started;
        public string finished;
        public string activeSceneBefore;
        public bool activeSceneDirtyBefore;
        public string activeSceneAfter;
        public bool activeSceneDirtyAfter;
        public bool activeScenePreserved;
        public bool defaultAutoFindTarget;
        public bool defaultUseTargetMesh;
        public bool boundTargetAfterFirstRender;
        public bool screenMeshAfterSphere;
        public bool screenMeshAfterCubeReturn;
        public string cubePath;
        public string spherePath;
        public string returnCubePath;
        public int sphereVsCubeChangedPixels;
        public int returnVsCubeChangedPixels;
        public bool autoDetectPass;
        public string billboard0Path;
        public string billboard18Path;
        public int billboardActiveCount0;
        public int billboardActiveCount18;
        public int registeredCameraCount;
        public int billboardChangedPixels;
        public bool billboardPass;
        public string billboardShaderName;
        public int billboardPassCount;
        public bool billboardHasCenter;
        public bool billboardHasRight;
        public bool billboardHasUp;
        public float billboardIntensity;
        public float billboardAlpha;
        public float billboardDepthBias;
        public int billboardMeshVertexCount;
        public string billboardFirstViewportPoint;
        public string billboardDepthBypassPath;
        public int billboardDepthBypassChangedPixels;
        public bool sourceMeshUnchanged;
        public bool sourceMaterialUnchanged;
        public float animationSpeed;
        public bool cleanupComplete;
        public bool pass;
        public string error;
        public string note;
    }
}
