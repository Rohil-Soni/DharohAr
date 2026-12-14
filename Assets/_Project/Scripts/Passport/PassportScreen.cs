using System;
using System.Linq;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;
using TMPro;
using UnityEngine;

namespace DharohAR.Passport
{
    /// <summary>Heritage passport: stamps, trail progress, badges and best quiz scores. All offline.</summary>
    public class PassportScreen : ScreenBase
    {
        RectTransform _body;

        protected override void Build()
        {
            _body = UiKitScreens.Page(transform, L.Get("passport.title"), () => Router.Back(), out _);
        }

        protected override void OnShow(object args)
        {
            PassportService.Store.Changed += Refresh;
            Refresh();
        }

        protected override void OnHide() => PassportService.Store.Changed -= Refresh;

        void Refresh() => _ = Populate();

        async System.Threading.Tasks.Task Populate()
        {
            var data = PassportService.Store.Data;
            System.Collections.Generic.IReadOnlyList<SiteSummary> catalog;
            try
            {
                catalog = await ContentService.Provider.GetCatalogAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Passport", e.Message);
                catalog = Array.Empty<SiteSummary>();
            }
            if (this == null || !isActiveAndEnabled) return;
            for (var i = _body.childCount - 1; i >= 0; i--) Destroy(_body.GetChild(i).gameObject);

            Section(L.Get("passport.stamps"));
            if (data.Stamps.Count == 0) Note(L.Get("passport.noStamps"));
            foreach (var stamp in data.Stamps.OrderBy(s => s.At))
            {
                var name = catalog.FirstOrDefault(c => c.Id == stamp.SiteId)?.Name;
                var how = BadgeNames.StampSubtitle(stamp.Method);
                Card($"<b>{(name != null ? L.Of(name) : stamp.SiteId)}</b>\n<color=#C8C8D0>{stamp.At.ToLocalTime():d MMM yyyy} · {how}</color>");
            }

            Section(L.Get("passport.trails"));
            var anyTrail = false;
            foreach (var site in catalog)
            {
                SiteManifest m;
                try
                {
                    m = await ContentService.Provider.GetManifestAsync(site.Id, destroyCancellationToken);
                }
                catch (Exception)
                {
                    continue;
                }
                if (this == null) return;
                foreach (var trail in m.Trails)
                {
                    anyTrail = true;
                    var seen = PassportService.Store.TrailSeenCount(m.Id, trail.Id);
                    var done = PassportService.Store.HasBadge(trail.Badge, m.Id);
                    Card($"<b>{L.Of(trail.Title)}</b> · {L.Of(m.Name)}\n<color=#C8C8D0>{L.Format("passport.trailProgress", seen, trail.PoiIds.Count)}{(done ? " · " + BadgeNames.Title(trail.Badge) : "")}</color>");
                }
            }
            if (!anyTrail) Note(L.Get("passport.noTrails"));

            Section(L.Get("passport.badges"));
            if (data.Badges.Count == 0) Note(L.Get("passport.noBadges"));
            foreach (var b in data.Badges.OrderBy(b => b.At))
                Card($"<b>{BadgeNames.Title(b.Id)}</b>\n<color=#C8C8D0>{BadgeNames.Description(b.Id)}</color>");

            Section(L.Get("passport.quizzes"));
            var anyQuiz = false;
            foreach (var site in catalog)
            {
                var best = PassportService.Store.BestQuizScore(site.Id);
                if (!best.HasValue) continue;
                anyQuiz = true;
                Card($"<b>{L.Of(site.Name)}</b>\n<color=#C8C8D0>{L.Format("passport.bestScore", Mathf.RoundToInt(best.Value * 100))}</color>");
            }
            if (!anyQuiz) Note(L.Get("passport.noQuizzes"));
            Note(L.Get("passport.privacy"));
        }

        void Section(string title) =>
            UiKitScreens.Paragraph(_body, title, UiKit.TitleSize * 0.55f).fontStyle = FontStyles.Bold;

        void Note(string text) => UiKitScreens.Paragraph(_body, text, UiKit.BodySize * 0.8f, UiKit.TextSecondary);

        void Card(string richText)
        {
            var panel = UiKit.Panel("Card", _body, UiKit.Surface);
            UiKit.Column(panel.transform, 0f, 28f);
            var fitter = panel.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            UiKit.Text("Text", panel.transform, richText, UiKit.BodySize * 0.9f);
        }
    }
}
