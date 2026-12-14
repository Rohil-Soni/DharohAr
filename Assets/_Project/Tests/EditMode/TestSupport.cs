using System.IO;
using System.Threading;
using DharohAR.Content;
using UnityEngine;

namespace DharohAR.Tests
{
    static class TestSupport
    {
        public static string SiteFolder(string siteId) =>
            Path.Combine(Application.streamingAssetsPath, "Sites", siteId);

        /// <summary>Editor-only file read for tests (the app itself reads StreamingAssets with UnityWebRequest).</summary>
        public static SiteManifest LoadBundledManifest(string siteId = "temple1") =>
            ManifestParser.Parse(File.ReadAllText(Path.Combine(SiteFolder(siteId), "manifest.json")));

        /// <summary>Runs task continuations inline so state-machine tests are deterministic.</summary>
        public sealed class InlineContinuations : System.IDisposable
        {
            readonly SynchronizationContext _previous = SynchronizationContext.Current;
            public InlineContinuations() => SynchronizationContext.SetSynchronizationContext(null);
            public void Dispose() => SynchronizationContext.SetSynchronizationContext(_previous);
        }
    }
}
