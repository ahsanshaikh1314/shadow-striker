using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>The palette, the materials and the pictures and meshes they are painted on.</summary>
    internal static class MaterialBuilder
    {
        private static readonly Color[] PaletteColors =
        {
            // Row 0 (bottom)
            Hex("#252B36"), // 0: Floor Slate
            Hex("#4A5568"), // 1: Wall Concrete
            Hex("#8C6239"), // 2: Crate / Cover
            Hex("#333B4A"), // 3: Paving slabs
            // Row 1
            Hex("#D93845"), // 4: Ninja Scarf / Accent
            Hex("#252B36"), // 5: Trims and joints
            Hex("#64728A"), // 6: Ledges
            Hex("#F2C94C"), // 7: Boss Gold
            // Row 2
            Hex("#2E7D52"), // 8: Unused
            Hex("#333A48"), // 9: Steel / Weapon
            Hex("#4D3620"), // 10: Crate bands
            Hex("#12151C"), // 11: Dark Visor / Trim
            // Row 3 (top)
            Hex("#8FC1FF"), // 12: Zone light (glows, as do the two after it)
            Hex("#1FB8AE"), // 13: Safe light, under a vent
            Hex("#ED8936"), // 14: Orange Accent
            Hex("#FFFFFF")  // 15: White
        };

        /// <summary>The palette, or a zone's version of it with some of its sixteen colours changed.</summary>
        internal static Texture2D CreatePaletteTexture(string fileName, Dictionary<int, Color> changes = null)
        {
            string texPath = $"{ShadowStrikeAssetBuilder.ArtRoot}/{fileName}";
            const int cellSize = 16;
            const int grid = 4;
            int size = cellSize * grid;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int idx = 0; idx < PaletteColors.Length; idx++)
            {
                int col = idx % grid;
                int row = idx / grid;
                Color c = changes != null && changes.TryGetValue(idx, out Color changed) ? changed : PaletteColors[idx];
                c.a = idx >= StageKit.Glow && idx <= StageKit.Lamp ? 1f : 0f; // how strongly it glows, see Room.shader
                for (int y = row * cellSize; y < (row + 1) * cellSize; y++)
                {
                    for (int x = col * cellSize; x < (col + 1) * cellSize; x++)
                    {
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();

            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(texPath) is TextureImporter importer)
            {
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        internal static Material CreateLitMaterial(string fileName, Texture2D paletteTex, Color? grime = null)
        {
            string matPath = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader litShader = Shader.Find("Shadow Strike/Room");
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = litShader;
            }

            mat.SetTexture("_BaseMap", paletteTex);
            mat.SetFloat("_Glow", 1.9f);
            mat.SetTexture("_Surface", StageKit.Surface("Walls"));
            mat.SetColor("_Grime", grime ?? new Color(0.12f, 0.17f, 0.18f));
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material CreateSightMaterial(string fileName, Color colour, string shader = "Shadow Strike/Sight")
        {
            string path = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{fileName}";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            material.renderQueue = -1; // the shader's own
            material.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material CreateUnlitMaterial(string fileName, Color color, bool transparent)
        {
            string matPath = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlitShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = unlitShader;
            }

            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>A white spot that fades out toward its rim: shadows under feet and pools of light.</summary>
        internal static Texture2D SoftSpot()
        {
            const int Size = 64;
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float away = new Vector2(x - Size * 0.5f + 0.5f, y - Size * 0.5f + 0.5f).magnitude / (Size * 0.5f);
                    float light = Mathf.Clamp01(1f - away);
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, light * light * (3f - 2f * light)));
                }
            }
            return CharacterModelBuilder.SavePicture(picture, $"{ShadowStrikeAssetBuilder.ArtRoot}/Tex_SoftSpot.png", true, 64);
        }

        internal static void CreatePaletteMeshes()
        {
            SavePalettePrimitiveMesh("Mesh_Floor.asset", PrimitiveType.Cube, 0);
            SavePalettePrimitiveMesh("Mesh_Wall.asset", PrimitiveType.Cube, 1);
            SavePalettePrimitiveMesh("Mesh_Crate.asset", PrimitiveType.Cube, 2);
            SavePalettePrimitiveMesh("Mesh_NinjaBody.asset", PrimitiveType.Capsule, 3);
            SavePalettePrimitiveMesh("Mesh_NinjaScarf.asset", PrimitiveType.Cube, 4);
            SavePalettePrimitiveMesh("Mesh_SentinelBody.asset", PrimitiveType.Capsule, 5);
            SavePalettePrimitiveMesh("Mesh_GunnerBody.asset", PrimitiveType.Capsule, 6);
            SavePalettePrimitiveMesh("Mesh_BossCrown.asset", PrimitiveType.Cube, 7);
            SavePalettePrimitiveMesh("Mesh_WeaponSteel.asset", PrimitiveType.Cube, 9);
            SavePalettePrimitiveMesh("Mesh_SkinHead.asset", PrimitiveType.Sphere, 10);
            SavePalettePrimitiveMesh("Mesh_Visor.asset", PrimitiveType.Cube, 11);
        }

        private static Mesh SavePalettePrimitiveMesh(string assetName, PrimitiveType primitiveType, int paletteIndex)
        {
            string meshPath = $"{ShadowStrikeAssetBuilder.MeshesRoot}/{assetName}";
            GameObject temp = GameObject.CreatePrimitive(primitiveType);
            Mesh sourceMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Mesh cloned = Object.Instantiate(sourceMesh);
            Object.DestroyImmediate(temp);

            int col = paletteIndex % 4;
            int row = paletteIndex / 4;
            Vector2 uvCenter = new Vector2((col + 0.5f) / 4f, (row + 0.5f) / 4f);

            Vector2[] uvs = new Vector2[cloned.vertexCount];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = uvCenter;
            }
            cloned.uv = uvs;

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(cloned, existing);
                Object.DestroyImmediate(cloned);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(cloned, meshPath);
            return cloned;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
