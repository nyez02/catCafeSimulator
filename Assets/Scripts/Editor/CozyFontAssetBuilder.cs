#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CatCafe.EditorTools
{
    /// <summary>
    /// Tạo và đồng bộ TMP_FontAsset tiếng Việt chuẩn (BeVietnamPro-SemiBold SDF, Dynamic SDFAA)
    /// để thay thế LiberationSans mặc định và gắn LiberationSans SDF làm fallback an toàn.
    /// </summary>
    public static class CozyFontAssetBuilder
    {
        private const string FontTtfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/BeVietnamPro-SemiBold.ttf";
        private const string FontSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/BeVietnamPro-SemiBold SDF.asset";
        private const string FallbackSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("Cat Cafe/Tạo & Áp Dụng Font Tiếng Việt (Be Vietnam Pro SDF)", false, 28)]
        public static void EnsureDefaultVietnameseTmpFont()
        {
            if (!File.Exists(FontTtfPath))
            {
                Debug.LogWarning($"[CozyFontAssetBuilder] Không tìm thấy {FontTtfPath}, giữ nguyên font hiện tại.");
                return;
            }

            AssetDatabase.ImportAsset(FontTtfPath, ImportAssetOptions.ForceUpdate);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[CozyFontAssetBuilder] Không thể nạp Font từ {FontTtfPath}.");
                return;
            }

            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontSdfPath);
            if (fontAsset == null || fontAsset.material == null)
            {
                if (fontAsset != null)
                {
                    AssetDatabase.DeleteAsset(FontSdfPath);
                }

                fontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    64,
                    6,
                    GlyphRenderMode.SDFAA,
                    1024,
                    1024,
                    AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (fontAsset == null)
                {
                    Debug.LogError("[CozyFontAssetBuilder] TMP_FontAsset.CreateFontAsset trả về null.");
                    return;
                }

                fontAsset.name = "BeVietnamPro-SemiBold SDF";
                AssetDatabase.CreateAsset(fontAsset, FontSdfPath);

                if (fontAsset.atlasTexture != null && !AssetDatabase.Contains(fontAsset.atlasTexture))
                {
                    fontAsset.atlasTexture.name = "BeVietnamPro-SemiBold Atlas";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
                }

                if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
                {
                    fontAsset.material.name = "BeVietnamPro-SemiBold Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }

                EditorUtility.SetDirty(fontAsset);
                AssetDatabase.SaveAssets();
            }

            ApplyToTmpSettings(fontAsset);
        }

        private static void ApplyToTmpSettings(TMP_FontAsset primaryFont)
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null)
            {
                Debug.LogWarning($"[CozyFontAssetBuilder] Không tìm thấy {TmpSettingsPath}.");
                return;
            }

            TMP_FontAsset fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackSdfPath);
            SerializedObject so = new SerializedObject(settings);

            SerializedProperty defaultProp = so.FindProperty("m_defaultFontAsset");
            if (defaultProp != null)
            {
                defaultProp.objectReferenceValue = primaryFont;
            }

            SerializedProperty fallbackProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbackProp != null && fallbackProp.isArray && fallbackFont != null)
            {
                var existing = new List<Object>();
                for (int i = 0; i < fallbackProp.arraySize; i++)
                {
                    Object obj = fallbackProp.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (obj != null && obj != primaryFont && !existing.Contains(obj))
                    {
                        existing.Add(obj);
                    }
                }
                if (!existing.Contains(fallbackFont))
                {
                    existing.Insert(0, fallbackFont);
                }

                fallbackProp.arraySize = existing.Count;
                for (int i = 0; i < existing.Count; i++)
                {
                    fallbackProp.GetArrayElementAtIndex(i).objectReferenceValue = existing[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[CozyFontAssetBuilder] Đã áp dụng BeVietnamPro-SemiBold SDF làm Default TMP Font (fallback: LiberationSans SDF).");
        }
    }
}
#endif
