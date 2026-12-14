using System;
using System.IO;
using System.Linq;
using DharohAR.Passport;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class PassportTests
    {
        string _dir;
        string _path;
        DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "dharohar-tests-" + Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_dir, "passport.json");
            _now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        PassportStore NewStore() => new PassportStore(_path, () => _now);

        [Test]
        public void Stamp_IsUnverified_AndRecordsMethod()
        {
            var store = NewStore();
            var stamp = store.AddStamp("temple1", StampMethod.Geo);
            Assert.IsNotNull(stamp);
            Assert.IsFalse(stamp.Verified);
            Assert.AreEqual(StampMethod.Geo, stamp.Method);
            Assert.IsNull(stamp.Token, "geo stamps carry no token");
            Assert.AreEqual(_now, stamp.At);
        }

        [Test]
        public void NoDuplicateStamps_QrLaterAttachesToken()
        {
            var store = NewStore();
            var added = 0;
            store.StampAdded += _ => added++;
            store.AddStamp("temple1", StampMethod.Geo);
            Assert.IsNull(store.AddStamp("temple1", StampMethod.Geo));
            Assert.IsNull(store.AddStamp("temple1", StampMethod.Qr, "tok"));
            Assert.AreEqual(1, store.Data.Stamps.Count);
            Assert.AreEqual(1, added);
            Assert.AreEqual("tok", store.GetStamp("temple1").Token, "token kept for later verification");
        }

        [Test]
        public void Store_RoundTripsThroughDisk()
        {
            var store = NewStore();
            store.AddStamp("temple1", StampMethod.Qr, "abc");
            store.RecordPoiSeen(TestSupport.LoadBundledManifest(), "gate");
            store.RecordQuiz("temple1", "gate", 1, 1);

            var reloaded = NewStore();
            var stamp = reloaded.GetStamp("temple1");
            Assert.AreEqual(StampMethod.Qr, stamp.Method);
            Assert.AreEqual("abc", stamp.Token);
            Assert.AreEqual(_now, stamp.At);
            Assert.AreEqual(1, reloaded.TrailSeenCount("temple1", "highlights"));
            Assert.AreEqual(1f, reloaded.BestQuizScore("temple1"));
            Assert.IsTrue(reloaded.HasBadge(BadgeRules.FirstSite));
            Assert.IsTrue(reloaded.Data.Pending.Count >= 3, "changes queued for sync");
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            StringAssert.Contains("\"Qr\"", File.ReadAllText(_path), "enums stored as names");
        }

        [Test]
        public void CorruptFile_StartsEmpty_AndKeepsBackup()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_path, "{ broken");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var store = NewStore();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(0, store.Data.Stamps.Count);
            Assert.IsTrue(File.Exists(_path + ".corrupt"));
        }

        [Test]
        public void Trail_CompletesWhenAllPoisSeen_AwardsBadgeOnce()
        {
            var site = TestSupport.LoadBundledManifest();
            var trail = site.Trails.Single(t => t.Id == "highlights");
            var store = NewStore();
            foreach (var poi in trail.PoiIds.Take(trail.PoiIds.Count - 1))
                Assert.IsEmpty(store.RecordPoiSeen(site, poi));
            Assert.IsFalse(store.HasBadge("explorer", "temple1"));

            var earned = store.RecordPoiSeen(site, trail.PoiIds.Last());
            Assert.AreEqual(1, earned.Count);
            Assert.AreEqual("explorer", earned[0].Id);
            Assert.AreEqual("temple1", earned[0].SiteId);
            Assert.IsEmpty(store.RecordPoiSeen(site, trail.PoiIds.Last()), "seeing it again changes nothing");
            Assert.AreEqual(1, store.Data.Badges.Count(b => b.Id == "explorer"));
        }

        [Test]
        public void RemoteProgress_CountsForTrails_NeverForStamps()
        {
            var site = TestSupport.LoadBundledManifest();
            var store = NewStore();
            foreach (var poi in site.Trails[0].PoiIds) store.RecordPoiSeen(site, poi);
            Assert.IsTrue(store.HasBadge("explorer", "temple1"));
            Assert.IsFalse(store.HasStamp("temple1"));
            Assert.IsFalse(store.HasBadge(BadgeRules.FirstSite));
        }

        [Test]
        public void GlobalBadges_FirstAndThreeSites()
        {
            var store = NewStore();
            store.AddStamp("a", StampMethod.Geo);
            Assert.IsTrue(store.HasBadge(BadgeRules.FirstSite));
            store.AddStamp("b", StampMethod.Geo);
            Assert.IsFalse(store.HasBadge(BadgeRules.ThreeSites));
            store.AddStamp("c", StampMethod.Qr, "t");
            Assert.IsTrue(store.HasBadge(BadgeRules.ThreeSites));
            Assert.AreEqual(1, store.Data.Badges.Count(b => b.Id == BadgeRules.FirstSite));
        }

        [Test]
        public void FiveQuizzesPassed_AwardsBadge_FailedOnesDontCount()
        {
            var store = NewStore();
            for (var i = 0; i < 4; i++) store.RecordQuiz("s", "p" + i, 3, 3);
            store.RecordQuiz("s", "fail", 1, 3);
            Assert.IsFalse(store.HasBadge(BadgeRules.FiveQuizzes), "1/3 is below the pass mark");
            store.RecordQuiz("s", "p4", 2, 3);
            Assert.IsTrue(store.HasBadge(BadgeRules.FiveQuizzes));
        }
    }
}
