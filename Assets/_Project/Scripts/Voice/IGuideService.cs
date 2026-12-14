using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Core;

namespace DharohAR.Voice
{
    public class GuideQuestion
    {
        public string SiteId;
        public string PoiId;
        public string Language;
        public GuideLevel Level;
        public string SessionId;
        public string InstallId;
        public string Text;
    }

    public class GuideAnswer
    {
        public string Text;
        /// <summary>Spoken answer audio, or null for captions only.</summary>
        public System.Uri AudioUri;
        public bool Cached;
        /// <summary>True when the answer is the "needs a connection" message rather than a real answer.</summary>
        public bool Offline;
        public int? RemainingToday;
    }

    public class GuideQuizQuestion
    {
        public string PoiId;
        public string Question;
        public List<string> Options;
        public int AnswerIndex;
        public string Explanation;
        public System.Uri AudioUri;
    }

    /// <summary>
    /// The AI voice guide. Track A: <see cref="OfflineGuideService"/> (no answers, bundled quiz).
    /// Track B: an API implementation; screens depend only on this interface.
    /// </summary>
    public interface IGuideService
    {
        Task<GuideAnswer> AskAsync(GuideQuestion question, CancellationToken ct = default);
        Task<IReadOnlyList<GuideQuizQuestion>> GetQuizAsync(string siteId, string poiId, string language, GuideLevel level,
            CancellationToken ct = default);
    }
}
