using DharohAR.Tour;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class TourSequenceTests
    {
        [Test]
        public void NextPrevious_StayInBounds()
        {
            var seq = new TourSequence(new[] { "a", "b", "c" });
            Assert.AreEqual("a", seq.Current);
            Assert.IsFalse(seq.Previous());
            Assert.IsTrue(seq.Next());
            Assert.IsTrue(seq.Next());
            Assert.IsFalse(seq.Next());
            Assert.AreEqual("c", seq.Current);
            Assert.IsFalse(seq.HasNext);
        }

        [Test]
        public void GoTo_RaisesChangedOnce()
        {
            var seq = new TourSequence(new[] { "a", "b" });
            var changes = 0;
            seq.Changed += _ => changes++;
            Assert.IsTrue(seq.GoTo("b"));
            Assert.IsFalse(seq.GoTo("b"));
            Assert.IsFalse(seq.GoTo("zz"));
            Assert.AreEqual(1, changes);
        }
    }
}
