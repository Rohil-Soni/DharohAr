using System;

namespace DharohAR.Guide
{
    public static class GeoMath
    {
        public const double EarthRadiusM = 6371008.8;

        static double Rad(double deg) => deg * Math.PI / 180.0;

        /// <summary>Great-circle distance in metres.</summary>
        public static double DistanceM(double lat1, double lng1, double lat2, double lng2)
        {
            var dLat = Rad(lat2 - lat1);
            var dLng = Rad(lng2 - lng1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            return 2 * EarthRadiusM * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
        }

        /// <summary>Initial bearing from point 1 to point 2, degrees clockwise from north (0..360).</summary>
        public static double BearingDeg(double lat1, double lng1, double lat2, double lng2)
        {
            var y = Math.Sin(Rad(lng2 - lng1)) * Math.Cos(Rad(lat2));
            var x = Math.Cos(Rad(lat1)) * Math.Sin(Rad(lat2)) -
                    Math.Sin(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Cos(Rad(lng2 - lng1));
            var deg = Math.Atan2(y, x) * 180.0 / Math.PI;
            return (deg + 360.0) % 360.0;
        }

        /// <summary>Moves a point by metres north/east (small offsets; used by the fake location panel).</summary>
        public static (double lat, double lng) Offset(double lat, double lng, double northM, double eastM)
        {
            var dLat = northM / EarthRadiusM * 180.0 / Math.PI;
            var dLng = eastM / (EarthRadiusM * Math.Cos(Rad(lat))) * 180.0 / Math.PI;
            return (lat + dLat, lng + dLng);
        }
    }
}
