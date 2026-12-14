using System.Collections.Generic;

namespace DharohAR.Guide
{
    /// <summary>
    /// Auto-play rules for the on-site guide: each POI plays at most once per visit; arrivals while
    /// something is playing wait their turn; skipped POIs count as played.
    /// </summary>
    public class AutoPlayQueue
    {
        readonly HashSet<string> _played = new HashSet<string>();
        readonly Queue<string> _waiting = new Queue<string>();

        public bool HasPlayed(string poiId) => _played.Contains(poiId);
        public int Waiting => _waiting.Count;

        /// <summary>Arrival at a POI. Returns the POI to play now, or null (already played, or busy → queued).</summary>
        public string OnArrived(string poiId, bool busy)
        {
            if (_played.Contains(poiId) || _waiting.Contains(poiId)) return null;
            if (busy)
            {
                _waiting.Enqueue(poiId);
                return null;
            }
            _played.Add(poiId);
            return poiId;
        }

        /// <summary>Playback finished or skipped. Returns the next queued POI to play, if any.</summary>
        public string OnFinished()
        {
            while (_waiting.Count > 0)
            {
                var next = _waiting.Dequeue();
                if (_played.Add(next)) return next;
            }
            return null;
        }

        /// <summary>A POI played by hand also counts for this visit.</summary>
        public void MarkPlayed(string poiId) => _played.Add(poiId);

        /// <summary>New visit (left the site): everything can play again.</summary>
        public void Reset()
        {
            _played.Clear();
            _waiting.Clear();
        }
    }
}
