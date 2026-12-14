using UnityEditor;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// XR Plug-in Management: ARCore enabled for Android, ARCore marked as required.
    /// </summary>
    public static class XrSetup
    {
        const string XrFolder = "Assets/XR";
        const string GeneralSettingsPath = XrFolder + "/XRGeneralSettingsPerBuildTarget.asset";
        const string ArCoreSettingsPath = XrFolder + "/Settings/ARCoreSettings.asset";
        const string ArCoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";

        public static void Run()
        {
            EnsureFolder(XrFolder);
            EnsureFolder(XrFolder + "/Settings");

            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(GeneralSettingsPath);
                if (perTarget == null)
                {
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, GeneralSettingsPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

            var settings = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            settings.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(settings.Manager, ArCoreLoader, BuildTargetGroup.Android);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(settings.Manager);
            EditorUtility.SetDirty(perTarget);

            var arCore = ARCoreSettings.currentSettings;
            if (arCore == null)
            {
                arCore = AssetDatabase.LoadAssetAtPath<ARCoreSettings>(ArCoreSettingsPath);
                if (arCore == null)
                {
                    arCore = ScriptableObject.CreateInstance<ARCoreSettings>();
                    AssetDatabase.CreateAsset(arCore, ArCoreSettingsPath);
                }
                ARCoreSettings.currentSettings = arCore;
            }
            arCore.requirement = ARCoreSettings.Requirement.Required;
            EditorUtility.SetDirty(arCore);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] XR: ARCore enabled for Android.");
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
