using System;

namespace DharohAR.Guide
{
    /// <summary>Manually positioned location for the editor and development builds.</summary>
    public class FakeLocationSource : ILocationSource
    {
        public LocationStatus Status { get; private set; } = LocationStatus.Stopped;
        public GeoFix? Latest { get; private set; }
        public event Action<GeoFix> Updated;
        public event Action<LocationStatus> StatusChanged;

        public void StartUpdates()
        {
            Status = LocationStatus.Running;
            StatusChanged?.Invoke(Status);
            if (Latest.HasValue) Updated?.Invoke(Latest.Value);
        }

        public void StopUpdates()
        {
            Status = LocationStatus.Stopped;
            StatusChanged?.Invoke(Status);
        }

        public void Set(double lat, double lng, float accuracyM = 5f)
        {
            Latest = new GeoFix(lat, lng, accuracyM, DateTime.UtcNow.Ticks / 1e7);
            if (Status == LocationStatus.Running) Updated?.Invoke(Latest.Value);
        }
    }
}
