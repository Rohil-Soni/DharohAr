using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Local development APK build (not a release): Builds/DharohAR-dev.apk.
    /// Unity -batchmode -quit -executeMethod DharohAR.EditorTools.BuildCheck.Run
    /// </summary>
    public static class BuildCheck
    {
        [MenuItem("DharohAR/Build Development APK")]
        public static void Run()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/DharohAR-dev.apk",
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            };
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Setup] Build {s.result}: {s.totalErrors} errors, {s.totalSize / (1024 * 1024)} MB, {s.totalTime}");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
