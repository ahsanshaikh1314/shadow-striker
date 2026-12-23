using System.Collections.Generic;
using ShadowStrike.Core;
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
    /// Builds MainMenu and hand-crafted Levels 01-10 following Section 7's difficulty curve,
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
            public GameObject BossSentinelPrefab;
            public GameObject BossPrefab;
            public GameObject StaticLaserPrefab;
            public GameObject OscillatingLaserPrefab;
            public GameObject HidingSpotPrefab;
            public int ObstacleLayer;
        }

        [MenuItem("Shadow Strike/3. Build MainMenu & Levels 01-10", false, 22)]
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

            for (int level = 1; level <= 10; level++)
            {
                string levelPath = $"{ScenesRoot}/Level_{level:D2}.unity";
                BuildLevelScene(level, levelPath, registry);
                buildScenes.Add(new EditorBuildSettingsScene(levelPath, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Built MainMenu + Levels 01-10 and updated EditorBuildSettings.");
        }

        private static void BuildMainMenuScene(string scenePath, LevelRegistry registry)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TMP_FontAsset uiFont = ShadowStrikeAssetBuilder.GetOrCreateTmpFont();

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            Camera cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);

            CreateEventSystem();

            GameObject canvasObj = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject safe = CreateRect("SafeArea", canvasObj.transform, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeAreaFitter>();

            // Main Panel
            GameObject mainPanel = CreateRect("MainPanel", safe.transform, Vector2.zero, Vector2.one);
            CreateAnchoredLabel("Title", mainPanel.transform, uiFont, "SHADOW STRIKE", 78,
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.84f), Color.white);
            CreateAnchoredLabel("Subtitle", mainPanel.transform, uiFont, "STEALTH ASSASSIN", 34,
                new Vector2(0.1f, 0.61f), new Vector2(0.9f, 0.68f), new Color(0.85f, 0.28f, 0.32f, 1f));

            Button playBtn = CreateMenuButton("PlayButton", mainPanel.transform, uiFont, "PLAY", new Vector2(0f, 60f), new Vector2(540f, 125f), new Color(0.18f, 0.65f, 0.52f, 1f));
            Button levelsBtn = CreateMenuButton("LevelSelectButton", mainPanel.transform, uiFont, "LEVEL SELECT", new Vector2(0f, -100f), new Vector2(540f, 115f), new Color(0.24f, 0.30f, 0.40f, 1f));
            Button fpsBtn = CreateMenuButton("FpsToggleButton", mainPanel.transform, uiFont, "FPS: 30", new Vector2(0f, -250f), new Vector2(420f, 92f), new Color(0.22f, 0.28f, 0.36f, 1f));
            Button resetBtn = CreateMenuButton("ResetProgressButton", mainPanel.transform, uiFont, "RESET PROGRESS", new Vector2(0f, -380f), new Vector2(420f, 90f), new Color(0.32f, 0.22f, 0.24f, 1f));

            // Level Select Panel (responsive header + scrollable grid + bottom back button)
            GameObject levelSelectPanel = CreateRect("LevelSelectPanel", safe.transform, Vector2.zero, Vector2.one);
            CreateAnchoredLabel("SelectTitle", levelSelectPanel.transform, uiFont, "SELECT CONTRACT", 54,
                new Vector2(0.06f, 0.87f), new Vector2(0.94f, 0.96f), Color.white);

            GameObject scrollObj = CreateRect("LevelScrollView", levelSelectPanel.transform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.85f));
            ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            GameObject viewportObj = CreateRect("Viewport", scrollObj.transform, Vector2.zero, Vector2.one);
            viewportObj.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportObj.GetComponent<RectTransform>();

            GameObject gridObj = CreateRect("LevelGrid", viewportObj.transform, new Vector2(0f, 1f), new Vector2(1f, 1f));
            RectTransform gridRect = gridObj.GetComponent<RectTransform>();
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.sizeDelta = new Vector2(0f, 0f);
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(410f, 185f);
            grid.spacing = new Vector2(30f, 28f);
            grid.padding = new RectOffset(16, 16, 16, 16);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            ContentSizeFitter csf = gridObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = gridRect;

            Button backBtn = CreateMenuButton("BackButton", levelSelectPanel.transform, uiFont, "BACK", Vector2.zero, new Vector2(420f, 100f), new Color(0.24f, 0.28f, 0.36f, 1f));
            RectTransform backRect = backBtn.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0.5f, 0.03f);
            backRect.anchorMax = new Vector2(0.5f, 0.03f);
            backRect.pivot = new Vector2(0.5f, 0f);
            backRect.anchoredPosition = Vector2.zero;
            levelSelectPanel.SetActive(false);

            MainMenuController controller = canvasObj.AddComponent<MainMenuController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("levelRegistry").objectReferenceValue = registry;
            so.FindProperty("uiFont").objectReferenceValue = uiFont;
            so.FindProperty("mainPanel").objectReferenceValue = mainPanel;
            so.FindProperty("levelSelectPanel").objectReferenceValue = levelSelectPanel;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("openLevelSelectButton").objectReferenceValue = levelsBtn;
            so.FindProperty("fpsToggleButton").objectReferenceValue = fpsBtn;
            so.FindProperty("fpsToggleLabel").objectReferenceValue = fpsBtn.GetComponentInChildren<TMP_Text>();
            so.FindProperty("resetProgressButton").objectReferenceValue = resetBtn;
            so.FindProperty("backToMainButton").objectReferenceValue = backBtn;
            so.FindProperty("levelButtonContainer").objectReferenceValue = gridObj.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildLevelScene(int levelNumber, string scenePath, LevelRegistry registry)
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
                BossSentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Boss_Sentinel.prefab"),
                BossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Boss.prefab"),
                StaticLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Static.prefab"),
                OscillatingLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Oscillating.prefab"),
                HidingSpotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/HidingSpot.prefab"),
                ObstacleLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle)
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
            gmSo.FindProperty("currentLevelNumber").intValue = levelNumber;
            gmSo.FindProperty("totalLevels").intValue = 10;
            gmSo.FindProperty("levelRegistry").objectReferenceValue = registry;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            AudioSource sfx = gmObj.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            SerializedObject audioSo = new SerializedObject(gmObj.GetComponent<AudioManager>());
            audioSo.FindProperty("sfxSource").objectReferenceValue = sfx;
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            // HUD + EventSystem
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/GameHUD.prefab");
            GameObject hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            VirtualJoystick joystick = hudObj.GetComponentInChildren<VirtualJoystick>(true);
            CreateEventSystem();

            // Spawn Player
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Player.prefab");
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.transform.position = new Vector3(0f, 0f, 2f);
            SerializedObject playerSo = new SerializedObject(playerObj.GetComponent<PlayerController>());
            playerSo.FindProperty("joystick").objectReferenceValue = joystick;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            // Main Camera (fixed ~60 deg angled top-down)
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(TopDownCameraFollow));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
            TopDownCameraFollow camFollow = camObj.GetComponent<TopDownCameraFollow>();
            SerializedObject camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camFollow.SnapToTarget();

            PopulateLevelLayout(levelNumber, ctx);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void PopulateLevelLayout(int level, LevelContext ctx)
        {
            switch (level)
            {
                case 1: // Movement & back-arc auto-kill with one Sentinel + Boss
                    BuildCorridorBounds(ctx, 10f, 24f);
                    AddCrate(ctx, new Vector3(-2.0f, 0.9f, 9f), new Vector3(3.6f, 1.8f, 1.4f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(1.8f, 0f, 10.5f), 0f);
                    SpawnGuard(ctx.BossSentinelPrefab, ctx, new Vector3(0f, 0f, 19.5f), 0f);
                    break;

                case 2: // Patrol timing with Sentinels
                    BuildCorridorBounds(ctx, 10f, 28f);
                    AddCrate(ctx, new Vector3(2.2f, 0.9f, 8.5f), new Vector3(3.5f, 1.8f, 1.5f));
                    AddCrate(ctx, new Vector3(-2.2f, 0.9f, 16.5f), new Vector3(3.5f, 1.8f, 1.5f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-2.5f, 0f, 11.5f), 90f,
                        new Vector3(-2.5f, 0f, 11.5f), new Vector3(2.5f, 0f, 11.5f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(2.5f, 0f, 19.5f), -90f,
                        new Vector3(2.5f, 0f, 19.5f), new Vector3(-2.5f, 0f, 19.5f));
                    SpawnGuard(ctx.BossSentinelPrefab, ctx, new Vector3(0f, 0f, 24.5f), 0f);
                    break;

                case 3: // Introduce static lasers
                    BuildCorridorBounds(ctx, 10f, 30f);
                    AddCrate(ctx, new Vector3(-2.8f, 0.9f, 10f), new Vector3(2.8f, 1.8f, 1.6f));
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(1.5f, 0f, 8.5f), 90f);
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(-1.5f, 0f, 16.5f), 90f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 20.5f), 180f,
                        new Vector3(-2.5f, 0f, 20.5f), new Vector3(2.5f, 0f, 20.5f));
                    SpawnGuard(ctx.BossSentinelPrefab, ctx, new Vector3(0f, 0f, 26f), 0f);
                    break;

                case 4: // Introduce oscillating lasers
                    BuildCorridorBounds(ctx, 11f, 32f);
                    SpawnLaser(ctx.OscillatingLaserPrefab, ctx, new Vector3(0f, 0f, 9f), 90f);
                    AddCrate(ctx, new Vector3(0f, 0.9f, 14.5f), new Vector3(2.6f, 1.8f, 2.2f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-2.8f, 0f, 16f), 0f,
                        new Vector3(-2.8f, 0f, 12f), new Vector3(-2.8f, 0f, 19f));
                    SpawnLaser(ctx.OscillatingLaserPrefab, ctx, new Vector3(0f, 0f, 22f), 90f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(2.5f, 0f, 25f), -90f);
                    SpawnGuard(ctx.BossSentinelPrefab, ctx, new Vector3(0f, 0f, 28.5f), 0f);
                    break;

                case 5: // Introduce Gunner + dash-to-cover
                    BuildCorridorBounds(ctx, 12f, 34f);
                    AddCrate(ctx, new Vector3(-2.2f, 0.9f, 8.5f), new Vector3(2.2f, 1.8f, 2.0f));
                    AddCrate(ctx, new Vector3(2.2f, 0.9f, 14.5f), new Vector3(2.2f, 1.8f, 2.0f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(0f, 0f, 18.5f), 180f);
                    AddCrate(ctx, new Vector3(-2.5f, 0.9f, 22.5f), new Vector3(2.8f, 1.8f, 1.6f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(2.4f, 0f, 24.5f), 180f);
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 30f), 180f,
                        new Vector3(-2.2f, 0f, 30f), new Vector3(2.2f, 0f, 30f));
                    break;

                case 6: // Introduce Hiding Spots
                    BuildCorridorBounds(ctx, 12f, 34f);
                    SpawnHidingSpot(ctx, new Vector3(-2.8f, 0f, 7.5f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 12.5f), 180f,
                        new Vector3(-3.0f, 0f, 12.5f), new Vector3(3.0f, 0f, 12.5f));
                    SpawnHidingSpot(ctx, new Vector3(2.8f, 0f, 17f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(-1.5f, 0f, 22.5f), 180f);
                    AddCrate(ctx, new Vector3(2.4f, 0.9f, 24f), new Vector3(2.4f, 1.8f, 1.8f));
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 30f), 180f,
                        new Vector3(-2f, 0f, 30f), new Vector3(2f, 0f, 30f));
                    break;

                case 7: // Mix: Crossfire
                    BuildCorridorBounds(ctx, 13f, 36f);
                    AddCrate(ctx, new Vector3(0f, 0.9f, 8.5f), new Vector3(2.4f, 1.8f, 2.0f));
                    SpawnHidingSpot(ctx, new Vector3(-3.6f, 0f, 10.5f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(-3.2f, 0f, 16.5f), 180f);
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(3.2f, 0f, 16.5f), 180f);
                    AddCrate(ctx, new Vector3(0f, 0.9f, 21f), new Vector3(3.2f, 1.8f, 1.8f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 26f), 180f,
                        new Vector3(-3.5f, 0f, 26f), new Vector3(3.5f, 0f, 26f));
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 32f), 180f,
                        new Vector3(-2.8f, 0f, 32f), new Vector3(2.8f, 0f, 32f));
                    break;

                case 8: // Mix: Laser Gauntlet
                    BuildCorridorBounds(ctx, 13f, 38f);
                    SpawnLaser(ctx.OscillatingLaserPrefab, ctx, new Vector3(0f, 0f, 8f), 90f);
                    SpawnHidingSpot(ctx, new Vector3(-3.6f, 0f, 12f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 15.5f), 180f,
                        new Vector3(-3.5f, 0f, 15.5f), new Vector3(3.5f, 0f, 15.5f));
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(2.4f, 0f, 20f), 90f);
                    AddCrate(ctx, new Vector3(-2.6f, 0.9f, 21.5f), new Vector3(2.4f, 1.8f, 1.8f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(2.5f, 0f, 26f), 180f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-2.5f, 0f, 28f), 90f);
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 34f), 180f,
                        new Vector3(-2.5f, 0f, 34f), new Vector3(2.5f, 0f, 34f));
                    break;

                case 9: // Mix: Inner Sanctum
                    BuildCorridorBounds(ctx, 14f, 40f);
                    AddCrate(ctx, new Vector3(-3.2f, 0.9f, 8f), new Vector3(2.6f, 1.8f, 1.8f));
                    AddCrate(ctx, new Vector3(3.2f, 0.9f, 8f), new Vector3(2.6f, 1.8f, 1.8f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 12.5f), 180f,
                        new Vector3(-3.5f, 0f, 12.5f), new Vector3(3.5f, 0f, 12.5f));
                    SpawnLaser(ctx.OscillatingLaserPrefab, ctx, new Vector3(0f, 0f, 17f), 90f);
                    SpawnHidingSpot(ctx, new Vector3(4.2f, 0f, 20.5f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(-3.4f, 0f, 24f), 160f);
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(3.4f, 0f, 24f), -160f);
                    AddCrate(ctx, new Vector3(0f, 0.9f, 27.5f), new Vector3(3.0f, 1.8f, 2.0f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 31.5f), 180f,
                        new Vector3(-4f, 0f, 31.5f), new Vector3(4f, 0f, 31.5f));
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 36.5f), 180f,
                        new Vector3(-3f, 0f, 36.5f), new Vector3(3f, 0f, 36.5f));
                    break;

                case 10: // Boss-focused finale (<= 7 guards total)
                    BuildCorridorBounds(ctx, 14f, 42f);
                    SpawnHidingSpot(ctx, new Vector3(-4.2f, 0f, 8f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(0f, 0f, 11.5f), 180f,
                        new Vector3(-4f, 0f, 11.5f), new Vector3(4f, 0f, 11.5f));
                    SpawnLaser(ctx.OscillatingLaserPrefab, ctx, new Vector3(0f, 0f, 16f), 90f);
                    AddCrate(ctx, new Vector3(-3f, 0.9f, 20.5f), new Vector3(2.6f, 1.8f, 2.0f));
                    AddCrate(ctx, new Vector3(3f, 0.9f, 20.5f), new Vector3(2.6f, 1.8f, 2.0f));
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(-3.5f, 0f, 25f), 180f);
                    SpawnGuard(ctx.GunnerPrefab, ctx, new Vector3(3.5f, 0f, 25f), 180f);
                    SpawnHidingSpot(ctx, new Vector3(4.2f, 0f, 29.5f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-2.8f, 0f, 32f), 90f,
                        new Vector3(-4f, 0f, 32f), new Vector3(1.5f, 0f, 32f));
                    AddCrate(ctx, new Vector3(0f, 0.9f, 34f), new Vector3(3.0f, 1.8f, 1.8f));
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 38f), 180f,
                        new Vector3(-3.5f, 0f, 38f), new Vector3(3.5f, 0f, 38f));
                    break;
            }
        }

        private static void BuildCorridorBounds(LevelContext ctx, float width, float length)
        {
            float halfW = width * 0.5f;
            float centerZ = length * 0.5f;

            // Floor
            GameObject floor = new GameObject("Floor", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            floor.transform.SetParent(ctx.EnvironmentRoot, false);
            floor.transform.position = new Vector3(0f, -0.25f, centerZ);
            floor.transform.localScale = new Vector3(width + 1f, 0.5f, length + 1f);
            floor.GetComponent<MeshFilter>().sharedMesh = ctx.FloorMesh;
            MeshRenderer mr = floor.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ctx.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);

            // Perimeter walls (Obstacle layer)
            AddWall(ctx, "Wall_Left", new Vector3(-halfW - 0.5f, 1.25f, centerZ), new Vector3(1f, 2.5f, length + 2f));
            AddWall(ctx, "Wall_Right", new Vector3(halfW + 0.5f, 1.25f, centerZ), new Vector3(1f, 2.5f, length + 2f));
            AddWall(ctx, "Wall_Back", new Vector3(0f, 1.25f, -0.5f), new Vector3(width + 2f, 2.5f, 1f));
            AddWall(ctx, "Wall_Front", new Vector3(0f, 1.25f, length + 0.5f), new Vector3(width + 2f, 2.5f, 1f));
        }

        private static void AddWall(LevelContext ctx, string name, Vector3 pos, Vector3 scale)
        {
            GameObject wall = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            wall.transform.SetParent(ctx.EnvironmentRoot, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.layer = ctx.ObstacleLayer;
            wall.GetComponent<MeshFilter>().sharedMesh = ctx.WallMesh;
            MeshRenderer mr = wall.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ctx.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(wall, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }

        private static void AddCrate(LevelContext ctx, Vector3 pos, Vector3 scale)
        {
            GameObject crate = new GameObject("CoverObstacle", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            crate.transform.SetParent(ctx.EnvironmentRoot, false);
            crate.transform.position = pos;
            crate.transform.localScale = scale;
            crate.layer = ctx.ObstacleLayer;
            crate.GetComponent<MeshFilter>().sharedMesh = ctx.CrateMesh;
            MeshRenderer mr = crate.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ctx.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(crate, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }

        private static void SpawnGuard(GameObject prefab, LevelContext ctx, Vector3 position, float yawDegrees, params Vector3[] waypointPositions)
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
        }

        private static void SpawnLaser(GameObject prefab, LevelContext ctx, Vector3 position, float yawDegrees)
        {
            GameObject laserObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ctx.GameplayRoot);
            laserObj.transform.position = position;
            laserObj.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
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

        private static void CreateAnchoredLabel(string name, Transform parent, TMP_FontAsset font, string textValue, int maxSize, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject obj = CreateRect(name, parent, anchorMin, anchorMax);
            TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = textValue;
            txt.fontSize = maxSize;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 20;
            txt.fontSizeMax = maxSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = color;
        }

        private static void CreateLabel(string name, Transform parent, TMP_FontAsset font, string textValue, int size, Vector2 pos, Vector2 rectSize, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;

            TextMeshProUGUI txt = obj.GetComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = textValue;
            txt.fontSize = size;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = color;
        }

        private static Button CreateMenuButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 pos, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            obj.GetComponent<Image>().color = color;

            CreateLabel("Label", obj.transform, font, label, 36, Vector2.zero, size, Color.white);
            return obj.GetComponent<Button>();
        }
    }
}
