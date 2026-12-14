using System.IO;
using System.Linq;
using DharohAR.Content;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Writes StreamingAssets/Sites/index.json (the list of bundled site ids). Runs before every build,
    /// from setup and from the menu.
    /// </summary>
    public class SiteIndexTool : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => Write();

        [MenuItem("DharohAR/Update Site Index")]
        public static void Write()
        {
            var root = Path.Combine(Application.streamingAssetsPath, "Sites");
            if (!Directory.Exists(root)) return;
            var index = new LocalContentProvider.SiteIndex
            {
                Sites = Directory.GetDirectories(root)
                    .Where(d => File.Exists(Path.Combine(d, "manifest.json")))
                    .Select(Path.GetFileName)
                    .OrderBy(id => id)
                    .ToList()
            };
            var path = Path.Combine(root, LocalContentProvider.IndexFile);
            var json = JsonConvert.SerializeObject(index, Formatting.Indented) + "\n";
            if (File.Exists(path) && File.ReadAllText(path) == json) return;
            File.WriteAllText(path, json);
            AssetDatabase.Refresh();
            Debug.Log($"[Setup] Site index: {string.Join(", ", index.Sites)}");
        }
    }
}
