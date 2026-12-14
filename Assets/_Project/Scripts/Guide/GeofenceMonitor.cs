using System;
using System.Collections.Generic;
using DharohAR.Content;

namespace DharohAR.Guide
{
    /// <summary>
    /// One site's geofences: the site boundary and an arrival circle per POI. Fixes worse than
    /// <see cref="MaxAccuracyM"/> are ignored so a jumpy GPS doesn't trigger arrivals.
    /// </summary>
    public class GeofenceMonitor
    {
        public float MaxAccuracyM = 50f;

        readonly Geofence _site;
        readonly Dictionary<string, Geofence> _pois = new Dictionary<string, Geofence>();
        readonly SiteManifest _manifest;

        public bool InsideSite => _site.Inside;
        public GeoFix? LastFix { get; private set; }

        public event Action SiteEntered;
        public event Action SiteExited;
        public event Action<PoiInfo> PoiArrived;
        public event Action<PoiInfo> PoiLeft;

        public GeofenceMonitor(SiteManifest manifest)
        {
            _manifest = manifest;
            _site = new Geofence(manifest.Id, manifest.Location.Lat, manifest.Location.Lng, manifest.Location.RadiusM);
            foreach (var poi in manifest.Pois)
                if (poi.Geo != null)
                    _pois[poi.Id] = new Geofence(poi.Id, poi.Geo.Lat, poi.Geo.Lng, poi.ArriveRadiusM);
        }

        public void Update(GeoFix fix)
        {
            if (fix.AccuracyM > MaxAccuracyM) return;
            LastFix = fix;
            switch (_site.Update(fix.Lat, fix.Lng))
            {
                case 1: SiteEntered?.Invoke(); break;
                case -1: SiteExited?.Invoke(); break;
            }
            foreach (var poi in _manifest.Pois)
            {
                if (!_pois.TryGetValue(poi.Id, out var fence)) continue;
                switch (fence.Update(fix.Lat, fix.Lng))
                {
                    case 1: PoiArrived?.Invoke(poi); break;
                    case -1: PoiLeft?.Invoke(poi); break;
                }
            }
        }

        public bool IsAt(string poiId) => _pois.TryGetValue(poiId, out var f) && f.Inside;

        /// <summary>Distance to a POI from the last accepted fix, or null if unknown.</summary>
        public double? DistanceTo(PoiInfo poi)
        {
            if (!LastFix.HasValue || poi.Geo == null) return null;
            return GeoMath.DistanceM(LastFix.Value.Lat, LastFix.Value.Lng, poi.Geo.Lat, poi.Geo.Lng);
        }

        public double? BearingTo(PoiInfo poi)
        {
            if (!LastFix.HasValue || poi.Geo == null) return null;
            return GeoMath.BearingDeg(LastFix.Value.Lat, LastFix.Value.Lng, poi.Geo.Lat, poi.Geo.Lng);
        }

        /// <summary>Distance to the site centre from the last accepted fix.</summary>
        public double? DistanceToSite => LastFix.HasValue ? _site.LastDistanceM : (double?)null;
    }
}
