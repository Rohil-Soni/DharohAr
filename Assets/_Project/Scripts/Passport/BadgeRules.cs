using System.Collections.Generic;
using System.Linq;
using DharohAR.Content;

namespace DharohAR.Passport
{
    /// <summary>Badges from manifest trails plus three global ones.</summary>
    public static class BadgeRules
    {
        public const string FirstSite = "first_site";
        public const string ThreeSites = "three_sites";
        public const string FiveQuizzes = "five_quizzes";
        public const int QuizPassPercent = 60;

        public static readonly string[] Global = { FirstSite, ThreeSites, FiveQuizzes };

        /// <summary>Global badges the data qualifies for.</summary>
        public static IEnumerable<string> GlobalEarned(PassportData data)
        {
            var sites = data.Stamps.Select(s => s.SiteId).Distinct().Count();
            if (sites >= 1) yield return FirstSite;
            if (sites >= 3) yield return ThreeSites;
            if (data.QuizBest.Values.Count(q => q.Passed) >= 5) yield return FiveQuizzes;
        }

        /// <summary>Trails of this site whose POIs have all been seen.</summary>
        public static IEnumerable<TrailInfo> CompletedTrails(PassportData data, SiteManifest site)
        {
            if (!data.TrailProgress.TryGetValue(site.Id, out var trails)) yield break;
            foreach (var trail in site.Trails)
            {
                if (string.IsNullOrEmpty(trail.Badge) || trail.PoiIds.Count == 0) continue;
                if (!trails.TryGetValue(trail.Id, out var seen)) continue;
                if (trail.PoiIds.All(seen.Contains)) yield return trail;
            }
        }
    }
}
