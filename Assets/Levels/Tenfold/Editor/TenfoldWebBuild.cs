using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tenfold
{
    /// <summary>
    /// WebGL (web) player build entry for the Tenfold level.
    /// Used by GitHub Actions: -executeMethod Tenfold.TenfoldWebBuild.BuildWeb
    /// Output: Build/WebGL (uncompressed, so Tools/WebGL/bundle_single_html.py can inline it).
    /// </summary>
    public static class TenfoldWebBuild
    {
        public const string Scene = "Assets/Levels/Tenfold/Tenfold.unity";
        public const string OutputDir = "Build/WebGL";

        public static void BuildWeb()
        {
            try
            {
                if (!File.Exists(Scene))
                    throw new FileNotFoundException("Scene not found", Scene);

                PlayerSettings.WebGL.template = "APPLICATION:Default";
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                PlayerSettings.WebGL.nameFilesAsHashes = false;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.runInBackground = true;
                PlayerSettings.stripEngineCode = true;

                if (Directory.Exists(OutputDir))
                    Directory.Delete(OutputDir, true);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = OutputDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                };

                Debug.Log($"[TenfoldWeb] Building {Scene} -> {OutputDir} (Unity {Application.unityVersion})");
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                Debug.Log($"[TenfoldWeb] result={summary.result} size={summary.totalSize} " +
                          $"time={summary.totalTime} errors={summary.totalErrors} warnings={summary.totalWarnings}");

                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[TenfoldWeb] Build failed: {summary.result}");
                    EditorApplication.Exit(1);
                    return;
                }

                foreach (var f in Directory.GetFiles(OutputDir, "*", SearchOption.AllDirectories))
                    Debug.Log($"[TenfoldWeb] out {f} {new FileInfo(f).Length}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
