using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PonyMagicHarmonyOcclusionReview
{
    const string PrefabPath = "Assets/Effects/PonyMagic/Prefabs/PonyMagicHarmony.prefab";
    const int Layer = 31, Width = 900, Height = 506;

    public static void RunCli()
    {
        string output = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "-ponyMagicOcclusionOutput") output = args[i + 1];
        var report = new Report { output = output, prefabPath = PrefabPath };
        try
        {
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("Missing -ponyMagicOcclusionOutput <directory>.");
            Directory.CreateDirectory(output);
            Run(output, report);
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
            report.pass = false;
        }
        finally
        {
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "report.json"),
                    JsonUtility.ToJson(report, true));
            }
        }
        EditorApplication.Exit(report.pass ? 0 : 1);
    }

    public static bool Run(string output)
    {
        var report = new Report
        {
            output = output,
            prefabPath = PrefabPath
        };
        try
        {
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException(
                    "Missing occlusion output directory.");
            Directory.CreateDirectory(output);
            Run(output, report);
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
            report.pass = false;
        }
        finally
        {
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "report.json"),
                    JsonUtility.ToJson(report, true));
            }
        }
        return report.pass;
    }

    static void Run(string output, Report report)
    {
        Scene preview = default;
        GameObject root = null, cube = null, cameraObject = null, lightObject = null;
        Camera camera = null;
        Light light = null;
        RenderTexture rt = null;
        Texture2D off = null, on = null, cubeMask = null, badgeMask = null;
        Material cubeMaterial = null, greenMaskMaterial = null, badgeMaskMaterial = null;
        Material[] sourceMaterials = null;
        PonyMagicEdgeEffect effect = null;
        float previewUse = Shader.GetGlobalFloat("_PonyMagicUsePreview");
        float previewTime = Shader.GetGlobalFloat("_PonyMagicPreviewTime");
        float exposure = Shader.GetGlobalFloat("_CanterlotEV");
        bool sourceMaterialsAssigned = false;
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Missing prefab: " + PrefabPath);
            preview = EditorSceneManager.NewPreviewScene();
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            effect = root.GetComponent<PonyMagicEdgeEffect>();
            if (effect == null) throw new InvalidOperationException("PonyMagicEdgeEffect missing.");
            effect.Rebuild();
            report.boundTargetMeshCount = effect.BoundTargetMeshCount;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("No source mesh renderers.");
            SetLayer(root, Layer);
            Bounds bounds = WorldBounds(renderers);

            cameraObject = new GameObject("PonyMagicOcclusionCamera");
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
            Frame(camera, bounds, 0.78f);

            lightObject = new GameObject("PonyMagicOcclusionLight");
            SceneManager.MoveGameObjectToScene(lightObject, preview);
            light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.84f);
            light.intensity = 1.35f;
            light.cullingMask = 1 << Layer;
            lightObject.transform.rotation = Quaternion.Euler(28f, -152f, 0f);

            cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "PonyMagicOcclusionCube";
            SceneManager.MoveGameObjectToScene(cube, preview);
            cube.layer = Layer;
            float depth = Mathf.Max(bounds.extents.z * 0.5f, 0.03f);
            cube.transform.position = new Vector3(
                bounds.center.x + bounds.extents.x * 0.5f, bounds.center.y,
                bounds.min.z - depth * 0.5f - Mathf.Max(0.01f, bounds.extents.z * 0.1f));
            cube.transform.localScale = new Vector3(
                bounds.extents.x * 1.04f, bounds.extents.y * 2.2f, depth);
            cubeMaterial = new Material(Shader.Find("Standard"))
            {
                name = "PonyMagicOcclusion_Green",
                color = new Color(0.04f, 0.72f, 0.08f, 1f)
            };
            MeshRenderer cubeRenderer = cube.GetComponent<MeshRenderer>();
            cubeRenderer.sharedMaterial = cubeMaterial;

            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            rt.Create();
            camera.targetTexture = rt;
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 1f);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 2.5f);
            Shader.SetGlobalFloat("_CanterlotEV", 0f);

            effect.SetIntensity(0f);
            off = Render(camera, rt, output, "occlusion_off.png");
            effect.SetIntensity(2.2f);
            on = Render(camera, rt, output, "occlusion_on.png");

            effect.SetIntensity(0f);
            foreach (MeshRenderer renderer in renderers) renderer.enabled = false;
            greenMaskMaterial = new Material(Shader.Find("Unlit/Color"))
            {
                name = "PonyMagicOcclusion_Mask",
                color = Color.green
            };
            cubeRenderer.sharedMaterial = greenMaskMaterial;
            camera.backgroundColor = Color.black;
            cubeMask = Render(camera, rt, output, "occlusion_mask_green.png");
            cubeRenderer.sharedMaterial = cubeMaterial;
            foreach (MeshRenderer renderer in renderers) renderer.enabled = true;

            cube.SetActive(false);
            badgeMaskMaterial = new Material(Shader.Find(PonyMagicEdgeEffect.ScreenShaderName))
            {
                name = "PonyMagicOcclusion_BadgeMask",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            sourceMaterials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                sourceMaterials[i] = renderers[i].sharedMaterial;
                renderers[i].sharedMaterial = badgeMaskMaterial;
            }
            sourceMaterialsAssigned = true;
            badgeMask = Render(camera, rt, output, "badge_mask.png");

            bool[] occluder = Erode(Threshold(cubeMask, true), Width, Height, 2);
            bool[] badge = Erode(Threshold(badgeMask, false), Width, Height, 2);
            int occludedBadge = IntersectionCount(occluder, badge);
            int occlusionChanged = ChangedCount(off, on, occluder, 8);
            int remainingChanged = ChangedCountExcept(off, on, badge, occluder, 8);
            SaveMask(occluder, Path.Combine(output, "occlusion_mask.png"));
            SaveMask(badge, Path.Combine(output, "badge_mask_eroded.png"));
            report.occluderInteriorPixels = Count(occluder);
            report.badgeInteriorPixels = Count(badge);
            report.occludedBadgePixels = occludedBadge;
            report.occlusionChangedPixels = occlusionChanged;
            report.remainingBadgeChangedPixels = remainingChanged;
            report.offPath = Path.Combine(output, "occlusion_off.png");
            report.onPath = Path.Combine(output, "occlusion_on.png");
            report.maskPath = Path.Combine(output, "occlusion_mask.png");
            report.pass = report.boundTargetMeshCount == 22 &&
                occludedBadge > 100 && Count(occluder) > 0 &&
                occlusionChanged == 0 && remainingChanged > 100;
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
            report.pass = false;
        }
        finally
        {
            Shader.SetGlobalFloat("_PonyMagicUsePreview", previewUse);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", previewTime);
            Shader.SetGlobalFloat("_CanterlotEV", exposure);
            if (sourceMaterialsAssigned && sourceMaterials != null)
            {
                MeshRenderer[] renderers = root == null ? new MeshRenderer[0] :
                    root.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length && i < sourceMaterials.Length; i++)
                    if (renderers[i] != null) renderers[i].sharedMaterial = sourceMaterials[i];
            }
            if (camera != null) camera.targetTexture = null;
            RenderTexture.active = null;
            Destroy(off); Destroy(on); Destroy(cubeMask); Destroy(badgeMask);
            if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
            if (cubeMaterial != null) Object.DestroyImmediate(cubeMaterial);
            if (greenMaskMaterial != null) Object.DestroyImmediate(greenMaskMaterial);
            if (badgeMaskMaterial != null) Object.DestroyImmediate(badgeMaskMaterial);
            if (root != null) Object.DestroyImmediate(root);
            if (cube != null) Object.DestroyImmediate(cube);
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (lightObject != null) Object.DestroyImmediate(lightObject);
            if (preview.IsValid() && preview.isLoaded)
                EditorSceneManager.ClosePreviewScene(preview);
            report.cleanupComplete = true;
        }
    }

    static Texture2D Render(Camera camera, RenderTexture rt, string output, string name)
    {
        camera.Render();
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        texture.Apply(false);
        File.WriteAllBytes(Path.Combine(output, name), texture.EncodeToPNG());
        return texture;
    }

    static void Frame(Camera camera, Bounds bounds, float fill)
    {
        float halfVertical = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * Width / (float)Height);
        float distance = Mathf.Max(bounds.extents.y / Mathf.Tan(halfVertical),
            bounds.extents.x / Mathf.Tan(halfHorizontal)) / fill + bounds.extents.z;
        camera.transform.position = bounds.center - Vector3.forward * distance;
        camera.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
    }

    static Bounds WorldBounds(MeshRenderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    static bool[] Threshold(Texture2D texture, bool green)
    {
        Color32[] pixels = texture.GetPixels32();
        var result = new bool[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
            result[i] = (green ? pixels[i].g : pixels[i].r) > 127;
        return result;
    }

    static bool[] Erode(bool[] source, int width, int height, int radius)
    {
        var result = new bool[source.Length];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool keep = true;
                for (int dy = -radius; dy <= radius && keep; dy++)
                    for (int dx = -radius; dx <= radius && keep; dx++)
                    {
                        int sx = x + dx, sy = y + dy;
                        keep = sx >= 0 && sx < width && sy >= 0 && sy < height &&
                               source[sy * width + sx];
                    }
                result[y * width + x] = keep;
            }
        return result;
    }

    static int ChangedCount(Texture2D a, Texture2D b, bool[] mask, int threshold)
    {
        Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
        int count = 0;
        for (int i = 0; i < mask.Length; i++)
            if (mask[i] && Delta(pa[i], pb[i]) >= threshold) count++;
        return count;
    }

    static int ChangedCountExcept(Texture2D a, Texture2D b, bool[] include, bool[] exclude,
        int threshold)
    {
        Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
        int count = 0;
        for (int i = 0; i < include.Length; i++)
            if (include[i] && !exclude[i] && Delta(pa[i], pb[i]) >= threshold) count++;
        return count;
    }

    static int Delta(Color32 a, Color32 b) => Math.Max(Math.Abs(a.r - b.r),
        Math.Max(Math.Abs(a.g - b.g), Math.Abs(a.b - b.b)));

    static int Count(bool[] mask)
    {
        int count = 0;
        foreach (bool value in mask) if (value) count++;
        return count;
    }

    static int IntersectionCount(bool[] a, bool[] b)
    {
        int count = 0;
        for (int i = 0; i < a.Length; i++) if (a[i] && b[i]) count++;
        return count;
    }

    static void SaveMask(bool[] mask, string path)
    {
        int width = Width, height = Height;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
        var pixels = new Color32[mask.Length];
        for (int i = 0; i < mask.Length; i++)
            pixels[i] = mask[i] ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
        texture.SetPixels32(pixels);
        texture.Apply(false);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    static void Destroy(Texture2D texture)
    {
        if (texture != null) Object.DestroyImmediate(texture);
    }

    [Serializable]
    sealed class Report
    {
        public string output;
        public string prefabPath;
        public string offPath;
        public string onPath;
        public string maskPath;
        public int boundTargetMeshCount;
        public int occluderInteriorPixels;
        public int badgeInteriorPixels;
        public int occludedBadgePixels;
        public int occlusionChangedPixels;
        public int remainingBadgeChangedPixels;
        public bool pass;
        public bool cleanupComplete;
        public string error;
        public string finished;
    }
}
