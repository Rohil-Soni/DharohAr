using System;

namespace DharohAR.AR
{
    /// <summary>
    /// Era switching without blank frames and with only one era kept: the next era's set loads in the
    /// background and replaces the current one once its always-loaded chunks are ready; the old set is
    /// disposed. A newer request replaces (and disposes) a pending one.
    /// </summary>
    public class EraSwitch
    {
        public string CurrentEra { get; private set; }
        public ChunkSet Current { get; private set; }
        public string PendingEra { get; private set; }
        public ChunkSet Pending { get; private set; }

        /// <summary>(oldEra, oldSet, newEra, newSet) when a switch completes; the old set is already disposed.</summary>
        public event Action<string, ChunkSet, string, ChunkSet> Switched;

        public void Start(string era, ChunkSet set)
        {
            Current?.Dispose();
            Pending?.Dispose();
            Pending = null;
            PendingEra = null;
            CurrentEra = era;
            Current = set;
            Current.LoadAlwaysLoaded();
        }

        public void Request(string era, ChunkSet set)
        {
            if (era == CurrentEra && Pending == null)
            {
                set.Dispose();
                return;
            }
            Pending?.Dispose();
            if (era == CurrentEra)
            {
                Pending = null;
                PendingEra = null;
                set.Dispose();
                return;
            }
            Pending = set;
            PendingEra = era;
            Pending.LoadAlwaysLoaded();
            Tick();
        }

        /// <summary>Completes a pending switch once it's ready. Returns true when it switched.</summary>
        public bool Tick()
        {
            if (Pending == null || !Pending.AllAlwaysLoadedReady) return false;
            var oldEra = CurrentEra;
            var oldSet = Current;
            Current = Pending;
            CurrentEra = PendingEra;
            Pending = null;
            PendingEra = null;
            oldSet?.Dispose();
            Switched?.Invoke(oldEra, oldSet, CurrentEra, Current);
            return true;
        }

        public void Dispose()
        {
            Pending?.Dispose();
            Current?.Dispose();
            Pending = null;
            Current = null;
        }
    }
}
