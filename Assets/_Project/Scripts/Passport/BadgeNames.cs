using DharohAR.Content;
using DharohAR.UI;

namespace DharohAR.Passport
{
    /// <summary>Display names for badges and stamps (UI strings live in <see cref="L"/>).</summary>
    public static class BadgeNames
    {
        public static string Title(string badgeId)
        {
            var key = "badge." + badgeId;
            var s = L.Get(key);
            return s == key ? Humanize(badgeId) : s;
        }

        public static string Description(string badgeId)
        {
            var key = "badge." + badgeId + ".desc";
            var s = L.Get(key);
            return s == key ? "" : s;
        }

        public static string StampTitle(SiteManifest site) => L.Format("passport.stamped", L.Of(site.Name));

        public static string StampSubtitle(StampMethod method) =>
            L.Get(method == StampMethod.Qr ? "passport.byQr" : "passport.byGeo");

        static string Humanize(string id) =>
            string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1).Replace('_', ' ');
    }
}
