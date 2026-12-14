using System;
using System.Collections.Generic;
using System.IO;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.Guide;
using UnityEngine;

namespace DharohAR.Passport
{
    /// <summary>
    /// The app's passport: stamps on site visits (geo or gate QR), trail progress from on-site arrivals and
    /// remote hotspots, badges, quiz scores. Celebrations wait until a scene can show them.
    /// </summary>
    public static class PassportService
    {
        public const string FileName = "passport.json";

        static PassportStore _store;
        static readonly Queue<Celebration> _celebrations = new Queue<Celebration>();

        public static IPassportSync Sync { get; set; } = new NoopPassportSync();

        public static PassportStore Store =>
            _store ??= new PassportStore(Path.Combine(Application.persistentDataPath, FileName));

        /// <summary>Raised when something should be celebrated (stamp, badge).</summary>
        public static event Action CelebrationQueued;

        public class Celebration
        {
            public string Title;
            public string Subtitle;
            public bool IsBadge;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Wire()
        {
            GuideEvents.SiteVisited -= OnSiteVisited;
            GuideEvents.SiteVisited += OnSiteVisited;
            GuideEvents.PoiArrived -= OnPoiArrived;
            GuideEvents.PoiArrived += OnPoiArrived;
        }

        static void OnSiteVisited(string siteId, VisitMethod method, string token) =>
            _ = Stamp(siteId, method == VisitMethod.Qr ? StampMethod.Qr : StampMethod.Geo, token);

        static void OnPoiArrived(string siteId, string poiId) => _ = SeePoi(siteId, poiId);

        static async System.Threading.Tasks.Task Stamp(string siteId, StampMethod method, string token)
        {
            try
            {
                var store = Store;
                store.BadgesEarned -= OnBadges;
                store.BadgesEarned += OnBadges;
                var stamp = store.AddStamp(siteId, method, token);
                if (stamp == null) return;
                var site = await ContentService.Provider.GetManifestAsync(siteId);
                Queue(new Celebration { Title = BadgeNames.StampTitle(site), Subtitle = BadgeNames.StampSubtitle(method) });
            }
            catch (Exception e)
            {
                Log.Warn("Passport", "Stamp failed: " + e.Message);
            }
        }

        /// <summary>Counts a POI toward trails (on-site arrival or remote hotspot opened). Never stamps.</summary>
        public static async System.Threading.Tasks.Task SeePoi(string siteId, string poiId)
        {
            try
            {
                var site = await ContentService.Provider.GetManifestAsync(siteId);
                var store = Store;
                store.BadgesEarned -= OnBadges;
                store.BadgesEarned += OnBadges;
                store.RecordPoiSeen(site, poiId);
            }
            catch (Exception e)
            {
                Log.Warn("Passport", "Trail progress failed: " + e.Message);
            }
        }

        public static bool RecordQuiz(string siteId, string poiId, int correct, int total)
        {
            var store = Store;
            store.BadgesEarned -= OnBadges;
            store.BadgesEarned += OnBadges;
            return store.RecordQuiz(siteId, poiId, correct, total);
        }

        static void OnBadges(IReadOnlyList<EarnedBadge> badges)
        {
            foreach (var b in badges)
                Queue(new Celebration { Title = BadgeNames.Title(b.Id), Subtitle = BadgeNames.Description(b.Id), IsBadge = true });
        }

        static void Queue(Celebration c)
        {
            _celebrations.Enqueue(c);
            CelebrationQueued?.Invoke();
        }

        public static bool TryTakeCelebration(out Celebration c)
        {
            c = _celebrations.Count > 0 ? _celebrations.Dequeue() : null;
            return c != null;
        }
    }
}
