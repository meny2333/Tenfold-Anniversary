using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
public static class PonyMagicRoBorgPixelProbe
{
    private const int ProbeLayer = 31;
    public static bool Run(string output)
    {
        if (string.IsNullOrEmpty(output)) return false;
        Directory.CreateDirectory(output);
        var report = new ProbeReport { started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") };
        Scene activeBefore = EditorSceneManager.GetActiveScene();
        Scene preview = default;
        GameObject root = null, cameraObject = null, lightObject = null;
        Camera camera = null; RenderTexture rt = null; Material sourceMaterial = null;
        Texture2D on = null, off = null;
        PonyMagicEdgeEffect effect = null;
        float oldUse = Shader.GetGlobalFloat("_PonyMagicUsePreview"), oldPreviewTime =
            Shader.GetGlobalFloat("_PonyMagicPreviewTime"); int rtBefore = CountProbeRenderTextures();
        try
        {
            Shader standard = Shader.Find("Standard");
            Shader transform = Shader.Find(PonyMagicEdgeEffect.RoBorgTransformShaderName);
            Shader glow = Shader.Find(PonyMagicEdgeEffect.RoBorgGlowCompatShaderName);
            Shader bridge = Shader.Find(PonyMagicEdgeEffect.RoBorgBridgeShaderName);
            if (standard == null || transform == null || glow == null || bridge == null)
                throw new InvalidOperationException("Standard/Transform/Glow/Bridge shader missing.");
            preview = EditorSceneManager.NewPreviewScene();
            root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "PonyMagic_RoBorgProbe_Cube";
            SceneManager.MoveGameObjectToScene(root, preview);
            root.layer = ProbeLayer;
            Object.DestroyImmediate(root.GetComponent<BoxCollider>());
            sourceMaterial = new Material(standard)
            {
                name = "PonyMagic_RoBorgProbe_Source",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                color = new Color(0.035f, 0.02f, 0.055f, 1f)
            };
            root.GetComponent<MeshRenderer>().sharedMaterial = sourceMaterial;
            effect = root.AddComponent<PonyMagicEdgeEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("useRoBorgGlow").boolValue = true;
            serialized.FindProperty("bodyOpacity").floatValue = 0f;
            serialized.FindProperty("billboardCount").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            cameraObject = new GameObject("PonyMagic_RoBorgProbe_Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = true; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.004f, 0.018f);
            camera.allowHDR = true; camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.03f; camera.farClipPlane = 30f;
            camera.cullingMask = 1 << ProbeLayer;
            camera.scene = preview; camera.overrideSceneCullingMask =
                EditorSceneManager.GetSceneCullingMask(preview);
            cameraObject.transform.position = new Vector3(2.3f, 1.8f, -4.2f);
            cameraObject.transform.LookAt(Vector3.zero);
            lightObject = new GameObject("PonyMagic_RoBorgProbe_Light");
            SceneManager.MoveGameObjectToScene(lightObject, preview);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.cullingMask = 1 << ProbeLayer;
            lightObject.transform.rotation = Quaternion.Euler(32f, -28f, 0f);
            rt = new RenderTexture(320, 240, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB) { name = "PonyMagic_RoBorgPixelProbe_RT" };
            if (!rt.Create()) throw new InvalidOperationException("RenderTexture.Create failed.");
            camera.targetTexture = rt;
            Shader.SetGlobalFloat("_PonyMagicUsePreview", 1f);
            Shader.SetGlobalFloat("_PonyMagicPreviewTime", 2.5f);
            effect.Rebuild();
            Vector4 timeBeforeOn = Shader.GetGlobalVector("_Time");
            on = Render(camera, rt, Path.Combine(output, "upstream_on.png"));
            Vector4 timeAfterOn = Shader.GetGlobalVector("_Time");
            report.usesRoBorgGlow = effect.UsesRoBorgGlow;
            report.usesRoBorgGlowCompat = effect.UsesRoBorgGlowCompat;
            report.transformShader = effect.ActiveRoBorgTransformShaderName;
            report.glowShader = effect.ActiveRoBorgGlowShaderName;
            report.bridgeShader = effect.ActiveRoBorgBridgeShaderName;
            report.boundMeshes = effect.BoundTargetMeshCount; report.cameras = effect.RegisteredCameraCount;
            report.billboards = effect.ActiveBillboardCount;
            FieldInfo gradientField = typeof(PonyMagicEdgeEffect).GetField("magicGradientTexture",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Texture2D gradient = gradientField != null ? gradientField.GetValue(effect) as Texture2D : null;
            if (gradient == null) throw new InvalidOperationException("Runtime gradient missing.");
            Color[] colors = gradient.GetPixels();
            for (int i = 0; i < colors.Length; i++) colors[i].a = 0f;
            gradient.SetPixels(colors);
            gradient.Apply(false, false);
            Vector4 timeBeforeOff = Shader.GetGlobalVector("_Time");
            off = Render(camera, rt, Path.Combine(output, "upstream_off.png"));
            Vector4 timeAfterOff = Shader.GetGlobalVector("_Time");
            report.changedPixels = ComparePixels(on, off, 8);
            report.rtAfterRender = CountProbeRenderTextures();
            report.timeRestored = Same(timeBeforeOn, timeAfterOn) && Same(timeBeforeOff, timeAfterOff);
            report.timeTrace = Trace(timeBeforeOn, timeAfterOn, timeBeforeOff, timeAfterOff);
            report.cameraConfigurationPass = camera.enabled && camera.scene == preview &&
                camera.cullingMask == (1 << ProbeLayer) && light != null;
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
        }
        finally
        {
            try
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = null;
                DestroyTexture(on);
                DestroyTexture(off);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                DestroyObject(root); DestroyObject(sourceMaterial); DestroyObject(cameraObject);
                DestroyObject(lightObject);
                if (preview.IsValid() && preview.isLoaded) EditorSceneManager.ClosePreviewScene(preview);
                Shader.SetGlobalFloat("_PonyMagicUsePreview", oldUse);
                Shader.SetGlobalFloat("_PonyMagicPreviewTime", oldPreviewTime);
                report.timeAfterCleanup = Format(Shader.GetGlobalVector("_Time"));
            report.rtBefore = rtBefore; report.rtAfterCleanup = CountProbeRenderTextures();
                report.rtCleanupPass = report.rtAfterCleanup <= rtBefore;
                report.cleanupComplete = report.rtCleanupPass;
            }
            catch (Exception cleanupException)
            {
                report.cleanupComplete = false;
                report.error = (string.IsNullOrEmpty(report.error) ? "" : report.error + "\n") +
                               cleanupException;
            }
            Scene activeAfter = EditorSceneManager.GetActiveScene();
            report.activeScenePreserved = activeBefore.path == activeAfter.path &&
                                           activeBefore.isDirty == activeAfter.isDirty;
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            report.pass = string.IsNullOrEmpty(report.error) && report.cameraConfigurationPass &&
                report.usesRoBorgGlow &&
                report.usesRoBorgGlowCompat &&
                report.transformShader == PonyMagicEdgeEffect.RoBorgTransformShaderName &&
                report.glowShader == PonyMagicEdgeEffect.RoBorgGlowCompatShaderName &&
                report.bridgeShader == PonyMagicEdgeEffect.RoBorgBridgeShaderName &&
                report.boundMeshes == 1 && report.cameras >= 1 && report.billboards == 0 &&
                report.changedPixels > 100 && report.timeRestored &&
                report.cleanupComplete && report.activeScenePreserved;
            File.WriteAllText(Path.Combine(output, "pixel_probe.json"),
                JsonUtility.ToJson(report, true));
        }
        return report.pass;
    }
    private static Texture2D Render(Camera camera, RenderTexture rt, string path)
    {
        camera.Render();
        RenderTexture.active = rt;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
        texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        texture.Apply(false);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        return texture;
    }
    private static int ComparePixels(Texture2D a, Texture2D b, int threshold)
    {
        if (a == null || b == null || a.width != b.width || a.height != b.height) return -1;
        Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
        int changed = 0;
        for (int i = 0; i < pa.Length; i++) {
            int difference = Math.Max(Math.Abs(pa[i].r - pb[i].r),
                Math.Max(Math.Abs(pa[i].g - pb[i].g), Math.Abs(pa[i].b - pb[i].b)));
            if (difference >= threshold) changed++;
        }
        return changed;
    }
    private static int CountProbeRenderTextures()
    {
        RenderTexture[] textures = Resources.FindObjectsOfTypeAll<RenderTexture>();
        int count = 0;
        for (int i = 0; i < textures.Length; i++) {
            if (textures[i].name.StartsWith("PonyMagic_", StringComparison.Ordinal)) count++;
        }
        return count;
    }
    private static bool Same(Vector4 a, Vector4 b) =>
        Mathf.Abs(a.x - b.x) < 0.00001f && Mathf.Abs(a.y - b.y) < 0.00001f &&
        Mathf.Abs(a.z - b.z) < 0.00001f && Mathf.Abs(a.w - b.w) < 0.00001f;
    private static string Trace(Vector4 a, Vector4 b, Vector4 c, Vector4 d) =>
        $"{a.x:R},{a.y:R}|{b.x:R},{b.y:R}|{c.x:R},{c.y:R}|{d.x:R},{d.y:R}";
    private static string Format(Vector4 value) => $"{value.x:R},{value.y:R},{value.z:R},{value.w:R}";
    private static void DestroyTexture(Texture2D texture) => DestroyObject(texture);
    private static void DestroyObject(Object value) { if (value != null) Object.DestroyImmediate(value); }
    // Call after each Camera.Render from ReuseReview; the first call is the baseline.
    public static bool CaptureBuffers(PonyMagicEdgeEffect effect, string output, string label)
    {
        var report = new BufferCaptureReport { started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") };
        if (effect == null || string.IsNullOrEmpty(output)) {
            AppendError(ref report.error, "Effect/output missing."); return WriteBufferReport(output, label, report);
        }
        Directory.CreateDirectory(output);
        if (bufferOutput != output || bufferOwner != effect.GetInstanceID()) {
            bufferBaselines.Clear(); mipBaselines.Clear(); gradientBaseline = null;
            bufferOutput = output; bufferOwner = effect.GetInstanceID();
        }
        object registration = null;
        try {
            IList cameras = typeof(PonyMagicEdgeEffect).GetField("cameras",
                BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(effect) as IList;
            report.registrationCount = cameras != null ? cameras.Count : 0;
            report.usesRoBorgGlowCompat = effect.UsesRoBorgGlowCompat;
            if (report.registrationCount == 0) throw new InvalidOperationException("Camera registrations missing.");
            registration = cameras[0];
            report.cameraName = Field<Camera>(registration, "camera")?.name ?? "";
            Material transform = Field<Material>(registration, "roBorgTransformMaterial");
            report.materialName = transform != null ? transform.name : "";
            report.materialShader = transform != null && transform.shader != null ? transform.shader.name : "";
            report.transformSpeed = MaterialFloat(transform, "_Speed");
            report.transformFrequency = MaterialFloat(transform, "_Frequency");
            report.transformAmplitude = MaterialFloat(transform, "_Amplitude");
            report.glowUseInnerGradient =
                MaterialFloat(Field<Material>(registration, "roBorgGlowMaterial"), "_UseInnerGradient");
            report.zBufferParams = Format(Shader.GetGlobalVector("_ZBufferParams"));
            report.projectionParams = Format(Shader.GetGlobalVector("_ProjectionParams"));
            SerializedProperty componentSpeed = new SerializedObject(effect).FindProperty("speed");
            report.componentSpeed = componentSpeed != null ? componentSpeed.floatValue : float.NaN;
        } catch (Exception exception) { AppendError(ref report.error, exception.ToString()); }
        var entries = new List<BufferCaptureEntry>();
        if (registration != null) foreach (string fieldName in BufferFields) {
            var entry = new BufferCaptureEntry { buffer = fieldName };
            try {
                RenderTexture texture = Field<RenderTexture>(registration, fieldName);
                BufferSnapshot snapshot = Capture(texture, output, label, entry);
                BufferSnapshot baseline;
                if (bufferBaselines.TryGetValue(fieldName, out baseline)) Compare(snapshot, baseline, entry);
                else { bufferBaselines[fieldName] = snapshot; entry.baselineLabel = label; }
            } catch (Exception exception) { entry.error = exception.ToString(); }
            entries.Add(entry);
        }
        report.buffers = entries.ToArray();
        report.mips = registration != null ? CaptureMips(registration, output, label) : Array.Empty<MipCaptureEntry>();
        report.gradient = registration != null ? CaptureGradient(effect, output, label) : null;
        report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        int compared = 0; var different = new List<string>();
        foreach (BufferCaptureEntry entry in report.buffers) {
            AppendError(ref report.error, entry.error);
            if (entry.compared) {
                compared++;
                if (entry.sizeMismatch || entry.changedPixels > 0) different.Add(entry.buffer);
            }
        }
        var mipDifferent = new List<string>();
        foreach (MipCaptureEntry entry in report.mips) {
            AppendError(ref report.error, entry.error);
            if (entry.compared) {
                compared++;
                if (entry.sizeMismatch || entry.changedPixels > 0) mipDifferent.Add(entry.buffer);
            }
        }
        if (report.gradient != null) {
            AppendError(ref report.error, report.gradient.error);
            if (report.gradient.compared) {
                compared++;
                if (report.gradient.changedPixels > 0) different.Add("magicGradientTexture");
            }
        }
        report.differingBuffers = different.ToArray();
        report.mipDifferingBuffers = mipDifferent.ToArray();
        report.allHashesMatchBaseline =
            compared > 0 && different.Count == 0 && mipDifferent.Count == 0;
        report.pass = string.IsNullOrEmpty(report.error) && entries.Count == BufferFields.Length &&
                      report.mips.Length > 0 && report.gradient != null &&
                      string.IsNullOrEmpty(report.gradient.error);
        return WriteBufferReport(output, label, report);
    }
    private static readonly string[] BufferFields = {
        "maskTexture", "binaryMaskTexture", "distortedMaskTexture", "maskDepthTexture",
        "distortedMaskDepthTexture", "sceneDepthTexture", "glowTexture"
    };
    private static void AppendError(ref string error, string message) {
        if (!string.IsNullOrEmpty(message)) error = string.IsNullOrEmpty(error) ? message : error + "\n" + message;
    }
    private static readonly Dictionary<string, BufferSnapshot> bufferBaselines =
        new Dictionary<string, BufferSnapshot>();
    private static readonly Dictionary<string, BufferSnapshot> mipBaselines =
        new Dictionary<string, BufferSnapshot>();
    private static readonly int[] MipLevels = { 0, 2, 3, 4, 5 };
    private static GradientSnapshot gradientBaseline;
    private static string bufferOutput = "";
    private static int bufferOwner;
    private static T Field<T>(object owner, string name) where T : class =>
        owner == null ? null : owner.GetType().GetField(name)?.GetValue(owner) as T;
    private static float MaterialFloat(Material material, string property) =>
        material != null && material.HasProperty(property) ? material.GetFloat(property) : float.NaN;
    private static MipCaptureEntry[] CaptureMips(object registration, string output, string label)
    {
        var entries = new List<MipCaptureEntry>();
        foreach (string fieldName in new[] { "binaryMaskTexture", "distortedMaskTexture" }) {
            RenderTexture source = Field<RenderTexture>(registration, fieldName);
            foreach (int mip in MipLevels) {
                if (source == null || mip >= source.mipmapCount) continue;
                var entry = new MipCaptureEntry { buffer = fieldName + "@mip" + mip, mip = mip };
                RenderTexture copy = null;
                try {
                    int width = Math.Max(1, source.width >> mip);
                    int height = Math.Max(1, source.height >> mip);
                    copy = RenderTexture.GetTemporary(width, height, 0, source.format,
                        RenderTextureReadWrite.Linear);
                    copy.name = source.name + "_Mip" + mip;
                    Graphics.CopyTexture(source, 0, mip, copy, 0, 0);
                    var bufferEntry = new BufferCaptureEntry();
                    BufferSnapshot snapshot = Capture(copy, output, label, bufferEntry);
                    CopyEntry(entry, bufferEntry);
                    BufferSnapshot baseline;
                    if (mipBaselines.TryGetValue(entry.buffer, out baseline)) {
                        Compare(snapshot, baseline, bufferEntry);
                        CopyEntry(entry, bufferEntry);
                    } else {
                        mipBaselines[entry.buffer] = snapshot; entry.baselineLabel = label;
                    }
                } catch (Exception exception) { entry.error = exception.ToString(); }
                finally { if (copy != null) RenderTexture.ReleaseTemporary(copy); }
                entries.Add(entry);
            }
        }
        return entries.ToArray();
    }
    private static GradientCapture CaptureGradient(PonyMagicEdgeEffect effect, string output,
        string label)
    {
        var entry = new GradientCapture { buffer = "magicGradientTexture" };
        try {
            Texture2D gradient = typeof(PonyMagicEdgeEffect).GetField("magicGradientTexture",
                BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(effect) as Texture2D;
            if (gradient == null) throw new InvalidOperationException("Gradient missing.");
            entry.width = gradient.width; entry.height = gradient.height;
            entry.format = gradient.format.ToString();
            byte[] raw = Copy(gradient.GetRawTextureData<byte>());
            entry.hash = Hash(raw); entry.rawBytes = raw.Length;
            string extension = gradient.format == TextureFormat.RGBA32 ? ".png" : ".exr";
            entry.imagePath = Path.Combine(output, SafeLabel(label) + "__magicGradientTexture" + extension);
            File.WriteAllBytes(entry.imagePath, gradient.format == TextureFormat.RGBA32
                ? gradient.EncodeToPNG()
                : gradient.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
            var snapshot = new GradientSnapshot { label = label, hash = entry.hash,
                pixels = gradient.GetPixels32() };
            if (gradientBaseline != null) {
                entry.compared = true; entry.baselineLabel = gradientBaseline.label;
                entry.baselineHash = gradientBaseline.hash;
                entry.changedChannels = new int[4]; entry.maxDelta = new float[4];
                if (snapshot.pixels.Length != gradientBaseline.pixels.Length) entry.sizeMismatch = true;
                else for (int i = 0; i < snapshot.pixels.Length; i++) {
                    Color32 a = snapshot.pixels[i], b = gradientBaseline.pixels[i];
                    byte[] ac = { a.r, a.g, a.b, a.a }, bc = { b.r, b.g, b.b, b.a };
                    bool changed = false;
                    for (int channel = 0; channel < 4; channel++) if (ac[channel] != bc[channel]) {
                        changed = true; entry.changedChannels[channel]++;
                        entry.maxDelta[channel] = Math.Max(entry.maxDelta[channel],
                            Math.Abs(ac[channel] - bc[channel]) / 255f);
                    }
                    if (changed) entry.changedPixels++;
                }
            } else gradientBaseline = snapshot;
        } catch (Exception exception) { entry.error = exception.ToString(); }
        return entry;
    }
    private static void CopyEntry(MipCaptureEntry target, BufferCaptureEntry source) {
        target.hash = source.hash; target.baselineHash = source.baselineHash;
        target.baselineLabel = source.baselineLabel; target.exrPath = source.exrPath;
        target.format = source.format; target.width = source.width; target.height = source.height;
        target.rawBytes = source.rawBytes; target.changedPixels = source.changedPixels;
        target.changedChannels = source.changedChannels; target.maxDelta = source.maxDelta;
        target.compared = source.compared; target.sizeMismatch = source.sizeMismatch;
        target.error = source.error;
    }
    private static BufferSnapshot Capture(RenderTexture rt, string output, string label,
        BufferCaptureEntry entry)
    {
        if (rt == null || !rt.IsCreated()) throw new InvalidOperationException("RenderTexture missing.");
        entry.width = rt.width; entry.height = rt.height; entry.format = rt.format.ToString();
        entry.graphicsFormat = rt.graphicsFormat.ToString(); entry.mipCount = rt.mipmapCount;
        RenderTexture previous = RenderTexture.active;
        var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
        try {
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0, false);
            texture.Apply(false, false);
            byte[] raw = Copy(texture.GetRawTextureData<byte>());
            entry.rawBytes = raw.Length; entry.nonZeroPixels = NonZeroPixels(raw);
            entry.hash = Hash(raw);
            string stem = SafeLabel(label) + "__" + rt.name.Replace('/', '_');
            entry.exrPath = Path.Combine(output, stem + ".exr");
            File.WriteAllBytes(entry.exrPath, texture.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
            return new BufferSnapshot { label = label, width = rt.width, height = rt.height,
                hash = entry.hash, raw = raw, nonZeroPixels = entry.nonZeroPixels };
        } finally { RenderTexture.active = previous; Object.DestroyImmediate(texture); }
    }
    private static void Compare(BufferSnapshot current, BufferSnapshot baseline,
        BufferCaptureEntry entry)
    {
        entry.compared = true; entry.baselineLabel = baseline.label;
        entry.baselineHash = baseline.hash; entry.baselineNonZeroPixels = baseline.nonZeroPixels;
        entry.sizeMismatch = current.width != baseline.width || current.height != baseline.height ||
                             current.raw.Length != baseline.raw.Length;
        entry.changedChannels = new int[4]; entry.maxDelta = new float[4];
        if (entry.sizeMismatch) return;
        int pixels = current.raw.Length / 16;
        for (int pixel = 0; pixel < pixels; pixel++) {
            bool changed = false;
            for (int channel = 0; channel < 4; channel++) {
                int offset = pixel * 16 + channel * 4;
                uint a = BitConverter.ToUInt32(current.raw, offset);
                uint b = BitConverter.ToUInt32(baseline.raw, offset);
                if (a == b) continue;
                changed = true; entry.changedChannels[channel]++;
                float av = BitConverter.ToSingle(current.raw, offset);
                float bv = BitConverter.ToSingle(baseline.raw, offset);
                if (Finite(av) && Finite(bv)) entry.maxDelta[channel] =
                    Math.Max(entry.maxDelta[channel], Math.Abs(av - bv));
            }
            if (changed) entry.changedPixels++;
        }
    }
    private static byte[] Copy(Unity.Collections.NativeArray<byte> source)
    {
        var bytes = new byte[source.Length];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = source[i];
        return bytes;
    }
    private static int NonZeroPixels(byte[] raw)
    {
        int count = 0;
        for (int offset = 0; offset + 15 < raw.Length; offset += 16) {
            bool nonzero = false;
            for (int i = 0; i < 16; i++) if (raw[offset + i] != 0) { nonzero = true; break; }
            if (nonzero) count++;
        }
        return count;
    }
    private static string Hash(byte[] raw) {
        using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(raw)).Replace("-", "");
    }
    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static string SafeLabel(string label) {
        string value = string.IsNullOrEmpty(label) ? "capture" : label;
        foreach (char invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
        return value.Replace('/', '_').Replace('\\', '_');
    }
    private static bool WriteBufferReport(string output, string label, BufferCaptureReport report) {
        if (string.IsNullOrEmpty(output)) return false;
        Directory.CreateDirectory(output);
        report.label = label;
        File.WriteAllText(Path.Combine(output, SafeLabel(label) + "_buffers.json"),
            JsonUtility.ToJson(report, true));
        return report.pass;
    }
    private sealed class BufferSnapshot {
        public string label, hash; public int width, height, nonZeroPixels; public byte[] raw;
    }
    [Serializable]
    private sealed class BufferCaptureReport {
        public string started, finished, error, label, cameraName, materialName, materialShader;
        public string zBufferParams, projectionParams;
        public float componentSpeed, transformSpeed, transformFrequency, transformAmplitude;
        public float glowUseInnerGradient;
        public bool usesRoBorgGlowCompat;
        public int registrationCount;
        public BufferCaptureEntry[] buffers;
        public MipCaptureEntry[] mips;
        public GradientCapture gradient;
        public string[] differingBuffers, mipDifferingBuffers;
        public bool allHashesMatchBaseline, pass;
    }
    [Serializable]
    private sealed class BufferCaptureEntry {
        public string buffer, hash, baselineHash, baselineLabel, exrPath, format, graphicsFormat, error;
        public int width, height, rawBytes, mipCount, nonZeroPixels, baselineNonZeroPixels;
        public int[] changedChannels; public float[] maxDelta;
        public int changedPixels; public bool compared, sizeMismatch;
    }
    [Serializable]
    private sealed class MipCaptureEntry {
        public string buffer, hash, baselineHash, baselineLabel, exrPath, format, error;
        public int mip, width, height, rawBytes, changedPixels;
        public int[] changedChannels; public float[] maxDelta;
        public bool compared, sizeMismatch;
    }
    [Serializable]
    private sealed class GradientCapture {
        public string buffer, hash, baselineHash, baselineLabel, imagePath, format, error;
        public int width, height, rawBytes, changedPixels;
        public int[] changedChannels; public float[] maxDelta;
        public bool compared, sizeMismatch;
    }
    private sealed class GradientSnapshot {
        public string label, hash; public Color32[] pixels;
    }
    [Serializable]
    private sealed class ProbeReport
    {
        public string started, finished, error, transformShader, glowShader, bridgeShader;
        public string timeTrace, timeAfterCleanup;
        public bool usesRoBorgGlow, usesRoBorgGlowCompat, cameraConfigurationPass, timeRestored;
        public bool rtCleanupPass, cleanupComplete, activeScenePreserved, pass;
        public int boundMeshes, cameras, billboards, changedPixels;
        public int rtBefore, rtAfterRender, rtAfterCleanup;
    }
}
