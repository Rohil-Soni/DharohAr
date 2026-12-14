using DharohAR.AR;
using DharohAR.Content;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class EraSwitchTests
    {
        TestSupport.InlineContinuations _inline;

        [SetUp]
        public void SetUp() => _inline = new TestSupport.InlineContinuations();

        [TearDown]
        public void TearDown() => _inline.Dispose();

        static ChunkSet Set(FakeLoader loader, params string[] ids)
        {
            var chunks = new System.Collections.Generic.List<ChunkInfo>();
            foreach (var id in ids) chunks.Add(new ChunkInfo { Id = id, Path = id + ".glb", LoadDistance = -1 });
            return new ChunkSet(chunks, loader);
        }

        static int Loaded(ChunkSet s) => s.CountIn(ChunkState.Loaded) + s.CountIn(ChunkState.Loading);

        [Test]
        public void Switch_KeepsOldEraUntilNewIsReady_ThenOnlyNewRemains()
        {
            var la = new FakeLoader();
            var lb = new FakeLoader();
            var sw = new EraSwitch();
            var today = Set(la, "base", "main");
            sw.Start("today", today);
            la.Complete(0);
            la.Complete(1);

            var restored = Set(lb, "base", "main");
            sw.Request("restored", restored);
            Assert.AreEqual("today", sw.CurrentEra, "not ready yet: today still shown");
            Assert.AreEqual(2, today.CountIn(ChunkState.Loaded));

            lb.Complete(0);
            Assert.IsFalse(sw.Tick());
            lb.Complete(1);
            Assert.IsTrue(sw.Tick());

            Assert.AreEqual("restored", sw.CurrentEra);
            Assert.AreEqual(0, Loaded(today), "old era fully unloaded");
            Assert.IsTrue(today.IsDisposed);
            Assert.AreEqual(2, restored.CountIn(ChunkState.Loaded));
        }

        [Test]
        public void RapidSwitches_DisposePendingSets()
        {
            var la = new FakeLoader();
            var lb = new FakeLoader { HonourCancellation = true };
            var lc = new FakeLoader();
            var sw = new EraSwitch();
            var today = Set(la, "a");
            sw.Start("today", today);
            la.Complete(0);

            var restored = Set(lb, "a");
            sw.Request("restored", restored);
            var original = Set(lc, "a");
            sw.Request("original", original);

            Assert.IsTrue(restored.IsDisposed);
            Assert.AreEqual(0, Loaded(restored));
            lc.Complete(0);
            sw.Tick();
            Assert.AreEqual("original", sw.CurrentEra);
            Assert.AreEqual(0, Loaded(today));
            Assert.AreEqual(1, original.CountIn(ChunkState.Loaded));
        }

        [Test]
        public void RequestingCurrentEra_CancelsPendingSwitch()
        {
            var la = new FakeLoader();
            var lb = new FakeLoader { HonourCancellation = true };
            var sw = new EraSwitch();
            sw.Start("today", Set(la, "a"));
            var restored = Set(lb, "a");
            sw.Request("restored", restored);
            sw.Request("today", Set(new FakeLoader(), "a"));
            Assert.IsNull(sw.Pending);
            Assert.IsTrue(restored.IsDisposed);
            Assert.AreEqual("today", sw.CurrentEra);
        }

        [Test]
        public void Tint_IsAppliedToChunksLoadedLater()
        {
            var loader = new FakeLoader();
            var set = Set(loader, "a");
            set.Tint = new UnityEngine.Color(1f, 0.5f, 0.5f);
            set.LoadAlwaysLoaded();
            var h = loader.Complete(0);
            Assert.AreEqual(0.5f, h.Tint.g, 1e-4f);
        }

        [Test]
        public void TintOf_DefaultsToWhite()
        {
            Assert.AreEqual(UnityEngine.Color.white, EraSwitcher.TintOf(new EraInfo()));
            Assert.AreEqual(0.55f, EraSwitcher.TintOf(TestSupport.LoadBundledManifest().FindEra("original")).g, 1e-4f);
        }
    }
}
