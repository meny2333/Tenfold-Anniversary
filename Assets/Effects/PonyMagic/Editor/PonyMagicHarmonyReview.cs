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

public static class PonyMagicHarmonyReview
{
    const string SourcePrefabPath = "Assets/Levels/Canterlot/Prefabs/ElementsOfHarmony.prefab";
    const string EdgePrefabPath = "Assets/Effects/PonyMagic/Prefabs/PonyMagicEdge.prefab";
    const string PrefabPath = "Assets/Effects/PonyMagic/Prefabs/PonyMagicHarmony.prefab";
    const string ScenePath = "Assets/Effects/PonyMagic/Demo/PonyMagicHarmonyDemo.unity";
    const int Width = 900;
    const int Height = 506;
    const int Layer = 31;

    [MenuItem("DLMTP/Effects/Build and Review PonyMagic Harmony")]
    public static void RunMenu()
    {
        string output = Path.Combine(Path.GetTempPath(), "PonyMagicHarmonyReview");
        BuildAssets(output);
        Run(output);
    }

    public static void RunCli()
    {
        string output = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "-ponyMagicHarmonyOutput") output = args[i + 1];

        var cli = new CliResult { output = output };
        try
        {
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("Missing -ponyMagicHarmonyOutput <directory>.");
            Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene(
                "Assets/Effects/PonyMagic/Demo/PonyMagicEdgeDemo.unity",
                OpenSceneMode.Single);
            BuildAssets(output);
            cli.review = Run(output);
            cli.pass = cli.review.pass;
        }
        catch (Exception exception)
        {
            cli.error = exception.ToString();
            cli.pass = false;
        }
        finally
        {
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "cli_result.json"),
                    JsonUtility.ToJson(cli, true));
            }
            EditorApplication.Exit(cli.pass ? 0 : 1);
        }
    }

    public static void BuildAssets(string output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
        GameObject edge = AssetDatabase.LoadAssetAtPath<GameObject>(EdgePrefabPath);
        if (source == null || edge == null)
            throw new InvalidOperationException("Harmony source or PonyMagicEdge prefab is missing.");

        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = new GameObject("PonyMagicHarmony");
            SceneManager.MoveGameObjectToScene(root, preview);
            GameObject harmony = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
            harmony.name = "ElementsOfHarmony";
            harmony.transform.SetParent(root.transform, false);
            harmony.transform.localPosition = Vector3.zero;
            harmony.transform.localRotation = Quaternion.identity;
            harmony.transform.localScale = Vector3.one;

            PonyMagicEdgeEffect effect = root.AddComponent<PonyMagicEdgeEffect>();
            PonyMagicEdgeEffect template =
                edge.GetComponentInChildren<PonyMagicEdgeEffect>(true);
            if (template == null)
                throw new InvalidOperationException("PonyMagicEdgeEffect template is missing.");
            Configure(effect, template);
            effect.SetTargetRoot(harmony.transform);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (saved == null)
                throw new InvalidOperationException("Failed to save " + PrefabPath);
            AssetDatabase.SaveAssetIfDirty(saved);
        }
        finally
        {
            if (root != null) Object.DestroyImmediate(root);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
        }

        BuildScene();
    }

    static void Configure(PonyMagicEdgeEffect effect, PonyMagicEdgeEffect template)
    {
        var serialized = new SerializedObject(effect);
        SetColor(serialized, "magicColor", new Color(0.58f, 0.22f, 1f, 1f));
        SetColor(serialized, "hotColor", new Color(0.96f, 0.72f, 1f, 1f));
        SetFloat(serialized, "intensity", 2.2f);
        SetFloat(serialized, "edgeWidth", 0.030f);
        SetFloat(serialized, "speed", 0.85f);
        SetFloat(serialized, "noiseScale", 5.8f);
        SetFloat(serialized, "breakup", 0.40f);
        SetFloat(serialized, "filamentWidth", 0.042f);
        SetFloat(serialized, "opacity", 1f);
        SetFloat(serialized, "screenEdgeWidth", 0.032f);
        SetFloat(serialized, "screenEdgeSoftness", 0.024f);
        SetFloat(serialized, "screenNoiseScale", 6.2f);
        SetFloat(serialized, "screenBreakup", 0.42f);
        SetFloat(serialized, "screenFilamentDensity", 6f);
        SetFloat(serialized, "screenFilamentWidth", 0.042f);
        SetFloat(serialized, "billboardSpill", 0.05f);
        SetInt(serialized, "billboardCount", 0);
        SetFloat(serialized, "billboardSize", 0.07f);
        SetFloat(serialized, "bodyOpacity", 0.28f);
        SetFloat(serialized, "bodyIntensity", 0.35f);
        SetBool(serialized, "autoFindTarget", true);
        SetBool(serialized, "useTargetMesh", true);
        SetBool(serialized, "includeChildMeshes", true);
        SetBool(serialized, "useRoBorgGlow", true);
        SetInt(serialized, "renderMode", (int)PonyMagicEdgeEffect.RenderMode.ScreenSpace);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var source = new SerializedObject(template);
        foreach (string propertyName in new[]
                 {
                     "materialTemplate", "shaderOverride", "screenShaderOverride",
                     "screenMaterialTemplate", "maskShaderOverride", "maskMaterialTemplate",
                     "billboardShaderOverride", "billboardMaterialTemplate",
                     "roBorgTransformShader", "roBorgGlowShader",
                     "roBorgBridgeShader"
                 })
        {
            var target = serialized.FindProperty(propertyName);
            var value = source.FindProperty(propertyName);
            if (target != null && value != null)
                target.objectReferenceValue = value.objectReferenceValue;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildScene()
    {
        Scene prior = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            GameObject magic = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject clean = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            GameObject on = (GameObject)PrefabUtility.InstantiatePrefab(magic, scene);
            clean.name = "ElementsOfHarmony_OFF";
            on.name = "ElementsOfHarmony_ON";
            Bounds cleanBounds = Bounds(clean);
            float offset = cleanBounds.extents.x + 0.20f;
            clean.transform.position = new Vector3(-offset, 0f, 0f);
            on.transform.position = new Vector3(offset, 0f, 0f);

            GameObject cameraObject = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.014f, 0.060f, 1f);
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;
            Frame(camera, Bounds(clean, on), new Vector3(0.16f, 0.06f, 1f), 0.80f);

            GameObject lightObject = new GameObject("Directional Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.84f);
            light.intensity = 1.35f;
            lightObject.transform.rotation = Quaternion.Euler(28f, -152f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save " + ScenePath);
        }
        finally
        {
            if (prior.IsValid() && prior.isLoaded) SceneManager.SetActiveScene(prior);
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static ReviewReport Run(string output)
    {
        Directory.CreateDirectory(output);
        var report = new ReviewReport
        {
            output = output,
            prefabPath = PrefabPath,
            scenePath = ScenePath,
            note = "Editor Camera.Render only; source Harmony prefab was loaded, not rebuilt."
        };
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject clean = null;
        GameObject magic = null;
        Camera camera = null;
        Light light = null;
        RenderTexture rt = null;
        Texture2D cleanFront = null;
        Texture2D offFront = null;
        Texture2D onFront = null;
        Texture2D comparisonFront = null;
        Texture2D offOblique = null;
        Texture2D onOblique = null;
        Texture2D mask = null;
        Material maskMaterial = null;
        Material[] originalMaterials = null;
        float exposure = Shader.GetGlobalFloat("_CanterlotEV");
        try
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (source == null || prefab == null)
                throw new InvalidOperationException("Harmony review prefab is missing.");
            clean = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
            magic = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            PonyMagicEdgeEffect effect = magic.GetComponent<PonyMagicEdgeEffect>();
            if (effect == null) throw new InvalidOperationException("Parent PonyMagicEdgeEffect is missing.");
            report.boundTargetMeshCount = effect.BoundTargetMeshCount;
            SetLayer(clean, Layer);
            SetLayer(magic, Layer);
            Bounds cleanBounds = Bounds(clean);
            float offset = cleanBounds.extents.x + 0.20f;
            clean.transform.position = new Vector3(-offset, 0f, 0f);
            magic.transform.position = new Vector3(offset, 0f, 0f);
            Bounds all = Bounds(clean, magic);

            GameObject cameraObject = new GameObject("HarmonyReviewCamera");
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.014f, 0.060f, 1f);
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;
            camera.cullingMask = 1 << Layer;
            camera.scene = preview;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);

            GameObject lightObject = new GameObject("HarmonyReviewLight");
            SceneManager.MoveGameObjectToScene(lightObject, preview);
            light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.84f);
            light.intensity = 1.35f;
            light.cullingMask = 1 << Layer;
            lightObject.transform.rotation = Quaternion.Euler(28f, -152f, 0f);

            Shader.SetGlobalFloat("_CanterlotEV", 0f);
            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            rt.Create();
            camera.targetTexture = rt;

            clean.SetActive(true);
            magic.SetActive(false);
            Frame(camera, all, new Vector3(0.16f, 0.06f, 1f), 0.80f);
            cleanFront = Render(camera, rt, output, "clean_front.png");
            clean.SetActive(false);
            magic.SetActive(true);

            effect.SetIntensity(0f);
            Frame(camera, all, new Vector3(0.16f, 0.06f, 1f), 0.80f);
            offFront = Render(camera, rt, output, "magic_off_front.png");
            effect.SetIntensity(2.2f);
            onFront = Render(camera, rt, output, "magic_on_front.png");
            clean.SetActive(true);
            comparisonFront = Render(camera, rt, output, "comparison_front.png");
            clean.SetActive(false);
            report.frontChangedPixels = ChangedPixels(offFront, onFront, 8);

            effect.SetIntensity(0f);
            Frame(camera, all, new Vector3(0.30f, 0.08f, 1f), 0.80f);
            offOblique = Render(camera, rt, output, "magic_off_oblique.png");
            effect.SetIntensity(2.2f);
            onOblique = Render(camera, rt, output, "magic_on_oblique.png");
            report.obliqueChangedPixels = ChangedPixels(offOblique, onOblique, 8);

            effect.SetIntensity(0f);
            Frame(camera, all, new Vector3(0.16f, 0.06f, 1f), 0.80f);
            Renderer[] renderers = magic.GetComponentsInChildren<Renderer>(true);
            originalMaterials = renderers.Select(renderer => renderer.sharedMaterial).ToArray();
            Shader maskShader = Shader.Find(PonyMagicEdgeEffect.ScreenShaderName);
            if (maskShader == null) throw new InvalidOperationException("Screen mask shader is missing.");
            maskMaterial = new Material(maskShader)
            {
                name = "PonyMagicHarmony_Mask",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = maskMaterial;
            Texture2D rawMask = Render(camera, rt, output, "magic_mask_raw.png");
            mask = WhiteMask(rawMask);
            Object.DestroyImmediate(rawMask);
            Save(mask, Path.Combine(output, "magic_mask.png"));
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = originalMaterials[i];
            report.maskPixels = CountWhite(mask);
            report.sourcePrefab = SourcePrefabPath;
            report.cleanPath = Path.Combine(output, "clean_front.png");
            report.offFrontPath = Path.Combine(output, "magic_off_front.png");
            report.onFrontPath = Path.Combine(output, "magic_on_front.png");
            report.comparisonPath = Path.Combine(output, "comparison_front.png");
            report.offObliquePath = Path.Combine(output, "magic_off_oblique.png");
            report.onObliquePath = Path.Combine(output, "magic_on_oblique.png");
            report.maskPath = Path.Combine(output, "magic_mask.png");
            report.pass = report.boundTargetMeshCount == 22 &&
                          report.maskPixels > Width * Height / 50 &&
                          report.frontChangedPixels > Width * Height / 50 &&
                          report.obliqueChangedPixels > Width * Height / 80 &&
                          new[] { report.cleanPath, report.offFrontPath, report.onFrontPath,
                              report.comparisonPath,
                              report.offObliquePath, report.onObliquePath, report.maskPath }
                              .All(path => File.Exists(path) && new FileInfo(path).Length > 0);
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
            report.pass = false;
        }
        finally
        {
            Shader.SetGlobalFloat("_CanterlotEV", exposure);
            if (camera != null) camera.targetTexture = null;
            RenderTexture.active = null;
            if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
            Destroy(cleanFront); Destroy(offFront); Destroy(onFront); Destroy(comparisonFront);
            Destroy(offOblique); Destroy(onOblique); Destroy(mask);
            if (maskMaterial != null) Object.DestroyImmediate(maskMaterial);
            if (clean != null) Object.DestroyImmediate(clean);
            if (magic != null) Object.DestroyImmediate(magic);
            if (camera != null) Object.DestroyImmediate(camera.gameObject);
            if (light != null) Object.DestroyImmediate(light.gameObject);
            if (preview.IsValid() && preview.isLoaded) EditorSceneManager.ClosePreviewScene(preview);
            File.WriteAllText(Path.Combine(output, "report.json"), JsonUtility.ToJson(report, true));
        }
        return report;
    }

    static Texture2D Render(Camera camera, RenderTexture rt, string output, string name)
    {
        camera.Render();
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        texture.Apply(false);
        Save(texture, Path.Combine(output, name));
        return texture;
    }

    static void Save(Texture2D texture, string path)
    {
        File.WriteAllBytes(path, texture.EncodeToPNG());
    }

    static Texture2D WhiteMask(Texture2D source)
    {
        var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false);
        Color32[] pixels = source.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = pixels[i].r > 127 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
        texture.SetPixels32(pixels);
        texture.Apply(false);
        return texture;
    }

    static int CountWhite(Texture2D texture)
    {
        return texture.GetPixels32().Count(pixel => pixel.r > 127);
    }

    static int ChangedPixels(Texture2D a, Texture2D b, int threshold)
    {
        Color32[] pa = a.GetPixels32();
        Color32[] pb = b.GetPixels32();
        int changed = 0;
        for (int i = 0; i < pa.Length; i++)
        {
            int delta = Math.Max(Math.Abs(pa[i].r - pb[i].r),
                Math.Max(Math.Abs(pa[i].g - pb[i].g), Math.Abs(pa[i].b - pb[i].b)));
            if (delta >= threshold) changed++;
        }
        return changed;
    }

    static Bounds Bounds(params GameObject[] roots)
    {
        bool found = false;
        var bounds = new Bounds(Vector3.zero, Vector3.one);
        foreach (Renderer renderer in roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true)))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return bounds;
    }

    static void Frame(Camera camera, Bounds bounds, Vector3 direction, float fill)
    {
        Vector3 forward = direction.normalized;
        float halfVertical = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * (Width / (float)Height));
        float vertical = bounds.extents.y / Mathf.Tan(halfVertical);
        float horizontal = bounds.extents.x / Mathf.Tan(halfHorizontal);
        float distance = Mathf.Max(vertical, horizontal) / fill + bounds.extents.z;
        camera.transform.position = bounds.center - forward * distance;
        camera.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    static void Destroy(Texture2D texture)
    {
        if (texture != null) Object.DestroyImmediate(texture);
    }

    static void SetFloat(SerializedObject serialized, string name, float value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null) throw new InvalidOperationException("Missing serialized field: " + name);
        property.floatValue = value;
    }

    static void SetInt(SerializedObject serialized, string name, int value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null) throw new InvalidOperationException("Missing serialized field: " + name);
        property.intValue = value;
    }

    static void SetBool(SerializedObject serialized, string name, bool value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null) throw new InvalidOperationException("Missing serialized field: " + name);
        property.boolValue = value;
    }

    static void SetColor(SerializedObject serialized, string name, Color value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null) throw new InvalidOperationException("Missing serialized field: " + name);
        property.colorValue = value;
    }

    [Serializable]
    public sealed class ReviewReport
    {
        public string output;
        public string prefabPath;
        public string scenePath;
        public string sourcePrefab;
        public string note;
        public int boundTargetMeshCount;
        public int maskPixels;
        public int frontChangedPixels;
        public int obliqueChangedPixels;
        public string cleanPath;
        public string offFrontPath;
        public string onFrontPath;
        public string comparisonPath;
        public string offObliquePath;
        public string onObliquePath;
        public string maskPath;
        public bool pass;
        public string error;
    }

    [Serializable]
    sealed class CliResult
    {
        public string output;
        public ReviewReport review;
        public bool pass;
        public string error;
    }
}
