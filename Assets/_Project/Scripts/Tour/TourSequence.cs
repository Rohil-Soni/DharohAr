using System;
using System.Collections.Generic;

namespace DharohAR.Tour
{
    /// <summary>Ordered tour steps (POI ids) and the current position.</summary>
    public class TourSequence
    {
        readonly List<string> _poiIds;
        public int Index { get; private set; }
        public int Count => _poiIds.Count;
        public string Current => Count == 0 ? null : _poiIds[Index];
        public bool HasNext => Index < Count - 1;
        public bool HasPrevious => Index > 0;
        public event Action<string> Changed;

        public TourSequence(IEnumerable<string> poiIds)
        {
            _poiIds = new List<string>(poiIds);
        }

        public bool Next() => Set(Index + 1);
        public bool Previous() => Set(Index - 1);

        public bool GoTo(string poiId)
        {
            var i = _poiIds.IndexOf(poiId);
            return i >= 0 && Set(i);
        }

        bool Set(int index)
        {
            if (index < 0 || index >= Count || index == Index) return false;
            Index = index;
            Changed?.Invoke(Current);
            return true;
        }
    }
}
