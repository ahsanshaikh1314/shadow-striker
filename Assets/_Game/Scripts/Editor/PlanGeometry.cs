using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Turns the pieces of a floor plan into objects, the same way for a campaign level and for an endless
    /// room. Endless rooms move, so their pieces are not marked static.
    /// </summary>
    internal sealed class PlanGeometry
    {
        // Sight, bullets and paths treat every wall as this tall, even one drawn low to see over.
        private const float BlockingHeight = LevelPlan.InteriorHeight;

        public readonly Transform Shell;  // floors, walls and crates
        public readonly Transform Things; // everything that does something
        public readonly bool Moves;
        public readonly Material SharedMat;
        public readonly Material GroundMat;
        public readonly Material GlassMat;

        private readonly Mesh _wallMesh;
        private readonly GameObject _staticLaser;
        private readonly GameObject _sweeper;
        private readonly GameObject _hidingSpot;
        private readonly GameObject _turret;
        private readonly int _obstacleLayer;
        private readonly int _glassLayer;

        public PlanGeometry(Transform shell, Transform things, bool moves)
        {
            Shell = shell;
            Things = things;
            Moves = moves;
            SharedMat = AssetDatabase.LoadAssetAtPath<Material>($"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_ShadowStrike_Shared.mat");
            GroundMat = StageKit.Ground("Mat_Ground", new Color(0.17f, 0.2f, 0.27f), new Color(0.22f, 0.24f, 0.29f), new Color(0.12f, 0.17f, 0.18f));
            GlassMat = StageKit.Glass();
            _wallMesh = PartMesh("Mesh_Wall");
            _staticLaser = Prefab("Laser_Static");
            _sweeper = Prefab("Laser_Oscillating");
            _hidingSpot = Prefab("HidingSpot");
            _turret = Prefab("Turret");
            _obstacleLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            _glassLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGlass);
        }

        public static Mesh PartMesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/{name}.asset");
        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/{name}.prefab");

        /// <summary>The path grid under the whole plan.</summary>
        public NavGrid Nav(LevelPlan plan)
        {
            plan.Bounds(out float minX, out float maxX, out float minZ, out float maxZ);
            GameObject nav = new GameObject("NavGrid", typeof(NavGrid));
            nav.transform.SetParent(Shell, false);
            SerializedObject so = new SerializedObject(nav.GetComponent<NavGrid>());
            so.FindProperty("width").floatValue = maxX - minX;
            so.FindProperty("length").floatValue = maxZ - minZ;
            so.FindProperty("origin").vector2Value = new Vector2(minX, minZ);
            so.ApplyModifiedPropertiesWithoutUndo();
            return nav.GetComponent<NavGrid>();
        }

        public void Floors(LevelPlan plan)
        {
            foreach (LevelPlan.Room room in plan.Rooms)
            {
                var size = new Vector3(room.X1 - room.X0, 0.5f, room.Z1 - room.Z0);
                Block("Floor", StageKit.FloorBlock(), GroundMat, 0, new Vector3((room.X0 + room.X1) * 0.5f, -0.25f, (room.Z0 + room.Z1) * 0.5f), size);
            }
        }

        /// <summary>
        /// A window standing in a wall's place. It stops at the face of whatever wall it meets, so that no two
        /// surfaces share a plane.
        /// </summary>
        public GameObject Pane(LevelPlan plan, LevelPlan.Wall wall)
        {
            bool across = wall.X1 - wall.X0 >= wall.Z1 - wall.Z0;
            float from = across ? wall.X0 : wall.Z0, to = across ? wall.X1 : wall.Z1, line = across ? (wall.Z0 + wall.Z1) * 0.5f : (wall.X0 + wall.X1) * 0.5f;
            bool Meets(float along)
            {
                float x = across ? along : line, z = across ? line : along;
                return plan.Walls.Exists(w => w != wall && x > w.X0 - 0.05f && x < w.X1 + 0.05f && z > w.Z0 - 0.05f && z < w.Z1 + 0.05f);
            }
            if (Meets(from)) from += LevelPlan.WallThickness;
            if (Meets(to)) to -= LevelPlan.WallThickness;
            float length = Mathf.Max(0.3f, to - from), middle = (from + to) * 0.5f;

            var root = new GameObject("Pane");
            root.transform.SetParent(Shell, false);
            root.transform.position = across ? new Vector3(middle, 0f, line) : new Vector3(line, 0f, middle);
            Quaternion turn = Quaternion.Euler(0f, across ? 0f : 90f, 0f);
            PropMesh.Place("Frame", root.transform, StageKit.GlassFrame(length, wall.Height), Vector3.zero, turn, Vector3.one, SharedMat);
            PropMesh.Place("Sheet", root.transform, StageKit.GlassSheet(length, wall.Height), Vector3.zero, turn, Vector3.one, GlassMat);
            return root;
        }

        public GameObject Wall(LevelPlan.Wall wall)
        {
            var size = new Vector3(wall.X1 - wall.X0, wall.Height, wall.Z1 - wall.Z0);
            StageKit.Skirt(Shell, new Vector3((wall.X0 + wall.X1) * 0.5f, 0f, (wall.Z0 + wall.Z1) * 0.5f), size);
            GameObject block = Block(wall.Glass ? "Window" : "Wall", wall.Glass ? _wallMesh : StageKit.WallOf(size), wall.Glass ? GlassMat : SharedMat, wall.Glass ? _glassLayer : _obstacleLayer,
                new Vector3((wall.X0 + wall.X1) * 0.5f, wall.Height * 0.5f, (wall.Z0 + wall.Z1) * 0.5f), size);
            if (Moves && wall.Height < BlockingHeight)
            {
                // Another room lies beyond, and nobody may look into it over a wall drawn low for the camera.
                BoxCollider box = block.GetComponent<BoxCollider>();
                float scale = BlockingHeight / wall.Height;
                box.size = new Vector3(1f, scale, 1f);
                box.center = new Vector3(0f, (scale - 1f) * 0.5f, 0f);
            }
            if (wall.Glass) block.GetComponent<MeshRenderer>().enabled = false; // the block only stops things; a Pane is seen
            return block;
        }

        /// <summary>Something to hide behind: crates, or in an arena a pillar.</summary>
        public GameObject Crate(LevelPlan.Box box, bool pillar = false)
        {
            var size = new Vector3(box.SizeX, 1.8f, box.SizeZ);
            StageKit.Skirt(Shell, new Vector3(box.X, 0f, box.Z), size);
            return Block("CoverObstacle", pillar ? StageKit.PillarOf(size) : StageKit.CrateOf(size), SharedMat, _obstacleLayer, new Vector3(box.X, 0.9f, box.Z), size);
        }

        /// <summary>A pillar at each end of a wall that meets no other, to finish the doorways. They only decorate.</summary>
        public void Pillars(LevelPlan plan)
        {
            const float Wide = LevelPlan.WallThickness + 0.12f;
            foreach (LevelPlan.Wall wall in plan.Walls)
            {
                if (wall.Glass) continue;
                bool across = wall.X1 - wall.X0 >= wall.Z1 - wall.Z0;
                foreach (bool far in new[] { false, true })
                {
                    float inset = LevelPlan.WallThickness * 0.5f;
                    float x = across ? (far ? wall.X1 : wall.X0) : (wall.X0 + wall.X1) * 0.5f, z = across ? (wall.Z0 + wall.Z1) * 0.5f : (far ? wall.Z1 : wall.Z0);
                    bool meets = plan.Walls.Exists(w => w != wall && x > w.X0 - 0.05f && x < w.X1 + 0.05f && z > w.Z0 - 0.05f && z < w.Z1 + 0.05f);
                    // The gate's own posts stand at the way out.
                    if (meets || (plan.IsEndless && Mathf.Abs(z - plan.Length) < 0.5f && Mathf.Abs(x - plan.Out) < LevelPlan.PassageWidth)) continue;
                    if (across) x += far ? -inset : inset; else z += far ? -inset : inset;
                    var size = new Vector3(Wide, wall.Height + 0.12f, Wide);
                    PropMesh.Place("Pillar", Shell, StageKit.PillarOf(size), new Vector3(x, size.y * 0.5f, z), Quaternion.identity, size, SharedMat);
                }
            }
        }

        /// <summary>A plain box that blocks nothing unless given a blocking layer.</summary>
        public GameObject Solid(string name, Material material, Vector3 position, Vector3 scale) =>
            Block(name, _wallMesh, material, _obstacleLayer, position, scale);

        public GameObject Block(string name, Mesh mesh, Material material, int layer, Vector3 position, Vector3 scale)
        {
            GameObject block = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            block.transform.SetParent(Shell, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            block.layer = layer;
            block.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = block.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (!Moves) GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return block;
        }

        /// <summary>
        /// Banners on the long walls that face the camera and rubble at the foot of others. They only decorate:
        /// both keep within a hand's breadth or two of the wall.
        /// </summary>
        public void Wear(LevelPlan plan)
        {
            const float Apart = 3.4f, Half = LevelPlan.WallThickness * 0.5f;
            int count = 0;
            foreach (LevelPlan.Wall wall in plan.Walls)
            {
                float wide = wall.X1 - wall.X0, deep = wall.Z1 - wall.Z0;
                if (wall.Glass || wall.GlassSlot != null) continue;
                bool across = wide >= deep;
                float middle = (wall.X0 + wall.X1) * 0.5f, line = (wall.Z0 + wall.Z1) * 0.5f;
                if (across && wall.Height >= LevelPlan.InteriorHeight && wide > 2.6f && plan.RoomAt(middle, line - 0.6f) != null)
                {
                    int banners = Mathf.Max(1, Mathf.FloorToInt((wide - 0.8f) / Apart));
                    for (int i = 0; i < banners; i++)
                    {
                        float x = middle + (i - (banners - 1) * 0.5f) * Apart;
                        if (plan.IsEndless && Mathf.Abs(line - plan.Length) < 0.5f && Mathf.Abs(x - plan.Out) < 3.1f) continue; // the gate and its lanterns
                        PropMesh.Place("Banner", Shell, StageKit.Banner(), new Vector3(x, wall.Height - 0.14f, line - Half - 0.045f), Quaternion.identity, Vector3.one, SharedMat);
                    }
                }

                // One heap to a wall, somewhere along it, on a side with floor.
                float length = across ? wide : deep;
                if (length < 2.8f) continue;
                count++;
                float along = (Mathf.Repeat(count * 0.618f, 1f) - 0.5f) * (length - 1.6f);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 at = across ? new Vector3(middle + along, 0f, line + side * (Half + 0.16f)) : new Vector3(middle + side * (Half + 0.16f), 0f, line + along);
                    if (plan.RoomAt(at.x, at.z) == null || plan.Doors.Exists(d => (new Vector2(at.x, at.z) - DoorSpot(plan, d)).magnitude < 1.8f)) continue;
                    PropMesh.Place("Rubble", Shell, StageKit.Rubble(count % 3), at, Quaternion.Euler(0f, across ? 0f : 90f, 0f), Vector3.one, SharedMat);
                    break;
                }
            }
        }

        // Where along the wall between two rooms their door is.
        private static Vector2 DoorSpot(LevelPlan plan, LevelPlan.Door door)
        {
            LevelPlan.Room a = plan.FindRoom(door.A), b = plan.FindRoom(door.B);
            if (Mathf.Approximately(a.Z1, b.Z0)) return new Vector2(door.At, a.Z1);
            if (Mathf.Approximately(b.Z1, a.Z0)) return new Vector2(door.At, b.Z1);
            return new Vector2(Mathf.Approximately(a.X1, b.X0) ? a.X1 : b.X1, door.At);
        }

        public GameObject Vent(LevelPlan.Item spot) => Place(_hidingSpot, new Vector3(spot.X, 0f, spot.Z), Quaternion.identity);

        // A beam runs across the way; the prefab is 3.6 m long along its own z.
        public GameObject Beam(LevelPlan.Laser laser)
        {
            GameObject beam = Place(laser.Sweeps ? _sweeper : _staticLaser, new Vector3(laser.X, 0f, laser.Z), Quaternion.Euler(0f, 90f, 0f));
            beam.transform.localScale = new Vector3(1f, 1f, laser.Length / 3.6f);
            if (laser.Sweeps)
            {
                SerializedObject so = new SerializedObject(beam.GetComponent<LaserHazard>());
                so.FindProperty("oscillationOffset").vector3Value = new Vector3(0.95f, 0f, 0f);
                so.FindProperty("oscillationPeriod").floatValue = laser.Period;
                so.FindProperty("phaseOffsetSeconds").floatValue = laser.Phase;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return beam;
        }

        public TurretHazard Turret(LevelPlan.Turret turret) =>
            Place(_turret, new Vector3(turret.X, 0f, turret.Z), Quaternion.Euler(0f, turret.Yaw, 0f)).GetComponent<TurretHazard>();

        /// <summary>Every turret that is always there, wired to its floor plate if it has one.</summary>
        public void Turrets(LevelPlan plan)
        {
            var byId = new Dictionary<string, List<TurretHazard>>();
            foreach (LevelPlan.Turret turret in plan.Turrets)
            {
                TurretHazard built = Turret(turret);
                if (turret.Id == null) continue;
                if (!byId.TryGetValue(turret.Id, out List<TurretHazard> list)) byId[turret.Id] = list = new List<TurretHazard>();
                list.Add(built);
            }

            foreach (LevelPlan.Item item in plan.Switches)
            {
                if (byId.TryGetValue(item.Colour, out List<TurretHazard> wired))
                {
                    ShadowStrikeAssetBuilder.CreateSwitch(Things, new Vector3(item.X, 0f, item.Z), wired);
                }
            }
        }

        public GameObject Pool(LevelPlan.Area area)
        {
            Material slime = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_PoisonPool.mat", new Color(0.36f, 0.78f, 0.16f, 0.62f), transparent: true);
            Material bubble = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Poison.mat", new Color(0.55f, 1.5f, 0.4f, 1f), transparent: false);
            GameObject root = new GameObject("PoisonPool");
            root.transform.SetParent(Things, false);
            root.transform.position = new Vector3(area.X, 0f, area.Z);
            Primitive("Slime", PrimitiveType.Cylinder, root.transform, slime, new Vector3(0f, 0.03f, 0f), new Vector3(area.SizeX, 0.01f, area.SizeZ));
            Primitive("Deep", PrimitiveType.Cylinder, root.transform, slime, new Vector3(0f, 0.045f, 0f), new Vector3(area.SizeX * 0.68f, 0.01f, area.SizeZ * 0.68f));

            PropMesh.Place("Rim", root.transform, StageKit.Rim(), Vector3.zero, Quaternion.identity, new Vector3(area.SizeX, 1f, area.SizeZ), SharedMat);

            var bubbles = new List<Transform>();
            Vector2[] at = { new Vector2(-0.22f, 0.12f), new Vector2(0.2f, 0.2f), new Vector2(0.06f, -0.24f), new Vector2(-0.12f, -0.1f) };
            foreach (Vector2 p in at)
            {
                bubbles.Add(Primitive("Bubble", PrimitiveType.Sphere, root.transform, bubble,
                    new Vector3(p.x * area.SizeX, 0.05f, p.y * area.SizeZ), Vector3.one * 0.2f).transform);
            }

            SerializedObject so = new SerializedObject(root.AddComponent<PoisonPool>());
            so.FindProperty("size").vector2Value = new Vector2(area.SizeX, area.SizeZ);
            Fill(so.FindProperty("bubbles"), bubbles);
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        public GameObject Plate(LevelPlan.Area area)
        {
            const float BoltHeight = 6f;
            Material glow = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_ThunderPlate.mat", new Color(0.4f, 0.6f, 1f, 0.4f), transparent: true);
            Material flash = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_ThunderBolt.mat", new Color(0.88f, 0.95f, 1f, 1f), transparent: false);
            GameObject root = new GameObject("ThunderPlate");
            root.transform.SetParent(Things, false);
            root.transform.position = new Vector3(area.X, 0f, area.Z);
            GameObject plate = Primitive("Glow", PrimitiveType.Cube, root.transform, glow, new Vector3(0f, 0.03f, 0f), new Vector3(area.SizeX - 0.03f, 0.04f, area.SizeZ - 0.03f));
            GameObject bolt = Primitive("Bolt", PrimitiveType.Cube, root.transform, flash, new Vector3(0f, BoltHeight * 0.5f, 0f), new Vector3(0.3f, BoltHeight, 0.3f));
            bolt.SetActive(false);
            PropMesh.Place("Border", root.transform, StageKit.Border(), Vector3.zero, Quaternion.identity, new Vector3(area.SizeX, 1f, area.SizeZ), SharedMat);

            SerializedObject so = new SerializedObject(root.AddComponent<ThunderPlate>());
            so.FindProperty("size").vector2Value = new Vector2(area.SizeX, area.SizeZ);
            so.FindProperty("period").floatValue = area.Period;
            so.FindProperty("phase").floatValue = area.Phase;
            so.FindProperty("glow").objectReferenceValue = plate.GetComponent<Renderer>();
            so.FindProperty("bolt").objectReferenceValue = bolt.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private GameObject Place(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Things);
            placed.transform.SetPositionAndRotation(position, rotation);
            return placed;
        }

        /// <summary>A simple shape that only decorates.</summary>
        public static GameObject Primitive(string name, PrimitiveType type, Transform parent, Material material, Vector3 localPosition, Vector3 localScale, Vector3 euler = default)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = localScale;
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }

        public static void Fill<T>(SerializedProperty list, IReadOnlyList<T> items) where T : Object
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
