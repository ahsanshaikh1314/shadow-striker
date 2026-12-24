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
            public GameObject HunterPrefab;
            public GameObject BossSentinelPrefab;
            public GameObject BossPrefab;
            public GameObject StaticLaserPrefab;
            public GameObject OscillatingLaserPrefab;
            public GameObject HidingSpotPrefab;
            public int ObstacleLayer;
            public float HalfWidth;
            public float Length;
            public float LastGateZ;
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

            // Keep endless mode in the build if its scene has already been generated.
            string endlessPath = ShadowStrikeEndlessBuilder.EndlessScenePath;
            if (System.IO.File.Exists(endlessPath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(endlessPath, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Built MainMenu + Levels 01-10 and updated EditorBuildSettings.");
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
                HunterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Hunter.prefab"),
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
            playerObj.transform.position = new Vector3(0f, 0f, 2f);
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

            PopulateLevelLayout(levelNumber, ctx);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void PopulateLevelLayout(int level, LevelContext ctx)
        {
            // Every level is a floor plan 11 m wide: rooms with offset doorways, split lanes, corners and
            // pillars. AcrossWall runs left to right, AlongWall runs toward the far end. Gates are the
            // full-width room dividers, and every boss needs a timed approach.
            switch (level)
            {
                case 1: // Movement and the back-arc kill: one doorway at a time
                    BuildCorridorBounds(ctx, 11f, 22f);
                    AcrossWall(ctx, 5.5f, -5.5f, 1f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 3f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 9f, -5.5f, -3f);
                    AlongWall(ctx, -1f, 9f, 11.5f);
                    SpawnLookout(ctx.SentinelPrefab, ctx, new Vector3(2f, 0f, 10.5f), 0f, 0f, 180f);
                    AcrossWall(ctx, 9f, 4f, 5.5f);
                    AddGate(ctx, 14f, -2.5f, 3f);
                    AlongWall(ctx, 1.5f, 16f, 19f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 16f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossSentinelPrefab, ctx, new Vector3(-1.5f, 0f, 19f), 0f, 0f, 180f);
                    break;

                case 2: // Patrol timing: a screened entry and two lanes
                    BuildCorridorBounds(ctx, 11f, 27f);
                    AcrossWall(ctx, 5.5f, -2.5f, 2.5f);
                    AlongWall(ctx, 2.5f, 3.5f, 5.5f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 7f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 9.5f), 90f,
                        new Vector3(-4f, 0f, 9.5f), new Vector3(4f, 0f, 9.5f));
                    AcrossWall(ctx, 12f, -1.5f, 1.5f);
                    AddGate(ctx, 14f, 2.5f, 3f);
                    AlongWall(ctx, 0f, 16.5f, 21f);
                    AcrossWall(ctx, 18.5f, -5.5f, -4f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-2.2f, 0f, 16f), 0f,
                        new Vector3(-2.2f, 0f, 16f), new Vector3(-2.2f, 0f, 21f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 19f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.SentinelPrefab, ctx, new Vector3(2.8f, 0f, 20.5f), 180f, 0f, -90f);
                    AddGate(ctx, 23f, -2.5f, 3f);
                    AlongWall(ctx, -0.5f, 23f, 24.5f);
                    AddCrate(ctx, new Vector3(4f, 0.9f, 24.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossSentinelPrefab, ctx, new Vector3(1.5f, 0f, 25.5f), 180f, 0f, -90f, 180f, 90f);
                    break;

                case 3: // Static lasers in the doorways
                    BuildCorridorBounds(ctx, 11f, 29f);
                    AcrossWall(ctx, 5f, -5.5f, -2f);
                    AlongWall(ctx, -2f, 3.5f, 5f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 8f, 0f, 5f);
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(0.9f, 0f, 8f), 3.2f);
                    AlongWall(ctx, 1f, 10f, 13f);
                    AcrossWall(ctx, 13f, 1f, 3f);
                    AddCrate(ctx, new Vector3(-3.5f, 0.9f, 11.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 15.5f, -5.5f, -2.5f);
                    SpawnLookout(ctx.SentinelPrefab, ctx, new Vector3(3.8f, 0f, 13f), -90f, 0f, 180f);
                    AlongWall(ctx, -0.5f, 15f, 16.5f);
                    AddGate(ctx, 18f, 0f, 5f);
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(-0.9f, 0f, 18f), 3.2f);
                    AlongWall(ctx, -2f, 19.5f, 22.5f);
                    AcrossWall(ctx, 22.5f, 1.5f, 5.5f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 20.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnGuard(ctx.BossSentinelPrefab, ctx, new Vector3(-3.5f, 0f, 25f), 90f,
                        new Vector3(-3.5f, 0f, 25f), new Vector3(3.5f, 0f, 25f));
                    AddCrate(ctx, new Vector3(-3.8f, 0.9f, 27.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 27.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    break;

                case 4: // Sweeping lasers between rooms
                    BuildCorridorBounds(ctx, 11f, 31f);
                    AcrossWall(ctx, 5f, 2f, 5.5f);
                    AddCrate(ctx, new Vector3(-3.8f, 0.9f, 4.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 8f, 0f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(0f, 0f, 8f), 2.6f, 0.95f, 3f, 0f);
                    AlongWall(ctx, -2f, 11f, 17f);
                    AcrossWall(ctx, 14f, -2f, 0.5f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-3.8f, 0f, 11f), 0f,
                        new Vector3(-3.8f, 0f, 11f), new Vector3(-3.8f, 0f, 17f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 13f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 16.5f, 2.5f, 5.5f);
                    AddGate(ctx, 20f, 0f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(0f, 0f, 20f), 2.6f, 0.95f, 2.6f, 1.3f);
                    AlongWall(ctx, 0.5f, 22f, 25f);
                    AcrossWall(ctx, 25f, -5.5f, -2.5f);
                    AddCrate(ctx, new Vector3(-3.8f, 0.9f, 22.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.SentinelPrefab, ctx, new Vector3(3.8f, 0f, 23f), -90f, 0f, 180f);
                    SpawnLookout(ctx.BossSentinelPrefab, ctx, new Vector3(0f, 0f, 27.5f), 180f, 0f, 120f, -120f);
                    AddCrate(ctx, new Vector3(-3.8f, 0.9f, 29f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 29f), new Vector3(1.2f, 1.8f, 1.2f));
                    break;

                case 5: // First Gunner: break its sight with corners, then flank
                    BuildCorridorBounds(ctx, 11f, 30f);
                    AcrossWall(ctx, 6f, -3f, 2f);
                    AlongWall(ctx, -3f, 6f, 9f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 6f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 10f, 2f, 5.5f);
                    AlongWall(ctx, 0f, 9.5f, 11f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 12f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(0f, 0f, 13.5f), 180f, 0f, 90f, 180f, -90f);
                    AcrossWall(ctx, 15f, -5.5f, -3.5f);
                    AddGate(ctx, 17f, -2f, 3f);
                    AlongWall(ctx, 1.5f, 17f, 21f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 23f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 20.5f), 90f,
                        new Vector3(-4f, 0f, 20.5f), new Vector3(-0.5f, 0f, 20.5f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 19.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 23.5f, 0f, 3f);
                    AddCrate(ctx, new Vector3(4.2f, 0.9f, 25f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 26.5f), 180f, 0f, 90f, 180f, -90f);
                    break;

                case 6: // First Hunter: alcoves to vanish into
                    BuildCorridorBounds(ctx, 11f, 31f);
                    AcrossWall(ctx, 5.5f, -5.5f, -3f);
                    AlongWall(ctx, -3f, 5.5f, 7.5f);
                    SpawnHidingSpot(ctx, new Vector3(-4.4f, 0f, 6.8f));
                    AcrossWall(ctx, 7.5f, 0f, 3f);
                    AlongWall(ctx, 0f, 7.5f, 9.5f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4.4f, 0f, 9.5f), 0f,
                        new Vector3(-4.4f, 0f, 9.5f), new Vector3(-4.4f, 0f, 14.5f));
                    AlongWall(ctx, -2.8f, 10.5f, 14.5f);
                    AcrossWall(ctx, 11.5f, 3f, 5.5f);
                    SpawnLookout(ctx.HunterPrefab, ctx, new Vector3(2.5f, 0f, 13.5f), 180f, 0f, -90f);
                    AddCrate(ctx, new Vector3(-0.5f, 0.9f, 14.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 17f, 1.5f, 3f);
                    AlongWall(ctx, -1.5f, 19f, 23f);
                    AcrossWall(ctx, 23f, -1.5f, 1f);
                    AlongWall(ctx, 3f, 18.5f, 21f);
                    SpawnHidingSpot(ctx, new Vector3(4.4f, 0f, 19.5f));
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(-3.5f, 0f, 21f), 90f, 0f, 90f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 23.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 25f, -2.5f, 3f);
                    SpawnGuard(ctx.BossPrefab, ctx, new Vector3(-3.5f, 0f, 28.5f), 90f,
                        new Vector3(-3.5f, 0f, 28.5f), new Vector3(3.5f, 0f, 28.5f));
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 26.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(0f, 0.9f, 26.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(4f, 0.9f, 26.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    break;

                case 7: // Crossfire: a split hall with a Gunner on each side
                    BuildCorridorBounds(ctx, 11f, 33f);
                    AcrossWall(ctx, 6f, -2.5f, 2.5f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 6f), new Vector3(1.2f, 1.8f, 1.2f));
                    AlongWall(ctx, -3.8f, 8f, 11f);
                    SpawnHidingSpot(ctx, new Vector3(-4.7f, 0f, 9.5f));
                    AcrossWall(ctx, 10.5f, 2.5f, 5.5f);
                    AlongWall(ctx, 0f, 9f, 16f);
                    AcrossWall(ctx, 9f, -1.5f, 1.5f);
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(-3.5f, 0f, 14f), 180f, 0f, -90f);
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(3.5f, 0f, 14f), 90f, 0f, 90f);
                    AddCrate(ctx, new Vector3(3f, 0.9f, 12f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 19f, 0f, 3f);
                    AlongWall(ctx, -2.5f, 20.5f, 23f);
                    AcrossWall(ctx, 23f, -5.5f, -2.5f);
                    AlongWall(ctx, 2f, 20.5f, 22f);
                    SpawnLookout(ctx.HunterPrefab, ctx, new Vector3(3.8f, 0f, 23.5f), -90f, 0f, -90f);
                    AddCrate(ctx, new Vector3(-1f, 0.9f, 24.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 26f, 2.5f, 3f);
                    AlongWall(ctx, -1.5f, 28f, 30f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 29f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(4f, 0.9f, 31f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 30f), 180f, 0f, -90f, 180f, 90f);
                    break;

                case 8: // Laser gauntlet: a zigzag of rooms
                    BuildCorridorBounds(ctx, 11f, 36f);
                    AddCrate(ctx, new Vector3(-3.8f, 0.9f, 4.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 5f, 2f, 5.5f);
                    AddGate(ctx, 7.5f, 0f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(0f, 0f, 7.5f), 2.6f, 0.95f, 2.6f, 0f);
                    SpawnHidingSpot(ctx, new Vector3(-4.6f, 0f, 11f));
                    AlongWall(ctx, -2.8f, 9.5f, 12f);
                    AcrossWall(ctx, 11f, 0f, 3f);
                    AlongWall(ctx, 3f, 11f, 13f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 14.5f), 90f,
                        new Vector3(-4f, 0f, 14.5f), new Vector3(4f, 0f, 14.5f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 10f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 17f, -1.5f, 4.5f);
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(-0.7f, 0f, 17f), 2.9f);
                    AlongWall(ctx, 1f, 18.5f, 24f);
                    AcrossWall(ctx, 21f, -5.5f, -3f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 19.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.HunterPrefab, ctx, new Vector3(3.5f, 0f, 22.5f), 180f, 0f, 90f, 180f, -90f);
                    AcrossWall(ctx, 24.5f, -2f, 1f);
                    AddGate(ctx, 27f, 1f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(1f, 0f, 27f), 2.6f, 0.95f, 2.4f, 0.6f);
                    AlongWall(ctx, -2.5f, 28.5f, 31f);
                    SpawnLookout(ctx.SentinelPrefab, ctx, new Vector3(-4.2f, 0f, 30f), 90f, 0f, 90f);
                    AddCrate(ctx, new Vector3(2.5f, 0.9f, 30f), new Vector3(1.2f, 1.8f, 1.2f));
                    AcrossWall(ctx, 32f, 2.5f, 5.5f);
                    SpawnLookout(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 32.5f), 180f, 0f, 90f, -90f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 33.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    break;

                case 9: // Inner sanctum: courtyard with side chambers
                    BuildCorridorBounds(ctx, 11f, 38f);
                    AcrossWall(ctx, 6f, -5.5f, -1.5f);
                    AlongWall(ctx, -1.5f, 6f, 8f);
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 6f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 10.5f), 90f,
                        new Vector3(-4f, 0f, 10.5f), new Vector3(4f, 0f, 10.5f));
                    AcrossWall(ctx, 12.5f, -1f, 1.5f);
                    AddGate(ctx, 15f, 2.2f, 3f);
                    AlongWall(ctx, -2.5f, 17f, 23f);
                    AcrossWall(ctx, 20f, -5.5f, -4f);
                    AddCrate(ctx, new Vector3(0.5f, 0.9f, 17.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(0.5f, 0.9f, 22.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AlongWall(ctx, 2.5f, 18.5f, 21.5f);
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(-4f, 0f, 21.5f), 90f, 0f, 90f, 180f, 90f);
                    SpawnHidingSpot(ctx, new Vector3(4.6f, 0f, 21f));
                    AddGate(ctx, 25f, -1.5f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(-1.5f, 0f, 25f), 2.6f, 0.95f, 2.6f, 0f);
                    AlongWall(ctx, 1.5f, 26.5f, 29f);
                    SpawnLookout(ctx.HunterPrefab, ctx, new Vector3(4f, 0f, 29f), -90f, 0f, -90f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 30.5f), 90f,
                        new Vector3(-4f, 0f, 30.5f), new Vector3(0f, 0f, 30.5f));
                    AcrossWall(ctx, 28f, -5.5f, -3.5f);
                    AddGate(ctx, 32f, 0f, 3f);
                    AlongWall(ctx, -2.5f, 33.5f, 35.5f);
                    AlongWall(ctx, 2.5f, 33.5f, 35.5f);
                    AddCrate(ctx, new Vector3(-4.2f, 0.9f, 33.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 35.5f), 180f, 0f, 90f, 180f, -90f);
                    break;

                case 10: // Finale: every trick, then a pillared throne room
                    BuildCorridorBounds(ctx, 11f, 42f);
                    SpawnHidingSpot(ctx, new Vector3(-4.6f, 0f, 6.8f));
                    AcrossWall(ctx, 5.5f, -3.5f, -0.5f);
                    AlongWall(ctx, -3.5f, 5.5f, 8f);
                    AcrossWall(ctx, 7.5f, 1f, 4f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(4f, 0f, 10.5f), -90f,
                        new Vector3(4f, 0f, 10.5f), new Vector3(-4f, 0f, 10.5f));
                    AddCrate(ctx, new Vector3(3.8f, 0.9f, 5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 14f, 0f, 4.5f);
                    SpawnSweeper(ctx, new Vector3(0f, 0f, 14f), 2.6f, 0.95f, 2.4f, 0f);
                    AlongWall(ctx, 0f, 17f, 23.5f);
                    AcrossWall(ctx, 19f, -5.5f, -3.5f);
                    AcrossWall(ctx, 19f, 3.5f, 5.5f);
                    AddCrate(ctx, new Vector3(-2f, 0.9f, 17f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(2f, 0.9f, 17f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.GunnerPrefab, ctx, new Vector3(-3.5f, 0f, 22f), 180f, 0f, -90f);
                    SpawnLookout(ctx.HunterPrefab, ctx, new Vector3(3.5f, 0f, 22f), 90f, 0f, 90f);
                    AddGate(ctx, 26f, -2f, 3f);
                    AlongWall(ctx, 2f, 27.5f, 31f);
                    SpawnHidingSpot(ctx, new Vector3(4.6f, 0f, 29f));
                    AcrossWall(ctx, 28f, -1.5f, 0.5f);
                    SpawnGuard(ctx.SentinelPrefab, ctx, new Vector3(-4f, 0f, 30.5f), 90f,
                        new Vector3(-4f, 0f, 30.5f), new Vector3(0f, 0f, 30.5f));
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 27.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddGate(ctx, 33.5f, 0f, 5f);
                    SpawnLaser(ctx.StaticLaserPrefab, ctx, new Vector3(0.9f, 0f, 33.5f), 3.2f);
                    AlongWall(ctx, -2f, 36f, 37.5f);
                    AlongWall(ctx, 2f, 36f, 37.5f);
                    AddCrate(ctx, new Vector3(-4f, 0.9f, 39.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    AddCrate(ctx, new Vector3(4f, 0.9f, 39.5f), new Vector3(1.2f, 1.8f, 1.2f));
                    SpawnLookout(ctx.BossPrefab, ctx, new Vector3(0f, 0f, 39f), 180f, 0f, 90f, -90f);
                    break;
            }
        }

        private static void BuildCorridorBounds(LevelContext ctx, float width, float length)
        {
            float halfW = width * 0.5f;
            ctx.HalfWidth = halfW;
            ctx.Length = length;

            GameObject nav = new GameObject("NavGrid", typeof(NavGrid));
            nav.transform.SetParent(ctx.EnvironmentRoot, false);
            SerializedObject navSo = new SerializedObject(nav.GetComponent<NavGrid>());
            navSo.FindProperty("width").floatValue = width;
            navSo.FindProperty("length").floatValue = length;
            navSo.ApplyModifiedPropertiesWithoutUndo();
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
            // Kept low so the angled camera can still see a player standing against it.
            AddWall(ctx, "Wall_Back", new Vector3(0f, 0.4f, -0.5f), new Vector3(width + 2f, 0.8f, 1f));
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

        private const float WallThickness = 0.5f;
        // Lower than the outer walls so the angled camera can see over them.
        private const float InteriorWallHeight = 1.5f;

        private static void AcrossWall(LevelContext ctx, float z, float fromX, float toX)
        {
            AddWall(ctx, "Wall_Across", new Vector3((fromX + toX) * 0.5f, InteriorWallHeight * 0.5f, z),
                new Vector3(toX - fromX + WallThickness, InteriorWallHeight, WallThickness));
        }

        private static void AlongWall(LevelContext ctx, float x, float fromZ, float toZ)
        {
            AddWall(ctx, "Wall_Along", new Vector3(x, InteriorWallHeight * 0.5f, (fromZ + toZ) * 0.5f),
                new Vector3(WallThickness, InteriorWallHeight, toZ - fromZ + WallThickness));
        }

        // A low wall across the corridor with one opening. Low enough to see over, tall enough to block sight.
        private static void AddGate(LevelContext ctx, float z, float gapCenterX, float gapWidth)
        {
            ctx.LastGateZ = Mathf.Max(ctx.LastGateZ, z);
            float leftEdge = gapCenterX - gapWidth * 0.5f;
            float rightEdge = gapCenterX + gapWidth * 0.5f;
            AddGateSegment(ctx, -ctx.HalfWidth, leftEdge, z);
            AddGateSegment(ctx, rightEdge, ctx.HalfWidth, z);
        }

        private static void AddGateSegment(LevelContext ctx, float fromX, float toX, float z)
        {
            float width = toX - fromX;
            if (width > 0.01f)
            {
                AddWall(ctx, "Wall_Gate", new Vector3((fromX + toX) * 0.5f, 0.8f, z), new Vector3(width, 1.6f, 0.8f));
            }
        }

        /// <summary>A stationary guard that cycles through yaw offsets from its spawn heading.</summary>
        private static void SpawnLookout(GameObject prefab, LevelContext ctx, Vector3 position, float yawDegrees, params float[] headings)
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

            ConfineBossToRoom(guardObj, ctx);
            return guardObj;
        }

        // The boss room is everything behind the last gate. Gates are listed before the boss in each level.
        private static void ConfineBossToRoom(GameObject guardObj, LevelContext ctx)
        {
            HunterGuard boss = guardObj.GetComponent<HunterGuard>();
            if (boss == null || !boss.IsBoss)
            {
                return;
            }

            SerializedObject so = new SerializedObject(boss);
            so.FindProperty("confineToRoom").boolValue = true;
            so.FindProperty("roomMinZ").floatValue = ctx.LastGateZ + 1f;
            so.FindProperty("roomMaxZ").floatValue = ctx.Length - 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();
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

        private static void SpawnSweeper(LevelContext ctx, Vector3 position, float length, float amplitude, float period, float phase)
        {
            GameObject laserObj = SpawnLaser(ctx.OscillatingLaserPrefab, ctx, position, length);
            SerializedObject so = new SerializedObject(laserObj.GetComponent<LaserHazard>());
            so.FindProperty("oscillationOffset").vector3Value = new Vector3(amplitude, 0f, 0f);
            so.FindProperty("oscillationPeriod").floatValue = period;
            so.FindProperty("phaseOffsetSeconds").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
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
