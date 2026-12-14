using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Content;
using DharohAR.Core;
using UnityEngine;

namespace DharohAR.AR
{
    public enum ChunkState
    {
        NotLoaded,
        Loading,
        Loaded,
        Unloading
    }

    /// <summary>A loaded chunk instance. Dispose destroys it and frees its meshes, materials and textures.</summary>
    public interface IChunkHandle : IDisposable
    {
        /// <summary>Bounds in the monument root's local (model) space.</summary>
        Bounds LocalBounds { get; }
        void SetVisible(bool visible);
        /// <summary>Multiplies the chunk's base colours (placeholder era tints).</summary>
        void SetTint(Color tint);
    }

    public interface IChunkLoader
    {
        /// <summary>Loads a chunk. Returns null on failure; throws OperationCanceledException when cancelled.</summary>
        Task<IChunkHandle> LoadAsync(ChunkInfo chunk, CancellationToken ct);
    }

    /// <summary>One chunk's state. Only <see cref="ChunkSet"/> changes it.</summary>
    public class ChunkSlot
    {
        public ChunkInfo Info { get; }
        public ChunkState State { get; internal set; } = ChunkState.NotLoaded;
        public IChunkHandle Handle { get; internal set; }
        public int LoadsStarted { get; internal set; }
        public int Failures { get; internal set; }
        internal CancellationTokenSource Cts;

        public ChunkSlot(ChunkInfo info)
        {
            Info = info;
        }
    }

    /// <summary>
    /// Streams the chunks of one era by distance. State machine per chunk:
    /// NotLoaded → Loading → Loaded → NotLoaded, and Loading → Unloading → NotLoaded when unloaded mid-load
    /// (the load is cancelled and whatever it produced is disposed). A chunk is only ever loaded once at a time.
    /// </summary>
    public class ChunkSet : IDisposable
    {
        public const int MaxFailures = 3;

        readonly IChunkLoader _loader;
        readonly List<ChunkSlot> _slots = new List<ChunkSlot>();
        readonly List<ChunkSlot> _byPriority;
        bool _disposed;

        public int MaxConcurrentLoads = 2;
        public IReadOnlyList<ChunkSlot> Slots => _slots;
        public event Action<ChunkSlot> ChunkLoaded;
        public event Action Disposed;
        public bool IsDisposed => _disposed;

        public ChunkSet(IEnumerable<ChunkInfo> chunks, IChunkLoader loader)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            foreach (var c in chunks) _slots.Add(new ChunkSlot(c));
            _byPriority = new List<ChunkSlot>(_slots);
            _byPriority.Sort((a, b) => a.Info.Priority.CompareTo(b.Info.Priority));
        }

        public bool AllAlwaysLoadedReady
        {
            get
            {
                foreach (var s in _slots)
                    if (s.Info.AlwaysLoaded && s.State != ChunkState.Loaded && s.Failures < MaxFailures)
                        return false;
                return true;
            }
        }

        public int CountIn(ChunkState state)
        {
            var n = 0;
            foreach (var s in _slots)
                if (s.State == state)
                    n++;
            return n;
        }

        /// <summary>Starts loading every always-loaded chunk (ignores distance).</summary>
        public void LoadAlwaysLoaded()
        {
            foreach (var s in _byPriority)
                if (s.Info.AlwaysLoaded)
                    RequestLoad(s);
        }

        /// <summary>
        /// Loads chunks in range and unloads chunks out of range. <paramref name="viewer"/> is in model space.
        /// A loaded chunk stays loaded until it is <paramref name="hysteresis"/> times its load distance away.
        /// </summary>
        public void UpdateDistances(Vector3 viewer, float hysteresis)
        {
            if (_disposed) return;
            foreach (var s in _byPriority)
            {
                if (ShouldBeLoaded(s, viewer, hysteresis))
                {
                    if (s.State == ChunkState.NotLoaded && CountIn(ChunkState.Loading) >= MaxConcurrentLoads) continue;
                    RequestLoad(s);
                }
                else
                {
                    RequestUnload(s);
                }
            }
        }

        public static bool ShouldBeLoaded(ChunkSlot s, Vector3 viewer, float hysteresis)
        {
            if (s.Info.AlwaysLoaded) return true;
            var d = DistanceTo(s, viewer);
            var limit = s.State == ChunkState.Loaded || s.State == ChunkState.Loading
                ? s.Info.LoadDistance * Mathf.Max(1f, hysteresis)
                : s.Info.LoadDistance;
            return d <= limit;
        }

        /// <summary>Distance to the chunk's bounds once loaded; before that, to its centre (or the model origin).</summary>
        public static float DistanceTo(ChunkSlot s, Vector3 viewer)
        {
            if (s.State == ChunkState.Loaded && s.Handle != null)
                return Mathf.Sqrt(s.Handle.LocalBounds.SqrDistance(viewer));
            var c = s.Info.Center;
            var centre = c != null && c.Length == 3 ? new Vector3(c[0], c[1], c[2]) : Vector3.zero;
            return Vector3.Distance(viewer, centre);
        }

        public void RequestLoad(ChunkSlot s)
        {
            if (_disposed || s.State != ChunkState.NotLoaded || s.Failures >= MaxFailures) return;
            s.State = ChunkState.Loading;
            s.LoadsStarted++;
            s.Cts = new CancellationTokenSource();
            _ = RunLoad(s, s.Cts.Token);
        }

        public void RequestUnload(ChunkSlot s)
        {
            switch (s.State)
            {
                case ChunkState.Loaded:
                    var handle = s.Handle;
                    s.Handle = null;
                    s.State = ChunkState.NotLoaded;
                    handle?.Dispose();
                    break;
                case ChunkState.Loading:
                    s.State = ChunkState.Unloading;
                    s.Cts?.Cancel();
                    break;
            }
        }

        async Task RunLoad(ChunkSlot s, CancellationToken ct)
        {
            IChunkHandle handle = null;
            var failed = false;
            try
            {
                handle = await _loader.LoadAsync(s.Info, ct);
                failed = handle == null && !ct.IsCancellationRequested;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                failed = true;
                Log.Error("Chunks", $"Loading {s.Info.Id} failed: {e.Message}");
            }

            s.Cts?.Dispose();
            s.Cts = null;

            if (_disposed || s.State != ChunkState.Loading || ct.IsCancellationRequested)
            {
                handle?.Dispose();
                s.State = ChunkState.NotLoaded;
                return;
            }

            if (failed || handle == null)
            {
                s.Failures++;
                s.State = ChunkState.NotLoaded;
                return;
            }

            s.Handle = handle;
            s.State = ChunkState.Loaded;
            if (_tint != Color.white) handle.SetTint(_tint);
            ChunkLoaded?.Invoke(s);
        }

        Color _tint = Color.white;

        /// <summary>Tint for every loaded chunk and every chunk loaded later.</summary>
        public Color Tint
        {
            get => _tint;
            set
            {
                _tint = value;
                foreach (var s in _slots) s.Handle?.SetTint(value);
            }
        }

        public void UnloadAll()
        {
            foreach (var s in _slots) RequestUnload(s);
        }

        public void Dispose()
        {
            if (_disposed) return;
            UnloadAll();
            _disposed = true;
            Disposed?.Invoke();
        }
    }
}
