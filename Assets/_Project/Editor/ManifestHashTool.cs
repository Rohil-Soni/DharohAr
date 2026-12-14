using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Recomputes sha256 and bytes of every chunk in the bundled site manifests.
    /// </summary>
    public static class ManifestHashTool
    {
        [MenuItem("DharohAR/Update Manifest Hashes")]
        public static void UpdateAll()
        {
            var sitesRoot = Path.Combine(Application.streamingAssetsPath, "Sites");
            if (!Directory.Exists(sitesRoot)) return;
            foreach (var manifestPath in Directory.GetFiles(sitesRoot, "manifest.json", SearchOption.AllDirectories))
                UpdateManifest(manifestPath);
            AssetDatabase.Refresh();
        }

        static void UpdateManifest(string manifestPath)
        {
            var siteDir = Path.GetDirectoryName(manifestPath)!;
            var root = JObject.Parse(File.ReadAllText(manifestPath));
            var changed = 0;
            foreach (var chunk in root.SelectTokens("model.eras[*].chunks[*]"))
            {
                var rel = (string)chunk["path"];
                if (string.IsNullOrEmpty(rel)) continue;
                var file = Path.Combine(siteDir, rel);
                if (!File.Exists(file))
                {
                    Debug.LogWarning($"[Manifest] Missing chunk file {file}");
                    continue;
                }
                var bytes = File.ReadAllBytes(file);
                using var sha = SHA256.Create();
                var hash = System.BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                if ((string)chunk["sha256"] == hash && (long?)chunk["bytes"] == bytes.Length) continue;
                chunk["sha256"] = hash;
                chunk["bytes"] = bytes.Length;
                changed++;
            }
            if (changed == 0) return;
            File.WriteAllText(manifestPath, root.ToString(Formatting.Indented) + "\n");
            Debug.Log($"[Manifest] Updated {changed} chunk hashes in {manifestPath}");
        }
    }
}
