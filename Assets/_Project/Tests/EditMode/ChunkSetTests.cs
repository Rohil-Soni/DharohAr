using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.AR;
using DharohAR.Content;
using NUnit.Framework;
using UnityEngine;

namespace DharohAR.Tests
{
    public class ChunkSetTests
    {
        sealed class FakeHandle : IChunkHandle
        {
            public bool Disposed;
            public Bounds LocalBounds { get; set; } = new Bounds(Vector3.zero, Vector3.one);
            public void SetVisible(bool visible) { }
            public void Dispose() => Disposed = true;
        }

        sealed class FakeLoader : IChunkLoader
        {
            public readonly List<(ChunkInfo chunk, TaskCompletionSource<IChunkHandle> tcs, CancellationToken ct)> Calls =
                new List<(ChunkInfo, TaskCompletionSource<IChunkHandle>, CancellationToken)>();
            public bool HonourCancellation;

            public Task<IChunkHandle> LoadAsync(ChunkInfo chunk, CancellationToken ct)
            {
                var tcs = new TaskCompletionSource<IChunkHandle>();
                if (HonourCancellation) ct.Register(() => tcs.TrySetCanceled());
                Calls.Add((chunk, tcs, ct));
                return tcs.Task;
            }

            public FakeHandle Complete(int call, Bounds? bounds = null)
            {
                var h = new FakeHandle();
                if (bounds.HasValue) h.LocalBounds = bounds.Value;
                Calls[call].tcs.TrySetResult(h);
                return h;
            }
        }

        TestSupport.InlineContinuations _inline;
        FakeLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _inline = new TestSupport.InlineContinuations();
            _loader = new FakeLoader();
        }

        [TearDown]
        public void TearDown() => _inline.Dispose();

        static ChunkInfo Chunk(string id, float loadDistance, int priority = 0, float[] center = null) =>
            new ChunkInfo { Id = id, Path = id + ".glb", LoadDistance = loadDistance, Priority = priority, Center = center };

        [Test]
        public void RequestLoad_Twice_LoadsOnce()
        {
            var set = new ChunkSet(new[] { Chunk("a", -1) }, _loader);
            var slot = set.Slots[0];
            set.RequestLoad(slot);
            set.RequestLoad(slot);
            set.UpdateDistances(Vector3.zero, 1.25f);
            set.LoadAlwaysLoaded();
            Assert.AreEqual(1, _loader.Calls.Count);
            Assert.AreEqual(ChunkState.Loading, slot.State);

            _loader.Complete(0);
            Assert.AreEqual(ChunkState.Loaded, slot.State);
            set.RequestLoad(slot);
            set.UpdateDistances(Vector3.zero, 1.25f);
            Assert.AreEqual(1, _loader.Calls.Count, "a loaded chunk must not load again");
        }

        [Test]
        public void UnloadDuringLoad_DisposesLateResult_AndEndsNotLoaded()
        {
            var set = new ChunkSet(new[] { Chunk("a", 3) }, _loader);
            var slot = set.Slots[0];
            set.RequestLoad(slot);
            set.RequestUnload(slot);
            Assert.AreEqual(ChunkState.Unloading, slot.State);
            Assert.IsTrue(_loader.Calls[0].ct.IsCancellationRequested, "unload must cancel the load");

            var late = _loader.Complete(0);
            Assert.IsTrue(late.Disposed, "a result that arrives after unload must be disposed (no orphan)");
            Assert.AreEqual(ChunkState.NotLoaded, slot.State);
            Assert.IsNull(slot.Handle);
        }

        [Test]
        public void UnloadDuringLoad_WithCancellingLoader_EndsNotLoaded_AndCanLoadAgain()
        {
            _loader.HonourCancellation = true;
            var set = new ChunkSet(new[] { Chunk("a", 3) }, _loader);
            var slot = set.Slots[0];
            set.RequestLoad(slot);
            set.RequestUnload(slot);
            Assert.AreEqual(ChunkState.NotLoaded, slot.State);
            Assert.AreEqual(0, slot.Failures, "cancellation is not a failure");

            set.RequestLoad(slot);
            Assert.AreEqual(2, _loader.Calls.Count);
            _loader.Complete(1);
            Assert.AreEqual(ChunkState.Loaded, slot.State);
        }

        [Test]
        public void LoadWhileUnloading_DoesNotStartSecondLoad()
        {
            var set = new ChunkSet(new[] { Chunk("a", 3) }, _loader);
            var slot = set.Slots[0];
            set.RequestLoad(slot);
            set.RequestUnload(slot);
            set.RequestLoad(slot);
            Assert.AreEqual(1, _loader.Calls.Count);
            _loader.Complete(0);
            Assert.AreEqual(ChunkState.NotLoaded, slot.State);
        }

        [Test]
        public void Distance_LoadsInRange_UnloadsOutOfRange_WithHysteresis()
        {
            var set = new ChunkSet(new[] { Chunk("pillar", 3, center: new[] { 0f, 0f, 0f }) }, _loader);
            var slot = set.Slots[0];

            set.UpdateDistances(new Vector3(0, 0, 4), 1.25f);
            Assert.AreEqual(0, _loader.Calls.Count, "out of range: no load");

            set.UpdateDistances(new Vector3(0, 0, 2), 1.25f);
            Assert.AreEqual(1, _loader.Calls.Count);
            _loader.Complete(0, new Bounds(Vector3.zero, Vector3.zero));

            set.UpdateDistances(new Vector3(0, 0, 3.5f), 1.25f);
            Assert.AreEqual(ChunkState.Loaded, slot.State, "within hysteresis band: stays loaded");

            set.UpdateDistances(new Vector3(0, 0, 4f), 1.25f);
            Assert.AreEqual(ChunkState.NotLoaded, slot.State);
        }

        [Test]
        public void Distance_UsesBoundsOnceLoaded()
        {
            var set = new ChunkSet(new[] { Chunk("wide", 3) }, _loader);
            var slot = set.Slots[0];
            set.RequestLoad(slot);
            _loader.Complete(0, new Bounds(new Vector3(0, 0, 10), new Vector3(2, 2, 2)));
            Assert.AreEqual(1f, ChunkSet.DistanceTo(slot, new Vector3(0, 0, 12)), 1e-4f);
        }

        [Test]
        public void AlwaysLoaded_IgnoresDistance()
        {
            var set = new ChunkSet(new[] { Chunk("base", -1) }, _loader);
            set.UpdateDistances(new Vector3(0, 0, 1000), 1.25f);
            Assert.AreEqual(1, _loader.Calls.Count);
            _loader.Complete(0);
            set.UpdateDistances(new Vector3(0, 0, 1000), 1.25f);
            Assert.AreEqual(ChunkState.Loaded, set.Slots[0].State);
        }

        [Test]
        public void ConcurrentLoads_AreCapped_InPriorityOrder()
        {
            var set = new ChunkSet(new[] { Chunk("c", 5, 2), Chunk("a", 5, 0), Chunk("d", 5, 3), Chunk("b", 5, 1) }, _loader);
            set.UpdateDistances(Vector3.zero, 1.25f);
            Assert.AreEqual(2, _loader.Calls.Count);
            Assert.AreEqual("a", _loader.Calls[0].chunk.Id);
            Assert.AreEqual("b", _loader.Calls[1].chunk.Id);

            _loader.Complete(0);
            set.UpdateDistances(Vector3.zero, 1.25f);
            Assert.AreEqual(3, _loader.Calls.Count);
            Assert.AreEqual("c", _loader.Calls[2].chunk.Id);
        }

        [Test]
        public void FailedLoads_StopAfterMaxFailures()
        {
            var set = new ChunkSet(new[] { Chunk("bad", -1) }, _loader);
            for (var i = 0; i < ChunkSet.MaxFailures + 2; i++)
            {
                set.UpdateDistances(Vector3.zero, 1.25f);
                if (i < _loader.Calls.Count) _loader.Calls[i].tcs.TrySetResult(null);
            }
            Assert.AreEqual(ChunkSet.MaxFailures, _loader.Calls.Count);
            Assert.AreEqual(ChunkState.NotLoaded, set.Slots[0].State);
        }

        [Test]
        public void Dispose_UnloadsEverything_AndLateResultsAreDisposed()
        {
            var set = new ChunkSet(new[] { Chunk("a", -1), Chunk("b", -1) }, _loader);
            set.LoadAlwaysLoaded();
            var loaded = _loader.Complete(0);
            set.Dispose();
            Assert.IsTrue(loaded.Disposed);
            var late = _loader.Complete(1);
            Assert.IsTrue(late.Disposed);
            foreach (var s in set.Slots) Assert.AreEqual(ChunkState.NotLoaded, s.State);
        }
    }
}
