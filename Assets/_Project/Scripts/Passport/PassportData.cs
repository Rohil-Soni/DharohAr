using System;
using System.Collections.Generic;

namespace DharohAR.Passport
{
    /// <summary>
    /// Everything the passport keeps. No personal data: no names, accounts or coordinates — only which sites
    /// and places were visited, how (geo/qr), when, and quiz scores.
    /// </summary>
    public class PassportData
    {
        public int SchemaVersion = 1;
        public List<Stamp> Stamps = new List<Stamp>();
        public List<EarnedBadge> Badges = new List<EarnedBadge>();
        /// <summary>siteId → trailId → POI ids seen (on site or as a remote hotspot).</summary>
        public Dictionary<string, Dictionary<string, List<string>>> TrailProgress =
            new Dictionary<string, Dictionary<string, List<string>>>();
        /// <summary>"siteId/poiId" → best result.</summary>
        public Dictionary<string, QuizBest> QuizBest = new Dictionary<string, QuizBest>();
        /// <summary>Changes not yet sent to the server (Track B sync).</summary>
        public List<PendingChange> Pending = new List<PendingChange>();
    }

    public enum StampMethod
    {
        Geo,
        Qr
    }

    public class Stamp
    {
        public string SiteId;
        public StampMethod Method;
        public bool Verified;
        /// <summary>Gate QR token for server verification later (Track B); null for geo stamps.</summary>
        public string Token;
        public DateTime At;
    }

    public class EarnedBadge
    {
        public string Id;
        /// <summary>Site the badge belongs to (trail badges), or null for global badges.</summary>
        public string SiteId;
        public DateTime At;
    }

    public class QuizBest
    {
        public int Correct;
        public int Total;
        public DateTime At;
        public bool Passed => Total > 0 && Correct * 100 >= Total * BadgeRules.QuizPassPercent;
    }

    public class PendingChange
    {
        public string Kind; // stamp | badge | quiz
        public string Key;
        public DateTime At;
    }
}
