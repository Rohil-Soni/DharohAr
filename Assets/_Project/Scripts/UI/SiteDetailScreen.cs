using System;
using DharohAR.Content;
using DharohAR.Core;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>One site: description and the ways to explore it. Args: site id.</summary>
    public class SiteDetailScreen : ScreenBase
    {
        RectTransform _body;
        TextMeshProUGUI _title;
        public SiteManifest Manifest { get; private set; }

        /// <summary>Later phases add their own entry buttons (on-site guide, quiz) here.</summary>
        public static event Action<SiteDetailScreen, RectTransform> ExtraActions;

        protected override void Build()
        {
            _body = UiKitScreens.Page(transform, "", () => Router.Back(), out var header);
            _title = header.GetComponentInChildren<TextMeshProUGUI>();
            foreach (var t in header.GetComponentsInChildren<TextMeshProUGUI>())
                if (t.name == "Title") _title = t;
        }

        protected override void OnShow(object args) => _ = Populate(args);

        async System.Threading.Tasks.Task Populate(object args)
        {
            for (var i = _body.childCount - 1; i >= 0; i--) Destroy(_body.GetChild(i).gameObject);
            var siteId = args as string;
            try
            {
                Manifest = await ContentService.Provider.GetManifestAsync(siteId, destroyCancellationToken);
                if (this == null || !isActiveAndEnabled) return;
                AppState.SetSite(siteId);
                _title.text = L.Of(Manifest.Name);
                UiKitScreens.Paragraph(_body, L.Of(Manifest.Description));
                UiKitScreens.Paragraph(_body,
                    L.Format("site.pois", Manifest.Pois.Count) + " · " + L.Format("site.eras", Manifest.Model.Eras.Count),
                    UiKit.BodySize * 0.85f, UiKit.TextSecondary);
                UiKit.Button("RemoteTour", _body, L.Get("site.remoteTour"), () => SceneNames.LoadRemoteTour(siteId));
                UiKitScreens.Paragraph(_body, L.Get("site.remoteTourHint"), UiKit.BodySize * 0.8f, UiKit.TextSecondary);
                ExtraActions?.Invoke(this, _body);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Warn("SiteDetail", e.Message);
                if (this != null) UiKitScreens.Paragraph(_body, L.Get("ar.error"));
            }
        }
    }
}
