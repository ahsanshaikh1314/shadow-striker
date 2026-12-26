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

            List<EndlessChunkDefinition> rooms = EndlessRoomBuilder.BuildAll(EndlessDataRoot, EndlessPrefabsRoot);
            RemoveStaleAssets(rooms);
            CreateStormWallPrefab(assets);

            CreateOrUpdateModeConfig(rooms, EndlessRoomBuilder.BuildLooks());
            BuildEndlessScene();
            RegisterSceneInBuildSettings();
            TutorialBuilder.Build(); // after endless mode, whose looks and dash it borrows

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

        // Rooms that are no longer in EndlessRooms, and cards from before they were written in code.
        private static void RemoveStaleAssets(List<EndlessChunkDefinition> rooms)
        {
            foreach (string guid in AssetDatabase.FindAssets("Buff_", new[] { EndlessDataRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).StartsWith("Buff_")) AssetDatabase.DeleteAsset(path);
            }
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

        private static EndlessModeConfig CreateOrUpdateModeConfig(List<EndlessChunkDefinition> rooms, ZoneLook[] looks)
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

            config.chunkCatalog = new List<EndlessChunkDefinition>(rooms);
            config.zoneLooks = looks;
            EditorUtility.SetDirty(config);
            return config;
        }

        // A light bloom and nothing else: a quarter of the screen's size, few steps and plain filtering, for phones.
        internal static VolumeProfile GlowProfile()
        {
            const string Path = "Assets/_Game/Art/Glow.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Path);
            }
            if (!profile.TryGet(out Bloom bloom)) bloom = AddTo<Bloom>(profile);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);
            bloom.clamp.Override(8f);
            bloom.highQualityFiltering.Override(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(4);
            // The project's default profile has these on, and nobody asked for them.
            if (!profile.TryGet(out Tonemapping tones)) tones = AddTo<Tonemapping>(profile);
            tones.mode.Override(TonemappingMode.None);
            if (!profile.TryGet(out Vignette edge)) edge = AddTo<Vignette>(profile);
            edge.intensity.Override(0.16f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T AddTo<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T part = profile.Add<T>();
            part.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(part, profile);
            return part;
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
            AddDash(playerObj);

            // Main Camera
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(TopDownCameraFollow), typeof(GlowSetting));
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

            Volume glow = new GameObject("Glow", typeof(Volume)).GetComponent<Volume>();
            glow.isGlobal = true;
            glow.sharedProfile = GlowProfile();

            // EndlessHUD Canvas
            EndlessHUDController endlessHud = EndlessHudBuilder.Build();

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
                typeof(Loadout),
                typeof(Lightning),
                typeof(CombatFeedback),
                typeof(XpOrbs),
                typeof(EndlessDebugHarness));

            EndlessRunManager runMgr = sysObj.GetComponent<EndlessRunManager>();
            EndlessWorldStreamer streamer = sysObj.GetComponent<EndlessWorldStreamer>();
            ShadowStormController storm = sysObj.GetComponent<ShadowStormController>();
            EndlessProgressionController prog = sysObj.GetComponent<EndlessProgressionController>();
            Loadout loadout = sysObj.GetComponent<Loadout>();
            Lightning lightning = sysObj.GetComponent<Lightning>();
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
            progSo.FindProperty("loadout").objectReferenceValue = loadout;
            progSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject lightningSo = new SerializedObject(lightning);
            lightningSo.FindProperty("material").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_Arc.mat", new Color(0.72f, 0.9f, 1f, 1f), transparent: false);
            lightningSo.FindProperty("zap").objectReferenceValue = ShadowStrikeAudioBuilder.Zap();
            lightningSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject loadoutSo = new SerializedObject(loadout);
            loadoutSo.FindProperty("config").objectReferenceValue = config;
            loadoutSo.FindProperty("player").objectReferenceValue = player;
            loadoutSo.FindProperty("storm").objectReferenceValue = storm;
            loadoutSo.FindProperty("lightning").objectReferenceValue = lightning;
            loadoutSo.FindProperty("smokeFloorMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_SmokeFloor.mat", new Color(0.36f, 0.32f, 0.62f, 0.42f), transparent: true);
            loadoutSo.FindProperty("poisonMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_PoisonCloud.mat", new Color(0.55f, 0.95f, 0.25f, 0.34f), transparent: true);
            loadoutSo.FindProperty("spikeMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_Spike.mat", new Color(0.75f, 0.95f, 0.45f, 1f), transparent: false);
            loadoutSo.FindProperty("afterimageMaterial").objectReferenceValue = StageKit.Decoy("Mat_Endless_Afterimage", new Color(0.55f, 0.78f, 1f, 0.3f));
            loadoutSo.FindProperty("crowMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_Crow.mat", new Color(0.55f, 0.3f, 0.75f, 1f), transparent: false);
            loadoutSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject runSo = new SerializedObject(runMgr);
            runSo.FindProperty("config").objectReferenceValue = config;
            runSo.FindProperty("player").objectReferenceValue = player;
            runSo.FindProperty("streamer").objectReferenceValue = streamer;
            runSo.FindProperty("storm").objectReferenceValue = storm;
            runSo.FindProperty("progression").objectReferenceValue = prog;
            runSo.FindProperty("loadout").objectReferenceValue = loadout;
            runSo.FindProperty("endlessHud").objectReferenceValue = endlessHud;
            runSo.FindProperty("directionalLight").objectReferenceValue = dirLight;
            runSo.FindProperty("gateClip").objectReferenceValue = ShadowStrikeAudioBuilder.Gate();
            runSo.FindProperty("prizeClip").objectReferenceValue = ShadowStrikeAudioBuilder.Prize();
            runSo.FindProperty("cardsClip").objectReferenceValue = ShadowStrikeAudioBuilder.Cards();
            runSo.FindProperty("epicClip").objectReferenceValue = ShadowStrikeAudioBuilder.Epic();
            runSo.FindProperty("warningClip").objectReferenceValue = ShadowStrikeAudioBuilder.Warning();
            runSo.FindProperty("victoryClip").objectReferenceValue = ShadowStrikeAudioBuilder.Victory();
            runSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject dbgSo = new SerializedObject(debug);
            dbgSo.FindProperty("progression").objectReferenceValue = prog;
            dbgSo.FindProperty("streamer").objectReferenceValue = streamer;
            dbgSo.FindProperty("player").objectReferenceValue = player;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, EndlessScenePath);
        }

        // Only endless mode has the dash, so it is added here and not to the player's prefab.
        internal static void AddDash(GameObject playerObj)
        {
            SerializedObject dash = new SerializedObject(playerObj.AddComponent<PlayerDash>());
            dash.FindProperty("trailMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_DashTrail.mat", new Color(0.35f, 0.92f, 0.95f, 0.5f), transparent: true);
            dash.FindProperty("clip").objectReferenceValue = ShadowStrikeAudioBuilder.Dash();
            dash.ApplyModifiedPropertiesWithoutUndo();
        }

        // Enough of each kind for three rooms in a row; a rare fourth is made on the spot.
        private static void StockGuardPool(GuardPool pool)
        {
            var stock = new (GuardKind kind, string prefab, int ready)[]
            {
                (GuardKind.Sentinel, "Guard_Sentinel", 7), (GuardKind.Gunner, "Guard_Gunner", 6), (GuardKind.Lookout, "Guard_Lookout", 4),
                (GuardKind.Hunter, "Guard_Hunter", 4), (GuardKind.Spitter, "Guard_Spitter", 3), (GuardKind.Bomber, "Guard_Bomber", 2),
                (GuardKind.Sniper, "Guard_Sniper", 2), (GuardKind.Ninja, "Guard_Ninja", 3),
                // Nightmare's own are made when first needed.
                (GuardKind.Reaver, "Guard_Reaver", 0), (GuardKind.Gatling, "Guard_Gatling", 0), (GuardKind.Demolisher, "Guard_Demolisher", 0)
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

        private static TMP_FontAsset LoadTmpFont() => ShadowStrikeAssetBuilder.GetOrCreateTmpFont();
    }
}
