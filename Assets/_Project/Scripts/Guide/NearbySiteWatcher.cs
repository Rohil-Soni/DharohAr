using System;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>
    /// Home scene: if location permission was already given, checks whether I'm inside a catalog site
    /// and offers "You're at Temple 1 · Open guide". Never asks for permission itself.
    /// </summary>
    public class NearbySiteWatcher : MonoBehaviour
    {
        ScreenRouter _router;
        NearbySiteDetector _detector;
        ILocationSource _source;
        GameObject _banner;
        TextMeshProUGUI _bannerText;
        SiteSummary _offered;
        bool _tracking;

        public void Init(ScreenRouter router)
        {
            _router = router;
            if (!AppPermissions.Has(AppPermission.FineLocation)) return;
            _ = Begin();
        }

        async System.Threading.Tasks.Task Begin()
        {
            try
            {
                var sites = await ContentService.Provider.GetCatalogAsync(destroyCancellationToken);
                if (this == null) return;
                _detector = new NearbySiteDetector(sites);
                _detector.Changed += OnNearbyChanged;
                _source = LocationServices.Source;
                _source.Updated += OnFix;
                _source.StartUpdates();
                _tracking = true;
                if (_source.Latest.HasValue) OnFix(_source.Latest.Value);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Warn("Nearby", e.Message);
            }
        }

        void OnFix(GeoFix fix) => _detector?.Update(fix);

        void Update()
        {
            // The guide takes over location while it's open; the banner is only for the catalog and site screens.
            var inGuide = _router.Current is GuideScreen || _router.Current is PermissionScreen;
            // The guide stops location when it closes; pick it up again for the banner.
            if (_tracking && !inGuide && _source.Status == LocationStatus.Stopped) _source.StartUpdates();
            var show = _offered != null && !inGuide;
            if (_banner == null) return;
            if (_banner.activeSelf != show) _banner.SetActive(show);
            if (show) _bannerText.text = L.Format("guide.offer", L.Of(_offered.Name));
        }

        void OnNearbyChanged(SiteSummary site)
        {
            _offered = site;
            if (site == null) return;
            EnsureBanner();
        }

        void EnsureBanner()
        {
            if (_banner != null) return;
            var panel = UiKit.Panel("NearbyOffer", _router.Overlay, UiKit.Accent);
            panel.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(UiKit.Padding, UiKit.Padding), new Vector2(-UiKit.Padding, UiKit.Padding + 220f));
            UiKit.Column(panel.transform, 8f, 24f);
            _bannerText = UiKit.Text("Text", panel.transform, "", UiKit.BodySize, TextAlignmentOptions.Center, Color.black);
            _bannerText.fontStyle = FontStyles.Bold;
            UiKit.Button("Open", panel.transform, L.Get("guide.offerOpen"), () =>
            {
                if (_offered != null) _router.Push<GuideScreen>(_offered.Id);
            }, primary: false);
            _banner = panel.gameObject;
        }

        void OnDestroy()
        {
            if (!_tracking || _source == null) return;
            _source.Updated -= OnFix;
            if (!(_router != null && _router.Current is GuideScreen)) _source.StopUpdates();
        }
    }
}
