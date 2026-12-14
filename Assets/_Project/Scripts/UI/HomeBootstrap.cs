using DharohAR.Core;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Entry point of the Home scene: catalog, site detail, settings (later: on-site guide, passport).</summary>
    public class HomeBootstrap : MonoBehaviour
    {
        public static ScreenRouter Router { get; private set; }

        void Start()
        {
            AppState.SetMode(AppMode.Home);
            Router = ScreenRouter.Create("HomeCanvas");
            Router.RootBack += Application.Quit;
            CaptionBar.Create(Router.Overlay, UiKit.Padding);
            DharohAR.Passport.StampCelebration.Attach(Router);
            Router.SetRoot<CatalogScreen>();
            gameObject.AddComponent<DharohAR.Guide.NearbySiteWatcher>().Init(Router);
            if (!string.IsNullOrEmpty(AppState.CurrentSiteId)) Router.Push<SiteDetailScreen>(AppState.CurrentSiteId);
            DharohAR.Guide.DeepLinkRouter.Open += OpenLink;
            var pending = DharohAR.Guide.DeepLinkRouter.TakePending();
            if (pending != null) OpenLink(pending);
        }

        void OpenLink(DeepLink link)
        {
            Router.SetRoot<CatalogScreen>();
            Router.Push<SiteDetailScreen>(link.SiteId);
            Router.Push<DharohAR.Guide.GuideScreen>(link.SiteId);
        }

        void OnDestroy() => DharohAR.Guide.DeepLinkRouter.Open -= OpenLink;
    }
}
