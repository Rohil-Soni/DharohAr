using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.AR;
using DharohAR.Content;
using UnityEngine;

namespace DharohAR.Tests
{
    public sealed class FakeHandle : IChunkHandle
    {
        public bool Disposed;
        public Bounds LocalBounds { get; set; } = new Bounds(Vector3.zero, Vector3.one);
        public Color Tint = Color.white;
        public void SetVisible(bool visible) { }
        public void SetTint(Color tint) => Tint = tint;
        public void Dispose() => Disposed = true;
    }

    public sealed class FakeLoader : IChunkLoader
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
}
