using System;
using System.Collections.Generic;
using System.IO;
using ShadowStrike.Core;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// The building blocks of a room. Walls and pillars come from the Maze pack, resized to fit a plan;
    /// crates, gates and lanterns are made here to match. All are painted with cells of the palette, so a zone
    /// recolours everything by changing one material, and each is symmetrical, so rooms can be mirrored.
    /// </summary>
    internal static class StageKit
    {
        private const string Maze = "Assets/Maze/Models";

        // Cells of the palette. The last three glow.
        public const int Wall = 1, Crate = 2, Gate = 4, Trim = 5, Ridge = 6, Steel = 9, Frame = 10, Dark = 11, Glow = 12, Safe = 13, Lamp = 14;

        private static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();
        private static Texture2D _shades;

        /// <summary>Forgets what was made, so that the next build makes it again.</summary>
        public static void Begin() => Made.Clear();

        private static Mesh Keep(string name, Vector3? size, Func<PropMesh> make)
        {
            if (Made.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
            return Made[name] = make().Save(name, size);
        }

        /// <summary>Rocks, pines, tufts and a rare stone lantern scattered round the floors, between two lines along z.</summary>
        public static Mesh Outskirts(string room, List<Rect> floors, float from, float to) => Keep($"Stage_Land_{room}", null, () =>
        {
            const float Cell = 2.1f;
            int seed = 17;
            foreach (char c in room) seed = unchecked(seed * 31 + c);
            var random = new System.Random(seed);
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);

            float left = float.MaxValue, right = float.MinValue;
            foreach (Rect floor in floors) { left = Mathf.Min(left, floor.xMin); right = Mathf.Max(right, floor.xMax); }

            Color rock = PropMesh.Matt("#586178"), pale = PropMesh.Matt("#747D93"), trunk = PropMesh.Matt("#4A3430");
            Color[] leaves = { PropMesh.Matt("#2F6656"), PropMesh.Matt("#47784F"), PropMesh.Matt("#2A5870") };
            var land = new PropMesh();

            for (float z = from + Cell * 0.5f; z < to; z += Cell)
                for (float x = left - 10f; x < right + 10f; x += Cell)
                {
                    var at = new Vector3(x + Between(-0.7f, 0.7f), 0f, z + Between(-0.7f, 0.7f));
                    float gap = float.MaxValue; // how far to the nearest floor
                    foreach (Rect floor in floors)
                        gap = Mathf.Min(gap, new Vector2(Mathf.Max(floor.xMin - at.x, 0f, at.x - floor.xMax), Mathf.Max(floor.yMin - at.z, 0f, at.z - floor.yMax)).magnitude);
                    int kind = random.Next(100);
                    if (gap < 0.9f || kind >= 62) continue;
                    float size = Between(0.7f, 1.25f);
                    if (kind < 20 && gap > 1.8f) // a pine
                    {
                        Color leaf = leaves[random.Next(leaves.Length)];
                        land.Tube(at + Vector3.up * 0.25f * size, 0.1f * size, 0.08f * size, 0.5f * size, trunk, default, 5);
                        for (int tier = 0; tier < 3; tier++)
                            land.Tube(at + Vector3.up * (0.75f + tier * 0.42f) * size, (0.68f - tier * 0.16f) * size, 0f, 0.75f * size, leaf, default, 6);
                    }
                    else if (kind < 36) // rocks
                    {
                        for (int i = random.Next(1, 4); i > 0; i--)
                        {
                            float r = Between(0.22f, 0.55f) * size;
                            Vector3 spot = at + new Vector3(Between(-0.45f, 0.45f), 0f, Between(-0.45f, 0.45f));
                            land.Turned(spot, i == 1 ? pale : rock, 5, new Vector2(r * 0.85f, 0f), new Vector2(r, r * 0.45f), new Vector2(r * 0.5f, r * 0.95f), new Vector2(0f, r));
                        }
                    }
                    else if (kind < 59) // a tuft of grass
                    {
                        Color blade = leaves[random.Next(leaves.Length)] * 1.25f;
                        blade.a = 0f;
                        for (int i = 0; i < 4; i++)
                            land.Tube(at + new Vector3(Between(-0.25f, 0.25f), 0.17f, Between(-0.25f, 0.25f)), 0.07f, 0f, Between(0.25f, 0.45f), blade, new Vector3(Between(-18f, 18f), 0f, Between(-18f, 18f)), 3);
                    }
                    else // a stone lantern
                    {
                        land.Turned(at, pale, 6, new Vector2(0.24f, 0f), new Vector2(0.1f, 0.12f), new Vector2(0.09f, 0.55f), new Vector2(0.22f, 0.62f), new Vector2(0f, 0.62f))
                            .Box(at + Vector3.up * 0.76f, new Vector3(0.22f, 0.22f, 0.22f), PropMesh.Glow(new Color(1f, 0.68f, 0.32f), 0.85f))
                            .Tube(at + Vector3.up * 0.97f, 0.28f, 0f, 0.22f, rock, default, 6);
                    }
                }
            return land;
        });

        private static string Key(Vector3 size) => FormattableString.Invariant($"{size.x:0.##}x{size.y:0.##}x{size.z:0.##}");
        private static Color C(int cell) => PropMesh.Cell(cell);

        // How light the pack painted a spot, which tells its trims, boards and ledges apart.
        private static float Shade(Vector2 uv)
        {
            if (_shades == null)
            {
                _shades = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
                _shades.LoadImage(File.ReadAllBytes($"{Maze}/../Materials/Textures/ImphenziaPixPal_BaseColor.png"));
            }
            return _shades.GetPixelBilinear(uv.x, uv.y).g;
        }

        // ------------------------------------------------------------------------------------ building

        /// <summary>The pack's four-metre wall made any length and height: its trims keep their size, its boards are squeezed.</summary>
        public static Mesh WallOf(Vector3 size) => Keep($"Stage_Wall_{Key(size)}", size, () =>
        {
            bool across = size.x >= size.z;
            float length = across ? size.x : size.z, thick = across ? size.z : size.x, tall = size.y;
            float foot = Mathf.Min(0.3f, tall * 0.2f), cap = Mathf.Min(0.34f, tall * 0.22f);
            Matrix4x4 turn = Matrix4x4.Rotate(Quaternion.Euler(0f, across ? 0f : 90f, 0f));
            PropMesh wall = new PropMesh().Model($"{Maze}/Wall_3M.fbx", turn, spot =>
            {
                if (Shade(spot.Uv) < 0.2f) return C(Trim);
                bool ledge = spot.At.y > 1.35f && spot.At.y < 1.5f || spot.At.y > 2.39f && spot.At.y < 2.54f;
                return C(ledge ? Ridge : Wall);
            }, v =>
            {
                float y = v.y < 0.53f ? v.y / 0.53f * foot : v.y > 3.4f ? tall - (4f - v.y) / 0.6f * cap : Mathf.Lerp(foot, tall - cap, (v.y - 0.53f) / 2.87f);
                return new Vector3((v.x / 3f + 0.5f) * length, y - tall * 0.5f, v.z / 0.4f * thick);
            });
            // A line of light under the cap, on both faces.
            if (tall > 1f && length > 0.8f)
            {
                var strip = new PropMesh().Box(new Vector3(0f, tall * 0.5f - cap - 0.035f, 0f), new Vector3(length - 0.3f, 0.03f, thick * 0.97f), C(Glow));
                wall.Add(strip, turn);
            }
            return wall;
        });

        /// <summary>A plain block: what covers it is the ground material's work.</summary>
        public static Mesh FloorBlock() => Keep("Stage_Floor", Vector3.one, () => new PropMesh().Box(Vector3.zero, Vector3.one, Color.white));

        /// <summary>Paving, gravel and earth mixed in patches, in a zone's colours.</summary>
        public static Material Ground(string name, Color stone, Color gravel, Color earth)
        {
            Material material = MaterialOf(name, "Shadow Strike/Ground");
            material.SetTexture("_BaseMap", Surface("Ground"));
            material.SetTexture("_NormalMap", Directions("GroundNormals"));
            material.SetTexture("_ReliefMap", Directions("GroundRelief"));
            material.SetColor("_Stone", stone);
            material.SetColor("_Gravel", gravel);
            material.SetColor("_Earth", earth);
            return material;
        }

        /// <summary>A picture drawn by Tools/Ground, imported as its shader expects: Ground or Walls.</summary>
        internal static Texture2D Surface(string name)
        {
            string path = $"Assets/_Game/ArtSource/Ground/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.sRGBTexture || importer.anisoLevel != 2)
            {
                importer.sRGBTexture = true; // read this way the joints are deeper and the surfaces easier to tell apart
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.anisoLevel = 2;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // A normal map drawn by Tools/Ground: directions, not colours, so it is read just as it was written.
        private static Texture2D Directions(string name)
        {
            string path = $"Assets/_Game/ArtSource/Ground/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture || importer.anisoLevel != 2)
            {
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput; // the fourth channel is a direction too,
                importer.alphaIsTransparency = false;                        // and must not bleed into the others
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.anisoLevel = 2;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Standing liquid with a rippled surface.</summary>
        public static Material Liquid(string name, Color colour)
        {
            Material material = MaterialOf(name, "Shadow Strike/Liquid");
            material.renderQueue = -1; // the shader's own
            material.SetTexture("_ReliefMap", Directions("GroundRelief"));
            material.SetColor("_BaseColor", colour);
            return material;
        }

        public static Material Glass() => MaterialOf("Mat_Glass", "Shadow Strike/Glass");

        /// <summary>For the copy of the player that a dash leaves behind.</summary>
        public static Material Decoy(string name, Color colour)
        {
            Material material = MaterialOf(name, "Shadow Strike/Decoy");
            material.renderQueue = -1; // the shader's own
            material.SetColor("_BaseColor", colour);
            return material;
        }

        private static Material MaterialOf(string name, string shader)
        {
            string path = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A soft dark edge on the ground round the foot of something, which seats it there.</summary>
        public static void Skirt(Transform parent, Vector3 middle, Vector3 size)
        {
            const float Reach = 0.75f;
            string name = FormattableString.Invariant($"Stage_Skirt_{size.x:0.##}x{size.z:0.##}");
            if (!Made.TryGetValue(name, out Mesh mesh) || mesh == null)
            {
                float x = size.x * 0.5f, z = size.z * 0.5f;
                var inner = new[] { new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z) };
                mesh = new Mesh { name = name };
                var corners = new List<Vector3>();
                var colours = new List<Color>();
                var triangles = new List<int>();
                // Three rings make the fade curve instead of ending in a visible line.
                foreach ((float out_, float dark) in new[] { (-0.1f, 0.62f), (0.22f, 0.27f), (Reach, 0f) })
                {
                    foreach (Vector3 c in inner)
                    {
                        corners.Add(c + new Vector3(Mathf.Sign(c.x), 0f, Mathf.Sign(c.z)) * out_);
                        colours.Add(new Color(0f, 0f, 0f, dark));
                    }
                }
                for (int ring = 0; ring < 2; ring++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int a = ring * 4 + i, b = ring * 4 + (i + 1) % 4;
                        triangles.AddRange(new[] { a, a + 4, b, b, a + 4, b + 4 });
                    }
                }
                mesh.SetVertices(corners);
                mesh.SetColors(colours);
                mesh.SetUVs(0, corners.ConvertAll(c => Vector2.zero));
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                Made[name] = mesh = PropMesh.SaveInPlace(mesh, $"{PropMesh.Root}/{name}.asset");
            }
            PropMesh.Place("Skirt", parent, mesh, new Vector3(middle.x, 0.012f, middle.z), Quaternion.identity, Vector3.one, Soft("Mat_Skirt", Texture2D.whiteTexture, Color.white, light: false, order: -20));
        }

        /// <summary>The pack's pillar, for the free end of a wall, or standing alone as something to hide behind.</summary>
        public static Mesh PillarOf(Vector3 size) => Keep($"Stage_Pillar_{Key(size)}", size, () => new PropMesh()
            .Model($"{Maze}/Pillar.fbx", Matrix4x4.identity, spot => C(spot.At.y < 0.85f || spot.At.y > 2.64f ? Trim : Ridge),
                v => new Vector3(v.x / 0.8f * size.x, (v.y / 4.2f - 0.5f) * size.y, v.z / 0.8f * size.z))
            .Box(new Vector3(0f, size.y * 0.13f, 0f), new Vector3(size.x * 0.8f, 0.05f, size.z * 0.8f), C(Glow)));

        /// <summary>A stack of banded crates filling the space.</summary>
        public static Mesh CrateOf(Vector3 size) => Keep($"Stage_Crate_{Key(size)}", size, () =>
        {
            int across = Mathf.Max(1, Mathf.RoundToInt(size.x / 1.5f)), deep = Mathf.Max(1, Mathf.RoundToInt(size.z / 1.5f));
            float wide = size.x / across, far = size.z / deep;
            var stack = new PropMesh();
            for (int i = 0; i < across; i++)
            {
                for (int k = 0; k < deep; k++)
                {
                    // Symmetrical, so that a mirrored room has the same stack.
                    int fromEdge = Mathf.Min(i, across - 1 - i) + Mathf.Min(k, deep - 1 - k);
                    float tall = size.y * (fromEdge % 2 == 0 ? 1f : 0.86f), w = wide - 0.04f, d = far - 0.04f, foot = -size.y * 0.5f;
                    var at = new Vector3((i + 0.5f) * wide - size.x * 0.5f, 0f, (k + 0.5f) * far - size.z * 0.5f);
                    stack.Box(at + Vector3.up * (foot + tall * 0.5f), new Vector3(w - 0.1f, tall - 0.04f, d - 0.1f), C(Crate));
                    stack.Box(at + Vector3.up * (foot + 0.08f), new Vector3(w, 0.16f, d), C(Frame));
                    stack.Taper(at + Vector3.up * (foot + tall - 0.07f), new Vector3(w, 0.14f, d), new Vector2(0.94f, 0.94f), C(Frame));
                    stack.Box(at + Vector3.up * (foot + tall), new Vector3(w * 0.68f, 0.03f, d * 0.68f), C(Crate));
                    stack.Box(at + Vector3.up * (foot + tall * 0.55f), new Vector3(w - 0.03f, 0.07f, d - 0.03f), C(Frame));
                    stack.Box(at + Vector3.up * (foot + tall - 0.17f), new Vector3(w - 0.07f, 0.03f, d - 0.07f), C(Glow));
                    foreach (float x in new[] { -1f, 1f })
                    {
                        foreach (float z in new[] { -1f, 1f }) stack.Box(at + new Vector3(x * (w * 0.5f - 0.06f), foot + tall * 0.5f, z * (d * 0.5f - 0.06f)), new Vector3(0.12f, tall - 0.1f, 0.12f), C(Frame));
                    }
                }
            }
            return stack;
        });

        // ------------------------------------------------------------------------------------ windows

        /// <summary>A window's frame: a low sill, posts, a rail with a line of light, and a mullion every metre and a half.</summary>
        public static Mesh GlassFrame(float length, float height) => Keep(FormattableString.Invariant($"Stage_Window_{length:0.##}x{height:0.##}"), null, () =>
        {
            float top = height - 0.04f, half = length * 0.5f;
            var frame = new PropMesh()
                .Box(new Vector3(0f, 0.11f, 0f), new Vector3(length, 0.22f, 0.36f), C(Trim))
                .Box(new Vector3(0f, 0.235f, 0f), new Vector3(length, 0.03f, 0.28f), C(Ridge))
                .Box(new Vector3(0f, top - 0.05f, 0f), new Vector3(length, 0.1f, 0.2f), C(Steel))
                .Box(new Vector3(0f, top + 0.012f, 0f), new Vector3(length - 0.04f, 0.024f, 0.09f), C(Glow));
            int bays = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
            for (int i = 0; i <= bays; i++)
            {
                bool end = i == 0 || i == bays;
                float x = Mathf.Lerp(-half + 0.1f, half - 0.1f, (float)i / bays);
                frame.Box(new Vector3(x, top * 0.5f, 0f), new Vector3(end ? 0.2f : 0.07f, top - 0.02f, end ? 0.3f : 0.14f), C(end ? Trim : Steel));
            }
            return frame;
        });

        /// <summary>The pane itself, one thin sheet.</summary>
        public static Mesh GlassSheet(float length, float height) => Keep(FormattableString.Invariant($"Stage_Pane_{length:0.##}x{height:0.##}"), null,
            () => new PropMesh().Box(new Vector3(0f, (height - 0.14f) * 0.5f + 0.2f, 0f), new Vector3(length - 0.16f, height - 0.34f, 0.04f), Color.white));

        /// <summary>A torii: two leaning posts, a beam whose ends lift, and light down the posts.</summary>
        public static Mesh ToriiOf(float width, float height, bool grand) => Keep(FormattableString.Invariant($"Stage_Torii_{width:0.##}x{height:0.##}{(grand ? "_Grand" : string.Empty)}"), null, () =>
        {
            var gate = new PropMesh();
            float side = width * 0.5f + 0.16f, over = grand ? 0.7f : 0.4f;
            foreach (float s in new[] { -1f, 1f })
            {
                gate.Tube(new Vector3(s * side, height * 0.5f, 0f), 0.17f, 0.13f, height, C(Gate));
                gate.Tube(new Vector3(s * side, 0.14f, 0f), 0.23f, 0.19f, 0.28f, C(Dark));
                gate.Tube(new Vector3(s * side, height - 0.52f, 0f), 0.165f, 0.165f, 0.05f, C(Glow));
                gate.Tube(new Vector3(s * side, 0.33f, 0f), 0.185f, 0.185f, 0.04f, C(Glow));
                // The beam's ends, lifted.
                gate.Box(new Vector3(s * (side + over * 0.5f), height + 0.13f, 0f), new Vector3(over + 0.06f, 0.15f, 0.32f), C(Gate), new Vector3(0f, 0f, s * 9f));
                gate.Box(new Vector3(s * (side + over * 0.52f), height + 0.25f, 0f), new Vector3(over + 0.14f, 0.08f, 0.44f), C(Dark), new Vector3(0f, 0f, s * 9f));
            }
            gate.Box(new Vector3(0f, height + 0.08f, 0f), new Vector3(side * 2f, 0.15f, 0.32f), C(Gate)).Box(new Vector3(0f, height + 0.19f, 0f), new Vector3(side * 2f + 0.02f, 0.08f, 0.44f), C(Dark));
            if (grand)
            {
                gate.Box(new Vector3(0f, height - 0.36f, 0f), new Vector3(width + 0.8f, 0.12f, 0.16f), C(Gate));
                gate.Box(new Vector3(0f, height - 0.14f, 0f), new Vector3(0.4f, 0.34f, 0.2f), C(Dark)).Box(new Vector3(0f, height - 0.14f, 0f), new Vector3(0.24f, 0.18f, 0.23f), C(Glow));
            }
            return gate;
        });

        /// <summary>What closes a gate: bars of light with a thin film between them. One unit in size.</summary>
        public static Mesh Barrier() => Keep("Stage_Barrier", Vector3.one, () =>
        {
            var bars = new PropMesh().Box(Vector3.zero, new Vector3(1f, 1f, 0.12f), C(Glow));
            for (int i = 0; i < 6; i++) bars.Box(new Vector3(0f, (i - 2.5f) / 6f, 0f), new Vector3(1f, 0.05f, 0.4f), C(Glow));
            return bars;
        });

        /// <summary>A paper lantern, one unit in size.</summary>
        public static Mesh Lantern() => Keep("Stage_Lantern", Vector3.one, () => new PropMesh().Turned(Vector3.zero, C(Lamp), 8,
            new Vector2(0f, -0.5f), new Vector2(0.24f, -0.5f), new Vector2(0.26f, -0.4f), new Vector2(0.48f, -0.22f), new Vector2(0.5f, 0.1f), new Vector2(0.28f, 0.38f), new Vector2(0.24f, 0.5f), new Vector2(0f, 0.5f)));

        /// <summary>A lantern's stand on top of a wall.</summary>
        public static Mesh LanternStand() => Keep("Stage_LanternStand", null, () => new PropMesh()
            .Taper(new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.08f, 0.36f), Vector2.one * 0.8f, C(Dark)).Taper(new Vector3(0f, 0.5f, 0f), new Vector3(0.24f, 0.1f, 0.24f), Vector2.one * 0.3f, C(Dark)));

        /// <summary>A floor plate with cut corners and a raised rim, one unit in size.</summary>
        public static Mesh Plate() => Keep("Stage_Plate", Vector3.one, () =>
        {
            var spin = new Vector3(0f, 22.5f, 0f);
            return new PropMesh().Tube(new Vector3(0f, -0.2f, 0f), 0.54f, 0.54f, 0.6f, C(Glow), spin).Tube(new Vector3(0f, 0.3f, 0f), 0.36f, 0.3f, 0.4f, C(Glow), spin);
        });

        /// <summary>A border for a square of floor, one unit across, with a stud on each corner.</summary>
        public static Mesh Border() => Keep("Stage_Border", null, () =>
        {
            var border = new PropMesh();
            foreach (float s in new[] { -0.5f, 0.5f })
            {
                border.Box(new Vector3(s, 0.03f, 0f), new Vector3(0.035f, 0.06f, 1f), C(Dark)).Box(new Vector3(0f, 0.03f, s), new Vector3(1f, 0.06f, 0.035f), C(Dark));
                foreach (float t in new[] { -0.5f, 0.5f }) border.Tube(new Vector3(s, 0.08f, t), 0.05f, 0.03f, 0.16f, C(Steel), sides: 6);
            }
            return border;
        });

        /// <summary>A rough rim round a pool, one unit across.</summary>
        public static Mesh Rim() => Keep("Stage_Rim", null, () => new PropMesh().Ring(new Vector3(0f, 0.025f, 0f), 0.5f, 0.05f, C(Trim), sides: 14));

        // ------------------------------------------------------------------------------------ the Storm Caller's daises

        /// <summary>How far from a dais's middle its conductors stand, and its cables leave it.</summary>
        public const float DaisReach = 1.36f;

        private const string SlateDeep = "#151926", Slate = "#2A3044", SlatePale = "#3B435C", PaleSteel = "#8C96AE", Iron = "#465069",
            Arc = "#4E9CFF", ArcHot = "#C4E6FF";

        // Where something stands so far from the middle, on a bearing.
        private static Vector3 Out(float degrees, float radius, float height) =>
            Quaternion.Euler(0f, degrees, 0f) * new Vector3(0f, 0f, radius) + Vector3.up * height;

        /// <summary>
        /// Two shallow octagonal steps of dressed stone with four conductors on the diagonals. The steps stay under
        /// 2.5 cm, below the shadows, rings and warnings drawn on the floor; only the conductors stand up.
        /// </summary>
        public static Mesh StormDais() => Keep("Prop_StormDais", null, () =>
        {
            var m = new PropMesh()
                .Tube(new Vector3(0f, 0.006f, 0f), 1.52f, 1.46f, 0.012f, PropMesh.Matt(SlateDeep), new Vector3(0f, 22.5f, 0f))
                .Tube(new Vector3(0f, 0.014f, 0f), 1.3f, 1.24f, 0.012f, PropMesh.Matt(Slate), new Vector3(0f, 22.5f, 0f));
            for (int i = 0; i < 8; i++) m.Sector(0.021f, 0.52f, 1.15f, i * 45f - 20.5f, i * 45f + 20.5f, PropMesh.Matt(i % 2 == 0 ? SlatePale : Slate));
            m.Sector(0.0212f, 1.16f, 1.24f, 0f, 360f, PropMesh.Matt(Iron), 32)
                .Tube(new Vector3(0f, 0.0205f, 0f), 0.47f, 0.47f, 0.003f, PropMesh.Matt(SlateDeep), sides: 16);
            for (int k = 0; k < 4; k++)
            {
                float bearing = 45f + 90f * k;
                var turn = new Vector3(0f, bearing, 0f);
                m.Tube(Out(bearing, 1.34f, 0.045f), 0.19f, 0.14f, 0.09f, PropMesh.Matt(Slate), turn, 6)
                    .Ring(Out(bearing, 1.34f, 0.095f), 0.11f, 0.035f, PropMesh.Matt(Iron), sides: 10)
                    .Tube(Out(bearing, 1.34f, 0.27f), 0.065f, 0.04f, 0.36f, PropMesh.Matt(PaleSteel), turn, 6)
                    .Tube(Out(bearing, 1.34f, 0.46f), 0.05f, 0.095f, 0.04f, PropMesh.Matt(Iron), turn, 6);
            }
            return m;
        });

        /// <summary>Everything on a dais that glows, apart so that it can brighten: circles, the storm's sign, coils and crystals.</summary>
        public static Mesh StormDaisLights() => Keep("Prop_StormDaisLights", null, () =>
        {
            var m = new PropMesh()
                .Sector(0.0218f, 0.93f, 0.99f, 0f, 360f, PropMesh.Glow(Arc, 0.6f), 40)
                .Sector(0.0226f, 0.4f, 0.44f, 0f, 360f, PropMesh.Glow(Arc, 0.55f), 24)
                .Triangle(0.0232f, PropMesh.Glow(ArcHot, 0.7f), new Vector2(0.1f, 0.31f), new Vector2(0.03f, -0.03f), new Vector2(-0.14f, -0.03f))
                .Triangle(0.0232f, PropMesh.Glow(ArcHot, 0.7f), new Vector2(-0.1f, -0.31f), new Vector2(-0.03f, 0.03f), new Vector2(0.14f, 0.03f));
            // A mark on each flagstone, and a channel from the outer circle to each conductor.
            for (int i = 0; i < 8; i++) m.Box(Out(i * 45f, 0.73f, 0.0222f), new Vector3(0.085f, 0.001f, 0.085f), PropMesh.Glow(Arc, 0.45f), new Vector3(0f, i * 45f + 45f, 0f));
            for (int k = 0; k < 4; k++)
            {
                float bearing = 45f + 90f * k;
                m.Box(Out(bearing, 1.08f, 0.0224f), new Vector3(0.055f, 0.001f, 0.26f), PropMesh.Glow(Arc, 0.55f), new Vector3(0f, bearing, 0f))
                    .Ring(Out(bearing, 1.34f, 0.19f), 0.072f, 0.022f, PropMesh.Glow(Arc, 0.5f), sides: 10)
                    .Ring(Out(bearing, 1.34f, 0.28f), 0.064f, 0.022f, PropMesh.Glow(Arc, 0.5f), sides: 10)
                    .Ring(Out(bearing, 1.34f, 0.37f), 0.056f, 0.022f, PropMesh.Glow(Arc, 0.5f), sides: 10)
                    .Tube(Out(bearing, 1.34f, 0.545f), 0f, 0.08f, 0.09f, PropMesh.Glow(ArcHot, 0.75f), new Vector3(0f, 45f, 0f), 4)
                    .Tube(Out(bearing, 1.34f, 0.635f), 0.08f, 0f, 0.09f, PropMesh.Glow(ArcHot, 0.75f), new Vector3(0f, 45f, 0f), 4);
            }
            return m;
        });

        /// <summary>A cable let into the floor between two daises, running north along its own middle.</summary>
        public static Mesh StormCable(float length) => Keep($"Prop_StormCable_{Mathf.RoundToInt(length * 100f)}", null, () => new PropMesh()
            .Box(new Vector3(0f, 0.004f, 0f), new Vector3(0.13f, 0.008f, length), PropMesh.Matt(Slate))
            .Box(new Vector3(0f, 0.009f, 0f), new Vector3(0.03f, 0.002f, length), PropMesh.Glow(Arc, 0.06f))
            .Box(new Vector3(0f, 0.01f, length * 0.5f - 0.12f), new Vector3(0.22f, 0.012f, 0.1f), PropMesh.Matt(Iron))
            .Box(new Vector3(0f, 0.01f, 0.12f - length * 0.5f), new Vector3(0.22f, 0.012f, 0.1f), PropMesh.Matt(Iron)));

        /// <summary>The grate of a steam vent.</summary>
        public static Mesh Vent() => Keep("Stage_Vent", null, () =>
        {
            var vent = new PropMesh().Box(new Vector3(0f, 0.012f, 0f), new Vector3(1.3f, 0.02f, 1.3f), C(Safe));
            foreach (float s in new[] { -1f, 1f })
            {
                vent.Box(new Vector3(s * 0.68f, 0.05f, 0f), new Vector3(0.14f, 0.1f, 1.5f), C(Steel)).Box(new Vector3(0f, 0.05f, s * 0.68f), new Vector3(1.5f, 0.1f, 0.14f), C(Steel));
            }
            for (int i = -3; i <= 3; i++) vent.Box(new Vector3(i * 0.175f, 0.045f, 0f), new Vector3(0.11f, 0.05f, 1.24f), C(Dark));
            return vent.Box(new Vector3(0f, 0.06f, 0f), new Vector3(1.24f, 0.05f, 0.1f), C(Steel));
        });

        /// <summary>A cloth hung from a rod, with a ring for a crest. It hangs down from where it is placed, on a wall to the north.</summary>
        public static Mesh Banner() => Keep("Stage_Banner", null, () => new PropMesh()
            .Box(new Vector3(0f, -0.03f, 0f), new Vector3(0.78f, 0.05f, 0.06f), C(Dark))
            .Box(new Vector3(0f, -0.5f, 0f), new Vector3(0.6f, 0.9f, 0.025f), C(Gate))
            .Taper(new Vector3(0f, -1.03f, 0f), new Vector3(0.6f, 0.16f, 0.025f), new Vector2(0.02f, 1f), C(Gate), new Vector3(180f, 0f, 0f))
            .Box(new Vector3(-0.27f, -0.5f, -0.015f), new Vector3(0.03f, 0.9f, 0.01f), C(Dark)).Box(new Vector3(0.27f, -0.5f, -0.015f), new Vector3(0.03f, 0.9f, 0.01f), C(Dark))
            .Ring(new Vector3(0f, -0.44f, -0.015f), 0.15f, 0.035f, C(15), new Vector3(90f, 0f, 0f), 14)
            .Box(new Vector3(0f, -0.44f, -0.02f), new Vector3(0.09f, 0.09f, 0.02f), C(15), new Vector3(0f, 0f, 45f)));

        /// <summary>A few stones fallen from a wall. There are three heaps to choose from.</summary>
        public static Mesh Rubble(int kind) => Keep($"Stage_Rubble_{kind}", null, () =>
        {
            var random = new System.Random(40 + kind);
            float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
            var heap = new PropMesh();
            for (int i = 0; i < 6; i++)
            {
                float size = Between(0.09f, 0.26f) * (i == 0 ? 1.3f : 1f);
                heap.Taper(new Vector3(Between(-0.45f, 0.45f), size * 0.3f, Between(-0.13f, 0.13f)), new Vector3(size * 1.35f, size * 0.75f, size), Vector2.one * Between(0.6f, 0.9f),
                    C(i % 3 == 0 ? Ridge : i % 3 == 1 ? Wall : Trim), new Vector3(Between(-14f, 14f), Between(0f, 180f), Between(-14f, 14f)));
            }
            return heap;
        });

        /// <summary>What a prize floats over.</summary>
        public static Mesh Stand() => Keep("Stage_Stand", null, () => new PropMesh().Turned(Vector3.zero, C(Trim), 8, new Vector2(0.56f, 0f), new Vector2(0.56f, 0.1f), new Vector2(0.36f, 0.16f), new Vector2(0.3f, 0.32f), new Vector2(0.46f, 0.4f), new Vector2(0.46f, 0.46f), new Vector2(0f, 0.46f))
            .Ring(new Vector3(0f, 0.1f, 0f), 0.5f, 0.05f, C(Ridge), sides: 8));

        // ------------------------------------------------------------------------------------ made to be seen, not recoloured

        /// <summary>The armoured figure that watches over a shrine, 2.1 m tall and looking along +z.</summary>
        public static Mesh Statue() => Keep("Prop_Statue", null, () =>
        {
            const string Path = "Assets/_Game/ArtSource/Armour.fbx";
            Color? Paint(PropMesh.Spot c) => c.Part == "Shield" || c.Part == "emblem" ? null : (Color?)(c.Material == "armor" ? PropMesh.Matt("#6E5A3C") : c.Material == "leather" ? PropMesh.Matt("#33282C") : PropMesh.Matt("#3A3F50"));
            Bounds size = new PropMesh().Model(Path, Matrix4x4.identity, Paint).Bounds;
            float scale = 2.1f / size.size.y;
            Color bronze = PropMesh.Matt("#6E5A3C"), iron = PropMesh.Matt("#262A38"), gold = PropMesh.Matt("#C79A45");
            // The model is a suit without a head, so it is given a helmet, empty but for two lights.
            var helmet = new PropMesh().Turned(Vector3.zero, iron, 8, new Vector2(0.13f, -0.12f), new Vector2(0.15f, 0.02f), new Vector2(0f, 0.02f))
                .Turned(Vector3.zero, bronze, 8, new Vector2(0.27f, -0.06f), new Vector2(0.2f, 0.06f), new Vector2(0.18f, 0.16f), new Vector2(0.1f, 0.25f), new Vector2(0f, 0.27f))
                .Box(new Vector3(0f, 0.09f, 0.19f), new Vector3(0.12f, 0.09f, 0.03f), gold)
                .Box(new Vector3(-0.055f, -0.03f, 0.145f), new Vector3(0.05f, 0.02f, 0.03f), PropMesh.Glow(new Color(1f, 0.75f, 0.3f)))
                .Box(new Vector3(0.055f, -0.03f, 0.145f), new Vector3(0.05f, 0.02f, 0.03f), PropMesh.Glow(new Color(1f, 0.75f, 0.3f)));
            foreach (float s in new[] { -1f, 1f }) helmet.Tube(new Vector3(s * 0.15f, 0.23f, 0.19f), 0.025f, 0f, 0.3f, gold, new Vector3(0f, 0f, s * -38f), 4);
            return new PropMesh().Model(Path, Matrix4x4.Translate(Vector3.up * 0.3f) * Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-new Vector3(size.center.x, size.min.y, size.center.z)), Paint)
                .Taper(new Vector3(0f, 0.15f, 0f), new Vector3(1.1f, 0.3f, 0.9f), Vector2.one * 0.85f, PropMesh.Matt("#2E3242"))
                .Add(helmet, Matrix4x4.TRS(new Vector3(0f, 2.44f, 0.02f), Quaternion.identity, Vector3.one * 1.15f));
        });

        /// <summary>A temple bell's body, hanging from 1.75 m.</summary>
        public static Mesh Bell() => Keep("Prop_Bell", null, () => new PropMesh().Turned(Vector3.zero, PropMesh.Matt("#8A6B34"), 12,
            new Vector2(0f, 0.62f), new Vector2(0.44f, 0.62f), new Vector2(0.47f, 0.7f), new Vector2(0.4f, 0.8f), new Vector2(0.36f, 1.2f), new Vector2(0.31f, 1.48f), new Vector2(0.17f, 1.62f), new Vector2(0f, 1.66f))
            .Ring(new Vector3(0f, 1.05f, 0f), 0.375f, 0.04f, PropMesh.Matt("#C79A45"), sides: 12).Ring(new Vector3(0f, 1.4f, 0f), 0.33f, 0.04f, PropMesh.Matt("#C79A45"), sides: 12));

        public static Mesh BellFrame() => Keep("Prop_BellFrame", null, () =>
        {
            var frame = new PropMesh();
            Color wood = PropMesh.Matt("#6B2A2C"), dark = PropMesh.Matt("#231E26");
            foreach (float s in new[] { -1f, 1f })
            {
                frame.Tube(new Vector3(s * 0.6f, 0.98f, 0f), 0.07f, 0.055f, 1.96f, wood, sides: 6).Box(new Vector3(s * 0.6f, 0.05f, 0f), new Vector3(0.2f, 0.1f, 0.5f), dark);
            }
            return frame.Box(new Vector3(0f, 1.84f, 0f), new Vector3(1.5f, 0.1f, 0.12f), wood).Box(new Vector3(0f, 2f, 0f), new Vector3(1.7f, 0.08f, 0.3f), dark).Tube(new Vector3(0f, 1.72f, 0f), 0.04f, 0.04f, 0.16f, dark, sides: 5);
        });

        /// <summary>The post at each end of a laser, looking along +z.</summary>
        public static Mesh Emitter() => Keep("Prop_Emitter", null, () => new PropMesh()
            .Taper(new Vector3(0f, 0.09f, 0f), new Vector3(0.42f, 0.18f, 0.42f), Vector2.one * 0.75f, PropMesh.Matt("#252A38"))
            .Taper(new Vector3(0f, 0.6f, 0f), new Vector3(0.24f, 0.94f, 0.26f), Vector2.one * 0.8f, PropMesh.Matt("#3C4458"))
            .Box(new Vector3(0f, 0.85f, 0.02f), new Vector3(0.3f, 0.24f, 0.3f), PropMesh.Matt("#252A38"))
            .Taper(new Vector3(0f, 1.1f, 0f), new Vector3(0.28f, 0.1f, 0.3f), Vector2.one * 0.5f, PropMesh.Matt("#56607A")));

        // ------------------------------------------------------------------------------------ smoke and light

        /// <summary>A material for smoke, or for light that adds to what is behind it.</summary>
        public static Material Soft(string name, Texture2D picture, Color colour, bool light, int order = 0)
        {
            Material material = MaterialOf(name, "Shadow Strike/Soft");
            material.SetTexture("_BaseMap", picture == Texture2D.whiteTexture ? null : picture);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_DstBlend", light ? 1f : 10f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + order;
            return material;
        }

        /// <summary>One of the slash pack's small pictures.</summary>
        public static Texture2D Picture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Adjustable Slash VFX Pack/Textures/ParticleTextures/SingleParticles/{name}.png");

        /// <summary>Steam that rises out of a vent and thins away, some 15 soft puffs at a time.</summary>
        public static void Steam(Transform parent) =>
            SoftSmoke.Rise(parent, Soft("Mat_Steam", Picture("smoke_04"), Color.white, light: false), 0.95f, 9f, new Color(0.78f, 0.97f, 0.98f, 0.6f));
    }
}
