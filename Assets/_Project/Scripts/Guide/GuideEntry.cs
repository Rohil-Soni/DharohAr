using DharohAR.Core;
using DharohAR.UI;
using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>Adds the on-site guide to the site detail screen.</summary>
    static class GuideEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
            SiteDetailScreen.ExtraActions -= AddButton;
            SiteDetailScreen.ExtraActions += AddButton;
        }

        static void AddButton(SiteDetailScreen screen, RectTransform body)
        {
            var siteId = screen.Manifest.Id;
            var router = screen.GetComponentInParent<ScreenRouter>();
            UiKit.Button("OnSiteGuide", body, L.Get("guide.open"), () => router.Push<GuideScreen>(siteId), primary: false);
            UiKitScreens.Paragraph(body, L.Get("guide.openHint"), UiKit.BodySize * 0.8f, UiKit.TextSecondary);
        }
    }
}
