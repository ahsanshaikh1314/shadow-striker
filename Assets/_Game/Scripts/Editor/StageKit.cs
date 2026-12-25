using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// The building blocks of a room. Walls, floors and pillars come from the Maze pack, resized to fit a plan;
    /// crates, gates and lanterns are made here to match. All are painted with cells of the palette, so a zone
    /// recolours everything by changing one material, and each is symmetrical, so rooms can be mirrored.
    /// </summary>
    internal static class StageKit
    {
        private const string Maze = "Assets/Maze/Models";

        // Cells of the palette. The last three glow.
        public const int Floor = 0, Wall = 1, Crate = 2, Slab = 3, Gate = 4, Trim = 5, Ridge = 6, Steel = 9, Frame = 10, Dark = 11, Glow = 12, Safe = 13, Lamp = 14;

        private static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();
        private static Texture2D _shades;

        /// <summary>Forgets what was made, so that the next build makes it again.</summary>
        public static void Begin() => Made.Clear();

        private static Mesh Keep(string name, Vector3? size, Func<PropMesh> make)
        {
            if (Made.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
            return Made[name] = make().Save(name, size);
        }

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

        /// <summary>Dark paving with joints and loose slabs. Its top is level with the top of the block.</summary>
        public static Mesh FloorOf(Vector3 size) => Keep($"Stage_Floor_{Key(size)}", size, () =>
        {
            const float Tile = 4f, Joint = 2f;
            float top = size.y * 0.5f, halfX = size.x * 0.5f, halfZ = size.z * 0.5f;
            PropMesh floor = new PropMesh().Box(Vector3.zero, size, C(Floor));
            for (float x = Joint; x < halfX - 0.1f; x += Joint)
            {
                floor.Box(new Vector3(x, top, 0f), new Vector3(0.04f, 0.006f, size.z), C(Trim)).Box(new Vector3(-x, top, 0f), new Vector3(0.04f, 0.006f, size.z), C(Trim));
            }
            for (float z = -halfZ + Joint; z < halfZ - 0.1f; z += Joint) floor.Box(new Vector3(0f, top, z), new Vector3(size.x, 0.006f, 0.04f), C(Trim));

            int turn = 0;
            for (float x = -halfX; x < halfX - 0.2f; x += Tile)
            {
                for (float z = -halfZ; z < halfZ - 0.2f; z += Tile)
                {
                    var middle = new Vector3(x + Tile * 0.5f, top, z + Tile * 0.5f);
                    Quaternion way = Quaternion.Euler(0f, 90f * (turn++ * 7 % 4), 0f);
                    floor.Model($"{Maze}/Floor_3M.fbx", Matrix4x4.identity, spot => spot.At.y < 0.101f ? null : C(Slab), v =>
                    {
                        Vector3 at = middle + way * new Vector3((v.x + 1.5f) * Tile / 3f, 0f, (v.z - 1.5f) * Tile / 3f);
                        // Slabs that would hang over the edge are cut off at it.
                        return new Vector3(Mathf.Clamp(at.x, -halfX, halfX), top + (v.y - 0.1f) * 0.6f, Mathf.Clamp(at.z, -halfZ, halfZ));
                    });
                }
            }
            return floor;
        });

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
        public static Material Soft(string name, Texture2D picture, Color colour, bool light)
        {
            string path = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Soft"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Shadow Strike/Soft");
            material.SetTexture("_BaseMap", picture);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_DstBlend", light ? 1f : 10f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>One of the slash pack's small pictures.</summary>
        public static Texture2D Picture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Adjustable Slash VFX Pack/Textures/ParticleTextures/SingleParticles/{name}.png");

        /// <summary>Steam that rises out of a vent and thins away, some 15 soft puffs at a time.</summary>
        public static void Steam(Transform parent)
        {
            var obj = new GameObject("Steam", typeof(ParticleSystem));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem steam = obj.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = steam.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.7f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.78f, 0.97f, 0.98f, 0.6f);
            main.maxParticles = 26;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // endless shifts the world under it
            ParticleSystem.EmissionModule emission = steam.emission;
            emission.rateOverTime = 9f;
            ParticleSystem.ShapeModule shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.95f, 0.95f, 0.05f);
            ParticleSystem.SizeOverLifetimeModule size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.35f));
            ParticleSystem.ColorOverLifetimeModule fade = steam.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer look = obj.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = Soft("Mat_Steam", Picture("smoke_04"), Color.white, light: false);
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
        }

        /// <summary>A pool of light on the floor under something that glows.</summary>
        public static void Pool(Transform parent, Vector3 at, float across, Material material)
        {
            GameObject pool = PlanGeometry.Primitive("LightPool", PrimitiveType.Quad, parent, material, at, new Vector3(across, across, 1f), new Vector3(90f, 0f, 0f));
            pool.GetComponent<MeshRenderer>().receiveShadows = false;
        }
    }
}
