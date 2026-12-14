using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DharohAR.Content
{
    /// <summary>Catalog entry shown on the Home screen.</summary>
    public class SiteSummary
    {
        public string Id;
        public int Version;
        public LocalizedText Name;
        public LocalizedText Description;
        public SiteLocation Location;
    }

    /// <summary>
    /// Where sites come from. Track A: bundled in StreamingAssets. Track B: the API plus a local cache.
    /// Screens depend only on this interface.
    /// </summary>
    public interface IContentProvider
    {
        Task<IReadOnlyList<SiteSummary>> GetCatalogAsync(CancellationToken ct = default);
        Task<SiteManifest> GetManifestAsync(string siteId, CancellationToken ct = default);
        /// <summary>URI of a manifest asset (chunk or audio), given its path or URL as written in the manifest.</summary>
        Uri ResolveAsset(string siteId, string pathOrUrl);
    }
}
