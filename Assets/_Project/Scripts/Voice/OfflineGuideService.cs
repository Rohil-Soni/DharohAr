using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Content;
using DharohAR.Core;
using DharohAR.UI;

namespace DharohAR.Voice
{
    /// <summary>
    /// Offline guide: live answers need a connection, so it says so (spoken via captions); "Quiz me" uses the
    /// questions bundled in the manifest — the POI's own, or up to <see cref="MaxQuestions"/> from the site.
    /// </summary>
    public class OfflineGuideService : IGuideService
    {
        public const int MaxQuestions = 3;
        readonly IContentProvider _content;
        readonly Random _random;

        public OfflineGuideService(IContentProvider content, int? seed = null)
        {
            _content = content;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public Task<GuideAnswer> AskAsync(GuideQuestion question, CancellationToken ct = default) =>
            Task.FromResult(new GuideAnswer { Text = OfflineMessage(question.Language), Offline = true });

        public static string OfflineMessage(string language) =>
            L.All("voice.offline").Get(language);

        public async Task<IReadOnlyList<GuideQuizQuestion>> GetQuizAsync(string siteId, string poiId, string language,
            GuideLevel level, CancellationToken ct = default)
        {
            var site = await _content.GetManifestAsync(siteId, ct);
            return Pick(site, poiId, language, _random);
        }

        public static List<GuideQuizQuestion> Pick(SiteManifest site, string poiId, string language, Random random)
        {
            var pool = new List<GuideQuizQuestion>();
            foreach (var poi in site.Pois)
            {
                if (poi.Quiz == null) continue;
                if (!string.IsNullOrEmpty(poiId) && poi.Id != poiId) continue;
                foreach (var q in poi.Quiz)
                    pool.Add(new GuideQuizQuestion
                    {
                        PoiId = poi.Id,
                        Question = q.Q.Get(language),
                        Options = new List<string>(q.Options.Get(language)),
                        AnswerIndex = q.AnswerIndex,
                        Explanation = q.Explanation?.Get(language)
                    });
            }
            // A POI without its own questions falls back to the whole site.
            if (pool.Count == 0 && !string.IsNullOrEmpty(poiId)) return Pick(site, null, language, random);
            for (var i = pool.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            if (pool.Count > MaxQuestions) pool.RemoveRange(MaxQuestions, pool.Count - MaxQuestions);
            return pool;
        }
    }
}
