using UnityEditor;
using UnityEngine;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Idempotent project setup. Run from the menu or in batchmode:
    /// Unity -batchmode -nographics -quit -projectPath . -executeMethod DharohAR.EditorTools.ProjectSetup.RunAll
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("DharohAR/Run Project Setup")]
        public static void RunAll()
        {
            XrSetup.Run();
            PlayerSetup.Run();
            AndroidManifestSetup.Run();
            FontSetup.Run();
            SceneSetup.Run();
            ManifestHashTool.UpdateAll();
            SiteIndexTool.Write();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Done.");
        }
    }
}
