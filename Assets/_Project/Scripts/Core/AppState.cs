using System;

namespace DharohAR.Core
{
    /// <summary>
    /// Process-wide app state shared by both scenes: mode, current site and POI, language and level.
    /// </summary>
    public static class AppState
    {
        public const string DefaultLanguage = "en";

        public static AppMode Mode { get; private set; } = AppMode.Home;
        public static string CurrentSiteId { get; private set; }
        public static string CurrentPoiId { get; private set; }
        public static string Language { get; private set; } = DefaultLanguage;
        public static GuideLevel Level { get; private set; } = GuideLevel.Student;

        public static event Action Changed;

        public static void SetMode(AppMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            Changed?.Invoke();
        }

        public static void SetSite(string siteId)
        {
            if (CurrentSiteId == siteId) return;
            CurrentSiteId = siteId;
            CurrentPoiId = null;
            Changed?.Invoke();
        }

        public static void SetPoi(string poiId)
        {
            if (CurrentPoiId == poiId) return;
            CurrentPoiId = poiId;
            Changed?.Invoke();
        }

        public static void SetLanguage(string language)
        {
            language = string.IsNullOrEmpty(language) ? DefaultLanguage : language;
            if (Language == language) return;
            Language = language;
            Changed?.Invoke();
        }

        public static void SetLevel(GuideLevel level)
        {
            if (Level == level) return;
            Level = level;
            Changed?.Invoke();
        }

        /// <summary>Resets everything to defaults. Used by tests.</summary>
        public static void Reset()
        {
            Mode = AppMode.Home;
            CurrentSiteId = null;
            CurrentPoiId = null;
            Language = DefaultLanguage;
            Level = GuideLevel.Student;
            Changed = null;
        }
    }
}
