using DharohAR.Content;
using DharohAR.Guide;
using NUnit.Framework;

namespace DharohAR.Tests
{
    public class GeoTests
    {
        [Test]
        public void Haversine_KnownDistances()
        {
            // New Delhi → Mumbai great-circle distance is about 1,150 km.
            Assert.AreEqual(1150000, GeoMath.DistanceM(28.6139, 77.2090, 19.0760, 72.8777), 10000);
            // One degree of latitude ≈ 111.2 km
            Assert.AreEqual(111195, GeoMath.DistanceM(0, 0, 1, 0), 50);
            Assert.AreEqual(0, GeoMath.DistanceM(12.3, 45.6, 12.3, 45.6), 1e-6);
        }

        [Test]
        public void Bearing_CardinalDirections()
        {
            Assert.AreEqual(0, GeoMath.BearingDeg(0, 0, 1, 0), 0.01);
            Assert.AreEqual(90, GeoMath.BearingDeg(0, 0, 0, 1), 0.01);
            Assert.AreEqual(180, GeoMath.BearingDeg(1, 0, 0, 0), 0.01);
            Assert.AreEqual(270, GeoMath.BearingDeg(0, 1, 0, 0), 0.01);
        }

        [Test]
        public void Offset_RoundTripsDistance()
        {
            var (lat, lng) = GeoMath.Offset(28.6, 77.2, 30, 40);
            Assert.AreEqual(50, GeoMath.DistanceM(28.6, 77.2, lat, lng), 0.5);
        }

        static (double, double) At(double north) => GeoMath.Offset(28.6, 77.2, north, 0);

        [Test]
        public void Geofence_EntersAtRadius_ExitsOnlyPastMargin()
        {
            var f = new Geofence("s", 28.6, 77.2, 100);
            var (a, b) = At(120);
            Assert.AreEqual(0, f.Update(a, b));
            (a, b) = At(95);
            Assert.AreEqual(1, f.Update(a, b));
            (a, b) = At(110); // outside radius but inside exit margin (125)
            Assert.AreEqual(0, f.Update(a, b));
            Assert.IsTrue(f.Inside);
            (a, b) = At(99);
            Assert.AreEqual(0, f.Update(a, b), "no second enter");
            (a, b) = At(130);
            Assert.AreEqual(-1, f.Update(a, b));
            Assert.IsFalse(f.Inside);
        }

        [Test]
        public void Geofence_SmallRadius_UsesTenMetreMargin()
        {
            Assert.AreEqual(25f, new Geofence("p", 0, 0, 15).ExitRadiusM, 1e-4);
        }

        [Test]
        public void Monitor_RaisesSiteAndPoiEvents_IgnoresInaccurateFixes()
        {
            var m = TestSupport.LoadBundledManifest();
            var mon = new GeofenceMonitor(m);
            int entered = 0, exited = 0;
            string arrived = null;
            mon.SiteEntered += () => entered++;
            mon.SiteExited += () => exited++;
            mon.PoiArrived += p => arrived = p.Id;

            var gate = m.FindPoi("gate").Geo;
            mon.Update(new GeoFix(gate.Lat, gate.Lng, 500f));
            Assert.AreEqual(0, entered, "500 m accuracy ignored");

            mon.Update(new GeoFix(gate.Lat, gate.Lng, 5f));
            Assert.AreEqual(1, entered);
            Assert.AreEqual("gate", arrived);
            Assert.IsTrue(mon.IsAt("gate"));
            Assert.AreEqual(0, mon.DistanceTo(m.FindPoi("gate")).Value, 0.5);

            var (lat, lng) = GeoMath.Offset(m.Location.Lat, m.Location.Lng, 1000, 0);
            mon.Update(new GeoFix(lat, lng, 5f));
            Assert.AreEqual(1, exited);
            Assert.IsFalse(mon.IsAt("gate"));
        }

        [Test]
        public void NearbySites_PicksTheSiteImInside()
        {
            var sites = new[]
            {
                new SiteSummary { Id = "a", Location = new SiteLocation { Lat = 28.6, Lng = 77.2, RadiusM = 100 } },
                new SiteSummary { Id = "b", Location = new SiteLocation { Lat = 19.0, Lng = 72.8, RadiusM = 100 } }
            };
            var d = new NearbySiteDetector(sites);
            d.Update(new GeoFix(19.0, 72.8, 10));
            Assert.AreEqual("b", d.Current.Id);
            d.Update(new GeoFix(0, 0, 10));
            Assert.IsNull(d.Current);
        }
    }
}
