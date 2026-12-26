using System;
using System.Collections.Generic;
using ShadowStrike.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Who looks like what: the model, its colours, its size, and what it carries. The rule that keeps a fight
    /// readable: teal light is the player's, and never an enemy's.
    /// </summary>
    internal static class CharacterLooks
    {
        private const int Hero = 10000;  // triangles, at most: the player and the bosses
        private const int Grunt = 6000;  // everyone who comes in numbers
        private const int Wiry = 9000;   // the Bomber: its thin arms fall apart with fewer, and few come at once

        private sealed class Look
        {
            public string Model;
            public int Triangles = Grunt;
            public float Size = 1f;
            public Func<Color, float, Color> Paint = (c, glow) => c;
            public Color Glow, Edge;
            public Action<Transform, Look> Arm = (body, look) => { };
        }

        private static readonly Color Teal = Hex("#28F0DC"), Red = Hex("#FF2A2F"), Amber = Hex("#FFA51E"), Orange = Hex("#FF6A14"), Pink = Hex("#FF5CB8"),
            Violet = Hex("#9A5CFF"), Green = Hex("#7CFF3A"), Gold = Hex("#FFC23D"), Azure = Hex("#3D8BFF"), Cyan = Hex("#7DE3FF"), Magenta = Hex("#F03DE0");

        private static readonly Dictionary<CharacterRole, Look> Looks = new Dictionary<CharacterRole, Look>
        {
            { CharacterRole.Player, new Look { Model = "cyber-ninja", Triangles = Hero, Glow = Teal, Edge = Teal * 0.55f, Paint = (c, g) => Lift(c, 0.72f, 0f), Arm = PlayerArms } },
            // The second skin: a slender android in black and pearl (the role keeps the name of the model it replaced).
            { CharacterRole.StylizedNinja, new Look { Model = "Catherine", Triangles = Hero, Size = 1f, Glow = Teal, Edge = Teal * 0.4f, Paint = Chart(Teal, Hex("#1E1D28"), Hex("#E4DEEA")), Arm = PlayerArms } },
            { CharacterRole.WhiteSamurai, new Look { Model = "cyber-samurai", Triangles = Hero, Glow = Teal, Edge = Teal * 0.45f, Paint = Bone, Arm = PlayerArms } },

            { CharacterRole.Ninja, new Look { Model = "cyber-ninja", Glow = Red, Edge = Red * 0.5f, Paint = (c, g) => g > 0.15f ? Red * Grey(c) : Lift(Tint(c, Hex("#C99AA0")), 0.6f, 0.01f), Arm = Katanas } },
            { CharacterRole.Warden, Robot("Paperman", Amber, "#3B3B49", "#C9C2B2", 1.06f, Halberd) },
            { CharacterRole.Gunner, Robot("Robert", Red, "#3A3745", "#D0C6CC", 1f, Blaster) },
            { CharacterRole.Hunter, Robot("Robert", Orange, "#4A3A30", "#D8C2A8", 1f, Bow) },
            { CharacterRole.Lookout, Robot("Robert", Pink, "#44364F", "#DCC8E0", 0.94f, Blaster) },
            { CharacterRole.Sniper, Robot("Catherine", Violet, "#3A3656", "#B9B0DA", 1.04f, Rifle) },
            { CharacterRole.Spitter, Robot("Catherine", Green, "#324636", "#BFD6B2", 1f, Sprayer) },
            { CharacterRole.Bomber, Robot("Engie", Orange, "#57504A", "#CDC3B6", 1.04f, Bombs, Wiry) },

            { CharacterRole.Reaver, new Look { Model = "cyber-samurai", Size = 1.2f, Glow = Color.white, Edge = Red * 0.7f, Paint = (c, g) => g > 0.15f ? Color.white * Grey(c) : Lift(Tint(c, Hex("#A8303C")), 0.75f, 0.01f), Arm = Katanas } },
            { CharacterRole.Gatling, Robot("Paperman", Gold, "#46181C", "#B87A50", 1.22f, Cannon) },
            { CharacterRole.Demolisher, Robot("Engie", Color.white, "#1E1C24", "#8A2A20", 1.28f, Bombs, Wiry) },

            { CharacterRole.Shogun, new Look { Model = "samurai-mech", Triangles = Hero, Size = 1.45f, Glow = Gold, Edge = Orange * 0.45f, Paint = (c, g) => Lift(c, 1.15f, 0.01f) } },
            { CharacterRole.CannonBoss, Boss("Paperman", Gold, "#2C2B36", "#A89C80", 1.5f, Cannon) },
            { CharacterRole.CrimsonTwin, new Look { Model = "cyber-samurai", Triangles = Hero, Size = 1.18f, Glow = Red, Edge = Red * 0.5f, Paint = (c, g) => g > 0.15f ? Red * Grey(c) : Lift(c, 1.15f, 0f), Arm = Katanas } },
            { CharacterRole.AzureTwin, new Look { Model = "cyber-samurai", Triangles = Hero, Size = 1.18f, Glow = Azure, Edge = Azure * 0.3f, Paint = (c, g) => Lift(new Color(c.b * 0.55f, c.g * 0.75f + c.r * 0.12f, c.r), 1.2f, 0f), Arm = Katanas } },
            { CharacterRole.Abbess, Boss("Catherine", Gold, "#2A2733", "#C2AC74", 1.5f, HaloAndBells) },
            { CharacterRole.StormCaller, Boss("Robert", Cyan, "#2B3A58", "#B4CCEC", 1.5f, Rods) },
            { CharacterRole.Puppeteer, Boss("Engie", Magenta, "#40304E", "#BFA8D4", 1.4f, Strings) }
        };

        /// <summary>How high a role stands.</summary>
        public static float TopOf(CharacterRole role) => 1.9f * Looks[role].Size;

        public static Animator Stand(Transform parent, CharacterRole role)
        {
            Look look = Looks[role];
            Material material = CharacterModelBuilder.Paint(look.Model, role.ToString(), look.Paint, look.Glow, look.Edge);
            Animator animator = CharacterModelBuilder.Stand(parent, look.Model, look.Triangles, material);
            look.Arm(animator.transform, look);
            animator.transform.localScale = Vector3.one * look.Size;
            return animator;
        }

        /// <summary>Gives a statue standing in the menu its whole mesh and close-up material.</summary>
        public static void CloseUp(SkinnedMeshRenderer body, CharacterRole role)
        {
            Look look = Looks[role];
            if (!CharacterModelBuilder.HasCloseUp(look.Model)) return; // a robot is its own colours, near or far
            body.sharedMesh = CharacterModelBuilder.WholeMesh(look.Model);
            body.sharedMaterial = CharacterModelBuilder.Showcase(look.Model, role.ToString(), look.Paint, look.Glow, look.Edge);
        }

        // ------------------------------------------------------------------------------------ colours

        private static Look Robot(string model, Color light, string dark, string plate, float size, Action<Transform, Look> arm, int triangles = Grunt) => new Look
        {
            Model = model, Triangles = triangles, Size = size, Glow = light, Edge = light * 0.22f, Paint = Chart(light, Hex(dark), Hex(plate)), Arm = arm
        };

        private static Look Boss(string model, Color light, string dark, string plate, float size, Action<Transform, Look> arm)
        {
            Look look = Robot(model, light, dark, plate, size, arm);
            look.Triangles = Hero;
            look.Edge = light * 0.38f;
            return look;
        }

        // A robot's picture is a chart of a few flat colours: its dark parts, its plates, and its trim.
        private static Func<Color, float, Color> Chart(Color light, Color dark, Color plate) => (c, glow) =>
        {
            Color.RGBToHSV(c, out _, out float strong, out float bright);
            if (glow > 0.2f) return light;
            if (strong > 0.45f) return Color.Lerp(light, Color.black, 0.22f + 0.4f * (1f - bright));
            return bright < 0.5f ? dark : plate * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.5f, 0.9f, bright));
        };

        // Red armour turns the colour of bone; the dark parts and the light stay.
        private static Color Bone(Color c, float glow)
        {
            if (glow > 0.15f) return c;
            float red = Mathf.InverseLerp(1.03f, 1.22f, (c.r + 0.02f) / (Mathf.Max(c.g, c.b) + 0.02f));
            return Color.Lerp(Lift(c, 1.2f, 0.01f), Hex("#F2EDE2") * (0.3f + c.r * 1.25f), red);
        }

        private static float Grey(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        private static Color Lift(Color c, float by, float add) => new Color(c.r * by + add, c.g * by + add, c.b * by + add);
        private static Color Tint(Color c, Color by) => new Color(c.r * by.r, c.g * by.g, c.b * by.b) * 1.3f;

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        // ------------------------------------------------------------------------------------ what they carry
        // A grip's z runs along the weapon, as it did for the character these animations were made for.

        private static readonly Color Steel = PropMesh.Matt("#7C8699"), Dark = PropMesh.Matt("#20222B"), Wood = PropMesh.Matt("#3A2B28");

        private static Transform Find(Transform body, string name)
        {
            foreach (Transform part in body.GetComponentsInChildren<Transform>(true)) if (part.name == name) return part;
            throw new MissingMemberException(name);
        }

        private static void Give(Transform body, string bone, string name, PropMesh model, Vector3 at = default, Vector3 euler = default, float size = 1f) =>
            PropMesh.Place(name, Find(body, bone), model.Save($"Prop_{name}_{body.parent.root.name}"), at, Quaternion.Euler(euler), Vector3.one * size);

        // An enemy's pair of light blades, a long one and a short one in its own colour.
        private static void Katanas(Transform body, Look look)
        {
            (Mesh hilt, Mesh blade) = LightSword(look);
            Dictionary<string, Quaternion> holds = Holds(body);
            foreach ((string grip, float length) in new[] { ("jointItemR", 1f), ("jointItemL", 0.62f) })
            {
                Transform sword = Sword(body, grip, holds);
                PlaceLight(sword, hilt, blade, length);
            }
        }

        // The player's: forged steel for each weapon, in the order of Weapon.All, and the light blades the shop sells.
        // PlayerSwords shows whichever is in use, by these names; as built, it is the steel katana.
        private static void PlayerArms(Transform body, Look look)
        {
            (Mesh hilt, Mesh blade) = LightSword(look);
            Mesh[] steel = { SteelKatana(), SteelFang(), SteelNodachi() };
            Dictionary<string, Quaternion> holds = Holds(body);
            foreach ((string grip, float length) in new[] { ("jointItemR", 1f), ("jointItemL", 0.62f) })
            {
                Transform sword = Sword(body, grip, holds);
                for (int weapon = 0; weapon < steel.Length; weapon++)
                {
                    if (grip == "jointItemL" && weapon != PlayerSwords.Fangs) continue; // only the fangs come as a pair
                    PropMesh.Place($"Steel_{weapon}", sword, steel[weapon], Vector3.zero, Quaternion.identity, Vector3.one, PropMesh.Steel())
                        .SetActive(weapon == PlayerSwords.Katana);
                }
                Transform light = new GameObject("Light").transform;
                light.SetParent(sword, false);
                PlaceLight(light, hilt, blade, length);
                light.gameObject.SetActive(false);
            }
        }

        private static Transform Sword(Transform body, string grip, Dictionary<string, Quaternion> holds)
        {
            Transform sword = new GameObject("Katana").transform;
            sword.SetParent(Find(body, grip), false);
            sword.localRotation = holds[grip];
            return sword;
        }

        private static (Mesh hilt, Mesh blade) LightSword(Look look)
        {
            string key = ColorUtility.ToHtmlStringRGB(look.Glow);
            Mesh hilt = new PropMesh().Box(new Vector3(0f, 0f, -0.03f), new Vector3(0.036f, 0.045f, 0.24f), Dark)
                .Box(new Vector3(0f, 0f, 0.095f), new Vector3(0.10f, 0.12f, 0.022f), PropMesh.Matt(look.Glow * 0.6f)).Save($"Prop_Hilt_{key}");
            Mesh blade = new PropMesh().Blade(PropMesh.Matt("#C9D3E2"), PropMesh.Glow(look.Glow)).Save($"Prop_Blade_{key}");
            return (hilt, blade);
        }

        private static void PlaceLight(Transform sword, Mesh hilt, Mesh blade, float length)
        {
            PropMesh.Place("Hilt", sword, hilt, Vector3.zero, Quaternion.identity, Vector3.one);
            PropMesh.Place("Blade", sword, blade, new Vector3(0f, 0.01f, 0.10f + 0.36f * length), Quaternion.identity, new Vector3(0.034f, 0.10f, 0.72f * length));
        }

        // ------------------------------------------------------------------------------------ forged weapons
        // Steel is given by how mirror-like each part is. z runs from the pommel to the point.

        private static readonly Color Keen = PropMesh.Metal("#EEF3FA", 1f), Flat = PropMesh.Metal("#97A3B6", 0.9f), Spine = PropMesh.Metal("#70798E", 0.75f),
            Iron = PropMesh.Metal("#343844", 0.55f), Brass = PropMesh.Metal("#D9AE55", 0.85f), Leather = PropMesh.Metal("#121318", 0f);

        // Long, slender and gently curved, with a round guard and a grip bound in teal.
        private static Mesh SteelKatana()
        {
            var cord = PropMesh.Metal("#1F7F76", 0f);
            var sword = new PropMesh().Wrapped(-0.22f, 0.065f, 0.023f, Leather, cord)
                .Tube(new Vector3(0f, 0f, -0.237f), 0.031f, 0.031f, 0.034f, Brass, new Vector3(90f, 0f, 0f), 8)
                .Tube(new Vector3(0f, 0f, 0.077f), 0.074f, 0.074f, 0.018f, Iron, new Vector3(90f, 0f, 0f), 12)
                .Ring(new Vector3(0f, 0f, 0.077f), 0.072f, 0.014f, Brass, new Vector3(90f, 0f, 0f), 12)
                .Box(new Vector3(0f, 0.002f, 0.108f), new Vector3(0.034f, 0.088f, 0.046f), Brass);
            return sword.Forged(new Vector3(0f, 0f, 0.125f), 0.8f, 0.082f, 0.03f, 0.095f, 0.13f, Spine, Flat, Keen).Save("Prop_SteelKatana");
        }

        // Short, broad and hooked like a fang, with a tooth on its back, two prongs and a ring to hook a finger in.
        private static Mesh SteelFang()
        {
            var cord = PropMesh.Metal("#3A3F4E", 0f);
            var sword = new PropMesh().Wrapped(-0.13f, 0.04f, 0.024f, Leather, cord)
                .Ring(new Vector3(0f, 0f, -0.175f), 0.042f, 0.018f, Flat, new Vector3(0f, 0f, 90f), 12)
                .Box(new Vector3(0f, 0.004f, 0.055f), new Vector3(0.04f, 0.15f, 0.032f), Iron);
            foreach (float side in new[] { -1f, 1f })
            {
                sword.Tube(new Vector3(0f, side * 0.066f, 0.108f), 0.017f, 0f, 0.085f, Flat, new Vector3(90f - side * 8f, 0f, 0f), 5);
            }
            sword.Tube(new Vector3(0f, 0.078f, 0.15f), 0.017f, 0f, 0.07f, Keen, new Vector3(-24f, 0f, 0f), 4);
            return sword.Forged(new Vector3(0f, 0f, 0.07f), 0.43f, 0.125f, 0.034f, -0.19f, 0.6f, Spine, Flat, Keen).Save("Prop_SteelFang");
        }

        // Longer than its bearer is wide: a broad dark-faced blade, a cross guard, a two-handed grip and a red tassel.
        private static Mesh SteelNodachi()
        {
            var cord = PropMesh.Metal("#8A1F27", 0f);
            var dark = PropMesh.Metal("#5B6374", 0.8f);
            var sword = new PropMesh().Wrapped(-0.4f, 0.07f, 0.028f, Leather, cord)
                .Tube(new Vector3(0f, 0f, -0.43f), 0.046f, 0.038f, 0.062f, Brass, new Vector3(90f, 0f, 0f), 6)
                .Box(new Vector3(0f, -0.075f, -0.45f), new Vector3(0.018f, 0.12f, 0.03f), cord, new Vector3(16f, 0f, 0f))
                .Box(new Vector3(0f, -0.1f, -0.485f), new Vector3(0.014f, 0.11f, 0.024f), cord, new Vector3(34f, 0f, 0f))
                .Box(new Vector3(0f, 0f, 0.092f), new Vector3(0.11f, 0.17f, 0.034f), Iron)
                .Box(new Vector3(0f, 0f, 0.092f), new Vector3(0.042f, 0.34f, 0.04f), Iron)
                .Ball(new Vector3(0f, 0.18f, 0.092f), 0.033f, Brass, 6).Ball(new Vector3(0f, -0.18f, 0.092f), 0.033f, Brass, 6)
                .Box(new Vector3(0f, 0.002f, 0.145f), new Vector3(0.05f, 0.15f, 0.072f), Brass);
            return sword.Forged(new Vector3(0f, 0f, 0.175f), 1.16f, 0.155f, 0.046f, 0.085f, 0.14f, Spine, dark, Keen, 12).Save("Prop_SteelNodachi");
        }

        // How each sword sits in its hand, worked out from the idle pose so that the blade points forward, down and
        // away from the body whatever the shape of the model's hand. The model is put back into its T afterwards.
        private static Dictionary<string, Quaternion> Holds(Transform body)
        {
            Transform[] parts = body.GetComponentsInChildren<Transform>(true);
            var places = Array.ConvertAll(parts, t => (t.localPosition, t.localRotation));

            AnimationClip idle = ShadowStrikeAnimationBuilder.Clip("Movement/Idle.fbx", "Idle");
            AnimationPlayableUtilities.PlayClip(body.GetComponent<Animator>(), idle, out PlayableGraph graph);
            graph.Evaluate();
            var holds = new Dictionary<string, Quaternion>();
            foreach ((string grip, float side) in new[] { ("jointItemR", 1f), ("jointItemL", -1f) })
            {
                Vector3 aim = body.rotation * new Vector3(side * 0.45f, -0.55f, 0.7f).normalized;
                holds[grip] = Quaternion.Inverse(Find(body, grip).rotation) * Quaternion.LookRotation(aim, body.up);
            }
            graph.Destroy();

            for (int i = 0; i < parts.Length; i++) parts[i].SetLocalPositionAndRotation(places[i].localPosition, places[i].localRotation);
            return holds;
        }

        private static void Halberd(Transform body, Look look) => Give(body, "jointItemR", "Halberd", new PropMesh()
            .Tube(new Vector3(0f, 0f, 0.25f), 0.024f, 0.024f, 1.5f, Wood, new Vector3(90f, 0f, 0f), 6)
            .Taper(new Vector3(0f, 0.15f, 0.84f), new Vector3(0.03f, 0.24f, 0.17f), new Vector2(0.6f, 2f), Steel)
            .Box(new Vector3(0f, 0.275f, 0.84f), new Vector3(0.022f, 0.03f, 0.36f), PropMesh.Glow(look.Glow))
            .Taper(new Vector3(0f, -0.09f, 0.86f), new Vector3(0.03f, 0.05f, 0.14f), new Vector2(1f, 0.2f), Steel, new Vector3(180f, 0f, 0f))
            .Tube(new Vector3(0f, 0f, 1.12f), 0.045f, 0f, 0.28f, Steel, new Vector3(90f, 0f, 0f), 4)
            .Tube(new Vector3(0f, 0f, 0.96f), 0.042f, 0.042f, 0.05f, PropMesh.Glow(look.Glow), new Vector3(90f, 0f, 0f), 6));

        private static PropMesh Gun(Look look, float length, float bore) => new PropMesh()
            .Box(new Vector3(0f, 0.045f, 0.12f), new Vector3(0.075f, 0.12f, 0.34f), Dark)
            .Box(new Vector3(0f, -0.045f, -0.01f), new Vector3(0.05f, 0.13f, 0.06f), Dark, new Vector3(14f, 0f, 0f))
            .Box(new Vector3(0f, 0.05f, -0.13f), new Vector3(0.05f, 0.08f, 0.18f), Steel)
            .Tube(new Vector3(0f, 0.055f, 0.28f + length * 0.5f), bore, bore, length, Steel, new Vector3(90f, 0f, 0f), 6)
            .Tube(new Vector3(0f, 0.055f, 0.29f + length), bore * 1.5f, bore * 1.5f, 0.06f, PropMesh.Glow(look.Glow), new Vector3(90f, 0f, 0f), 6)
            .Box(new Vector3(0f, 0.112f, 0.13f), new Vector3(0.024f, 0.02f, 0.26f), PropMesh.Glow(look.Glow));

        private static void Blaster(Transform body, Look look) => Give(body, "jointItemR", "Blaster", Gun(look, 0.22f, 0.028f), size: 1.15f);

        // Held upright in the left hand, its limbs sweeping back to a string of light.
        private static void Bow(Transform body, Look look)
        {
            var bow = new PropMesh().Box(Vector3.zero, new Vector3(0.05f, 0.16f, 0.06f), Dark);
            foreach (float up in new[] { -1f, 1f })
            {
                bow.Box(new Vector3(0f, up * 0.21f, -0.035f), new Vector3(0.032f, 0.29f, 0.045f), Wood, new Vector3(up * -15f, 0f, 0f))
                    .Box(new Vector3(0f, up * 0.45f, -0.145f), new Vector3(0.026f, 0.26f, 0.034f), Steel, new Vector3(up * -33f, 0f, 0f))
                    .Box(new Vector3(0f, up * 0.56f, -0.215f), new Vector3(0.036f, 0.05f, 0.036f), PropMesh.Glow(look.Glow));
            }
            Give(body, "jointItemL", "Bow", bow.Box(new Vector3(0f, 0f, -0.215f), new Vector3(0.008f, 1.12f, 0.008f), PropMesh.Glow(look.Glow)), size: 1.1f);
            Give(body, "Chest", "Quiver", new PropMesh().Tube(new Vector3(0.1f, 0.12f, -0.2f), 0.07f, 0.075f, 0.44f, Dark, new Vector3(0f, 0f, -24f), 8)
                .Ball(new Vector3(0.19f, 0.36f, -0.2f), 0.035f, PropMesh.Glow(look.Glow), 5).Ball(new Vector3(0.23f, 0.33f, -0.18f), 0.03f, PropMesh.Glow(look.Glow), 5)
                .Ball(new Vector3(0.17f, 0.38f, -0.23f), 0.03f, PropMesh.Glow(look.Glow), 5));
        }

        private static void Rifle(Transform body, Look look) => Give(body, "jointItemR", "Rifle", Gun(look, 0.72f, 0.02f)
            .Tube(new Vector3(0f, 0.15f, 0.12f), 0.026f, 0.034f, 0.24f, Dark, new Vector3(90f, 0f, 0f), 6), size: 1.1f);

        private static void Sprayer(Transform body, Look look)
        {
            Give(body, "jointItemR", "Sprayer", Gun(look, 0.14f, 0.045f).Ball(new Vector3(0f, 0.17f, 0.1f), 0.075f, PropMesh.Glow(look.Glow, 0.7f), 6), size: 1.1f);
            Give(body, "Chest", "Tank", new PropMesh().Tube(new Vector3(0f, 0.14f, -0.22f), 0.11f, 0.11f, 0.34f, PropMesh.Glow(look.Glow, 0.55f))
                .Tube(new Vector3(0f, 0.33f, -0.22f), 0.12f, 0.07f, 0.06f, Dark).Tube(new Vector3(0f, -0.05f, -0.22f), 0.08f, 0.12f, 0.06f, Dark));
        }

        private static void Bombs(Transform body, Look look)
        {
            Give(body, "jointItemR", "HeldBomb", new PropMesh().Ball(new Vector3(0f, 0f, 0.06f), 0.12f, Dark).Ring(new Vector3(0f, 0f, 0.06f), 0.122f, 0.03f, PropMesh.Glow(look.Glow), sides: 10));
            Give(body, "Chest", "BombRack", new PropMesh().Box(new Vector3(0f, 0.12f, -0.2f), new Vector3(0.44f, 0.36f, 0.1f), Dark)
                .Ball(new Vector3(-0.12f, 0.2f, -0.29f), 0.09f, Steel, 6).Ball(new Vector3(0.12f, 0.2f, -0.29f), 0.09f, Steel, 6).Ball(new Vector3(0f, 0.04f, -0.29f), 0.09f, PropMesh.Glow(look.Glow, 0.8f), 6));
        }

        private static void Cannon(Transform body, Look look) => Give(body, "jointItemR", "Cannon", Gun(look, 0.42f, 0.075f)
            .Ring(new Vector3(0f, 0.055f, 0.45f), 0.1f, 0.03f, PropMesh.Glow(look.Glow), new Vector3(90f, 0f, 0f), 10), size: 1.15f);

        private static void HaloAndBells(Transform body, Look look)
        {
            var halo = new PropMesh().Ring(new Vector3(0f, 0.16f, -0.16f), 0.3f, 0.025f, PropMesh.Glow(look.Glow), new Vector3(90f, 0f, 0f), 24);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Vector3 way = Quaternion.Euler(0f, 0f, angle) * Vector3.up;
                halo.Tube(new Vector3(0f, 0.16f, -0.16f) + way * 0.37f, 0.02f, 0f, 0.1f, PropMesh.Glow(look.Glow), new Vector3(0f, 0f, angle), 4);
            }
            Give(body, "Head", "Halo", halo);
            var bells = new PropMesh();
            foreach (float x in new[] { -0.24f, -0.12f, 0.12f, 0.24f })
            {
                bells.Tube(new Vector3(x, -0.12f, 0.12f), 0.055f, 0.028f, 0.09f, PropMesh.Matt(look.Glow * 0.75f), sides: 8).Ball(new Vector3(x, -0.175f, 0.12f), 0.018f, Dark, 5)
                    .Tube(new Vector3(x, -0.03f, 0.12f), 0.006f, 0.006f, 0.1f, Dark, sides: 4);
            }
            Give(body, "Hips", "Bells", bells.Box(new Vector3(0f, 0.02f, 0.11f), new Vector3(0.56f, 0.04f, 0.03f), Dark));
            Give(body, "jointItemR", "Striker", new PropMesh().Tube(new Vector3(0f, 0f, 0.3f), 0.018f, 0.018f, 1f, Wood, new Vector3(90f, 0f, 0f), 6)
                .Ball(new Vector3(0f, 0f, 0.82f), 0.07f, PropMesh.Glow(look.Glow, 0.8f), 7));
        }

        private static void Rods(Transform body, Look look)
        {
            var rods = new PropMesh().Ring(new Vector3(0f, 0.2f, -0.2f), 0.2f, 0.035f, Dark, new Vector3(90f, 0f, 0f), 14);
            foreach (float angle in new[] { -72f, -36f, 0f, 36f, 72f })
            {
                Vector3 way = Quaternion.Euler(0f, 0f, angle) * Vector3.up, from = new Vector3(0f, 0.2f, -0.2f);
                rods.Tube(from + way * 0.36f, 0.018f, 0.012f, 0.34f, Steel, new Vector3(0f, 0f, angle), 5).Ball(from + way * 0.55f, 0.04f, PropMesh.Glow(look.Glow), 6);
            }
            Give(body, "Chest", "Rods", rods);
            Give(body, "jointItemR", "StormStaff", new PropMesh().Tube(new Vector3(0f, 0f, 0.25f), 0.02f, 0.02f, 1.3f, Dark, new Vector3(90f, 0f, 0f), 6)
                .Tube(new Vector3(0.06f, 0f, 0.95f), 0.02f, 0.01f, 0.2f, Steel, new Vector3(90f, 0f, 0f), 5).Tube(new Vector3(-0.06f, 0f, 0.95f), 0.02f, 0.01f, 0.2f, Steel, new Vector3(90f, 0f, 0f), 5)
                .Ball(new Vector3(0f, 0f, 0.98f), 0.05f, PropMesh.Glow(look.Glow), 7));
        }

        private static void Strings(Transform body, Look look)
        {
            foreach (string hand in new[] { "jointItemR", "jointItemL" })
            {
                var cross = new PropMesh().Box(Vector3.zero, new Vector3(0.05f, 0.03f, 0.42f), Wood).Box(new Vector3(0f, 0f, 0.06f), new Vector3(0.36f, 0.03f, 0.05f), Wood);
                foreach (Vector3 end in new[] { new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, -0.2f), new Vector3(0.17f, 0f, 0.06f), new Vector3(-0.17f, 0f, 0.06f) })
                {
                    cross.Box(end + Vector3.down * 0.22f, new Vector3(0.008f, 0.44f, 0.008f), PropMesh.Glow(look.Glow)).Ball(end + Vector3.down * 0.45f, 0.022f, PropMesh.Glow(look.Glow), 5);
                }
                Give(body, hand, "Cross", cross);
            }
        }
    }
}
