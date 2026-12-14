using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DharohAR.EditorTools
{
    /// <summary>
    /// Dynamic TMP font asset for Noto Sans Devanagari, added as a global TMP fallback so Hindi renders
    /// in every text without per-label font changes.
    /// </summary>
    public static class FontSetup
    {
        const string FontPath = "Assets/_Project/Art/Fonts/NotoSansDevanagari-Regular.ttf";
        const string AssetPath = "Assets/_Project/Art/Fonts/NotoSansDevanagari SDF.asset";
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static void Run()
        {
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (fontAsset == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                if (font == null)
                {
                    Debug.LogWarning("[Setup] Missing " + FontPath);
                    return;
                }
                fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                fontAsset.name = "NotoSansDevanagari SDF";
                AssetDatabase.CreateAsset(fontAsset, AssetPath);
                var atlas = fontAsset.atlasTextures[0];
                atlas.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                EditorUtility.SetDirty(fontAsset);
                AssetDatabase.SaveAssets();
            }

            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var list = so.FindProperty("m_fallbackFontAssets");
            for (var i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset)
                    return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fontAsset;
            so.ApplyModifiedProperties();
            Debug.Log("[Setup] Devanagari font added as TMP fallback.");
        }
    }
}
