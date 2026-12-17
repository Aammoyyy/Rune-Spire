#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RunaSpire.Editor
{
    public static class RunaSpireBuilder
    {
        [MenuItem("RunaSpire/Build Windows (.exe)")]
        public static void BuildWindows64()
        {
            string[] scenes = { "Assets/Scenes/SampleScene.unity" };
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            outDir = Path.Combine(outDir, "Builds", "Windows");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "RunaSpire.exe");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[RunaSpire] Build succeeded: {exePath} ({report.summary.totalSize / (1024f * 1024f):0.1f} MB)");
                EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                Debug.LogError($"[RunaSpire] Build failed: {report.summary.result}");
            }
        }
    }
}
#endif
