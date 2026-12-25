using System;
using System.IO;
using ShadowStrike.Core;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>Draws the blades' streaks and gathers what effects wear at run time into Resources/EffectArt.</summary>
    internal static class EffectBuilder
    {
        private const string ArtPath = "Assets/_Game/Resources/EffectArt.asset";

        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ArtPath));
            EffectArt art = AssetDatabase.LoadAssetAtPath<EffectArt>(ArtPath);
            if (art == null)
            {
                AssetDatabase.Refresh();
                art = ScriptableObject.CreateInstance<EffectArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }
            art.slashes = new[]
            {
                // One keen edge with a thin wake; two narrow cuts; one broad, torn sweep.
                Slash("Katana", (u, v, torn) => Edge(v, 0.86f, 0.05f) + 0.55f * Wake(u, v, 0.86f, 0.5f, torn)),
                Slash("Fangs", (u, v, torn) => Edge(v, 0.9f, 0.035f) + Edge(v, 0.56f, 0.035f) + 0.4f * Wake(u, v, 0.9f, 0.22f, torn) + 0.4f * Wake(u, v, 0.56f, 0.2f, torn)),
                Slash("Nodachi", (u, v, torn) => Edge(v, 0.88f, 0.09f) + 0.85f * Wake(u, v, 0.88f, 0.85f, torn))
            };
            art.smoke = StageKit.Soft("Mat_Smoke", StageKit.Picture("smoke_07"), Color.white, light: false, order: 5);
            art.spark = StageKit.Soft("Mat_Spark", ShadowStrikeAssetBuilder.SoftSpot(), new Color(2.4f, 2.4f, 2.4f, 1f), light: true, order: 12);
            var iron = PropMesh.Matt("#23252F");
            art.bomb = new PropMesh().Ball(Vector3.zero, 0.2f, iron, 10).Ring(Vector3.zero, 0.202f, 0.045f, PropMesh.Glow(new Color(1f, 0.42f, 0.12f)), default, 14)
                .Tube(new Vector3(0f, 0.21f, 0f), 0.06f, 0.05f, 0.07f, PropMesh.Matt("#6B7188")).Tube(new Vector3(0.02f, 0.29f, 0f), 0.012f, 0.012f, 0.12f, PropMesh.Matt("#8A6B44"), new Vector3(0f, 0f, -18f), 4)
                .Ball(new Vector3(0.04f, 0.36f, 0f), 0.04f, PropMesh.Glow(new Color(1f, 0.85f, 0.35f)), 6).Save("Prop_Bomb");
            art.prop = PropMesh.Material();
            EditorUtility.SetDirty(art);
        }

        // u runs from the streak's tail to the blade, v from the grip to the tip.
        private static Material Slash(string name, Func<float, float, float, float> shape)
        {
            const int Wide = 256, Tall = 64;
            var picture = new Texture2D(Wide, Tall, TextureFormat.RGBA32, false);
            for (int y = 0; y < Tall; y++)
            {
                for (int x = 0; x < Wide; x++)
                {
                    float u = (x + 0.5f) / Wide, v = (y + 0.5f) / Tall;
                    // Long streaks: noise that changes quickly across the blade and slowly along it.
                    float torn = Mathf.PerlinNoise(u * 3.5f + 7f, v * 26f) * 0.65f + Mathf.PerlinNoise(u * 9f, v * 60f + 3f) * 0.35f;
                    float along = Mathf.Pow(u, 1.6f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.05f);
                    float rim = Mathf.SmoothStep(0f, 1f, v / 0.06f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.06f);
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(shape(u, v, torn) * along * rim)));
                }
            }
            Texture2D saved = CharacterModelBuilder.SavePicture(picture, $"{ShadowStrikeAssetBuilder.ArtRoot}/Tex_Slash_{name}.png", true, 256);
            return StageKit.Soft($"Mat_Slash_{name}", saved, Color.white, light: true, order: 11);
        }

        private static float Edge(float v, float at, float width) => Mathf.Exp(-(v - at) * (v - at) / (width * width));

        private static float Wake(float u, float v, float from, float depth, float torn)
        {
            float back = (from - v) / depth;
            return back < 0f || back > 1f ? 0f : (1f - back) * (1f - back) * Mathf.SmoothStep(0.25f, 0.75f, torn + u * 0.25f);
        }
    }
}
