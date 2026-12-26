using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>The game's one font, made once from the icon pack and then kept.</summary>
    internal static class FontBuilder
    {
        /// <summary>
        /// Ibarra Real Nova, from the icon pack (free licence), with Unity's own font behind it for anything it lacks. It is
        /// made once and then kept, as every text in the game points at it.
        /// </summary>
        public static TMP_FontAsset GetOrCreateTmpFont()
        {
            const string FontPath = "Assets/_Game/Art/Fonts/Ibarra_SemiBold.asset";
            TMP_FontAsset face = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (face != null) return face;
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Modern GDR - Free icons pack/01_Demo/Font/IbarraRealNova-SemiBold.ttf");
            if (source != null)
            {
                ShadowStrikeAssetBuilder.EnsureFolder("Assets/_Game/Art/Fonts");
                face = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                var letters = new System.Text.StringBuilder("\u00a0\u00b7\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u00d7\u00b0");
                for (char c = ' '; c <= '~'; c++) letters.Append(c);
                face.TryAddCharacters(letters.ToString(), out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.Log($"[Shadow Strike] The font lacks: {missing}");
                face.atlasPopulationMode = AtlasPopulationMode.Static;
                if (fallback != null) face.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                face.name = "Ibarra_SemiBold";
                AssetDatabase.CreateAsset(face, FontPath);
                face.material.name = "Ibarra_SemiBold Material";
                face.atlasTexture.name = "Ibarra_SemiBold Atlas";
                AssetDatabase.AddObjectToAsset(face.material, face);
                AssetDatabase.AddObjectToAsset(face.atlasTexture, face);
                AssetDatabase.SaveAssets();
                return face;
            }
            if (fallback != null) return fallback;

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            ShadowStrikeAssetBuilder.EnsureFolder("Assets/_Game");
            ShadowStrikeAssetBuilder.EnsureFolder(ShadowStrikeAssetBuilder.ArtRoot);
            ShadowStrikeAssetBuilder.EnsureFolder($"{ShadowStrikeAssetBuilder.ArtRoot}/Fonts");

            string fontPath = $"{ShadowStrikeAssetBuilder.ArtRoot}/Fonts/ShadowStrike_TMP_Font.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (existing != null)
            {
                return existing;
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (sourceFont == null)
            {
                return null;
            }

            TMP_FontAsset tmpFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (tmpFont == null)
            {
                return null;
            }

            tmpFont.name = "ShadowStrike_TMP_Font";
            AssetDatabase.CreateAsset(tmpFont, fontPath);

            if (tmpFont.material != null)
            {
                tmpFont.material.name = "ShadowStrike_TMP_Font Material";
                AssetDatabase.AddObjectToAsset(tmpFont.material, fontPath);
            }
            if (tmpFont.atlasTexture != null)
            {
                tmpFont.atlasTexture.name = "ShadowStrike_TMP_Font Atlas";
                AssetDatabase.AddObjectToAsset(tmpFont.atlasTexture, fontPath);
            }

            EditorUtility.SetDirty(tmpFont);
            AssetDatabase.SaveAssets();
            return tmpFont;
        }
    }
}
