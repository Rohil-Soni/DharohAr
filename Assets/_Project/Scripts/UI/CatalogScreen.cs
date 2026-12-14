using System;
using DharohAR.Content;
using DharohAR.Core;
using TMPro;
using UnityEngine;

namespace DharohAR.UI
{
    /// <summary>Home: list of heritage sites.</summary>
    public class CatalogScreen : ScreenBase
    {
        RectTransform _list;
        RectTransform _header;

        protected override void Build()
        {
            _list = UiKitScreens.Page(transform, L.Get("app.title"), null, out _header);
            var passport = UiKit.Button("Passport", _header, L.Get("passport.open"),
                () => Router.Push<DharohAR.Passport.PassportScreen>(), primary: false);
            passport.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 280f;
            var settings = UiKit.Button("Settings", _header, L.Get("common.settings"), () => Router.Push<SettingsScreen>(), primary: false);
            settings.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 280f;
        }

        protected override void OnShow(object args) => _ = Populate(args);

        async System.Threading.Tasks.Task Populate(object args)
        {
            Clear();
            UiKitScreens.Paragraph(_list, L.Get("app.tagline"), UiKit.BodySize, UiKit.TextSecondary);
            var loading = UiKitScreens.Paragraph(_list, L.Get("common.loading"));
            try
            {
                var sites = await ContentService.Provider.GetCatalogAsync(destroyCancellationToken);
                if (this == null || !isActiveAndEnabled) return;
                Destroy(loading.gameObject);
                UiKitScreens.Paragraph(_list, L.Get("catalog.title"), UiKit.TitleSize * 0.6f).fontStyle = FontStyles.Bold;
                if (sites.Count == 0) UiKitScreens.Paragraph(_list, L.Get("catalog.empty"));
                foreach (var site in sites) AddCard(site);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Warn("Catalog", e.Message);
                if (this == null) return;
                loading.text = L.Get("catalog.error");
                UiKit.Button("Retry", _list, L.Get("common.retry"), () => _ = Populate(null));
            }
        }

        void AddCard(SiteSummary site)
        {
            var card = UiKit.Button("Site_" + site.Id, _list, "", () => Router.Push<SiteDetailScreen>(site.Id), primary: false);
            var le = card.GetComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 260f;
            le.preferredHeight = 260f;
            var label = card.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.rectTransform.Stretch(36f);
            label.text = $"<size=56><b>{L.Of(site.Name)}</b></size>\n<color=#C8C8D0>{L.Of(site.Description)}</color>";
            label.fontStyle = FontStyles.Normal;
        }

        void Clear()
        {
            for (var i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);
        }
    }
}
