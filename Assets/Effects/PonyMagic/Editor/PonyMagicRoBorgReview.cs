using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PonyMagicRoBorgReview
{
    private const string Root = "Assets/Effects/PonyMagic";
    private const string EdgePrefabPath =
        Root + "/Prefabs/PonyMagicEdge.prefab";
    private const string DemoScenePath =
        Root + "/Demo/PonyMagicEdgeDemo.unity";
    private const string UpstreamCommit =
        "74f1c931089cce507e2e8b60608453c09453375e";
    private const string GlowPath =
        "Assets/RoBorg/MlpMagic/Shaders/Glow.shader";
    private const string GlowCompatPath =
        Root + "/Shaders/PonyMagicRoBorgGlowCompat.shader";
    private const string TransformPath =
        "Assets/RoBorg/MlpMagic/Shaders/Transform.shader";
    private const string BridgePath =
        Root + "/Shaders/PonyMagicRoBorgBridge.shader";
    private const string CompositePath =
        "Assets/RoBorg/MlpMagic/Shaders/Composite.shader";
    private const string DepthBufferPath =
        "Assets/RoBorg/MlpMagic/Shaders/DepthBuffer.shader";
    private const string ReplacePath =
        "Assets/RoBorg/MlpMagic/Shaders/Replace.shader";
    private const string GlowSha256 =
        "f1421852d88894ebe6ca8782ff953ad960ddb9ac9158f26e4a4f57f6cb61aee5";
    private const string GlowCompatSha256 =
        "af152a637b376d355bee051b0f72e775ac02b295c6ccb13c60897807d77d4cd6";
    private const string TransformSha256 =
        "4950b717cceb4e0fdcd5475e3718dc11807bccafbfc9a79ac7785fa2a9f33b0f";
    private const string CompositeSha256 =
        "fc23167bf69db54ccb9cc23d5bde78e98e9e43d33012a32d4f7ec0f9134ed227";

    private static readonly string[] OptionalSerializedReferences =
    {
        "useRoBorgGlow",
        "roBorgTransformShader",
        "roBorgGlowShader",
        "roBorgBridgeShader"
    };

    private static readonly string[] OptionalPublicProperties =
    {
        "UsesRoBorgGlow",
        "UsesRoBorgGlowCompat",
        "ActiveRoBorgGlowShaderName",
        "ActiveRoBorgTransformShaderName",
        "ActiveRoBorgBridgeShaderName"
    };

    [MenuItem("DLMTP/Effects/Run PonyMagic RoBorg Review")]
    public static void RunMenu()
    {
        string output = Path.Combine(Path.GetTempPath(),
            "PonyMagicRoBorgReview_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Run(output);
        Debug.Log("[PonyMagicRoBorgReview] report=" +
                  Path.Combine(output, "report.json"));
    }

    public static void RunCli()
    {
        string output = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "-ponyMagicRoBorgOutput")
            {
                output = args[i + 1];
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
                    "Missing -ponyMagicRoBorgOutput <directory>.");
            cli.report = Run(output);
            cli.pass = cli.report.pass;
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

    public static AggregateReport Run(string output)
    {
        if (string.IsNullOrEmpty(output))
            throw new ArgumentException("Output directory is required.", nameof(output));
        Directory.CreateDirectory(output);

        var report = new AggregateReport
        {
            output = output,
            started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            note = "Single-process serial review. No stage calls EditorApplication.Exit."
        };
        try
        {
            string buildOutput = Path.Combine(output, "build");
            string reuseOutput = Path.Combine(output, "reuse");
            string harmonyBuildOutput = Path.Combine(output, "harmony_build");
            string harmonyOutput = Path.Combine(output, "harmony");
            string occlusionOutput = Path.Combine(output, "occlusion");
            string integrationOutput = Path.Combine(output, "integration");
            Directory.CreateDirectory(buildOutput);
            Directory.CreateDirectory(reuseOutput);
            Directory.CreateDirectory(harmonyBuildOutput);
            Directory.CreateDirectory(harmonyOutput);
            Directory.CreateDirectory(occlusionOutput);
            Directory.CreateDirectory(integrationOutput);

            EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);

            PonyMagicBuilder.BuildFromBridge(buildOutput);
            report.buildReport = Path.Combine(buildOutput, "report.json");
            report.buildPass = ReadReportPass(report.buildReport);

            PonyMagicReuseReview.Run(reuseOutput);
            report.reuseReport = Path.Combine(reuseOutput, "report.json");
            report.reusePass = ReadReportPass(report.reuseReport);

            PonyMagicHarmonyReview.BuildAssets(harmonyBuildOutput);
            PonyMagicHarmonyReview.ReviewReport harmony =
                PonyMagicHarmonyReview.Run(harmonyOutput);
            report.harmonyReport = Path.Combine(harmonyOutput, "report.json");
            report.harmonyPass = harmony != null && harmony.pass &&
                                 ReadReportPass(report.harmonyReport);

            report.occlusionPass =
                PonyMagicHarmonyOcclusionReview.Run(occlusionOutput);
            report.occlusionReport = Path.Combine(occlusionOutput, "report.json");
            report.occlusionPass =
                report.occlusionPass && ReadReportPass(report.occlusionReport);

            report.upstream = AuditUpstreamShaders();
            report.integration = InspectIntegration(integrationOutput);

            report.pass = report.buildPass && report.reusePass &&
                          report.harmonyPass && report.occlusionPass &&
                          report.upstream.pass && report.integration.pass;
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
            report.pass = false;
        }
        finally
        {
            report.finished = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            File.WriteAllText(Path.Combine(output, "report.json"),
                JsonUtility.ToJson(report, true));
        }
        return report;
    }

    private static UpstreamAudit AuditUpstreamShaders()
    {
        var audit = new UpstreamAudit
        {
            repository = "https://github.com/RoBorg/mlp-magic.git",
            commit = UpstreamCommit
        };
        audit.shaders = new[]
        {
            AuditShader(GlowPath, "Hidden/MlpMagic/Glow", GlowSha256),
            AuditShader(TransformPath, "Hidden/MlpMagic/Transform", TransformSha256),
            AuditShader(CompositePath, "Hidden/MlpMagic/Composite", CompositeSha256),
            AuditShader(DepthBufferPath, "Hidden/MlpMagic/DepthBuffer", null),
            AuditShader(ReplacePath, "Hidden/MlpMagic/Replace", null)
        };
        audit.errorCount = audit.shaders.Sum(shader => shader.errorCount);
        audit.pass = audit.shaders.Take(3).All(shader =>
                         shader.assetPresent && shader.shaderObjectPresent &&
                         shader.nameMatches && shader.shaMatches &&
                         shader.errorCount == 0) &&
                     audit.shaders.Skip(3).All(shader =>
                         shader.assetPresent && shader.shaderObjectPresent &&
                         shader.nameMatches && shader.errorCount == 0);
        return audit;
    }

    private static ShaderAudit AuditShader(string path, string expectedName,
        string expectedSha256)
    {
        var result = new ShaderAudit
        {
            path = path,
            expectedName = expectedName,
            expectedSha256 = expectedSha256,
            assetPresent = File.Exists(path),
            guid = AssetDatabase.AssetPathToGUID(path)
        };
        if (result.assetPresent)
            result.actualSha256 = Sha256(path);

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
        result.shaderObjectPresent = shader != null;
        if (shader != null)
        {
            result.actualName = shader.name;
            result.nameMatches = shader.name == expectedName;
            result.supported = shader.isSupported;
            ShaderMessage[] messages = ShaderUtil.GetShaderMessages(shader);
            result.messages = messages.Select(message => new ShaderMessageRecord
            {
                severity = message.severity.ToString(),
                line = message.line,
                message = message.message
            }).ToArray();
            result.errorCount = messages.Count(message =>
                message.severity.ToString() == "Error");
        }
        result.shaMatches = string.IsNullOrEmpty(expectedSha256) ||
                            result.actualSha256 == expectedSha256;
        return result;
    }

    private static IntegrationProbe InspectIntegration(string output)
    {
        var result = new IntegrationProbe
        {
            output = output,
            note = "Prefab contract scan plus the independent upstream gradient-alpha render probe."
        };
        Scene preview = default;
        GameObject root = null;
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EdgePrefabPath);
            if (prefab == null)
                throw new InvalidOperationException(
                    "PonyMagic edge prefab is missing: " + EdgePrefabPath);

            preview = EditorSceneManager.NewPreviewScene();
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            PonyMagicEdgeEffect effect =
                root.GetComponentInChildren<PonyMagicEdgeEffect>(true);
            if (effect == null)
                throw new InvalidOperationException(
                    "PonyMagicEdgeEffect is missing from the edge prefab.");

            var serialized = new SerializedObject(effect);
            result.serializedFields = OptionalSerializedReferences
                .Select(name => InspectSerializedProperty(serialized, name))
                .ToArray();
            result.publicProperties = OptionalPublicProperties
                .Select(name => InspectPublicProperty(effect, name))
                .ToArray();
            result.useRoBorgGlowFieldPresent =
                result.serializedFields.First(field => field.name == "useRoBorgGlow").present;
            SerializedProperty roBorgEnabled =
                serialized.FindProperty("useRoBorgGlow");
            result.useRoBorgGlowEnabled =
                roBorgEnabled != null && roBorgEnabled.boolValue;
            result.publicContractPresent = OptionalPublicProperties.All(name =>
                result.publicProperties.First(property => property.name == name).present);
            result.serializedReferencesExact =
                HasSerializedShader(serialized, "roBorgTransformShader",
                    TransformPath, PonyMagicEdgeEffect.RoBorgTransformShaderName) &&
                HasSerializedShader(serialized, "roBorgGlowShader",
                    GlowCompatPath, PonyMagicEdgeEffect.RoBorgGlowCompatShaderName) &&
                HasSerializedShader(serialized, "roBorgBridgeShader",
                    BridgePath, PonyMagicEdgeEffect.RoBorgBridgeShaderName);
            result.activeShaderNamesMatch =
                effect.ActiveRoBorgTransformShaderName ==
                    PonyMagicEdgeEffect.RoBorgTransformShaderName &&
                effect.ActiveRoBorgGlowShaderName ==
                    PonyMagicEdgeEffect.RoBorgGlowCompatShaderName &&
                effect.ActiveRoBorgBridgeShaderName ==
                    PonyMagicEdgeEffect.RoBorgBridgeShaderName;
            result.usesRoBorgGlow = effect.UsesRoBorgGlow;
            result.usesRoBorgGlowCompat = effect.UsesRoBorgGlowCompat;
            result.activeGlowShaderName = effect.ActiveRoBorgGlowShaderName;
            result.shaderAudits = new[]
            {
                AuditShader(TransformPath,
                    PonyMagicEdgeEffect.RoBorgTransformShaderName, TransformSha256),
                AuditShader(GlowCompatPath,
                    PonyMagicEdgeEffect.RoBorgGlowCompatShaderName, GlowCompatSha256),
                AuditShader(BridgePath,
                    PonyMagicEdgeEffect.RoBorgBridgeShaderName, null)
            };
            result.glowCompatShaderPath = GlowCompatPath;
            result.glowCompatShaderGuid = AssetDatabase.AssetPathToGUID(GlowCompatPath);
            result.glowCompatShaderName =
                PonyMagicEdgeEffect.RoBorgGlowCompatShaderName;
            result.vendorGlowShaderPath = GlowPath;
            result.vendorGlowShaderGuid = AssetDatabase.AssetPathToGUID(GlowPath);
            result.vendorGlowSha256 = Sha256(GlowPath);
            result.vendorGlowShaMatches = result.vendorGlowSha256 == GlowSha256;
            result.shaderErrorCount =
                result.shaderAudits.Sum(shader => shader.errorCount);
            result.shaderAssetsPass = result.shaderAudits.All(shader =>
                shader.assetPresent && shader.shaderObjectPresent &&
                shader.nameMatches && shader.supported &&
                shader.errorCount == 0);
            result.compatShaderDiagnostics = result.shaderAudits[1].messages;
            result.compatShaderErrorCount = result.shaderAudits[1].errorCount;
        }
        catch (Exception exception)
        {
            result.error = exception.ToString();
        }
        finally
        {
            if (root != null) Object.DestroyImmediate(root);
            if (preview.IsValid() && preview.isLoaded)
                EditorSceneManager.ClosePreviewScene(preview);
        }

        try
        {
            result.pixelProbeReportPath =
                Path.Combine(output, "pixel_probe.json");
            result.pixelProbePass =
                PonyMagicRoBorgPixelProbe.Run(output);
            if (File.Exists(result.pixelProbeReportPath))
            {
                result.pixelProbe = JsonUtility.FromJson<PixelProbeReport>(
                    File.ReadAllText(result.pixelProbeReportPath));
            }
            result.rendered = result.pixelProbePass &&
                              result.pixelProbe != null &&
                              result.pixelProbe.pass;
        }
        catch (Exception exception)
        {
            result.error += (result.error.Length > 0 ? "\n" : "") +
                            exception;
        }

        result.pass =
            string.IsNullOrEmpty(result.error) &&
            result.useRoBorgGlowFieldPresent &&
            result.useRoBorgGlowEnabled &&
            result.usesRoBorgGlow &&
            result.usesRoBorgGlowCompat &&
            result.publicContractPresent &&
            result.serializedReferencesExact &&
            result.activeShaderNamesMatch &&
            result.shaderAssetsPass &&
            result.shaderErrorCount == 0 &&
            result.compatShaderErrorCount == 0 &&
            result.vendorGlowShaMatches &&
            result.rendered &&
            result.pixelProbePass &&
            result.pixelProbe != null &&
            result.pixelProbe.usesRoBorgGlowCompat &&
            result.pixelProbe.pass;
        File.WriteAllText(Path.Combine(output, "report.json"),
            JsonUtility.ToJson(result, true));
        return result;
    }

    private static bool HasSerializedShader(SerializedObject serialized,
        string propertyName, string expectedPath, string expectedShaderName)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        Shader shader = property != null
            ? property.objectReferenceValue as Shader
            : null;
        return shader != null &&
               shader.name == expectedShaderName &&
               AssetDatabase.GetAssetPath(shader) == expectedPath;
    }

    private static SerializedFieldRecord InspectSerializedProperty(
        SerializedObject serialized, string name)
    {
        SerializedProperty property = serialized.FindProperty(name);
        var record = new SerializedFieldRecord
        {
            name = name,
            present = property != null
        };
        if (property == null)
            return record;

        record.propertyType = property.propertyType.ToString();
        if (property.propertyType == SerializedPropertyType.ObjectReference)
        {
            Object value = property.objectReferenceValue;
            record.objectType = value == null ? string.Empty : value.GetType().Name;
            record.assetPath = value == null
                ? string.Empty
                : AssetDatabase.GetAssetPath(value);
            record.assetGuid = value == null ? string.Empty : record.assetPath.Length > 0
                ? AssetDatabase.AssetPathToGUID(record.assetPath)
                : string.Empty;
        }
        else if (property.propertyType == SerializedPropertyType.Boolean)
        {
            record.boolValue = property.boolValue;
        }
        else if (property.propertyType == SerializedPropertyType.Enum)
        {
            record.intValue = property.intValue;
        }
        return record;
    }

    private static PublicPropertyRecord InspectPublicProperty(
        PonyMagicEdgeEffect effect, string name)
    {
        PropertyInfo property = typeof(PonyMagicEdgeEffect).GetProperty(
            name, BindingFlags.Instance | BindingFlags.Public);
        var record = new PublicPropertyRecord
        {
            name = name,
            present = property != null
        };
        if (property == null)
            return record;
        try
        {
            object value = property.GetValue(effect);
            record.value = DescribeValue(value);
        }
        catch (Exception exception)
        {
            record.error = exception.ToString();
        }
        return record;
    }

    private static string DescribeValue(object value)
    {
        if (value == null) return "<null>";
        if (value is string text) return text;
        if (value is bool boolean) return boolean ? "true" : "false";
        if (value is Array array)
            return string.Join(", ", array.Cast<object>().Select(DescribeValue));
        return value.ToString();
    }

    private static bool ReadReportPass(string path)
    {
        if (!File.Exists(path))
            return false;
        try
        {
            ReportPass header =
                JsonUtility.FromJson<ReportPass>(File.ReadAllText(path));
            return header != null && header.pass;
        }
        catch
        {
            return false;
        }
    }

    private static string Sha256(string path)
    {
        using (SHA256 sha = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
            return string.Concat(sha.ComputeHash(stream)
                .Select(value => value.ToString("x2")));
    }

    [Serializable]
    public sealed class AggregateReport
    {
        public string output;
        public string started;
        public string finished;
        public string note;
        public string buildReport;
        public string reuseReport;
        public string harmonyReport;
        public string occlusionReport;
        public bool buildPass;
        public bool reusePass;
        public bool harmonyPass;
        public bool occlusionPass;
        public UpstreamAudit upstream;
        public IntegrationProbe integration;
        public bool pass;
        public string error;
    }

    [Serializable]
    public sealed class UpstreamAudit
    {
        public string repository;
        public string commit;
        public ShaderAudit[] shaders;
        public int errorCount;
        public bool pass;
    }

    [Serializable]
    public sealed class ShaderAudit
    {
        public string path;
        public string guid;
        public string expectedName;
        public string actualName;
        public bool nameMatches;
        public string expectedSha256;
        public string actualSha256;
        public bool shaMatches;
        public bool assetPresent;
        public bool shaderObjectPresent;
        public bool supported;
        public int errorCount;
        public ShaderMessageRecord[] messages;
    }

    [Serializable]
    public sealed class ShaderMessageRecord
    {
        public string severity;
        public int line;
        public string message;
    }

    [Serializable]
    public sealed class IntegrationProbe
    {
        public string output;
        public string note;
        public bool useRoBorgGlowFieldPresent;
        public bool useRoBorgGlowEnabled;
        public bool usesRoBorgGlow;
        public bool usesRoBorgGlowCompat;
        public string activeGlowShaderName;
        public string glowCompatShaderPath;
        public string glowCompatShaderGuid;
        public string glowCompatShaderName;
        public string vendorGlowShaderPath;
        public string vendorGlowShaderGuid;
        public string vendorGlowSha256;
        public bool vendorGlowShaMatches;
        public ShaderMessageRecord[] compatShaderDiagnostics;
        public int compatShaderErrorCount;
        public bool publicContractPresent;
        public bool serializedReferencesExact;
        public bool activeShaderNamesMatch;
        public SerializedFieldRecord[] serializedFields;
        public PublicPropertyRecord[] publicProperties;
        public ShaderAudit[] shaderAudits;
        public int shaderErrorCount;
        public bool shaderAssetsPass;
        public string pixelProbeReportPath;
        public bool pixelProbePass;
        public PixelProbeReport pixelProbe;
        public bool rendered;
        public bool pass;
        public string error;
    }

    [Serializable]
    public sealed class PixelProbeReport
    {
        public string started;
        public string finished;
        public string error;
        public string transformShader;
        public string glowShader;
        public string bridgeShader;
        public string timeTrace;
        public string timeAfterCleanup;
        public bool usesRoBorgGlow;
        public bool usesRoBorgGlowCompat;
        public bool cameraConfigurationPass;
        public bool timeRestored;
        public bool rtCleanupPass;
        public bool cleanupComplete;
        public bool activeScenePreserved;
        public bool pass;
        public int boundMeshes;
        public int cameras;
        public int billboards;
        public int changedPixels;
        public int rtBefore;
        public int rtAfterRender;
        public int rtAfterCleanup;
    }

    [Serializable]
    public sealed class SerializedFieldRecord
    {
        public string name;
        public bool present;
        public string propertyType;
        public string objectType;
        public string assetPath;
        public string assetGuid;
        public bool boolValue;
        public int intValue;
    }

    [Serializable]
    public sealed class PublicPropertyRecord
    {
        public string name;
        public bool present;
        public string value;
        public string error;
    }

    [Serializable]
    private sealed class ReportPass
    {
        public bool pass;
    }

    [Serializable]
    private sealed class CliResult
    {
        public string output;
        public string started;
        public string finished;
        public AggregateReport report;
        public bool pass;
        public string error;
    }
}
