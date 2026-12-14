using System;

namespace DharohAR.Guide
{
    public enum VisitMethod
    {
        Geo,
        Qr
    }

    /// <summary>On-site events other modules listen to (the passport, in Phase 4).</summary>
    public static class GuideEvents
    {
        /// <summary>The visitor is at a site: by location, or by opening its gate QR (token may be null).</summary>
        public static event Action<string, VisitMethod, string> SiteVisited;
        /// <summary>(siteId, poiId) the visitor physically arrived at a POI.</summary>
        public static event Action<string, string> PoiArrived;

        public static void RaiseSiteVisited(string siteId, VisitMethod method, string token = null) =>
            SiteVisited?.Invoke(siteId, method, token);

        public static void RaisePoiArrived(string siteId, string poiId) => PoiArrived?.Invoke(siteId, poiId);
    }
}
