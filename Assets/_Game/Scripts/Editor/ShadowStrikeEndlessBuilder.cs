using System.Collections.Generic;
using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Generates endless mode's cards, settings, storm, HUD and scene. The rooms come from
    /// EndlessRoomBuilder.
    /// </summary>
    public static class ShadowStrikeEndlessBuilder
    {
        private const string EndlessDataRoot = "Assets/_Game/Data/Endless";
        private const string EndlessPrefabsRoot = "Assets/_Game/Prefabs/Endless";
        public const string EndlessScenePath = "Assets/_Game/Scenes/EndlessMode.unity";

        private class BuilderAssets
        {
            public Material StormCloudMat;
            public Material StormEdgeMat;
            public Material RainMat;
        }

        [MenuItem("Shadow Strike/Endless/Build Endless Mode Assets & Scene", false, 30)]
        public static void BuildAllEndless()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            EnsureDirectories();

            BuilderAssets assets = LoadBuilderAssets();

            List<EndlessBuffDefinition> buffs = CreateAllBuffs();
            List<EndlessChunkDefinition> rooms = EndlessRoomBuilder.BuildAll(EndlessDataRoot, EndlessPrefabsRoot);
            RemoveStaleRooms(rooms);
            CreateStormWallPrefab(assets);

            CreateOrUpdateModeConfig(buffs, rooms, EndlessRoomBuilder.BuildLooks());
            BuildEndlessScene();
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Endless Mode assets, prefabs, and EndlessMode.unity generated successfully.");
        }

        private static void EnsureDirectories()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder("Assets/_Game/Data");
            EnsureFolder(EndlessDataRoot);
            EnsureFolder("Assets/_Game/Prefabs");
            EnsureFolder(EndlessPrefabsRoot);
            EnsureFolder("Assets/_Game/Scenes");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }

        // Rooms that are no longer in EndlessRooms, such as the corridors of the first version.
        private static void RemoveStaleRooms(List<EndlessChunkDefinition> rooms)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EndlessChunkDefinition", new[] { EndlessDataRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!rooms.Exists(r => AssetDatabase.GetAssetPath(r) == path)) AssetDatabase.DeleteAsset(path);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EndlessPrefabsRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab.GetComponent<EndlessChunkInstance>() != null && !rooms.Exists(r => r.prefab.gameObject == prefab)) AssetDatabase.DeleteAsset(path);
            }
        }

        private static BuilderAssets LoadBuilderAssets()
        {
            return new BuilderAssets
            {
                StormCloudMat = CreateCloudMaterial(),
                RainMat = CreateUnlitMaterial("Mat_Endless_Rain.mat", new Color(0.65f, 0.75f, 0.95f, 0.45f), transparent: true),
                StormEdgeMat = CreateUnlitMaterial("Mat_Endless_StormEdge.mat", new Color(0.95f, 0.14f, 0.20f, 1f), transparent: false)
            };
        }

        private static Material CreateUnlitMaterial(string fileName, Color color, bool transparent) =>
            ShadowStrikeAssetBuilder.CreateUnlitMaterial(fileName, color, transparent);

        // Cloud seen from above: solid at the back, breaking into wisps toward the front edge (top of the
        // picture). It tiles sideways, so it can roll for ever.
        private static Material CreateCloudMaterial()
        {
            const int W = 256, H = 128;
            string path = $"{ShadowStrikeAssetBuilder.ArtRoot}/Tex_StormCloud.png";
            var picture = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / W, v = (float)y / (H - 1), noise = 0f, weight = 0f;
                    for (int octave = 0; octave < 4; octave++)
                    {
                        // Walking round a circle makes the noise meet itself at the edges.
                        float size = 1.3f * (1 << octave), angle = u * Mathf.PI * 2f, share = 1f / (1 << octave);
                        noise += share * Mathf.PerlinNoise(10f + octave * 7f + Mathf.Cos(angle) * size, 20f + Mathf.Sin(angle) * size + v * size * 1.6f);
                        weight += share;
                    }
                    noise /= weight;
                    // Solid within about a metre and a half of the edge, ragged before that.
                    float alpha = Mathf.Clamp01((1f - v) * 15f + (noise - 0.6f) * 2.4f) * 0.96f;
                    float light = Mathf.Clamp01((noise - 0.36f) * 2.4f);
                    Color colour = Color.Lerp(new Color(0.03f, 0.025f, 0.06f), new Color(0.27f, 0.22f, 0.40f), light * light);
                    colour = Color.Lerp(colour, new Color(0.60f, 0.10f, 0.24f), Mathf.Clamp01((v - 0.86f) / 0.14f) * 0.5f);
                    colour.a = alpha;
                    picture.SetPixel(x, y, colour);
                }
            }
            byte[] png = picture.EncodeToPNG();
            Object.DestroyImmediate(picture);
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.wrapModeV != TextureWrapMode.Clamp || !importer.alphaIsTransparency)
            {
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            Material cloud = CreateUnlitMaterial("Mat_Endless_StormCloud.mat", Color.white, transparent: true);
            cloud.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(cloud);
            return cloud;
        }

        private static List<EndlessBuffDefinition> CreateAllBuffs()
        {
            Color commonCol = new Color(0.55f, 0.78f, 0.90f, 1f);
            Color rareCol = new Color(0.22f, 0.70f, 0.67f, 1f);
            Color epicCol = new Color(0.75f, 0.42f, 0.95f, 1f);
            Color relicCol = new Color(0.95f, 0.79f, 0.30f, 1f);

            var list = new List<EndlessBuffDefinition>
            {
                CreateBuff("Buff_SwiftSteps", "SWIFT STEPS", "+12% movement speed.", BuffRarity.Common, commonCol, 3, 1.2f, b =>
                {
                    b.moveSpeedAdd = 0.12f;
                }),
                CreateBuff("Buff_IronWill", "IRON WILL", "+25 max health and heal 25.", BuffRarity.Common, commonCol, 3, 1.0f, b =>
                {
                    b.bonusMaxHP = 25;
                }),
                CreateBuff("Buff_SilentFootwork", "SILENT FOOTWORK", "-15% guard vision range and -20% Sentinel alert fill rate.", BuffRarity.Common, commonCol, 3, 1.1f, b =>
                {
                    b.visionRangeMultDelta = -0.15f;
                    b.sentinelFillRateMultDelta = -0.20f;
                }),
                CreateBuff("Buff_QuickBlade", "QUICK BLADE", "-20% assassination wind-up and +15% XP gain.", BuffRarity.Common, commonCol, 3, 1.1f, b =>
                {
                    b.killWindUpMultDelta = -0.20f;
                    b.xpMultAdd = 0.15f;
                }),
                CreateBuff("Buff_KeenEdge", "KEEN EDGE", "+20% damage with every strike.", BuffRarity.Common, commonCol, 5, 1.6f, b =>
                {
                    b.strikeAdd = 0.20f;
                }),
                CreateBuff("Buff_AssassinsPatience", "ASSASSIN'S PATIENCE", "Ambushes do x2.5 damage instead of x2, and more with each rank.", BuffRarity.Common, commonCol, 3, 1.4f, b =>
                {
                    b.ambushAdd = 0.5f;
                }),
                CreateBuff("Buff_BloodOath", "BLOOD OATH", "Every kill heals 4.", BuffRarity.Rare, rareCol, 3, 0.9f, b =>
                {
                    b.healOnKill = 4;
                }),
                CreateBuff("Buff_PhantomReach", "PHANTOM REACH", "+0.55m kill range and wider back-arc assassination angle.", BuffRarity.Rare, rareCol, 2, 0.85f, b =>
                {
                    b.killRangeAdd = 0.55f;
                    b.backArcDotBonus = 0.20f;
                }),
                CreateBuff("Buff_ChainBlink", "CHAIN BLINK", "Kills blink behind the nearest guard within 3.5m for an instant chain strike.", BuffRarity.Epic, epicCol, 2, 0.65f, b =>
                {
                    b.specialEffect = BuffEffectType.ChainBlink;
                    b.specialValue = 3.5f;
                }),
                CreateBuff("Buff_SmokeShroud", "SMOKE SHROUD", "Kills drop a 2.5s stealth smoke shroud at your feet.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.specialEffect = BuffEffectType.SmokeShroud;
                    b.specialValue = 2.5f;
                }),
                CreateBuff("Buff_BladeDeflect", "BLADE DEFLECT", "While moving, reflect an incoming projectile back to kill its shooter (1.5s cd).", BuffRarity.Epic, epicCol, 2, 0.65f, b =>
                {
                    b.specialEffect = BuffEffectType.BladeDeflect;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_ShadowSurge", "SHADOW SURGE", "Leaving a hiding spot grants a 2.0s speed burst and halves nearby Sentinel awareness.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.specialEffect = BuffEffectType.ShadowSurge;
                    b.specialValue = 2.0f;
                }),
                CreateBuff("Buff_StormLeech", "STORM LEECH", "Kills stall the Shadow Storm +0.5s longer and push it back 1.5m.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.stormStallBonus = 0.5f;
                    b.stormPushbackOnKill = 1.5f;
                    b.specialEffect = BuffEffectType.StormLeech;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_EmpStep", "EMP STEP", "Approaching a laser disables it for 1.5s (8s cooldown).", BuffRarity.Rare, rareCol, 2, 0.75f, b =>
                {
                    b.specialEffect = BuffEffectType.EmpStep;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_ShogunSoul", "SHOGUN SOUL", "Relic: +25 max health, +10% speed, +0.4m kill range, and +25% XP.", BuffRarity.BossRelic, relicCol, 2, 1.0f, b =>
                {
                    b.bonusMaxHP = 25;
                    b.moveSpeedAdd = 0.10f;
                    b.killRangeAdd = 0.40f;
                    b.xpMultAdd = 0.25f;
                })
            };

            return list;
        }

        private static EndlessBuffDefinition CreateBuff(
            string assetName,
            string displayName,
            string description,
            BuffRarity rarity,
            Color accent,
            int maxStacks,
            float weight,
            System.Action<EndlessBuffDefinition> configure)
        {
            string path = $"{EndlessDataRoot}/{assetName}.asset";
            EndlessBuffDefinition asset = AssetDatabase.LoadAssetAtPath<EndlessBuffDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EndlessBuffDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.buffId = assetName;
            asset.displayName = displayName;
            asset.description = description;
            asset.rarity = rarity;
            asset.cardAccentColor = accent;
            asset.maxStacks = maxStacks;
            asset.selectionWeight = weight;
            asset.moveSpeedAdd = 0f;
            asset.bonusMaxHP = 0;
            asset.killRangeAdd = 0f;
            asset.backArcDotBonus = 0f;
            asset.killWindUpMultDelta = 0f;
            asset.visionRangeMultDelta = 0f;
            asset.sentinelFillRateMultDelta = 0f;
            asset.xpMultAdd = 0f;
            asset.strikeAdd = 0f;
            asset.ambushAdd = 0f;
            asset.healOnKill = 0;
            asset.stormStallBonus = 0f;
            asset.stormPushbackOnKill = 0f;
            asset.specialEffect = BuffEffectType.None;
            asset.specialValue = 0f;

            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // StormVisuals makes its own cloud, rain and sound when the scene starts; it only needs the ingredients.
        private static GameObject CreateStormWallPrefab(BuilderAssets assets)
        {
            GameObject root = new GameObject("StormWall");
            SerializedObject so = new SerializedObject(root.AddComponent<StormVisuals>());
            so.FindProperty("cloudMaterial").objectReferenceValue = assets.StormCloudMat;
            so.FindProperty("edgeMaterial").objectReferenceValue = assets.StormEdgeMat;
            so.FindProperty("rainMaterial").objectReferenceValue = assets.RainMat;
            so.FindProperty("windLoop").objectReferenceValue = ShadowStrikeAudioBuilder.Wind();
            so.FindProperty("thunderClip").objectReferenceValue = ShadowStrikeAudioBuilder.Thunder();
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{EndlessPrefabsRoot}/StormWall.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static EndlessModeConfig CreateOrUpdateModeConfig(
            List<EndlessBuffDefinition> buffs,
            List<EndlessChunkDefinition> rooms,
            ZoneLook[] looks)
        {
            string path = $"{EndlessDataRoot}/EndlessModeConfig.asset";
            EndlessModeConfig config = AssetDatabase.LoadAssetAtPath<EndlessModeConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EndlessModeConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            // The numbers written in EndlessModeConfig are the source of truth, so start from them each time.
            EndlessModeConfig defaults = ScriptableObject.CreateInstance<EndlessModeConfig>();
            string assetName = config.name;
            EditorUtility.CopySerialized(defaults, config);
            config.name = assetName;
            Object.DestroyImmediate(defaults);

            config.buffCatalog = new List<EndlessBuffDefinition>(buffs);
            config.chunkCatalog = new List<EndlessChunkDefinition>(rooms);
            config.zoneLooks = looks;
            EditorUtility.SetDirty(config);
            return config;
        }

        private static void BuildEndlessScene()
        {
            AssetDatabase.SaveAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Opening a new scene unloads unused assets, so load these afterwards.
            EndlessModeConfig config = AssetDatabase.LoadAssetAtPath<EndlessModeConfig>($"{EndlessDataRoot}/EndlessModeConfig.asset");
            GameObject stormPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EndlessPrefabsRoot}/StormWall.prefab");

            // Lighting (zero real-time shadows)
            GameObject lightObj = new GameObject("Directional Light", typeof(Light), typeof(UniversalAdditionalLightData));
            Light dirLight = lightObj.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.6f;
            dirLight.color = new Color(1f, 0.97f, 0.92f, 1f);
            dirLight.shadows = LightShadows.None;
            lightObj.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            // GameManager + AudioManager
            LevelRegistry registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>($"{ShadowStrikeAssetBuilder.DataRoot}/LevelRegistry.asset");
            GameObject gmObj = new GameObject("GameManager", typeof(GameManager), typeof(AudioManager));
            GameManager gm = gmObj.GetComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("currentLevelNumber").intValue = 1;
            gmSo.FindProperty("totalLevels").intValue = LevelProgress.LevelCount;
            gmSo.FindProperty("levelRegistry").objectReferenceValue = registry;
            gmSo.FindProperty("useInPlaceRestart").boolValue = true;
            gmSo.FindProperty("winOnBossKill").boolValue = false;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            ShadowStrikeLevelBuilder.WireGameAudio(gmObj);

            // GameHUD + EventSystem
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/GameHUD.prefab");
            GameObject hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            VirtualJoystick joystick = hudObj.GetComponentInChildren<VirtualJoystick>(true);
            ShadowStrikeLevelBuilder.CreateEventSystem();

            // Player
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Player.prefab");
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.transform.position = new Vector3(0f, 0f, 2f);
            PlayerController player = playerObj.GetComponent<PlayerController>();
            SerializedObject playerSo = new SerializedObject(player);
            playerSo.FindProperty("joystick").objectReferenceValue = joystick;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            // Main Camera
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

            // EndlessHUD Canvas
            EndlessHUDController endlessHud = BuildEndlessHUDCanvas();

            // StormWall instance
            GameObject stormObj = (GameObject)PrefabUtility.InstantiatePrefab(stormPrefab);

            GuardPool guardPool = new GameObject("GuardPool", typeof(GuardPool)).GetComponent<GuardPool>();
            StockGuardPool(guardPool);

            // EndlessSystem
            GameObject sysObj = new GameObject(
                "EndlessSystem",
                typeof(EndlessRunManager),
                typeof(EndlessWorldStreamer),
                typeof(ShadowStormController),
                typeof(EndlessProgressionController),
                typeof(EndlessSpecialEffects),
                typeof(CombatFeedback),
                typeof(XpOrbs),
                typeof(EndlessDebugHarness));

            EndlessRunManager runMgr = sysObj.GetComponent<EndlessRunManager>();
            EndlessWorldStreamer streamer = sysObj.GetComponent<EndlessWorldStreamer>();
            ShadowStormController storm = sysObj.GetComponent<ShadowStormController>();
            EndlessProgressionController prog = sysObj.GetComponent<EndlessProgressionController>();
            EndlessSpecialEffects fx = sysObj.GetComponent<EndlessSpecialEffects>();
            EndlessDebugHarness debug = sysObj.GetComponent<EndlessDebugHarness>();

            SerializedObject stormSo = new SerializedObject(storm);
            stormSo.FindProperty("config").objectReferenceValue = config;
            stormSo.FindProperty("playerTransform").objectReferenceValue = playerObj.transform;
            stormSo.FindProperty("playerController").objectReferenceValue = player;
            stormSo.FindProperty("streamer").objectReferenceValue = streamer;
            stormSo.FindProperty("visuals").objectReferenceValue = stormObj.GetComponent<StormVisuals>();
            stormSo.FindProperty("boltMarkMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_BoltMark.mat", new Color(0.45f, 0.62f, 1f, 0.38f), transparent: true);
            stormSo.FindProperty("boltMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_Bolt.mat", new Color(0.85f, 0.93f, 1f, 1f), transparent: false);
            stormSo.ApplyModifiedPropertiesWithoutUndo();

            XpOrbs orbs = sysObj.GetComponent<XpOrbs>();
            SerializedObject orbSo = new SerializedObject(orbs);
            orbSo.FindProperty("orbMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_XpOrb.mat", new Color(0.35f, 0.95f, 0.85f, 1f), transparent: false);
            orbSo.FindProperty("orbClip").objectReferenceValue = ShadowStrikeAudioBuilder.Orb();
            orbSo.FindProperty("player").objectReferenceValue = player;
            orbSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject feedbackSo = new SerializedObject(sysObj.GetComponent<CombatFeedback>());
            feedbackSo.FindProperty("font").objectReferenceValue = LoadTmpFont();
            feedbackSo.FindProperty("barMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_HealthBar.mat", Color.white, transparent: false);
            feedbackSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject streamerSo = new SerializedObject(streamer);
            streamerSo.FindProperty("config").objectReferenceValue = config;
            streamerSo.FindProperty("player").objectReferenceValue = player;
            streamerSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            streamerSo.FindProperty("stormController").objectReferenceValue = storm;
            streamerSo.FindProperty("guardPool").objectReferenceValue = guardPool;
            streamerSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject progSo = new SerializedObject(prog);
            progSo.FindProperty("config").objectReferenceValue = config;
            progSo.FindProperty("player").objectReferenceValue = player;
            progSo.FindProperty("streamer").objectReferenceValue = streamer;
            progSo.FindProperty("orbs").objectReferenceValue = orbs;
            progSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject fxSo = new SerializedObject(fx);
            fxSo.FindProperty("config").objectReferenceValue = config;
            fxSo.FindProperty("player").objectReferenceValue = player;
            fxSo.FindProperty("streamer").objectReferenceValue = streamer;
            fxSo.FindProperty("storm").objectReferenceValue = storm;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject runSo = new SerializedObject(runMgr);
            runSo.FindProperty("config").objectReferenceValue = config;
            runSo.FindProperty("player").objectReferenceValue = player;
            runSo.FindProperty("streamer").objectReferenceValue = streamer;
            runSo.FindProperty("storm").objectReferenceValue = storm;
            runSo.FindProperty("progression").objectReferenceValue = prog;
            runSo.FindProperty("specialEffects").objectReferenceValue = fx;
            runSo.FindProperty("endlessHud").objectReferenceValue = endlessHud;
            runSo.FindProperty("directionalLight").objectReferenceValue = dirLight;
            runSo.FindProperty("gateClip").objectReferenceValue = ShadowStrikeAudioBuilder.Gate();
            runSo.FindProperty("prizeClip").objectReferenceValue = ShadowStrikeAudioBuilder.Prize();
            runSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject dbgSo = new SerializedObject(debug);
            dbgSo.FindProperty("progression").objectReferenceValue = prog;
            dbgSo.FindProperty("streamer").objectReferenceValue = streamer;
            dbgSo.FindProperty("player").objectReferenceValue = player;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, EndlessScenePath);
        }

        // Enough of each kind for three rooms in a row; a rare fourth is made on the spot.
        private static void StockGuardPool(GuardPool pool)
        {
            var stock = new (GuardKind kind, string prefab, int ready)[]
            {
                (GuardKind.Sentinel, "Guard_Sentinel", 7), (GuardKind.Gunner, "Guard_Gunner", 6), (GuardKind.Lookout, "Guard_Lookout", 4),
                (GuardKind.Hunter, "Guard_Hunter", 4), (GuardKind.Spitter, "Guard_Spitter", 3), (GuardKind.Bomber, "Guard_Bomber", 2),
                (GuardKind.Sniper, "Guard_Sniper", 2), (GuardKind.Ninja, "Guard_Ninja", 3)
            };
            SerializedObject so = new SerializedObject(pool);
            SerializedProperty kinds = so.FindProperty("kinds");
            kinds.arraySize = stock.Length;
            for (int i = 0; i < stock.Length; i++)
            {
                SerializedProperty entry = kinds.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("kind").intValue = (int)stock[i].kind;
                entry.FindPropertyRelative("prefab").objectReferenceValue = PlanGeometry.Prefab(stock[i].prefab).GetComponent<GuardBase>();
                entry.FindPropertyRelative("ready").intValue = stock[i].ready;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static EndlessHUDController BuildEndlessHUDCanvas()
        {
            TMP_FontAsset font = LoadTmpFont();
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShadowStrikeAssetBuilder.ArtRoot}/UI_White.png");

            GameObject canvasObj = new GameObject("EndlessHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(EndlessHUDController));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Storm Vignette (full-screen bottom tint, non-raycast)
            GameObject vigObj = CreateRect("StormVignette", canvasObj.transform, new Vector2(0f, 0f), new Vector2(1f, 0.42f));
            Image vigImg = vigObj.AddComponent<Image>();
            vigImg.sprite = ShadowStrikeUIBuilder.FadeUpSprite(); // a glow from the bottom edge, so the storm shows through
            vigImg.color = new Color(0.85f, 0.08f, 0.14f, 0f);
            vigImg.raycastTarget = false;

            GameObject safe = CreateRect("SafeArea", canvasObj.transform, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeAreaFitter>();

            // Top Run Bar (below GameHUD HP pips)
            GameObject topBar = CreateRect("TopRunBar", safe.transform, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.91f));
            TMP_Text distTxt = CreateHudText("DistanceText", topBar.transform, font, "0m", 38, new Vector2(0f, 0.35f), new Vector2(0.35f, 1f), TextAlignmentOptions.Left, Color.white);
            TMP_Text tierTxt = CreateHudText("TierText", topBar.transform, font, "ZONE 1", 28, new Vector2(0.35f, 0.35f), new Vector2(0.68f, 1f), TextAlignmentOptions.Center, new Color(0.22f, 0.70f, 0.67f, 1f));
            TMP_Text lvlTxt = CreateHudText("LevelText", topBar.transform, font, "LV 1", 32, new Vector2(0.68f, 0.35f), new Vector2(1f, 1f), TextAlignmentOptions.Right, new Color(0.95f, 0.79f, 0.30f, 1f));

            GameObject xpBg = CreateRect("XPBarBg", topBar.transform, new Vector2(0f, 0.05f), new Vector2(1f, 0.25f));
            Image xpBgImg = xpBg.AddComponent<Image>();
            xpBgImg.color = new Color(0.12f, 0.14f, 0.20f, 0.85f);
            xpBgImg.raycastTarget = false;

            GameObject xpFill = CreateRect("XPBarFill", xpBg.transform, Vector2.zero, Vector2.one);
            Image xpFillImg = xpFill.AddComponent<Image>();
            xpFillImg.sprite = whiteSprite;
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0f;
            xpFillImg.color = new Color(0.58f, 0.47f, 0.96f, 1f);
            xpFillImg.raycastTarget = false;

            // Storm meter: the safe ground left behind the player, and how bad the storm is
            GameObject stormBar = CreateRect("StormBar", safe.transform, new Vector2(0.04f, 0.803f), new Vector2(0.96f, 0.832f));
            Image stormBg = stormBar.AddComponent<Image>();
            stormBg.color = new Color(0.08f, 0.09f, 0.14f, 0.9f);
            stormBg.raycastTarget = false;
            Image stormFillImg = CreateFill("StormFill", stormBar.transform, whiteSprite, new Color(0.22f, 0.70f, 0.67f, 1f));
            stormFillImg.fillAmount = 1f;
            TMP_Text stormDistTxt = CreateHudText("StormDistance", stormBar.transform, font, "STORM", 28, new Vector2(0.02f, 0f), new Vector2(0.45f, 1f), TextAlignmentOptions.Left, Color.white);
            TMP_Text stormStageTxt = CreateHudText("StormStage", stormBar.transform, font, "RISING WIND", 28, new Vector2(0.40f, 0f), new Vector2(0.98f, 1f), TextAlignmentOptions.Right, Color.white);

            // Streak Badge
            GameObject streakObj = CreateRect("StreakBadge", safe.transform, new Vector2(0.04f, 0.762f), new Vector2(0.46f, 0.796f));
            Image streakBg = streakObj.AddComponent<Image>();
            streakBg.color = new Color(0.85f, 0.24f, 0.28f, 0.90f);
            streakBg.raycastTarget = false;
            TMP_Text streakTxt = CreateHudText("StreakText", streakObj.transform, font, "2x STREAK", 24, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white);

            // What the gate is waiting for, and an arrow to it once it is open
            GameObject objective = CreateRect("ObjectiveBadge", safe.transform, new Vector2(0.48f, 0.762f), new Vector2(0.96f, 0.796f));
            Image objectiveBg = objective.AddComponent<Image>();
            objectiveBg.color = new Color(0.42f, 0.13f, 0.18f, 0.92f);
            objectiveBg.raycastTarget = false;
            TMP_Text objectiveTxt = CreateHudText("ObjectiveText", objective.transform, font, string.Empty, 26, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), TextAlignmentOptions.Center, Color.white);
            objectiveTxt.enableAutoSizing = true;
            objectiveTxt.fontSizeMin = 16;
            objectiveTxt.fontSizeMax = 26;

            GameObject arrow = CreateRect("ExitArrow", safe.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            arrow.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 110f);
            Image arrowImg = arrow.AddComponent<Image>();
            arrowImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShadowStrikeAssetBuilder.ArtRoot}/UI/ui_chevron.png");
            arrowImg.color = new Color(0.35f, 0.95f, 0.85f, 0.95f);
            arrowImg.raycastTarget = false;

            // Boss health
            GameObject bossBar = CreateRect("BossBar", safe.transform, new Vector2(0.12f, 0.715f), new Vector2(0.88f, 0.752f));
            Image bossBg = bossBar.AddComponent<Image>();
            bossBg.color = new Color(0.08f, 0.09f, 0.14f, 0.92f);
            bossBg.raycastTarget = false;
            Image bossFillImg = CreateFill("BossFill", bossBar.transform, whiteSprite, new Color(0.88f, 0.22f, 0.30f, 1f));
            TMP_Text bossTxt = CreateHudText("BossText", bossBar.transform, font, string.Empty, 30, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white);

            // Status Banner
            GameObject bannerObj = CreateRect("StatusBanner", safe.transform, new Vector2(0.10f, 0.655f), new Vector2(0.90f, 0.705f));
            Image bannerBg = bannerObj.AddComponent<Image>();
            bannerBg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            bannerBg.raycastTarget = false;
            TMP_Text bannerTxt = CreateHudText("BannerText", bannerObj.transform, font, string.Empty, 30, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, new Color(0.95f, 0.79f, 0.30f, 1f));

            // Buff Draft Modal
            GameObject modalObj = CreateRect("BuffDraftModal", safe.transform, Vector2.zero, Vector2.one);
            Image modalBg = modalObj.AddComponent<Image>();
            modalBg.color = new Color(0f, 0f, 0f, 0.80f);

            CreateHudText("DraftHeader", modalObj.transform, font, "CHOOSE SHADOW TECHNIQUE", 44, new Vector2(0.05f, 0.802f), new Vector2(0.95f, 0.838f), TextAlignmentOptions.Center, Color.white);

            Button[] cardBtns = new Button[3];
            Image[] cardAccents = new Image[3];
            TMP_Text[] cardRarities = new TMP_Text[3];
            TMP_Text[] cardTitles = new TMP_Text[3];
            TMP_Text[] cardDescs = new TMP_Text[3];
            TMP_Text[] cardStacks = new TMP_Text[3];

            for (int i = 0; i < 3; i++)
            {
                float top = 0.80f - i * 0.24f;
                float bottom = top - 0.21f;
                GameObject card = CreateRect($"BuffCard_{i}", modalObj.transform, new Vector2(0.08f, bottom), new Vector2(0.92f, top));
                Image cardBg = card.AddComponent<Image>();
                cardBg.color = new Color(0.14f, 0.17f, 0.24f, 1f);
                cardBtns[i] = card.AddComponent<Button>();

                GameObject accent = CreateRect("AccentBar", card.transform, new Vector2(0f, 0f), new Vector2(0.03f, 1f));
                cardAccents[i] = accent.AddComponent<Image>();
                cardAccents[i].raycastTarget = false;

                cardRarities[i] = CreateHudText("Rarity", card.transform, font, "RARE", 22, new Vector2(0.06f, 0.72f), new Vector2(0.55f, 0.94f), TextAlignmentOptions.Left, Color.cyan);
                cardStacks[i] = CreateHudText("Rank", card.transform, font, "RANK 0/3", 22, new Vector2(0.55f, 0.72f), new Vector2(0.95f, 0.94f), TextAlignmentOptions.Right, new Color(0.75f, 0.80f, 0.88f, 1f));
                cardTitles[i] = CreateHudText("Title", card.transform, font, "BUFF NAME", 36, new Vector2(0.06f, 0.44f), new Vector2(0.95f, 0.72f), TextAlignmentOptions.Left, Color.white);
                cardDescs[i] = CreateHudText("Desc", card.transform, font, "Description", 26, new Vector2(0.06f, 0.08f), new Vector2(0.95f, 0.44f), TextAlignmentOptions.TopLeft, new Color(0.85f, 0.88f, 0.94f, 1f));
                cardDescs[i].textWrappingMode = TextWrappingModes.Normal;
            }

            // Run Summary Strip (clear of the Fail panel, which fills the middle of the screen)
            GameObject summaryObj = CreateRect("RunSummaryStrip", safe.transform, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.79f));
            Image summaryBg = summaryObj.AddComponent<Image>();
            summaryBg.color = new Color(0.10f, 0.13f, 0.18f, 0.92f);
            summaryBg.raycastTarget = false;
            TMP_Text summaryTxt = CreateHudText("SummaryText", summaryObj.transform, font, string.Empty, 30, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center, Color.white);

            EndlessHUDController hud = canvasObj.GetComponent<EndlessHUDController>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("distanceText").objectReferenceValue = distTxt;
            so.FindProperty("tierText").objectReferenceValue = tierTxt;
            so.FindProperty("levelText").objectReferenceValue = lvlTxt;
            so.FindProperty("xpFillImage").objectReferenceValue = xpFillImg;
            so.FindProperty("streakBadge").objectReferenceValue = streakObj;
            so.FindProperty("streakText").objectReferenceValue = streakTxt;
            so.FindProperty("stormVignetteImage").objectReferenceValue = vigImg;
            so.FindProperty("stormFill").objectReferenceValue = stormFillImg;
            so.FindProperty("stormDistanceText").objectReferenceValue = stormDistTxt;
            so.FindProperty("stormStageText").objectReferenceValue = stormStageTxt;
            so.FindProperty("objectiveRoot").objectReferenceValue = objective;
            so.FindProperty("objectiveBack").objectReferenceValue = objectiveBg;
            so.FindProperty("objectiveText").objectReferenceValue = objectiveTxt;
            so.FindProperty("exitArrow").objectReferenceValue = arrow.GetComponent<RectTransform>();
            so.FindProperty("bossBarRoot").objectReferenceValue = bossBar;
            so.FindProperty("bossFill").objectReferenceValue = bossFillImg;
            so.FindProperty("bossText").objectReferenceValue = bossTxt;
            so.FindProperty("bannerRoot").objectReferenceValue = bannerObj;
            so.FindProperty("bannerText").objectReferenceValue = bannerTxt;
            so.FindProperty("draftModalRoot").objectReferenceValue = modalObj;
            SetArrayProp(so.FindProperty("cardButtons"), cardBtns);
            SetArrayProp(so.FindProperty("cardAccentBars"), cardAccents);
            SetArrayProp(so.FindProperty("cardRarityTexts"), cardRarities);
            SetArrayProp(so.FindProperty("cardTitleTexts"), cardTitles);
            SetArrayProp(so.FindProperty("cardDescTexts"), cardDescs);
            SetArrayProp(so.FindProperty("cardStackTexts"), cardStacks);
            so.FindProperty("summaryRoot").objectReferenceValue = summaryObj;
            so.FindProperty("summaryText").objectReferenceValue = summaryTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static void RegisterSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == EndlessScenePath)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(EndlessScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static TMP_FontAsset LoadTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{ShadowStrikeAssetBuilder.ArtRoot}/Fonts/ShadowStrike_TMP_Font.asset");
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        private static Image CreateFill(string name, Transform parent, Sprite sprite, Color colour)
        {
            Image fill = CreateRect(name, parent, Vector2.zero, Vector2.one).AddComponent<Image>();
            fill.sprite = sprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.color = colour;
            fill.raycastTarget = false;
            return fill;
        }

        private static TMP_Text CreateHudText(string name, Transform parent, TMP_FontAsset font, string textValue, int fontSize, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align, Color color)
        {
            GameObject obj = CreateRect(name, parent, anchorMin, anchorMax);
            TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = textValue;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static void SetArrayProp<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}

