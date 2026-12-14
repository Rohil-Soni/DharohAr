using DharohAR.Guide;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class AutoPlayQueueTests
    {
        [Test]
        public void PlaysOncePerVisit()
        {
            var q = new AutoPlayQueue();
            Assert.AreEqual("gate", q.OnArrived("gate", busy: false));
            Assert.IsNull(q.OnArrived("gate", busy: false), "second arrival in the same visit");
            q.Reset();
            Assert.AreEqual("gate", q.OnArrived("gate", busy: false), "new visit plays again");
        }

        [Test]
        public void ArrivalWhileBusy_WaitsItsTurn()
        {
            var q = new AutoPlayQueue();
            q.OnArrived("gate", false);
            Assert.IsNull(q.OnArrived("shrine", busy: true));
            Assert.IsNull(q.OnArrived("shrine", busy: true), "not queued twice");
            Assert.AreEqual(1, q.Waiting);
            Assert.AreEqual("shrine", q.OnFinished());
            Assert.IsNull(q.OnFinished());
        }

        [Test]
        public void ManualPlay_CountsAsPlayed()
        {
            var q = new AutoPlayQueue();
            q.MarkPlayed("roof");
            Assert.IsNull(q.OnArrived("roof", false));
            Assert.IsTrue(q.HasPlayed("roof"));
        }
    }
}
