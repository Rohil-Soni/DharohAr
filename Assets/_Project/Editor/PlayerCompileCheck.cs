using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Compiles the player scripts for Android (device-only code paths included) without a full build.
    /// Unity -batchmode -quit -executeMethod DharohAR.EditorTools.PlayerCompileCheck.Run
    /// </summary>
    public static class PlayerCompileCheck
    {
        public static void Run()
        {
            var settings = new ScriptCompilationSettings
            {
                target = BuildTarget.Android,
                group = BuildTargetGroup.Android,
                options = ScriptCompilationOptions.None
            };
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, "Temp/PlayerScriptsCheck");
            var ok = result.assemblies != null && result.assemblies.Contains("DharohAR.dll");
            Debug.Log(ok
                ? $"[Setup] Android player scripts compiled ({result.assemblies.Count} assemblies)."
                : "[Setup] Android player script compile FAILED.");
            if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
