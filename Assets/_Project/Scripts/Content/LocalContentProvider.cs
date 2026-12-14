using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DharohAR.Core;
using Newtonsoft.Json;

namespace DharohAR.Content
{
    /// <summary>
    /// Sites bundled under StreamingAssets/&lt;sitesFolder&gt;/. The catalog comes from index.json
    /// (generated at build time: folders inside an APK can't be listed), then each site's manifest.json.
    /// </summary>
    public class LocalContentProvider : IContentProvider
    {
        public const string IndexFile = "index.json";

        readonly string _sitesFolder;
        readonly Dictionary<string, SiteManifest> _manifests = new Dictionary<string, SiteManifest>();
        List<SiteSummary> _catalog;

        public LocalContentProvider(string sitesFolder)
        {
            _sitesFolder = sitesFolder.Trim('/');
        }

        public class SiteIndex
        {
            public List<string> Sites = new List<string>();
        }

        public async Task<IReadOnlyList<SiteSummary>> GetCatalogAsync(CancellationToken ct = default)
        {
            if (_catalog != null) return _catalog;
            var json = await StreamingAssetsReader.ReadTextAsync(StreamingAssetsReader.ToUri($"{_sitesFolder}/{IndexFile}"), ct);
            var index = JsonConvert.DeserializeObject<SiteIndex>(json) ?? new SiteIndex();
            var catalog = new List<SiteSummary>();
            foreach (var id in index.Sites)
            {
                try
                {
                    var m = await GetManifestAsync(id, ct);
                    catalog.Add(new SiteSummary
                    {
                        Id = m.Id, Version = m.Version, Name = m.Name, Description = m.Description, Location = m.Location
                    });
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    Log.Warn("Content", $"Skipping site {id}: {e.Message}");
                }
            }
            _catalog = catalog;
            return _catalog;
        }

        public async Task<SiteManifest> GetManifestAsync(string siteId, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(siteId)) throw new ArgumentException("No site id.", nameof(siteId));
            if (_manifests.TryGetValue(siteId, out var cached)) return cached;
            var json = await StreamingAssetsReader.ReadTextAsync(StreamingAssetsReader.ToUri($"{_sitesFolder}/{siteId}/manifest.json"), ct);
            var manifest = ManifestParser.Parse(json);
            if (manifest.Id != siteId) throw new ManifestException($"Folder {siteId} holds manifest for {manifest.Id}.");
            _manifests[siteId] = manifest;
            return manifest;
        }

        public Uri ResolveAsset(string siteId, string pathOrUrl)
        {
            if (string.IsNullOrEmpty(pathOrUrl)) return null;
            if (pathOrUrl.Contains("://")) return new Uri(pathOrUrl);
            return StreamingAssetsReader.ToUri($"{_sitesFolder}/{siteId}/{pathOrUrl.TrimStart('/')}");
        }
    }
}
