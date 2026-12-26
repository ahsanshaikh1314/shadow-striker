using System.Collections.Generic;
using System.Reflection;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Builds a prefab and a definition for every plan in EndlessRooms, and the colours of each zone.
    /// </summary>
    internal static class EndlessRoomBuilder
    {
        private const float CameraTilt = 48f; // signs lean back to face the camera, which never turns
        private const float PostHeight = 2.5f;

        private static Material _barrier, _lampLit, _lampSpent, _gold, _goldUsed, _accent;

        public static List<EndlessChunkDefinition> BuildAll(string dataRoot, string prefabsRoot)
        {
            _barrier = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_Barrier.mat", new Color(1f, 0.16f, 0.2f, 0.32f), transparent: true);
            _lampLit = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_LampLit.mat", Bright(new Color(1f, 0.55f, 0.2f, 1f)), transparent: false);
            _lampSpent = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_LampSpent.mat", new Color(0.16f, 0.17f, 0.22f, 1f), transparent: false);
            _gold = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_Seal.mat", new Color(1f, 0.78f, 0.25f, 1f), transparent: false);
            _goldUsed = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_SwitchUsed.mat", new Color(0.3f, 0.33f, 0.4f, 1f), transparent: false);
            _accent = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Zone_1_Accent.mat", Bright(Zones[0].Accent), transparent: false);

            StageKit.Begin();
            var rooms = new List<EndlessChunkDefinition>();
            foreach (FloorPlan plan in EndlessRooms.Load())
            {
                foreach (string problem in FloorPlanValidator.Check(plan)) Debug.LogError($"[Shadow Strike] Endless room {plan.Id}: {problem}");
                rooms.Add(BuildRoom(plan, dataRoot, prefabsRoot));
            }
            return rooms;
        }

        // ------------------------------------------------------------------------------------ zones

        private sealed class ZoneColours
        {
            public Color Stone, Gravel, Earth, Wall, Crate, Gate, Accent, Light, Background;
        }

        // In the order of EndlessZones.Themes.
        private static readonly ZoneColours[] Zones =
        {
            new ZoneColours { Stone = Hex("#33446C"), Gravel = Hex("#4A5673"), Earth = Hex("#1D3A4A"), Wall = Hex("#40527C"), Crate = Hex("#6B5540"), Gate = Hex("#C9323F"),
                Accent = Hex("#8FC1FF"), Light = Hex("#E6EEFF"), Background = Hex("#080D1C") },
            new ZoneColours { Stone = Hex("#214A4A"), Gravel = Hex("#46595A"), Earth = Hex("#1C4A3A"), Wall = Hex("#305F5F"), Crate = Hex("#505E6C"), Gate = Hex("#C9323F"),
                Accent = Hex("#45F2D2"), Light = Hex("#DDFFF8"), Background = Hex("#041111") },
            new ZoneColours { Stone = Hex("#3C4F36"), Gravel = Hex("#5B583C"), Earth = Hex("#2A4522"), Wall = Hex("#485F39"), Crate = Hex("#64502D"), Gate = Hex("#B93C34"),
                Accent = Hex("#B4FF62"), Light = Hex("#F1FFDD"), Background = Hex("#081107") },
            new ZoneColours { Stone = Hex("#5E4630"), Gravel = Hex("#7D6340"), Earth = Hex("#38240F"), Wall = Hex("#705236"), Crate = Hex("#5C3E25"), Gate = Hex("#CC4A28"),
                Accent = Hex("#FFC85A"), Light = Hex("#FFE9C6"), Background = Hex("#170D07") },
            new ZoneColours { Stone = Hex("#472A33"), Gravel = Hex("#5C4A4E"), Earth = Hex("#512024"), Wall = Hex("#552B39"), Crate = Hex("#3F2B30"), Gate = Hex("#D9B244"),
                Accent = Hex("#FF5468"), Light = Hex("#FFDADA"), Background = Hex("#0F0408") }
        };

        /// <summary>One material for the building and one for its lanterns, for each zone.</summary>
        public static ZoneLook[] BuildLooks()
        {
            var looks = new ZoneLook[Zones.Length];
            for (int i = 0; i < Zones.Length; i++)
            {
                ZoneColours zone = Zones[i];
                Texture2D palette = ShadowStrikeAssetBuilder.CreatePaletteTexture($"Palette_Zone_{i + 1}.png", new Dictionary<int, Color>
                {
                    { StageKit.Wall, zone.Wall }, { StageKit.Trim, zone.Wall * 0.78f },
                    { StageKit.Ridge, zone.Wall * 1.35f }, { StageKit.Crate, zone.Crate }, { StageKit.Frame, zone.Crate * 0.55f }, { StageKit.Gate, zone.Gate }, { StageKit.Glow, zone.Accent }
                });
                looks[i] = new ZoneLook
                {
                    rooms = ShadowStrikeAssetBuilder.CreateLitMaterial($"Mat_Zone_{i + 1}.mat", palette, zone.Earth),
                    ground = StageKit.Ground($"Mat_Zone_{i + 1}_Ground", zone.Stone, zone.Gravel, zone.Earth),
                    accent = ShadowStrikeAssetBuilder.CreateUnlitMaterial($"Mat_Zone_{i + 1}_Accent.mat", Bright(zone.Accent), transparent: false),
                    outside = StageKit.Ground($"Mat_Zone_{i + 1}_Outside", Color.Lerp(zone.Stone, zone.Earth, 0.5f) * 1.1f, zone.Earth * 1.6f, zone.Earth * 1.15f),
                    light = zone.Light,
                    background = zone.Background
                };
            }
            return looks;
        }

        // Beyond white, so that it spills over into bloom.
        private static Color Bright(Color colour) => new Color(colour.r * 1.6f, colour.g * 1.6f, colour.b * 1.6f, colour.a);

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color colour);
            return colour;
        }

        // ------------------------------------------------------------------------------------ rooms

        private static EndlessChunkDefinition BuildRoom(FloorPlan plan, string dataRoot, string prefabsRoot)
        {
            GameObject root = new GameObject("Room_" + plan.Id);
            Transform shell = Child(root.transform, "Shell"), things = Child(root.transform, "Things");
            PlanGeometry geometry = new PlanGeometry(shell, things, moves: true);
            EndlessChunkInstance room = root.AddComponent<EndlessChunkInstance>();

            geometry.Nav(plan);
            geometry.Floors(plan);
            Material outside = BuildLooks()[0].outside;
            Land(shell, "Land", plan.Id, plan.Rooms.ConvertAll(r => Rect.MinMaxRect(r.X0, r.Z0, r.X1, r.Z1)), 0f, plan.Length, outside);
            var glassWalls = new Dictionary<string, List<MeshRenderer>>();
            var glassPanes = new Dictionary<string, List<GameObject>>();
            foreach (FloorPlan.Wall wall in plan.Walls)
            {
                GameObject built = geometry.Wall(wall);
                if (wall.Glass) geometry.Pane(plan, wall);
                if (wall.GlassSlot == null) continue;
                GameObject pane = geometry.Pane(plan, wall);
                pane.SetActive(false);
                if (!glassPanes.TryGetValue(wall.GlassSlot, out List<GameObject> shown)) glassPanes[wall.GlassSlot] = shown = new List<GameObject>();
                shown.Add(pane);
                if (!glassWalls.TryGetValue(wall.GlassSlot, out List<MeshRenderer> list)) glassWalls[wall.GlassSlot] = list = new List<MeshRenderer>();
                list.Add(built.GetComponent<MeshRenderer>());
            }
            var crates = new List<Collider>();
            foreach (FloorPlan.Box box in plan.Boxes) crates.Add(geometry.Crate(box, pillar: plan.Kind == RoomKind.Boss || plan.Kind == RoomKind.Shrine).GetComponent<Collider>());
            geometry.Pillars(plan);
            geometry.Wear(plan);
            foreach (FloorPlan.Item vent in plan.HidingSpots) geometry.Vent(vent);
            foreach (FloorPlan.Laser laser in plan.Lasers) geometry.Beam(laser);
            geometry.Turrets(plan);
            foreach (FloorPlan.Area pool in plan.Pools) geometry.Pool(pool);
            foreach (FloorPlan.Area plate in plan.Plates) geometry.Plate(plate);

            var hazards = new List<EndlessChunkInstance.Hazard>();
            foreach (FloorPlan.HazardSlot slot in plan.HazardSlots)
            {
                var hazard = new EndlessChunkInstance.Hazard { type = slot.Type };
                if (slot.Beam != null) hazard.parts = new[] { geometry.Beam(slot.Beam) };
                if (slot.Gun != null) hazard.parts = new[] { geometry.Turret(slot.Gun).gameObject };
                if (slot.Pool != null) hazard.parts = new[] { geometry.Pool(slot.Pool) };
                if (slot.Side != null && glassWalls.TryGetValue(slot.Side, out List<MeshRenderer> walls))
                {
                    hazard.walls = walls.ToArray();
                    hazard.parts = glassPanes[slot.Side].ToArray();
                }
                hazards.Add(hazard);
            }

            EndlessGate gate = BuildGate(things, geometry, "Gate", plan.Out, plan.Length, FloorPlan.PassageWidth, Mathf.Max(0, plan.Seal), grand: true);
            Lanterns(shell, geometry, plan);

            Set(room, "slots", plan.Slots.ToArray());
            Set(room, "hazards", hazards.ToArray());
            Set(room, "gate", gate);
            Set(room, "backWall", geometry.Wall(new FloorPlan.Wall
            {
                X0 = plan.In - 1.75f, X1 = plan.In + 1.75f, Z0 = -0.25f, Z1 = 0.25f, Height = FloorPlan.SouthExteriorHeight
            }));
            Set(room, "roomMaterial", geometry.SharedMat);
            Set(room, "groundMaterial", geometry.GroundMat);
            Set(room, "accentMaterial", _accent);
            Set(room, "outsideMaterial", outside);
            Set(room, "landBehind", Land(shell, "LandBehind", plan.Id + "_Behind", new List<Rect> { Rect.MinMaxRect(plan.In - 2f, -0.3f, plan.In + 2f, 0.3f) }, -14f, 0f, outside));
            if (plan.Lever != null) Set(room, "lever", BuildLever(things, plan));
            if (plan.Kind == RoomKind.Fork) BuildFork(root, things, geometry, plan);
            if (plan.Kind == RoomKind.Shrine) BuildShrine(root, things, plan);
            if (plan.Kind == RoomKind.Boss) BuildArena(root, things, geometry, plan, crates.ToArray());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{prefabsRoot}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return Define(plan, prefab.GetComponent<EndlessChunkInstance>(), $"{dataRoot}/Room_{plan.Id}.asset");
        }

        // The ground below the rooms and what grows on it. Only to be seen: nothing here can be touched.
        private static GameObject Land(Transform shell, string name, string id, List<Rect> floors, float from, float to, Material ground)
        {
            const float Level = -0.55f, Wide = 56f;
            Transform land = Child(shell, name);
            PropMesh.Place("Earth", land, StageKit.FloorBlock(), new Vector3(0f, Level - 0.25f, (from + to) * 0.5f), Quaternion.identity, new Vector3(Wide, 0.5f, to - from), ground);
            PropMesh.Place("Growth", land, StageKit.Outskirts(id, floors, from, to), new Vector3(0f, Level, 0f), Quaternion.identity, Vector3.one, PropMesh.Material());
            return land.gameObject;
        }

        private static EndlessChunkDefinition Define(FloorPlan plan, EndlessChunkInstance prefab, string path)
        {
            EndlessChunkDefinition def = AssetDatabase.LoadAssetAtPath<EndlessChunkDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<EndlessChunkDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }

            def.chunkId = plan.Id;
            def.shape = plan.Shape;
            def.kind = plan.Kind;
            def.minZone = plan.MinZone;
            def.entranceX = plan.In;
            def.exitX = plan.Out;
            def.lengthZ = plan.Length;
            def.bestSeconds = plan.Par;
            def.seal = plan.Seal;
            def.lanes = plan.Lanes.ConvertAll(l => new EndlessChunkDefinition.Lane { seal = l.Seal, rewards = l.Rewards.ToArray() }).ToArray();
            def.prefab = prefab;
            EditorUtility.SetDirty(def);
            return def;
        }

        // A torii: two posts and two beams, with the barrier between and a lantern for every kill owed.
        private static EndlessGate BuildGate(Transform parent, PlanGeometry geometry, string name, float x, float z, float width, int lamps, bool grand)
        {
            Transform root = Child(parent, name);
            root.position = new Vector3(x, 0f, z);
            float height = grand ? PostHeight : 1.95f;
            PropMesh.Place("Frame", root, StageKit.ToriiOf(width, height, grand), Vector3.zero, Quaternion.identity, Vector3.one, geometry.SharedMat);

            var lanterns = new List<Renderer>();
            for (int i = 0; i < lamps; i++)
            {
                lanterns.Add(PropMesh.Place($"Lamp_{i + 1}", root, StageKit.Lantern(), new Vector3((i - (lamps - 1) * 0.5f) * 0.62f, height - (grand ? 0.66f : 0.2f), -0.12f),
                    Quaternion.identity, new Vector3(0.34f, 0.44f, 0.34f), _lampLit).GetComponent<Renderer>());
            }

            GameObject barrier = PlanGeometry.Primitive("Barrier", PrimitiveType.Cube, root, _barrier, new Vector3(0f, 0.8f, 0f), new Vector3(width, 1.6f, 0.36f));
            barrier.AddComponent<BoxCollider>();
            barrier.GetComponent<MeshFilter>().sharedMesh = StageKit.Barrier();
            barrier.layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);

            EndlessGate gate = root.gameObject.AddComponent<EndlessGate>();
            Set(gate, "barrier", barrier.transform);
            Set(gate, "lamps", lanterns.ToArray());
            Set(gate, "litMaterial", _lampLit);
            Set(gate, "spentMaterial", _lampSpent);
            return gate;
        }

        // Lights in the zone's own colour along the tops of the walls by the gate and the entrance.
        private static void Lanterns(Transform shell, PlanGeometry geometry, FloorPlan plan)
        {
            var spots = new List<Vector3>();
            foreach (float side in new[] { -1f, 1f })
            {
                spots.Add(new Vector3(plan.Out + side * 2.6f, FloorPlan.InteriorHeight, plan.Length));
                spots.Add(new Vector3(plan.In + side * 1.5f, FloorPlan.ExteriorHeight, 1.5f));
            }
            foreach (Vector3 spot in spots)
            {
                bool onWall = plan.Walls.Exists(w => spot.x > w.X0 - 0.1f && spot.x < w.X1 + 0.1f && spot.z > w.Z0 - 0.1f && spot.z < w.Z1 + 0.1f);
                if (!onWall) continue;
                PropMesh.Place("LanternStand", shell, StageKit.LanternStand(), spot, Quaternion.identity, Vector3.one, geometry.SharedMat);
                PropMesh.Place("Lantern", shell, StageKit.Lantern(), spot + Vector3.up * 0.26f, Quaternion.identity, new Vector3(0.3f, 0.36f, 0.3f), _accent);
            }
        }

        private static SealPlate BuildLever(Transform things, FloorPlan plan)
        {
            Transform root = Child(things, "SealPlate");
            root.position = new Vector3(plan.Lever.X, 0f, plan.Lever.Z);
            GameObject plate = PlanGeometry.Primitive("Plate", PrimitiveType.Cube, root, _gold, new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.1f, 1.2f));
            plate.GetComponent<MeshFilter>().sharedMesh = StageKit.Plate();

            // A line on the floor shows what it is wired to.
            Vector3 from = root.position, to = new Vector3(plan.Out, 0f, plan.Length), corner = new Vector3(from.x, 0f, plan.Length - 3f);
            if (plan.RoomAt(corner.x, corner.z) == null) corner = new Vector3(plan.Out, 0f, from.z);
            Line(root, from, corner);
            Line(root, corner, to);

            SealPlate lever = root.gameObject.AddComponent<SealPlate>();
            Set(lever, "liveMaterial", _gold);
            Set(lever, "usedMaterial", _goldUsed);
            return lever;
        }

        private static void Line(Transform parent, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            if (along.magnitude < 0.1f) return;
            GameObject line = PlanGeometry.Primitive("Line", PrimitiveType.Cube, parent, _gold, Vector3.zero, new Vector3(0.08f, 0.03f, along.magnitude));
            line.transform.SetPositionAndRotation((from + to) * 0.5f + Vector3.up * 0.02f, Quaternion.LookRotation(along));
        }

        // -------------------------------------------------------------------------- forks and shrines

        private static void BuildFork(GameObject root, Transform things, PlanGeometry geometry, FloorPlan plan)
        {
            FloorPlan.Room hall = plan.FindRoom("hall"), end = plan.FindRoom("end");
            var sides = new ForkRoom.Side[2];
            for (int i = 0; i < 2; i++)
            {
                FloorPlan.Room lane = plan.FindRoom(plan.Lanes[i].Room);
                FloorPlan.Door into = plan.Doors.Find(d => d.A == hall.Name && d.B == lane.Name);
                FloorPlan.Door onward = plan.Doors.Find(d => d.A == lane.Name && d.B == end.Name);
                // Both doors of a lane count its floor from half a step inside, so turning in the doorway is no choice yet.
                sides[i] = new ForkRoom.Side
                {
                    door = BuildGate(things, geometry, $"Door_{lane.Name}", into.At, lane.Z0, into.Width, 0, grand: false),
                    exit = BuildGate(things, geometry, $"Exit_{lane.Name}", onward.At, lane.Z1, onward.Width, plan.Lanes[i].Seal, grand: false),
                    floor = new Rect(lane.X0, lane.Z0 + 0.9f, lane.X1 - lane.X0, lane.Z1 - lane.Z0 - 0.9f),
                    // Close to the middle, so that both can be read at once on a narrow screen.
                    sign = Sign(things, new Vector3(plan.In + (into.At > plan.In ? 1.5f : -1.5f), 2.65f, lane.Z0 - 0.1f), 3.9f)
                };
            }

            ForkRoom fork = root.AddComponent<ForkRoom>();
            Set(fork, "sides", sides);
            Set(fork, "prize", Pedestal(things, new Vector3(plan.Out, 0f, (end.Z0 + end.Z1) * 0.5f)));
        }

        private static void BuildShrine(GameObject root, Transform things, FloorPlan plan)
        {
            Material stone = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_ShrineRing.mat", new Color(1f, 0.85f, 0.5f, 0.025f), transparent: true);
            Transform altar = Child(things, "Altar");
            altar.position = new Vector3(plan.Altar.X, 0f, plan.Altar.Z);
            PlanGeometry.Primitive("Circle", PrimitiveType.Cylinder, altar, stone, new Vector3(0f, 0.02f, 0f), new Vector3(7.4f, 0.01f, 7.4f));
            PlanGeometry.Primitive("InnerCircle", PrimitiveType.Cylinder, altar, stone, new Vector3(0f, 0.03f, 0f), new Vector3(3.4f, 0.01f, 3.4f));

            // Two old suits of armour keep watch from the walls beside it.
            FloorPlan.Room hall = plan.RoomAt(plan.Altar.X, plan.Altar.Z);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side < 0f ? hall.X0 + 0.85f : hall.X1 - 0.85f;
                GameObject statue = PropMesh.Place("Statue", things, StageKit.Statue(), new Vector3(x, 0f, plan.Altar.Z), Quaternion.Euler(0f, 180f + side * 40f, 0f), Vector3.one);
                BoxCollider solid = statue.AddComponent<BoxCollider>();
                solid.center = new Vector3(0f, 1f, 0f);
                solid.size = new Vector3(1f, 2f, 0.8f);
                statue.layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            }

            ShrineRoom shrine = root.AddComponent<ShrineRoom>();
            Set(shrine, "offers", new[]
            {
                Pedestal(things, altar.position + new Vector3(-2.5f, 0f, 0f)),
                Pedestal(things, altar.position + new Vector3(0f, 0f, 1.3f)),
                Pedestal(things, altar.position + new Vector3(2.5f, 0f, 0f))
            });
        }

        private static RewardPedestal Pedestal(Transform parent, Vector3 position)
        {
            Material shared = AssetDatabase.LoadAssetAtPath<Material>($"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_ShadowStrike_Shared.mat");
            Transform root = Child(parent, "Prize");
            root.position = position;
            PropMesh.Place("Stand", root, StageKit.Stand(), Vector3.zero, Quaternion.identity, Vector3.one, shared);
            PlanGeometry.Primitive("Rim", PrimitiveType.Cylinder, root, _gold, new Vector3(0f, 0.46f, 0f), new Vector3(0.7f, 0.015f, 0.7f));
            Transform hover = Child(root, "Hover");
            hover.localPosition = new Vector3(0f, 1.1f, 0f);

            // In the order of RewardType, then a card's extra rank.
            Transform heal = Icon(hover, "Heal"), xp = Icon(hover, "Experience"), rare = Icon(hover, "RareCard"), focus = Icon(hover, "Focus"),
                school = Icon(hover, "School"), rank = Icon(hover, "Rank");
            Material green = Prize("Heal", RewardType.Heal), violet = Prize("Experience", RewardType.Experience), gold = Prize("RareCard", RewardType.RareCard), teal = Prize("Focus", RewardType.Focus);
            PlanGeometry.Primitive("Upright", PrimitiveType.Cube, heal, green, Vector3.zero, new Vector3(0.2f, 0.62f, 0.2f));
            PlanGeometry.Primitive("Bar", PrimitiveType.Cube, heal, green, Vector3.zero, new Vector3(0.62f, 0.2f, 0.2f));
            PlanGeometry.Primitive("Gem", PrimitiveType.Cube, xp, violet, Vector3.zero, Vector3.one * 0.38f, new Vector3(45f, 0f, 45f));
            PlanGeometry.Primitive("Spark", PrimitiveType.Sphere, xp, violet, new Vector3(0.34f, 0.2f, 0f), Vector3.one * 0.14f);
            PlanGeometry.Primitive("Spark", PrimitiveType.Sphere, xp, violet, new Vector3(-0.3f, -0.18f, 0.1f), Vector3.one * 0.12f);
            PlanGeometry.Primitive("Card", PrimitiveType.Cube, rare, gold, Vector3.zero, new Vector3(0.44f, 0.64f, 0.06f), new Vector3(0f, 0f, 10f));
            PlanGeometry.Primitive("Card", PrimitiveType.Cube, rare, gold, new Vector3(-0.1f, -0.02f, 0.09f), new Vector3(0.44f, 0.64f, 0.04f), new Vector3(0f, 0f, -12f));
            foreach (float turn in new[] { 0f, 45f, 90f, 135f }) PlanGeometry.Primitive("Ray", PrimitiveType.Cube, focus, teal, Vector3.zero, new Vector3(0.12f, 0.7f, 0.12f), new Vector3(0f, 0f, turn));
            // Three cards fanned out; the words above say which school.
            for (int i = -1; i <= 1; i++)
            {
                PlanGeometry.Primitive("Card", PrimitiveType.Cube, school, i == 0 ? gold : teal, new Vector3(0.2f * i, -0.04f * Mathf.Abs(i), 0.05f * i),
                    new Vector3(0.34f, 0.56f, 0.04f), new Vector3(0f, 0f, -16f * i));
            }
            PlanGeometry.Primitive("Blade", PrimitiveType.Cube, rank, gold, new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.78f, 0.05f));
            PlanGeometry.Primitive("Guard", PrimitiveType.Cube, rank, gold, new Vector3(0f, -0.26f, 0f), new Vector3(0.36f, 0.07f, 0.12f));

            RewardPedestal pedestal = root.gameObject.AddComponent<RewardPedestal>();
            Set(pedestal, "hover", hover);
            Set(pedestal, "icons", new[] { heal.gameObject, xp.gameObject, rare.gameObject, focus.gameObject, school.gameObject, rank.gameObject });
            Set(pedestal, "label", Sign(root, position + new Vector3(0f, 2.35f, 0f), 3.4f));
            return pedestal;
        }

        private static Material Prize(string name, RewardType reward) =>
            ShadowStrikeAssetBuilder.CreateUnlitMaterial($"Mat_Prize_{name}.mat", RewardPedestal.ColourOf(reward), transparent: false);

        private static Transform Icon(Transform parent, string name) => Child(parent, name);

        private static TextMeshPro Sign(Transform parent, Vector3 position, float size)
        {
            GameObject obj = new GameObject("Sign", typeof(TextMeshPro));
            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, Quaternion.Euler(CameraTilt, 0f, 0f));
            TextMeshPro text = obj.GetComponent<TextMeshPro>();
            text.font = ShadowStrikeAssetBuilder.GetOrCreateTmpFont();
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(4f, 1.6f);
            return text;
        }

        // ------------------------------------------------------------------------------------- arena

        private static void BuildArena(GameObject root, Transform things, PlanGeometry geometry, FloorPlan plan, Collider[] crates)
        {
            FloorPlan.Room court = plan.RoomAt(plan.In, FloorPlan.PorchLength + 0.1f);
            EndlessGate rear = BuildGate(things, geometry, "RearGate", plan.In, court.Z0, FloorPlan.PassageWidth, 0, grand: false);

            Transform center = Child(things, "Center");
            center.position = new Vector3((court.X0 + court.X1) * 0.5f, 0f, (court.Z0 + court.Z1) * 0.5f);
            var fight = new Arena { Root = root, Things = things, Geometry = geometry, Plan = plan, Center = center, Crates = crates };

            var bosses = new List<BossGuard>();
            string title, hint;
            switch (plan.Boss)
            {
                case "shogun":
                    title = "IRON SHOGUN";
                    hint = "Make him charge into a pillar.";
                    bosses.Add(Shogun(fight));
                    break;
                case "twins":
                    title = "CRESCENT TWINS";
                    hint = "Dodge their dash, then strike back.";
                    bosses.AddRange(Twins(fight));
                    break;
                case "abbess":
                    title = "BELL ABBESS";
                    hint = "Ring all three bells. Hide from her waves.";
                    bosses.Add(Abbess(fight));
                    break;
                case "caller":
                    title = "STORM CALLER";
                    hint = "Strike him after every third teleport.";
                    bosses.Add(Caller(fight));
                    break;
                case "puppeteer":
                    title = "PUPPETEER";
                    hint = "The real one leaves footprints.";
                    bosses.Add(Puppet(fight));
                    break;
                default:
                    throw new System.FormatException($"{plan.Id}: no boss called '{plan.Boss}'");
            }

            BossArenaController arena = root.AddComponent<BossArenaController>();
            Set(arena, "rearGate", rear);
            Set(arena, "bosses", bosses.ToArray());
            Set(arena, "center", center);
            Set(arena, "entryZ", court.Z0 + 2.5f);
            Set(arena, "title", title);
            Set(arena, "hint", hint);
        }

        private sealed class Arena
        {
            public GameObject Root;
            public Transform Things, Center;
            public PlanGeometry Geometry;
            public FloorPlan Plan;
            public Collider[] Crates;

            /// <summary>So far north of the middle.</summary>
            public Vector3 North(float metres, float east = 0f) => Center.position + new Vector3(east, 0f, metres);
        }

        private static BossGuard Shogun(Arena fight)
        {
            IronShogun boss = MakeBoss<IronShogun>(fight, "Guard_Boss_Sentinel", "IronShogun", CharacterRole.Shogun, fight.North(6f), 550, 120, new Color(1f, 0.5f, 0.15f));
            Set(boss, "pillars", fight.Crates);
            Theme(boss, "Shogun", new Color(1f, 0.52f, 0.06f));
            return boss;
        }

        private static IEnumerable<BossGuard> Twins(Arena fight)
        {
            Projectile blade = AssetDatabase.LoadAssetAtPath<Projectile>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Shot_Blade.prefab");
            WeaponSettings blades = AssetDatabase.LoadAssetAtPath<WeaponSettings>($"{ShadowStrikeAssetBuilder.DataRoot}/TwinWeapon.asset");
            var pair = new CrescentTwin[2];
            for (int i = 0; i < 2; i++)
            {
                pair[i] = MakeBoss<CrescentTwin>(fight, "Guard_Boss", i == 0 ? "TwinDancer" : "TwinThrower", i == 0 ? CharacterRole.CrimsonTwin : CharacterRole.AzureTwin,
                    fight.North(5f, i == 0 ? -3f : 3f), 290, 60, i == 0 ? new Color(1f, 0.25f, 0.3f) : new Color(0.3f, 0.6f, 1f));
                Set(pair[i], "bladePrefab", blade);
                Set(pair[i], "blades", blades);
                Color theme = i == 0 ? CrimsonWarning : AzureWarning;
                Theme(pair[i], i == 0 ? "Crimson" : "Azure", theme);
                // The whirl's flight lines: the warning's own shader, but with hardly any edge to it.
                Material spokes = ShadowStrikeAssetBuilder.CreateSightMaterial($"Mat_Endless_Spoke_{(i == 0 ? "Crimson" : "Azure")}.mat",
                    new Color(theme.r, theme.g, theme.b, 0.36f), "Shadow Strike/Warning");
                spokes.SetFloat("_Rim", 0.14f);
                Set(pair[i], "spokeMaterial", spokes);
            }
            Set(pair[0], "partner", pair[1]);
            Set(pair[1], "partner", pair[0]);
            Set(pair[1], "throws", true);
            return pair;
        }

        private static BossGuard Abbess(Arena fight)
        {
            Material quiet = PropMesh.Material();
            var bells = new List<ArenaBell>();
            foreach (FloorPlan.Item at in fight.Plan.Bells)
            {
                Transform bell = Child(fight.Things, $"Bell_{bells.Count + 1}");
                bell.position = new Vector3(at.X, 0f, at.Z);
                bell.gameObject.layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
                BoxCollider solid = bell.gameObject.AddComponent<BoxCollider>();
                solid.center = new Vector3(0f, 1f, 0f);
                solid.size = new Vector3(0.7f, 2f, 0.7f);
                PropMesh.Place("Frame", bell, StageKit.BellFrame(), Vector3.zero, Quaternion.identity, Vector3.one);
                GameObject body = PropMesh.Place("Bell", bell, StageKit.Bell(), Vector3.zero, Quaternion.identity, Vector3.one);

                ArenaBell ringer = bell.gameObject.AddComponent<ArenaBell>();
                Set(ringer, "body", body.GetComponent<Renderer>());
                Set(ringer, "quietMaterial", quiet);
                Set(ringer, "ringingMaterial", _gold);
                Set(ringer, "clip", ShadowStrikeAudioBuilder.Bell());
                bells.Add(ringer);
            }
            BellAbbess boss = MakeBoss<BellAbbess>(fight, "Guard_Boss", "BellAbbess", CharacterRole.Abbess, fight.North(2f), 525, 140, new Color(0.8f, 0.55f, 1f));
            Set(boss, "bells", bells.ToArray());
            Theme(boss, "Abbess", new Color(1f, 0.76f, 0.2f));
            return boss;
        }

        private static BossGuard Caller(Arena fight)
        {
            var pads = new List<Transform>();
            foreach (FloorPlan.Item at in fight.Plan.Pads)
            {
                Transform spot = Child(fight.Things, $"Pad_{pads.Count + 1}");
                spot.position = new Vector3(at.X, 0f, at.Z);
                PropMesh.Place("Dais", spot, StageKit.StormDais(), Vector3.zero, Quaternion.identity, Vector3.one);
                GameObject lights = PropMesh.Place("Lights", spot, StageKit.StormDaisLights(), Vector3.zero, Quaternion.identity, Vector3.one);
                Set(spot.gameObject.AddComponent<StormPad>(), "lights", lights.GetComponent<Renderer>());
                pads.Add(spot);
            }
            // Cables run in the floor from the first dais, the middle one, out to the others.
            for (int i = 1; i < pads.Count; i++)
            {
                Vector3 way = pads[i].position - pads[0].position;
                Transform cable = Child(fight.Things, $"Cable_{i}");
                cable.SetPositionAndRotation(pads[0].position + way * 0.5f, Quaternion.LookRotation(way));
                PropMesh.Place("Line", cable, StageKit.StormCable(way.magnitude - 2f * StageKit.DaisReach), Vector3.zero, Quaternion.identity, Vector3.one);
            }
            StormCaller boss = MakeBoss<StormCaller>(fight, "Guard_Boss", "StormCaller", CharacterRole.StormCaller, pads[0].position, 560, 130, new Color(0.35f, 0.75f, 1f));
            Set(boss, "pads", pads.ToArray());
            Theme(boss, "Caller", new Color(0.4f, 0.82f, 1f));
            return boss;
        }

        private static BossGuard Puppet(Arena fight)
        {
            var violet = new Color(0.9f, 0.3f, 0.9f);
            Puppeteer boss = MakeBoss<Puppeteer>(fight, "Guard_Boss", "Puppeteer", CharacterRole.Puppeteer, fight.North(5f), 560, 130, violet);
            Material bomb = AssetDatabase.LoadAssetAtPath<Material>($"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_Bomb.mat");

            // Made just as the real one is, so that nothing but the footprints tells them apart. They and the guns
            // are saved switched on, so that each wakes with its room; the boss puts them away.
            var copies = new PuppetCopy[5];
            for (int i = 0; i < copies.Length; i++)
            {
                PuppetCopy copy = MakeGuard<PuppetCopy>(fight, "Guard_Boss", $"Copy_{i + 1}", CharacterRole.Puppeteer, fight.North(5f), violet);
                SerializedObject so = new SerializedObject(copy);
                so.FindProperty("isBoss").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                Set(copy, "bombMaterial", bomb);
                copies[i] = copy;
            }

            var guns = new List<TurretHazard>();
            foreach (float side in new[] { -1f, 1f })
            {
                TurretHazard gun = fight.Geometry.Turret(new FloorPlan.Turret
                {
                    X = fight.Center.position.x + side * 6.3f, Z = fight.Center.position.z, Yaw = side < 0f ? 90f : 270f
                });
                guns.Add(gun);
            }

            Set(boss, "copies", copies);
            var magenta = new Color(0.95f, 0.22f, 0.9f);
            Theme(boss, "Puppeteer", magenta);
            foreach (PuppetCopy copy in copies) Theme(copy, "Puppeteer", magenta); // their bombs are the same as its own
            Set(boss, "guns", guns.ToArray());
            Set(boss, "mineMaterial", bomb);
            Set(boss, "printMaterial", ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_Footprint.mat", new Color(0.62f, 0.5f, 0.72f, 0.42f), transparent: true));
            Set(boss, "threadMaterial", ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_Thread.mat", new Color(2.6f, 0.55f, 2.4f, 1f), transparent: false)); // bright enough to bloom
            return boss;
        }

        private static readonly Color CrimsonWarning = new Color(1f, 0.2f, 0.34f), AzureWarning = new Color(0.22f, 0.5f, 1f);

        // Each boss marks the floor, and strikes it, in its own colour.
        private static void Theme(GuardBase guard, string name, Color colour)
        {
            Set(guard, "telegraphMaterial", ShadowStrikeAssetBuilder.CreateSightMaterial($"Mat_Warning_{name}.mat",
                new Color(colour.r, colour.g, colour.b, 0.45f), "Shadow Strike/Warning"));
        }

        // One of the two boss guard prefabs, with its script exchanged for the boss's, and a body and marker of its own.
        private static T MakeGuard<T>(Arena fight, string prefab, string name, CharacterRole role, Vector3 position, Color marker) where T : GuardBase
        {
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(PlanGeometry.Prefab(prefab), fight.Root.transform);
            PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            obj.name = name;
            obj.transform.SetPositionAndRotation(new Vector3(position.x, 0f, position.z), Quaternion.Euler(0f, 180f, 0f));
            GuardBase stock = obj.GetComponent<GuardBase>();
            T guard = obj.AddComponent<T>();
            CopySharedFields(stock, guard);
            Object.DestroyImmediate(stock);

            Transform visual = obj.transform.Find("VisualRoot");
            Object.DestroyImmediate(visual.Find("CharacterModel").gameObject);
            SerializedObject body = new SerializedObject(guard);
            body.FindProperty("animator").objectReferenceValue = ShadowStrikeAnimationBuilder.AttachCharacter(visual, role);
            body.ApplyModifiedPropertiesWithoutUndo();
            PlanGeometry.Primitive("KindMarker", PrimitiveType.Cube, visual,
                ShadowStrikeAssetBuilder.CreateUnlitMaterial($"Mat_BossMarker_{ColorUtility.ToHtmlStringRGB(marker)}.mat", marker, transparent: false),
                new Vector3(0f, CharacterLooks.TopOf(role) + 0.35f, 0f), Vector3.one * 0.24f, new Vector3(45f, 0f, 45f));
            foreach (Transform part in visual.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = obj.layer;
            return guard;
        }

        private static T MakeBoss<T>(Arena fight, string prefab, string name, CharacterRole role, Vector3 position, int health, int experience, Color marker)
            where T : BossGuard
        {
            T boss = MakeGuard<T>(fight, prefab, name, role, position, marker);
            SerializedObject so = new SerializedObject(boss);
            so.FindProperty("center").objectReferenceValue = fight.Center;
            so.FindProperty("health").intValue = health;
            so.FindProperty("experience").intValue = experience;
            so.ApplyModifiedPropertiesWithoutUndo();
            return boss;
        }

        private static void CopySharedFields(Object source, Object destination)
        {
            SerializedObject from = new SerializedObject(source), to = new SerializedObject(destination);
            SerializedProperty property = from.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                if (property.name != "m_Script" && to.FindProperty(property.propertyPath) != null) to.CopyFromSerializedProperty(property);
            }
            to.ApplyModifiedPropertiesWithoutUndo();
        }

        // ----------------------------------------------------------------------------------- helpers

        private static Transform Child(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        // Rooms hold lists of small classes, which SerializedObject makes long-winded, so their fields are
        // set directly before the prefab is saved.
        private static void Set(Object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (info == null) throw new System.MissingFieldException(target.GetType().Name, field);
            info.SetValue(target, value);
            EditorUtility.SetDirty(target);
        }
    }
}
