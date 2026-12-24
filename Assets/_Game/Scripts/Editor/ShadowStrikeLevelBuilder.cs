using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Builds MainMenu and the campaign levels from the floor plans in LevelPlans,
    /// and registers all scenes in EditorBuildSettings.
    /// </summary>
    public static class ShadowStrikeLevelBuilder
    {
        private const string ScenesRoot = "Assets/_Game/Scenes";

        private class LevelContext
        {
            public Transform EnvironmentRoot;
            public Transform GameplayRoot;
            public Material SharedMat;
            public Mesh FloorMesh;
            public Mesh WallMesh;
            public Mesh CrateMesh;
            public GameObject SentinelPrefab;
            public GameObject GunnerPrefab;
            public GameObject HunterPrefab;
            public GameObject BossSentinelPrefab;
            public GameObject BossPrefab;
            public GameObject StaticLaserPrefab;
            public GameObject OscillatingLaserPrefab;
            public GameObject HidingSpotPrefab;
            public GameObject SniperPrefab;
            public GameObject LookoutPrefab;
            public GameObject NinjaPrefab;
            public GameObject BomberPrefab;
            public GameObject SpitterPrefab;
            public GameObject TurretPrefab;
            public int ObstacleLayer;
            public int GlassLayer;
            public Material GlassMat;
        }

        [MenuItem("Shadow Strike/3. Build MainMenu & Levels", false, 22)]
        public static void BuildAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            LevelRegistry registry = ShadowStrikeAssetBuilder.CreateOrUpdateLevelRegistry();

            var buildScenes = new List<EditorBuildSettingsScene>();

            string menuPath = $"{ScenesRoot}/MainMenu.unity";
            BuildMainMenuScene(menuPath, registry);
            buildScenes.Add(new EditorBuildSettingsScene(menuPath, true));

            foreach (LevelPlan plan in LevelPlans.Load())
            {
                string levelPath = $"{ScenesRoot}/Level_{plan.Number:D2}.unity";
                BuildLevelScene(plan, levelPath, registry);
                buildScenes.Add(new EditorBuildSettingsScene(levelPath, true));
            }

            // Keep endless mode in the build if its scene has already been generated.
            string endlessPath = ShadowStrikeEndlessBuilder.EndlessScenePath;
            if (System.IO.File.Exists(endlessPath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(endlessPath, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Built MainMenu + the campaign levels and updated EditorBuildSettings.");
        }

        /// <summary>Adds the gameplay music and sound effects to a scene's GameManager.</summary>
        public static void WireGameAudio(GameObject gmObj)
        {
            AudioSource sfx = gmObj.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            SerializedObject audioSo = new SerializedObject(gmObj.GetComponent<AudioManager>());
            audioSo.FindProperty("sfxSource").objectReferenceValue = sfx;

            AudioSource music = gmObj.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.volume = 0.35f;
            audioSo.FindProperty("musicSource").objectReferenceValue = music;
            audioSo.FindProperty("musicLoop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"{ShadowStrikeAudioBuilder.AudioRoot}/sneaky-fight.mp3");
            audioSo.FindProperty("killClip").objectReferenceValue = ShadowStrikeAudioBuilder.Kill();
            audioSo.FindProperty("hitClip").objectReferenceValue = ShadowStrikeAudioBuilder.Hit();
            audioSo.FindProperty("winClip").objectReferenceValue = ShadowStrikeAudioBuilder.Win();
            audioSo.FindProperty("failClip").objectReferenceValue = ShadowStrikeAudioBuilder.Fail();
            audioSo.FindProperty("spottedClip").objectReferenceValue = ShadowStrikeAudioBuilder.Spotted();
            audioSo.FindProperty("healClip").objectReferenceValue = ShadowStrikeAudioBuilder.Heal();
            audioSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMainMenuScene(string scenePath, LevelRegistry registry)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            Camera cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);

            CreateEventSystem();

            GameObject menuAudioObj = new GameObject("MenuAudio", typeof(AudioSource), typeof(AudioManager));
            AudioSource menuMusic = menuAudioObj.GetComponent<AudioSource>();
            menuMusic.playOnAwake = false;
            menuMusic.volume = 0.35f;

            SerializedObject menuAudioSo = new SerializedObject(menuAudioObj.GetComponent<AudioManager>());
            menuAudioSo.FindProperty("musicSource").objectReferenceValue = menuMusic;
            menuAudioSo.FindProperty("musicLoop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"{ShadowStrikeAudioBuilder.AudioRoot}/path-of-the-black-wind-ancient.mp3");
            menuAudioSo.ApplyModifiedPropertiesWithoutUndo();

            ShadowStrikeUIBuilder.BuildMainMenu(registry);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/{name}.prefab");

        private static void BuildLevelScene(LevelPlan plan, string scenePath, LevelRegistry registry)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelContext ctx = new LevelContext
            {
                EnvironmentRoot = new GameObject("Environment").transform,
                GameplayRoot = new GameObject("Gameplay").transform,
                SharedMat = AssetDatabase.LoadAssetAtPath<Material>($"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_ShadowStrike_Shared.mat"),
                FloorMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Floor.asset"),
                WallMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Wall.asset"),
                CrateMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Crate.asset"),
                SentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Sentinel.prefab"),
                GunnerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Gunner.prefab"),
                HunterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Hunter.prefab"),
                BossSentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Boss_Sentinel.prefab"),
                BossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Boss.prefab"),
                StaticLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Static.prefab"),
                OscillatingLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Oscillating.prefab"),
                HidingSpotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/HidingSpot.prefab"),
                ObstacleLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle),
                SniperPrefab = Prefab("Guard_Sniper"),
                LookoutPrefab = Prefab("Guard_Lookout"),
                NinjaPrefab = Prefab("Guard_Ninja"),
                BomberPrefab = Prefab("Guard_Bomber"),
                SpitterPrefab = Prefab("Guard_Spitter"),
                TurretPrefab = Prefab("Turret"),
                GlassLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGlass),
                GlassMat = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Glass.mat", new Color(0.55f, 0.85f, 1f, 0.28f), transparent: true)
            };

            // Lighting (no real-time shadows per Section 9)
            GameObject lightObj = new GameObject("Directional Light", typeof(Light), typeof(UniversalAdditionalLightData));
            Light dirLight = lightObj.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.6f;
            dirLight.color = new Color(1f, 0.97f, 0.92f, 1f);
            dirLight.shadows = LightShadows.None;
            lightObj.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            // GameManager + AudioManager
            GameObject gmObj = new GameObject("GameManager", typeof(GameManager), typeof(AudioManager));
            GameManager gm = gmObj.GetComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("currentLevelNumber").intValue = plan.Number;
            gmSo.FindProperty("totalLevels").intValue = LevelProgress.LevelCount;
            // Opening a new scene unloads unused assets, so the reference passed in may be dead by now.
            gmSo.FindProperty("levelRegistry").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<LevelRegistry>($"{ShadowStrikeAssetBuilder.DataRoot}/LevelRegistry.asset");
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            WireGameAudio(gmObj);

            // HUD + EventSystem
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/GameHUD.prefab");
            GameObject hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            VirtualJoystick joystick = hudObj.GetComponentInChildren<VirtualJoystick>(true);
            CreateEventSystem();

            // Spawn Player
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Player.prefab");
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.transform.position = new Vector3(plan.SpawnX, 0f, plan.SpawnZ);
            SerializedObject playerSo = new SerializedObject(playerObj.GetComponent<PlayerController>());
            playerSo.FindProperty("joystick").objectReferenceValue = joystick;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            // Main Camera (angle and distance: CameraConfig)
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(TopDownCameraFollow));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            cam.fieldOfView = CameraConfig.FieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
            TopDownCameraFollow camFollow = camObj.GetComponent<TopDownCameraFollow>();
            SerializedObject camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camFollow.SnapToTarget();

            PopulateLevelLayout(plan, ctx);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void PopulateLevelLayout(LevelPlan plan, LevelContext ctx)
        {
            foreach (string problem in LevelValidator.Check(plan))
            {
                Debug.LogError($"[Shadow Strike] Level {plan.Number}: {problem}");
            }

            BuildGeometry(plan, ctx);

            foreach (LevelPlan.Box box in plan.Boxes)
            {
                AddCrate(ctx, new Vector3(box.X, 0.9f, box.Z), new Vector3(box.SizeX, 1.8f, box.SizeZ));
            }
            foreach (LevelPlan.Guard guard in plan.Guards)
            {
                SpawnPlannedGuard(guard, plan, ctx);
            }
            foreach (LevelPlan.Laser laser in plan.Lasers)
            {
                Vector3 at = new Vector3(laser.X, 0f, laser.Z);
                GameObject beam = laser.Sweeps
                    ? SpawnSweeper(ctx, at, laser.Length, 0.95f, laser.Period, laser.Phase)
                    : SpawnLaser(ctx.StaticLaserPrefab, ctx, at, laser.Length);
                if (plan.Number >= 9) beam.GetComponent<LaserHazard>().SetAlarm(true);
            }
            SpawnTurrets(plan, ctx);
            foreach (LevelPlan.Item spot in plan.HidingSpots)
            {
                SpawnHidingSpot(ctx, new Vector3(spot.X, 0f, spot.Z));
            }
            foreach (LevelPlan.Item key in plan.Keys)
            {
                SpawnKey(ctx, key);
            }
            for (int i = 0; i < plan.Coins.Count; i++)
            {
                SpawnCoin(ctx, plan.Coins[i], i);
            }
        }

        private static void SpawnTurrets(LevelPlan plan, LevelContext ctx)
        {
            var byId = new Dictionary<string, List<TurretHazard>>();
            foreach (LevelPlan.Turret turret in plan.Turrets)
            {
                GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(ctx.TurretPrefab, ctx.GameplayRoot);
                obj.transform.SetPositionAndRotation(new Vector3(turret.X, 0f, turret.Z), Quaternion.Euler(0f, turret.Yaw, 0f));
                if (turret.Id == null) continue;
                if (!byId.TryGetValue(turret.Id, out List<TurretHazard> list)) byId[turret.Id] = list = new List<TurretHazard>();
                list.Add(obj.GetComponent<TurretHazard>());
            }

            foreach (LevelPlan.Item item in plan.Switches)
            {
                if (byId.TryGetValue(item.Colour, out List<TurretHazard> wired))
                {
                    ShadowStrikeAssetBuilder.CreateSwitch(ctx.GameplayRoot, new Vector3(item.X, 0f, item.Z), wired);
                }
            }
        }

        private static void BuildGeometry(LevelPlan plan, LevelContext ctx)
        {
            plan.Bounds(out float minX, out float maxX, out float minZ, out float maxZ);
            GameObject nav = new GameObject("NavGrid", typeof(NavGrid));
            nav.transform.SetParent(ctx.EnvironmentRoot, false);
            SerializedObject navSo = new SerializedObject(nav.GetComponent<NavGrid>());
            navSo.FindProperty("width").floatValue = maxX - minX;
            navSo.FindProperty("length").floatValue = maxZ - minZ;
            navSo.FindProperty("origin").vector2Value = new Vector2(minX, minZ);
            navSo.ApplyModifiedPropertiesWithoutUndo();

            foreach (LevelPlan.Room room in plan.Rooms)
            {
                AddBlock(ctx, "Floor", ctx.FloorMesh, ctx.SharedMat, 0,
                    new Vector3((room.X0 + room.X1) * 0.5f, -0.25f, (room.Z0 + room.Z1) * 0.5f),
                    new Vector3(room.X1 - room.X0, 0.5f, room.Z1 - room.Z0));
            }

            foreach (LevelPlan.Wall wall in plan.Walls)
            {
                Vector3 position = new Vector3((wall.X0 + wall.X1) * 0.5f, wall.Height * 0.5f, (wall.Z0 + wall.Z1) * 0.5f);
                Vector3 size = new Vector3(wall.X1 - wall.X0, wall.Height, wall.Z1 - wall.Z0);
                if (wall.Glass)
                {
                    AddBlock(ctx, "Window", ctx.WallMesh, ctx.GlassMat, ctx.GlassLayer, position, size);
                }
                else
                {
                    AddWall(ctx, "Wall", position, size);
                }
            }

            foreach (LevelPlan.LockedDoorway doorway in plan.LockedDoors)
            {
                GameObject door = AddBlock(ctx, "LockedDoor", ctx.WallMesh, KeyMaterial(doorway.Colour), ctx.ObstacleLayer,
                    new Vector3((doorway.X0 + doorway.X1) * 0.5f, LevelPlan.InteriorHeight * 0.5f, (doorway.Z0 + doorway.Z1) * 0.5f),
                    new Vector3(doorway.X1 - doorway.X0, LevelPlan.InteriorHeight, doorway.Z1 - doorway.Z0));
                // It opens at runtime, so it must not be baked into a static batch.
                GameObjectUtility.SetStaticEditorFlags(door, 0);
                SetString(door.AddComponent<LockedDoor>(), "colour", doorway.Colour);
            }
        }

        private static GameObject AddBlock(LevelContext ctx, string name, Mesh mesh, Material material, int layer, Vector3 position, Vector3 scale)
        {
            GameObject block = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            block.transform.SetParent(ctx.EnvironmentRoot, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            block.layer = layer;
            block.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = block.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return block;
        }

        private static Material KeyMaterial(string colour)
        {
            Color tint = colour == "blue" ? new Color(0.2f, 0.5f, 1f, 1f) : new Color(0.9f, 0.18f, 0.22f, 1f);
            return ShadowStrikeAssetBuilder.CreateUnlitMaterial($"Mat_Key_{colour}.mat", tint, transparent: false);
        }

        // A small spinning shape made of primitives, under a pickup component that stays active.
        private static GameObject SpawnPickup(LevelContext ctx, string name, LevelPlan.Item item, out GameObject visual)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(ctx.GameplayRoot, false);
            root.transform.position = new Vector3(item.X, 0f, item.Z);
            visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            return root;
        }

        private static void AddPart(GameObject parent, PrimitiveType type, Material material, Vector3 position, Vector3 euler, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            MeshRenderer mr = part.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void SpawnKey(LevelContext ctx, LevelPlan.Item item)
        {
            GameObject root = SpawnPickup(ctx, $"Key_{item.Colour}", item, out GameObject visual);
            Material material = KeyMaterial(item.Colour);
            AddPart(visual, PrimitiveType.Cylinder, material, new Vector3(-0.25f, 0f, 0f), Vector3.zero, new Vector3(0.4f, 0.06f, 0.4f));
            AddPart(visual, PrimitiveType.Cube, material, new Vector3(0.15f, 0f, 0f), Vector3.zero, new Vector3(0.55f, 0.12f, 0.12f));
            AddPart(visual, PrimitiveType.Cube, material, new Vector3(0.36f, 0f, -0.14f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.18f));
            KeyPickup pickup = root.AddComponent<KeyPickup>();
            SetString(pickup, "colour", item.Colour);
            SetObject(pickup, "visual", visual);
        }

        private static void SpawnCoin(LevelContext ctx, LevelPlan.Item item, int index)
        {
            GameObject root = SpawnPickup(ctx, $"Coin_{index + 1}", item, out GameObject visual);
            Material material = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Coin.mat", new Color(1f, 0.8f, 0.2f, 1f), transparent: false);
            AddPart(visual, PrimitiveType.Cylinder, material, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.45f, 0.04f, 0.45f));
            CoinPickup pickup = root.AddComponent<CoinPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("index").intValue = index;
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("popup").objectReferenceValue = CreateCoinPopup(root.transform);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMPro.TextMeshPro CreateCoinPopup(Transform parent)
        {
            var obj = new GameObject("Popup", typeof(TMPro.TextMeshPro));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<TMPro.TextMeshPro>();
            text.font = ShadowStrikeAssetBuilder.GetOrCreateTmpFont();
            text.fontSize = 7f;
            text.fontStyle = TMPro.FontStyles.Bold;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.82f, 0.2f, 1f);
            text.rectTransform.sizeDelta = new Vector2(2.5f, 1f);
            obj.SetActive(false);
            return text;
        }

        private static void SetString(Object target, string property, string value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(property).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(Object target, string property, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SpawnPlannedGuard(LevelPlan.Guard guard, LevelPlan plan, LevelContext ctx)
        {
            GameObject prefab = guard.Kind == LevelPlan.GuardKind.Sniper ? ctx.SniperPrefab
                : guard.Kind == LevelPlan.GuardKind.Lookout ? ctx.LookoutPrefab
                : guard.Kind == LevelPlan.GuardKind.Ninja ? ctx.NinjaPrefab
                : guard.Kind == LevelPlan.GuardKind.Bomber ? ctx.BomberPrefab
                : guard.Kind == LevelPlan.GuardKind.Spitter ? ctx.SpitterPrefab
                : guard.Kind == LevelPlan.GuardKind.Gunner ? ctx.GunnerPrefab
                : guard.Kind == LevelPlan.GuardKind.Hunter ? ctx.HunterPrefab
                : guard.Kind == LevelPlan.GuardKind.SentinelBoss ? ctx.BossSentinelPrefab
                : guard.Kind == LevelPlan.GuardKind.GunnerBoss ? ctx.BossPrefab
                : ctx.SentinelPrefab;
            Vector3 position = new Vector3(guard.X, 0f, guard.Z);

            GameObject guardObj;
            if (guard.Waypoints.Count > 0)
            {
                var points = new Vector3[guard.Waypoints.Count];
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = new Vector3(guard.Waypoints[i][0], 0f, guard.Waypoints[i][1]);
                }
                guardObj = SpawnGuard(prefab, ctx, position, guard.Yaw, points);
            }
            else
            {
                float[] headings = guard.Kind == LevelPlan.GuardKind.Sniper && guard.Headings.Count == 0
                    ? new[] { -LevelPlan.SniperSweep, LevelPlan.SniperSweep }
                    : guard.Headings.ToArray();
                guardObj = SpawnLookout(prefab, ctx, position, guard.Yaw, headings);
            }

            // Bosses toughen as the campaign goes on; armoured guards take two strikes.
            int hits = !guard.IsBoss ? guard.Hits : plan.Number >= 10 ? 3 : plan.Number >= 5 ? 2 : 1;
            ShadowStrikeAssetBuilder.SetToughness(guardObj, hits, !guard.IsBoss);

            ConfineBossToRoom(guardObj, plan.Vault);
        }

        // A boss that moves never leaves the vault.
        private static void ConfineBossToRoom(GameObject guardObj, LevelPlan.Room vault)
        {
            GuardBase boss = guardObj.GetComponent<GuardBase>();
            if (boss == null || !boss.IsBoss)
            {
                return;
            }

            SerializedObject so = new SerializedObject(boss);
            so.FindProperty("confineToRoom").boolValue = true;
            so.FindProperty("roomMinX").floatValue = vault.X0 + 0.7f;
            so.FindProperty("roomMaxX").floatValue = vault.X1 - 0.7f;
            so.FindProperty("roomMinZ").floatValue = vault.Z0 + 0.7f;
            so.FindProperty("roomMaxZ").floatValue = vault.Z1 - 0.7f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddWall(LevelContext ctx, string name, Vector3 pos, Vector3 scale)
        {
            AddBlock(ctx, name, ctx.WallMesh, ctx.SharedMat, ctx.ObstacleLayer, pos, scale);
        }

        private static void AddCrate(LevelContext ctx, Vector3 pos, Vector3 scale)
        {
            AddBlock(ctx, "CoverObstacle", ctx.CrateMesh, ctx.SharedMat, ctx.ObstacleLayer, pos, scale);
        }

        /// <summary>A stationary guard that cycles through yaw offsets from its spawn heading.</summary>
        private static GameObject SpawnLookout(GameObject prefab, LevelContext ctx, Vector3 position, float yawDegrees, params float[] headings)
        {
            GameObject guardObj = SpawnGuard(prefab, ctx, position, yawDegrees);
            SerializedObject so = new SerializedObject(guardObj.GetComponent<GuardBase>());
            SerializedProperty prop = so.FindProperty("lookHeadings");
            prop.arraySize = headings.Length;
            for (int i = 0; i < headings.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).floatValue = headings[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return guardObj;
        }

        private static GameObject SpawnGuard(GameObject prefab, LevelContext ctx, Vector3 position, float yawDegrees, params Vector3[] waypointPositions)
        {
            GameObject guardObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ctx.GameplayRoot);
            guardObj.transform.position = position;
            guardObj.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            if (waypointPositions != null && waypointPositions.Length > 0)
            {
                GameObject wpContainer = new GameObject($"{guardObj.name}_Waypoints");
                wpContainer.transform.SetParent(ctx.GameplayRoot, false);
                for (int i = 0; i < waypointPositions.Length; i++)
                {
                    GameObject wp = new GameObject($"WP_{i + 1}");
                    wp.transform.SetParent(wpContainer.transform, false);
                    wp.transform.position = waypointPositions[i];
                }

                GuardBase guard = guardObj.GetComponent<GuardBase>();
                SerializedObject so = new SerializedObject(guard);
                so.FindProperty("waypointContainer").objectReferenceValue = wpContainer.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return guardObj;
        }

        // The beam runs across the corridor; the prefab is 3.6 m long along its local Z.
        private static GameObject SpawnLaser(GameObject prefab, LevelContext ctx, Vector3 position, float length)
        {
            GameObject laserObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ctx.GameplayRoot);
            laserObj.transform.position = position;
            laserObj.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            laserObj.transform.localScale = new Vector3(1f, 1f, length / 3.6f);
            return laserObj;
        }

        private static GameObject SpawnSweeper(LevelContext ctx, Vector3 position, float length, float amplitude, float period, float phase)
        {
            GameObject laserObj = SpawnLaser(ctx.OscillatingLaserPrefab, ctx, position, length);
            SerializedObject so = new SerializedObject(laserObj.GetComponent<LaserHazard>());
            so.FindProperty("oscillationOffset").vector3Value = new Vector3(amplitude, 0f, 0f);
            so.FindProperty("oscillationPeriod").floatValue = period;
            so.FindProperty("phaseOffsetSeconds").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
            return laserObj;
        }

        private static void SpawnHidingSpot(LevelContext ctx, Vector3 position)
        {
            GameObject spotObj = (GameObject)PrefabUtility.InstantiatePrefab(ctx.HidingSpotPrefab, ctx.GameplayRoot);
            spotObj.transform.position = position;
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<EventSystem>().sendNavigationEvents = false;
            InputSystemUIInputModule uiModule = es.GetComponent<InputSystemUIInputModule>();

            const string actionsPath = "Assets/InputSystem_Actions.inputactions";
            InputActionAsset actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(actionsPath);
            if (actionsAsset != null)
            {
                uiModule.actionsAsset = actionsAsset;
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(actionsPath);
                uiModule.point = FindActionRef(subAssets, "UI/Point");
                uiModule.leftClick = FindActionRef(subAssets, "UI/Click");
                uiModule.rightClick = FindActionRef(subAssets, "UI/RightClick");
                uiModule.middleClick = FindActionRef(subAssets, "UI/MiddleClick");
                uiModule.scrollWheel = FindActionRef(subAssets, "UI/ScrollWheel");
                uiModule.move = FindActionRef(subAssets, "UI/Navigate");
                uiModule.submit = FindActionRef(subAssets, "UI/Submit");
                uiModule.cancel = FindActionRef(subAssets, "UI/Cancel");
            }
            else
            {
                uiModule.AssignDefaultActions();
            }
        }

        private static InputActionReference FindActionRef(Object[] subAssets, string actionName)
        {
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is InputActionReference actionRef && actionRef.action != null)
                {
                    string fullName = actionRef.action.actionMap != null
                        ? $"{actionRef.action.actionMap.name}/{actionRef.action.name}"
                        : actionRef.action.name;
                    if (fullName == actionName)
                    {
                        return actionRef;
                    }
                }
            }
            return null;
        }
    }
}
