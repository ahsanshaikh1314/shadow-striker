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
            loadoutSo.FindProperty("afterimageMaterial").objectReferenceValue = CreateUnlitMaterial("Mat_Endless_Afterimage.mat", new Color(0.7f, 0.85f, 1f, 0.5f), transparent: true);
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
        private static void AddDash(GameObject playerObj)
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
            ShadowStrikeUIBuilder.Prepare();
            Sprite brush = ShadowStrikeUIBuilder.Brush;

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
            Transform run = CreateRect("Run", safe.transform, Vector2.zero, Vector2.one).transform; // steps aside while cards are out
            CanvasGroup runGroup = run.gameObject.AddComponent<CanvasGroup>();

            // Top Run Bar (below GameHUD HP pips)
            GameObject topBar = CreateRect("TopRunBar", run, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.91f));
            Inked(CreateRect("Plate", topBar.transform, new Vector2(-0.01f, 0f), new Vector2(1.01f, 1.02f))).color = new Color(UITheme.HudChip.r, UITheme.HudChip.g, UITheme.HudChip.b, 0.66f);
            topBar.GetComponentInChildren<Image>().raycastTarget = false;
            TMP_Text distTxt = CreateHudText("DistanceText", topBar.transform, font, "0m", 38, new Vector2(0.02f, 0.35f), new Vector2(0.35f, 1f), TextAlignmentOptions.Left, Color.white);
            TMP_Text tierTxt = CreateHudText("TierText", topBar.transform, font, "ZONE 1", 28, new Vector2(0.35f, 0.35f), new Vector2(0.68f, 1f), TextAlignmentOptions.Center, new Color(0.22f, 0.70f, 0.67f, 1f));
            TMP_Text lvlTxt = CreateHudText("LevelText", topBar.transform, font, "LV 1", 32, new Vector2(0.68f, 0.35f), new Vector2(0.98f, 1f), TextAlignmentOptions.Right, UITheme.Gold);

            GameObject xpBg = CreateRect("XPBarBg", topBar.transform, new Vector2(0f, 0.05f), new Vector2(1f, 0.25f));
            Image xpBgImg = Inked(xpBg);
            xpBgImg.color = UITheme.HudChip;
            xpBgImg.raycastTarget = false;

            GameObject xpFill = CreateRect("XPBarFill", xpBg.transform, Vector2.zero, Vector2.one);
            Image xpFillImg = xpFill.AddComponent<Image>();
            xpFillImg.sprite = brush;
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0f;
            xpFillImg.color = new Color(0.58f, 0.47f, 0.96f, 1f);
            xpFillImg.raycastTarget = false;

            // Storm meter: the safe ground left behind the player, and how bad the storm is
            GameObject stormBar = CreateRect("StormBar", run, new Vector2(0.04f, 0.803f), new Vector2(0.96f, 0.832f));
            Image stormBg = Inked(stormBar);
            stormBg.color = UITheme.HudChip;
            stormBg.raycastTarget = false;
            Image stormFillImg = CreateFill("StormFill", Inside(stormBar, 7f), brush, new Color(0.22f, 0.70f, 0.67f, 1f));
            stormFillImg.fillAmount = 1f;
            TMP_Text stormDistTxt = CreateHudText("StormDistance", stormBar.transform, font, "STORM", 28, new Vector2(0.02f, 0f), new Vector2(0.45f, 1f), TextAlignmentOptions.Left, Color.white);
            TMP_Text stormStageTxt = CreateHudText("StormStage", stormBar.transform, font, "RISING WIND", 28, new Vector2(0.40f, 0f), new Vector2(0.98f, 1f), TextAlignmentOptions.Right, Color.white);

            // Streak Badge
            GameObject streakObj = CreateRect("StreakBadge", run, new Vector2(0.04f, 0.762f), new Vector2(0.46f, 0.796f));
            Image streakBg = Inked(streakObj);
            streakBg.color = UITheme.Crimson;
            streakBg.raycastTarget = false;
            TMP_Text streakTxt = CreateHudText("StreakText", streakObj.transform, font, "2x STREAK", 24, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white);

            // What the gate is waiting for, and an arrow to it once it is open
            GameObject objective = CreateRect("ObjectiveBadge", run, new Vector2(0.48f, 0.762f), new Vector2(0.96f, 0.796f));
            Image objectiveBg = Inked(objective);
            objectiveBg.color = new Color(0.42f, 0.13f, 0.18f, 0.92f);
            objectiveBg.raycastTarget = false;
            TMP_Text objectiveTxt = CreateHudText("ObjectiveText", objective.transform, font, string.Empty, 26, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), TextAlignmentOptions.Center, Color.white);
            objectiveTxt.enableAutoSizing = true;
            objectiveTxt.fontSizeMin = 16;
            objectiveTxt.fontSizeMax = 26;

            GameObject arrow = CreateRect("ExitArrow", run, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            arrow.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 110f);
            Image arrowImg = arrow.AddComponent<Image>();
            arrowImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShadowStrikeAssetBuilder.ArtRoot}/UI/ui_chevron.png");
            arrowImg.color = new Color(0.35f, 0.95f, 0.85f, 0.95f);
            arrowImg.raycastTarget = false;

            // Boss health
            GameObject bossBar = CreateRect("BossBar", run, new Vector2(0.12f, 0.715f), new Vector2(0.88f, 0.752f));
            Image bossBg = Inked(bossBar);
            bossBg.color = UITheme.HudChip;
            bossBg.raycastTarget = false;
            Image bossFillImg = CreateFill("BossFill", Inside(bossBar, 9f), brush, UITheme.Crimson);
            TMP_Text bossTxt = CreateHudText("BossText", bossBar.transform, font, string.Empty, 30, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white);

            // Status Banner
            GameObject bannerObj = CreateRect("StatusBanner", run, new Vector2(0.10f, 0.655f), new Vector2(0.90f, 0.705f));
            Image bannerBg = Inked(bannerObj);
            bannerBg.color = UITheme.HudChip;
            bannerBg.raycastTarget = false;
            TMP_Text bannerTxt = CreateHudText("BannerText", bannerObj.transform, font, string.Empty, 30, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, UITheme.Gold);

            // A boss's name and how to get at it
            GameObject intro = CreateRect("BossIntro", run, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.645f));
            Image introBg = Inked(intro);
            introBg.color = UITheme.HudChip;
            introBg.raycastTarget = false;
            TMP_Text introName = CreateHudText("BossName", intro.transform, font, string.Empty, 56, new Vector2(0.02f, 0.45f), new Vector2(0.98f, 0.98f), TextAlignmentOptions.Center, UITheme.Gold);
            TMP_Text introHint = CreateHudText("BossHint", intro.transform, font, string.Empty, 30, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.46f), TextAlignmentOptions.Center, Color.white);
            introHint.enableAutoSizing = true;
            introHint.fontSizeMin = 20f;
            introHint.fontSizeMax = 30f;

            // A red glow from the bottom edge when the player is hurt
            GameObject hurt = CreateRect("HurtFlash", canvasObj.transform, Vector2.zero, Vector2.one);
            Image hurtImg = hurt.AddComponent<Image>();
            hurtImg.sprite = ShadowStrikeUIBuilder.FadeUpSprite();
            hurtImg.color = new Color(1f, 0.1f, 0.12f, 0f);
            hurtImg.raycastTarget = false;

                        EndlessHUDController hud = canvasObj.GetComponent<EndlessHUDController>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("runGroup").objectReferenceValue = runGroup;
            BuildDashAndStatus(run, so);
            BuildDraftScreen(safe.transform, so);
            BuildPages(safe.transform, so); // over the draft, so made after it
            so.FindProperty("hurtFlash").objectReferenceValue = hurtImg;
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
            so.FindProperty("introRoot").objectReferenceValue = intro;
            so.FindProperty("introName").objectReferenceValue = introName;
            so.FindProperty("introHint").objectReferenceValue = introHint;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        // The dash sits lowest on the thumb's side, where the campaign keeps its coins and healing. What the cards
        // have ready is listed across from it.
        private static void BuildDashAndStatus(Transform safe, SerializedObject hud)
        {
            Vector2 aboveZone = new Vector2(1f, 0.34f);
            Image dash = ShadowStrikeUIBuilder.Round("DashButton", safe, UITheme.Teal, aboveZone, new Vector2(-128f, 124f), 216f);
            dash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ShadowStrikeUIBuilder.Label(dash.transform, "Label", "DASH", 32f, UITheme.Text, new Vector2(0f, -32f), new Vector2(130f, 46f));
            ShadowStrikeUIBuilder.Icon("Icon", dash.transform, AssetDatabase.LoadAssetAtPath<Sprite>($"{ShadowStrikeAssetBuilder.ArtRoot}/UI/ui_school_dash.png"), UITheme.Text, new Vector2(0f, 24f), 62f);
            Image shade = CreateRect("Shade", dash.transform, Vector2.zero, Vector2.one).AddComponent<Image>();
            shade.sprite = ShadowStrikeUIBuilder.Circle;
            shade.color = new Color(0.03f, 0.05f, 0.09f, 0.72f);
            shade.type = Image.Type.Filled;
            shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Top;
            shade.fillClockwise = false;
            shade.fillAmount = 0f;
            shade.raycastTarget = false;
            SerializedObject button = new SerializedObject(dash.gameObject.AddComponent<DashButton>());
            button.FindProperty("shade").objectReferenceValue = shade;
            button.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text status = CreateHudText("Statuses", safe, LoadTmpFont(), string.Empty, 30, new Vector2(0.03f, 0.345f), new Vector2(0.62f, 0.50f), TextAlignmentOptions.BottomLeft, Color.white);
            hud.FindProperty("statusText").objectReferenceValue = status;
        }

        private static void BuildDraftScreen(Transform safe, SerializedObject hud)
        {
            const int Cards = 4, Pips = 5; // the fourth is for the Golden Mask
            TMP_FontAsset font = LoadTmpFont();
            GameObject screen = CreateRect("Draft", safe, new Vector2(-0.1f, -0.1f), new Vector2(1.1f, 1.1f));
            screen.AddComponent<Image>().color = new Color(0.02f, 0.015f, 0.02f, 0.94f);
            Transform page = CreateRect("Page", screen.transform, new Vector2(1f / 12f, 1f / 12f), new Vector2(11f / 12f, 11f / 12f)).transform;

            TMP_Text title = CreateHudText("Title", page, font, "CHOOSE A CARD", 60, new Vector2(0.04f, 0.885f), new Vector2(0.96f, 0.945f), TextAlignmentOptions.Center, Color.white);
            TMP_Text note = CreateHudText("Note", page, font, string.Empty, 32, new Vector2(0.05f, 0.795f), new Vector2(0.95f, 0.88f), TextAlignmentOptions.Center, UITheme.Muted);
            note.enableAutoSizing = true;
            note.fontSizeMin = 18f;
            note.fontSizeMax = 32f;
            note.textWrappingMode = TextWrappingModes.Normal;

            var buttons = new Button[Cards];
            var edges = new Image[Cards];
            var discs = new Image[Cards];
            var icons = new Image[Cards];
            var tags = new TMP_Text[Cards];
            var names = new TMP_Text[Cards];
            var texts = new TMP_Text[Cards];
            var pips = new Image[Cards * Pips];
            for (int i = 0; i < Cards; i++)
            {
                float top = 0.785f - i * 0.222f;
                GameObject card = CreateRect($"Card_{i}", page, new Vector2(0.045f, top - 0.208f), new Vector2(0.955f, top));
                edges[i] = Rounded(card);
                buttons[i] = card.AddComponent<Button>();
                PopIn pop = card.AddComponent<PopIn>();
                SerializedObject popSo = new SerializedObject(pop);
                popSo.FindProperty("delay").floatValue = 0.07f * i;
                popSo.ApplyModifiedPropertiesWithoutUndo();

                GameObject face = CreateRect("Face", card.transform, Vector2.zero, Vector2.one);
                Inset(face, 8f);
                Inked(face).color = new Color(0.13f, 0.115f, 0.135f, 1f);
                face.GetComponent<Image>().raycastTarget = false;

                discs[i] = ShadowStrikeUIBuilder.Icon("Disc", face.transform, ShadowStrikeUIBuilder.Circle, Color.gray, Vector2.zero, 190f);
                PlaceLeft(discs[i].rectTransform, 122f);
                icons[i] = ShadowStrikeUIBuilder.Icon("Icon", discs[i].transform, null, Color.white, Vector2.zero, 116f);

                tags[i] = CreateHudText("Tag", face.transform, font, string.Empty, 30, new Vector2(0.255f, 0.77f), new Vector2(0.74f, 0.94f), TextAlignmentOptions.Left, Color.white);
                names[i] = CreateHudText("Name", face.transform, font, string.Empty, 52, new Vector2(0.255f, 0.56f), new Vector2(0.97f, 0.79f), TextAlignmentOptions.Left, Color.white);
                names[i].enableAutoSizing = true;
                names[i].fontSizeMin = 30f;
                names[i].fontSizeMax = 52f;
                texts[i] = CreateHudText("Text", face.transform, font, string.Empty, 41, new Vector2(0.255f, 0.05f), new Vector2(0.97f, 0.55f), TextAlignmentOptions.TopLeft, UITheme.Text);
                texts[i].textWrappingMode = TextWrappingModes.Normal;
                texts[i].enableAutoSizing = true;
                texts[i].fontSizeMin = 28f;
                texts[i].fontSizeMax = 41f;
                texts[i].fontStyle = FontStyles.Normal;
                for (int pip = 0; pip < Pips; pip++)
                {
                    Image dot = ShadowStrikeUIBuilder.Icon("Pip", face.transform, ShadowStrikeUIBuilder.Circle, Color.white, Vector2.zero, 26f);
                    dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(1f, 1f);
                    dot.rectTransform.anchoredPosition = new Vector2(-40f - (Pips - 1 - pip) * 36f, -44f);
                    pips[i * Pips + pip] = dot;
                }
            }

            Button reroll = DraftButton("Reroll", page, new Vector2(0.045f, 0.035f), new Vector2(0.49f, 0.105f), UITheme.PanelRaised, out TMP_Text rerollText);
            Button skip = DraftButton("Skip", page, new Vector2(0.51f, 0.035f), new Vector2(0.955f, 0.105f), UITheme.PanelRaised, out TMP_Text skipText);

            hud.FindProperty("draftRoot").objectReferenceValue = screen;
            hud.FindProperty("draftTitle").objectReferenceValue = title;
            hud.FindProperty("draftNote").objectReferenceValue = note;
            SetArrayProp(hud.FindProperty("cardButtons"), buttons);
            SetArrayProp(hud.FindProperty("cardEdges"), edges);
            SetArrayProp(hud.FindProperty("cardDiscs"), discs);
            SetArrayProp(hud.FindProperty("cardIcons"), icons);
            SetArrayProp(hud.FindProperty("cardTags"), tags);
            SetArrayProp(hud.FindProperty("cardNames"), names);
            SetArrayProp(hud.FindProperty("cardTexts"), texts);
            SetArrayProp(hud.FindProperty("cardPips"), pips);
            SetArrayProp(hud.FindProperty("icons"), ShadowStrikeUIBuilder.DraftIcons());
            hud.FindProperty("rerollButton").objectReferenceValue = reroll;
            hud.FindProperty("rerollText").objectReferenceValue = rerollText;
            hud.FindProperty("skipButton").objectReferenceValue = skip;
            hud.FindProperty("skipText").objectReferenceValue = skipText;
        }

        // The summary at a run's end and the records page: each a dimmed screen with a card of words and one way out.
        private static void BuildPages(Transform safe, SerializedObject hud)
        {
            GameObject summary = BuildPage("RunSummary", safe, "CONTINUE", out TMP_Text title, out TMP_Text body, out Button onward);
            hud.FindProperty("summaryRoot").objectReferenceValue = summary;
            hud.FindProperty("summaryTitle").objectReferenceValue = title;
            hud.FindProperty("summaryText").objectReferenceValue = body;
            hud.FindProperty("summaryButton").objectReferenceValue = onward;
            summary.SetActive(false);

            Transform draft = safe.Find("Draft/Page");
            Button open = DraftButton("Records", draft, new Vector2(0.28f, 0.035f), new Vector2(0.72f, 0.105f), UITheme.PanelRaised, out TMP_Text openText);
            openText.text = "RECORDS";
            hud.FindProperty("recordsButton").objectReferenceValue = open;

            GameObject records = BuildPage("RecordsPage", safe, "BACK", out TMP_Text heading, out TMP_Text list, out Button back);
            heading.text = "RECORDS";
            hud.FindProperty("recordsRoot").objectReferenceValue = records;
            hud.FindProperty("recordsText").objectReferenceValue = list;
            hud.FindProperty("recordsBack").objectReferenceValue = back;
            records.SetActive(false);
        }

        private static GameObject BuildPage(string name, Transform safe, string way, out TMP_Text title, out TMP_Text body, out Button button)
        {
            TMP_FontAsset font = LoadTmpFont();
            GameObject screen = CreateRect(name, safe, new Vector2(-0.1f, -0.1f), new Vector2(1.1f, 1.1f));
            screen.AddComponent<Image>().color = new Color(0.02f, 0.015f, 0.02f, 0.99f); // also stops taps reaching what is behind
            Transform page = CreateRect("Page", screen.transform, new Vector2(1f / 12f, 1f / 12f), new Vector2(11f / 12f, 11f / 12f)).transform;

            title = CreateHudText("Title", page, font, string.Empty, 68, new Vector2(0.04f, 0.87f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center, UITheme.Gold);
            body = CreateHudText("Body", page, font, string.Empty, 36, new Vector2(0.07f, 0.15f), new Vector2(0.93f, 0.85f), TextAlignmentOptions.Top, Color.white);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 22f;
            body.fontSizeMax = 36f;
            button = DraftButton("Way", page, new Vector2(0.25f, 0.045f), new Vector2(0.75f, 0.12f), UITheme.Crimson, out TMP_Text label);
            label.text = way;
            return screen;
        }

        private static Button DraftButton(string name, Transform parent, Vector2 from, Vector2 to, Color colour, out TMP_Text label)
        {
            GameObject obj = CreateRect(name, parent, from, to);
            Rounded(obj).color = colour;
            label = CreateHudText("Label", obj.transform, LoadTmpFont(), string.Empty, 34, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), TextAlignmentOptions.Center, Color.white);
            Button button = obj.AddComponent<Button>();
            obj.AddComponent<PressFeedback>();
            return button;
        }

        // The dark, ragged plate behind bars, badges and cards.
        private static Image Inked(GameObject obj)
        {
            Image image = obj.AddComponent<Image>();
            image.sprite = ShadowStrikeUIBuilder.Ink;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.4f;
            return image;
        }

        // Room for a bar's fill, so that the plate's edge shows round it.
        private static Transform Inside(GameObject bar, float by)
        {
            GameObject inner = CreateRect("Inside", bar.transform, Vector2.zero, Vector2.one);
            Inset(inner, by);
            return inner.transform;
        }

        private static Image Rounded(GameObject obj)
        {
            Image image = obj.AddComponent<Image>();
            image.sprite = ShadowStrikeUIBuilder.Rounded;
            image.type = Image.Type.Sliced;
            return image;
        }

        private static void Inset(GameObject obj, float by)
        {
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.offsetMin = new Vector2(by, by);
            rect.offsetMax = new Vector2(-by, -by);
        }

        private static void PlaceLeft(RectTransform rect, float x)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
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
            txt.fontStyle = FontStyles.Normal; // the font itself is heavy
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

