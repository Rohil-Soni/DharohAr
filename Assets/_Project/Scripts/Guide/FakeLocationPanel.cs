using DharohAR.Content;
using DharohAR.UI;
using UnityEngine;

namespace DharohAR.Guide
{
    /// <summary>Editor / development-build controls to move the fake location around a site.</summary>
    public static class FakeLocationPanel
    {
        public static void Build(Transform parent, SiteManifest site)
        {
            if (!LocationServices.FakeAllowed) return;
            UiKitScreens.Paragraph(parent, "Dev: fake location", UiKit.BodySize * 0.7f, UiKit.Accent);
            if (!Application.isEditor)
                UiKit.Button("FakeToggle", parent, LocationServices.UsingFake ? "Use real GPS" : "Use fake location",
                    () => LocationServices.UseFake(!LocationServices.UsingFake), primary: false);
            var fake = LocationServices.Fake;
            UiKit.Button("FakeOutside", parent, "Outside the site", () =>
            {
                var (lat, lng) = GeoMath.Offset(site.Location.Lat, site.Location.Lng, site.Location.RadiusM * 3, 0);
                fake.Set(lat, lng);
            }, primary: false);
            UiKit.Button("FakeCentre", parent, "Site centre",
                () => fake.Set(site.Location.Lat, site.Location.Lng), primary: false);
            foreach (var poi in site.Pois)
            {
                if (poi.Geo == null) continue;
                var p = poi;
                UiKit.Button("Fake_" + p.Id, parent, "At " + L.Of(p.Title),
                    () => fake.Set(p.Geo.Lat, p.Geo.Lng), primary: false);
            }
        }
    }
}
