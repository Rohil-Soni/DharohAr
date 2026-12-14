using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DharohAR.Content;
using DharohAR.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace DharohAR.Passport
{
    /// <summary>
    /// The passport on disk (JSON in persistentDataPath), written through on every change with an atomic
    /// replace. One stamp per site; remote tour progress counts toward trails, never toward stamps.
    /// </summary>
    public class PassportStore
    {
        static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() },
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        readonly string _path;
        readonly Func<DateTime> _now;

        public PassportData Data { get; private set; }

        public event Action<Stamp> StampAdded;
        public event Action<IReadOnlyList<EarnedBadge>> BadgesEarned;
        public event Action Changed;

        public PassportStore(string path, Func<DateTime> now = null)
        {
            _path = path;
            _now = now ?? (() => DateTime.UtcNow);
            Data = Load(path);
        }

        static PassportData Load(string path)
        {
            try
            {
                if (File.Exists(path))
                    return JsonConvert.DeserializeObject<PassportData>(File.ReadAllText(path), Json) ?? new PassportData();
            }
            catch (Exception e)
            {
                Log.Error("Passport", $"Passport file unreadable, keeping a backup: {e.Message}");
                try
                {
                    File.Copy(path, path + ".corrupt", true);
                }
                catch (Exception)
                {
                }
            }
            return new PassportData();
        }

        void Save()
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(Data, Json));
            if (File.Exists(_path)) File.Replace(tmp, _path, null);
            else File.Move(tmp, _path);
            Changed?.Invoke();
        }

        public bool HasStamp(string siteId) => Data.Stamps.Any(s => s.SiteId == siteId);
        public Stamp GetStamp(string siteId) => Data.Stamps.FirstOrDefault(s => s.SiteId == siteId);

        /// <summary>Stamps a site (once). A QR visit to a geo-stamped site attaches the token for verification.</summary>
        public Stamp AddStamp(string siteId, StampMethod method, string token = null)
        {
            if (string.IsNullOrEmpty(siteId)) return null;
            var existing = GetStamp(siteId);
            if (existing != null)
            {
                if (method == StampMethod.Qr && !string.IsNullOrEmpty(token) && string.IsNullOrEmpty(existing.Token))
                {
                    existing.Token = token;
                    AddPending("stamp", siteId);
                    Save();
                }
                return null;
            }
            var stamp = new Stamp
            {
                SiteId = siteId, Method = method, Verified = false,
                Token = method == StampMethod.Qr ? token : null, At = _now()
            };
            Data.Stamps.Add(stamp);
            AddPending("stamp", siteId);
            var badges = AwardGlobal();
            Save();
            StampAdded?.Invoke(stamp);
            if (badges.Count > 0) BadgesEarned?.Invoke(badges);
            return stamp;
        }

        /// <summary>Records that a POI was seen, on site or as a remote hotspot; completes trails.</summary>
        public IReadOnlyList<EarnedBadge> RecordPoiSeen(SiteManifest site, string poiId)
        {
            var changed = false;
            foreach (var trail in site.Trails)
            {
                if (!trail.PoiIds.Contains(poiId)) continue;
                if (!Data.TrailProgress.TryGetValue(site.Id, out var trails))
                    Data.TrailProgress[site.Id] = trails = new Dictionary<string, List<string>>();
                if (!trails.TryGetValue(trail.Id, out var seen)) trails[trail.Id] = seen = new List<string>();
                if (seen.Contains(poiId)) continue;
                seen.Add(poiId);
                changed = true;
            }
            if (!changed) return Array.Empty<EarnedBadge>();

            var earned = new List<EarnedBadge>();
            foreach (var trail in BadgeRules.CompletedTrails(Data, site))
                if (TryAward(trail.Badge, site.Id, out var b))
                    earned.Add(b);
            Save();
            if (earned.Count > 0) BadgesEarned?.Invoke(earned);
            return earned;
        }

        public int TrailSeenCount(string siteId, string trailId) =>
            Data.TrailProgress.TryGetValue(siteId, out var t) && t.TryGetValue(trailId, out var seen) ? seen.Count : 0;

        public static string QuizKey(string siteId, string poiId) => $"{siteId}/{poiId}";

        /// <summary>Saves a quiz result if it beats the best so far. Returns true when it's a new best.</summary>
        public bool RecordQuiz(string siteId, string poiId, int correct, int total)
        {
            if (total <= 0) return false;
            correct = Math.Max(0, Math.Min(correct, total));
            var key = QuizKey(siteId, poiId);
            if (Data.QuizBest.TryGetValue(key, out var best) &&
                (long)best.Correct * total >= (long)correct * best.Total)
                return false;
            Data.QuizBest[key] = new QuizBest { Correct = correct, Total = total, At = _now() };
            AddPending("quiz", key);
            var badges = AwardGlobal();
            Save();
            if (badges.Count > 0) BadgesEarned?.Invoke(badges);
            return true;
        }

        /// <summary>Best score (0..1) across a site's quizzes, or null if none taken.</summary>
        public float? BestQuizScore(string siteId)
        {
            var prefix = siteId + "/";
            var results = Data.QuizBest.Where(p => p.Key.StartsWith(prefix)).Select(p => p.Value).ToList();
            if (results.Count == 0) return null;
            return results.Max(r => r.Total > 0 ? (float)r.Correct / r.Total : 0f);
        }

        public bool HasBadge(string id, string siteId = null) =>
            Data.Badges.Any(b => b.Id == id && b.SiteId == siteId);

        /// <summary>Marks pending changes as synced (Track B).</summary>
        public void ClearPending()
        {
            if (Data.Pending.Count == 0) return;
            Data.Pending.Clear();
            Save();
        }

        List<EarnedBadge> AwardGlobal()
        {
            var earned = new List<EarnedBadge>();
            foreach (var id in BadgeRules.GlobalEarned(Data))
                if (TryAward(id, null, out var b))
                    earned.Add(b);
            return earned;
        }

        bool TryAward(string id, string siteId, out EarnedBadge badge)
        {
            badge = null;
            if (HasBadge(id, siteId)) return false;
            badge = new EarnedBadge { Id = id, SiteId = siteId, At = _now() };
            Data.Badges.Add(badge);
            AddPending("badge", siteId == null ? id : $"{siteId}/{id}");
            return true;
        }

        void AddPending(string kind, string key)
        {
            if (Data.Pending.Any(p => p.Kind == kind && p.Key == key)) return;
            Data.Pending.Add(new PendingChange { Kind = kind, Key = key, At = _now() });
        }
    }
}
