using System;

namespace DharohAR.Guide
{
    /// <summary>
    /// A circle with hysteresis: entered at <see cref="RadiusM"/>, left only beyond radius + margin, so a
    /// position hovering at the edge doesn't flicker in and out.
    /// </summary>
    public class Geofence
    {
        public readonly string Id;
        public readonly double Lat;
        public readonly double Lng;
        public readonly float RadiusM;
        public bool Inside { get; private set; }
        public double LastDistanceM { get; private set; } = double.PositiveInfinity;

        public Geofence(string id, double lat, double lng, float radiusM)
        {
            Id = id;
            Lat = lat;
            Lng = lng;
            RadiusM = Math.Max(1f, radiusM);
        }

        /// <summary>Exit margin: a quarter of the radius, at least 10 m.</summary>
        public float ExitRadiusM => RadiusM + Math.Max(10f, RadiusM * 0.25f);

        /// <summary>Feeds a position. Returns +1 on enter, -1 on exit, 0 otherwise.</summary>
        public int Update(double lat, double lng)
        {
            LastDistanceM = GeoMath.DistanceM(lat, lng, Lat, Lng);
            if (!Inside && LastDistanceM <= RadiusM)
            {
                Inside = true;
                return 1;
            }
            if (Inside && LastDistanceM > ExitRadiusM)
            {
                Inside = false;
                return -1;
            }
            return 0;
        }

        public void Reset()
        {
            Inside = false;
            LastDistanceM = double.PositiveInfinity;
        }
    }
}
