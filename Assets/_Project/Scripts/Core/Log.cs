using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace DharohAR.Core
{
    /// <summary>
    /// Logging helper. Info/verbose calls compile out of release builds; warnings and errors always log.
    /// </summary>
    public static class Log
    {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Info(string tag, string message) => Debug.Log($"[{tag}] {message}");

        public static void Warn(string tag, string message) => Debug.LogWarning($"[{tag}] {message}");

        public static void Error(string tag, string message) => Debug.LogError($"[{tag}] {message}");
    }
}
