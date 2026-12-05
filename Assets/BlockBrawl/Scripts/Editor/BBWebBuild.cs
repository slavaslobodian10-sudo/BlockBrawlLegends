using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlockBrawl.EditorTools
{
    /// <summary>Builds the game for the web into the repository's docs/ folder (served by GitHub Pages).</summary>
    public static class BBWebBuild
    {
        [MenuItem("Block Brawl/Build Web (docs folder)")]
        public static void Build()
        {
            BlockBrawlSetup.Ensure();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs"));

            PlayerSettings.companyName = "BlockBrawl";
            PlayerSettings.productName = "Block Brawl Legends";
            // GitHub Pages cannot send Content-Encoding headers, so ship uncompressed files.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport r = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[BBWebBuild] Result: " + r.summary.result + "  size: " + r.summary.totalSize + "  errors: " + r.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
