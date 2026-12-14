using System;
using DharohAR.Content;
using DharohAR.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DharohAR.Guide
{
    /// <summary>
    /// Opens a site's on-site guide from a gate QR / deep link, at launch or while running.
    /// The token is stored unverified (Track B verifies it on the server).
    /// </summary>
    public static class DeepLinkRouter
    {
        /// <summary>A link waiting for the Home scene to open it.</summary>
        public static DeepLink Pending { get; private set; }
        /// <summary>Raised in the Home scene when a link should be opened now.</summary>
        public static event Action<DeepLink> Open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Application.deepLinkActivated -= Handle;
            Application.deepLinkActivated += Handle;
            if (!string.IsNullOrEmpty(Application.absoluteURL)) Handle(Application.absoluteURL);
        }

        public static void Handle(string url)
        {
            var cfg = AppConfig.Instance;
            if (!DeepLink.TryParse(url, cfg.deepLinkScheme, cfg.appLinkHost, out var link))
            {
                Log.Warn("DeepLink", "Ignored link: " + url);
                return;
            }
            _ = Route(link);
        }

        static async System.Threading.Tasks.Task Route(DeepLink link)
        {
            try
            {
                await ContentService.Provider.GetManifestAsync(link.SiteId);
            }
            catch (Exception e)
            {
                Log.Warn("DeepLink", $"Unknown site {link.SiteId}: {e.Message}");
                return;
            }
            GateTokenStore.Save(link.SiteId, link.Token);
            GuideEvents.RaiseSiteVisited(link.SiteId, VisitMethod.Qr, link.Token);
            Pending = link;
            if (SceneManager.GetActiveScene().name == SceneNames.Home && Open != null) Open.Invoke(TakePending());
            else if (SceneManager.GetActiveScene().name == SceneNames.AR) SceneNames.LoadHome();
        }

        /// <summary>Returns and clears the pending link.</summary>
        public static DeepLink TakePending()
        {
            var link = Pending;
            Pending = null;
            return link;
        }
    }
}
