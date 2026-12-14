using UnityEngine;

namespace DharohAR.Core
{
    /// <summary>
    /// App-wide settings. One asset lives at Assets/_Project/Config/Resources/AppConfig.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "DharohAR/App Config", fileName = "AppConfig")]
    public class AppConfig : ScriptableObject
    {
        public const string ResourcePath = "AppConfig";

        [Header("Content")]
        [Tooltip("Folder under StreamingAssets that holds bundled sites.")]
        public string sitesFolder = "Sites";
        [Tooltip("Site opened by the AR scene when none is selected (dev convenience).")]
        public string fallbackSiteId = "temple1";

        [Header("Links (placeholders until Track B)")]
        public string apiBaseUrl = "https://api.example.invalid";
        public string appLinkHost = "api.example.invalid";
        public string deepLinkScheme = "dharohar";

        [Header("Streaming")]
        [Tooltip("Seconds between chunk distance checks.")]
        public float chunkCheckInterval = 0.5f;
        [Tooltip("A loaded chunk unloads once it is this many times further than its load distance.")]
        public float chunkUnloadHysteresis = 1.25f;

        [Header("Placement")]
        public float minScale = 0.01f;
        public float maxScale = 1.0f;

        static AppConfig _instance;

        public static AppConfig Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<AppConfig>(ResourcePath);
                if (_instance == null)
                {
                    Log.Warn("AppConfig", "No AppConfig asset in Resources; using defaults.");
                    _instance = CreateInstance<AppConfig>();
                }
                return _instance;
            }
        }
    }
}
