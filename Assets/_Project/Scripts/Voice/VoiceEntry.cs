using DharohAR.AR;
using DharohAR.Core;
using DharohAR.Guide;
using DharohAR.UI;
using UnityEngine;

namespace DharohAR.Voice
{
    /// <summary>Hooks the voice guide into both modes and the level picker into Settings.</summary>
    static class VoiceEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
            GuideScreen.ExtraActions -= AddToGuide;
            GuideScreen.ExtraActions += AddToGuide;
            SettingsScreen.ExtraSettings -= AddLevelPicker;
            SettingsScreen.ExtraSettings += AddLevelPicker;
            TourOverlayScreen.ExtraTopBar -= AddToTour;
            TourOverlayScreen.ExtraTopBar += AddToTour;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateTextToSpeech()
        {
            var go = new GameObject("TextToSpeech");
            Object.DontDestroyOnLoad(go);
            NarrationPlayer.TextToSpeech = go.AddComponent<DeviceTextToSpeech>();
        }

        static void AddToGuide(GuideScreen screen, RectTransform body, Content.SiteManifest site)
        {
            var router = screen.GetComponentInParent<ScreenRouter>();
            UiKit.Button("AskGuide", body, L.Get("voice.title"),
                () => router.Push<VoiceGuideScreen>(new VoiceGuideArgs { SiteId = site.Id, PoiId = AppState.CurrentPoiId }));
        }

        static void AddToTour(TourOverlayScreen screen, RectTransform topBar, ArTourContext context)
        {
            var router = screen.GetComponentInParent<ScreenRouter>();
            UiKit.Button("Ask", topBar, L.Get("voice.open"), () => router.Push<VoiceGuideScreen>(
                new VoiceGuideArgs { SiteId = context?.SiteId ?? AppState.CurrentSiteId, PoiId = AppState.CurrentPoiId }));
        }

        static void AddLevelPicker(SettingsScreen screen, RectTransform body)
        {
            UiKitScreens.Paragraph(body, L.Get("settings.level"), UiKit.BodySize, UiKit.TextSecondary);
            var row = UiKit.Rect("Levels", body);
            UiKit.Row(row);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = UiKit.TouchTarget;
            foreach (GuideLevel level in System.Enum.GetValues(typeof(GuideLevel)))
            {
                var l = level;
                UiKit.Button("Level_" + l, row, L.Get("level." + l), () =>
                {
                    Preferences.SetLevel(l);
                    screen.GetComponentInParent<ScreenRouter>().Refresh();
                }, primary: AppState.Level == l);
            }
        }
    }
}
