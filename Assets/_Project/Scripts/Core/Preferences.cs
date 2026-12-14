using UnityEngine;

namespace DharohAR.Core
{
    /// <summary>Saved user choices (PlayerPrefs) applied to <see cref="AppState"/> at start-up.</summary>
    public static class Preferences
    {
        const string LanguageKey = "dharohar.language";
        const string LevelKey = "dharohar.level";
        public static readonly string[] Languages = { "en", "hi" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            AppState.SetLanguage(PlayerPrefs.GetString(LanguageKey, AppState.DefaultLanguage));
            AppState.SetLevel((GuideLevel)PlayerPrefs.GetInt(LevelKey, (int)GuideLevel.Student));
        }

        public static void SetLanguage(string language)
        {
            PlayerPrefs.SetString(LanguageKey, language);
            PlayerPrefs.Save();
            AppState.SetLanguage(language);
        }

        public static void SetLevel(GuideLevel level)
        {
            PlayerPrefs.SetInt(LevelKey, (int)level);
            PlayerPrefs.Save();
            AppState.SetLevel(level);
        }

        public static string NextLanguage()
        {
            var i = System.Array.IndexOf(Languages, AppState.Language);
            return Languages[(i + 1) % Languages.Length];
        }
    }
}
