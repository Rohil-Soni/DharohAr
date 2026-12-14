using System;
using System.Collections.Generic;
using DharohAR.Content;

namespace DharohAR.Guide
{
    /// <summary>Which catalog site (if any) the visitor is inside, with the same hysteresis as the guide.</summary>
    public class NearbySiteDetector
    {
        readonly List<(SiteSummary site, Geofence fence)> _sites = new List<(SiteSummary, Geofence)>();
        public float MaxAccuracyM = 100f;

        public SiteSummary Current { get; private set; }
        public event Action<SiteSummary> Changed;

        public NearbySiteDetector(IEnumerable<SiteSummary> sites)
        {
            foreach (var s in sites)
                if (s.Location != null)
                    _sites.Add((s, new Geofence(s.Id, s.Location.Lat, s.Location.Lng, s.Location.RadiusM)));
        }

        public void Update(GeoFix fix)
        {
            if (fix.AccuracyM > MaxAccuracyM) return;
            SiteSummary nearest = null;
            var best = double.MaxValue;
            foreach (var (site, fence) in _sites)
            {
                fence.Update(fix.Lat, fix.Lng);
                if (fence.Inside && fence.LastDistanceM < best)
                {
                    best = fence.LastDistanceM;
                    nearest = site;
                }
            }
            if (nearest == Current) return;
            Current = nearest;
            Changed?.Invoke(nearest);
        }
    }
}
