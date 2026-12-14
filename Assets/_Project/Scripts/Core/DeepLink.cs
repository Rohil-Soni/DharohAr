using System;
using System.Text.RegularExpressions;

namespace DharohAR.Core
{
    /// <summary>
    /// A site link: <c>dharohar://site/&lt;siteId&gt;?t=&lt;token&gt;</c> (testing) or the gate QR App Link
    /// <c>https://&lt;appLinkHost&gt;/s/&lt;siteId&gt;?t=&lt;token&gt;</c>. The token is optional and unverified here.
    /// </summary>
    public class DeepLink
    {
        public const int MaxTokenLength = 512;
        static readonly Regex SiteIdPattern = new Regex("^[a-z0-9][a-z0-9_-]{0,63}$");

        public string SiteId { get; private set; }
        public string Token { get; private set; }
        public bool FromAppLink { get; private set; }

        public static bool TryParse(string url, string scheme, string appLinkHost, out DeepLink link)
        {
            link = null;
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;

            string siteId;
            bool appLink;
            var segments = uri.AbsolutePath.Trim('/').Split('/');
            if (!string.IsNullOrEmpty(scheme) && string.Equals(uri.Scheme, scheme, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(uri.Host, "site", StringComparison.OrdinalIgnoreCase) || segments.Length != 1) return false;
                siteId = segments[0];
                appLink = false;
            }
            else if (uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(appLinkHost) &&
                     string.Equals(uri.Host, appLinkHost, StringComparison.OrdinalIgnoreCase))
            {
                if (segments.Length != 2 || segments[0] != "s") return false;
                siteId = segments[1];
                appLink = true;
            }
            else return false;

            siteId = Uri.UnescapeDataString(siteId).ToLowerInvariant();
            if (!SiteIdPattern.IsMatch(siteId)) return false;

            var token = QueryValue(uri.Query, "t");
            if (token != null && (token.Length == 0 || token.Length > MaxTokenLength)) token = null;
            link = new DeepLink { SiteId = siteId, Token = token, FromAppLink = appLink };
            return true;
        }

        static string QueryValue(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return null;
            foreach (var pair in query.TrimStart('?').Split('&'))
            {
                var i = pair.IndexOf('=');
                var k = i < 0 ? pair : pair.Substring(0, i);
                if (k != key) continue;
                return i < 0 ? "" : Uri.UnescapeDataString(pair.Substring(i + 1).Replace('+', ' '));
            }
            return null;
        }
    }
}
