using System;

namespace DharohAR.Guide
{
    /// <summary>Device GPS, or a fake one in the editor and dev builds.</summary>
    public interface ILocationSource
    {
        LocationStatus Status { get; }
        GeoFix? Latest { get; }
        event Action<GeoFix> Updated;
        event Action<LocationStatus> StatusChanged;
        void StartUpdates();
        void StopUpdates();
    }
}
