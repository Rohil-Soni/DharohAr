namespace DharohAR.Guide
{
    /// <summary>A position fix in WGS84 degrees.</summary>
    public readonly struct GeoFix
    {
        public readonly double Lat;
        public readonly double Lng;
        public readonly float AccuracyM;
        public readonly double Timestamp;

        public GeoFix(double lat, double lng, float accuracyM, double timestamp = 0)
        {
            Lat = lat;
            Lng = lng;
            AccuracyM = accuracyM;
            Timestamp = timestamp;
        }

        public override string ToString() => $"{Lat:F6}, {Lng:F6} ±{AccuracyM:F0} m";
    }

    public enum LocationStatus
    {
        Stopped,
        Starting,
        Running,
        TimedOut,
        Disabled,
        Denied,
        Failed
    }
}
