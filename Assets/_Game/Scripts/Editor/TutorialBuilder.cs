using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ShadowStrike.Editor.UiKit;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Builds Tutorial.unity: a short corridor of rooms in endless mode's first colours, the HUD with the dash,
    /// and what TutorialDirector says over it. Needs the prefabs and endless mode's looks built first.
    /// </summary>
    internal static class TutorialBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Tutorial.unity";

        // In LevelPlan's notation. A room to each lesson, south to north.
        private const string Plan = @"spawn 0 1.5
            room move -4 4 0 8
            room strike -4 4 8 18
            room steam -4 4 18 30
            room chime -4 4 30 44
            room dash -4 4 44 54
            room super -4 4 54 66
            door move strike 0 2.5
            door strike steam 0 2.5
            door steam chime 0 2.5
            door chime dash 0 2.5
            door dash super 0 2.5
            look S 1.5 14.5 N
            hide -2.5 22
            walk S -3 23.5 3 23.5
            look S 0 40 S
            box -2.6 33 1.2 1.2
            box 2.6 33 1.2 1.2
            laser 0 49 7.6
            look S -1 59.3 N
            look S 1 59.3 N
            look S 0 60.2 N";

        private static readonly float[] GateLines = { 8f, 18f, 30f, 44f, 54f };

        public static void Build()
        {
            AssetDatabase.SaveAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LevelPlan plan = LevelPlan.Parse(1, Plan);
            ZoneLook look = EndlessRoomBuilder.BuildLooks()[0];

            Light sun = new GameObject("Directional Light", typeof(Light), typeof(UniversalAdditionalLightData)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.color = look.light;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            // The game, as a level has it: no boss to kill and nothing to win.
            GameObject gmObj = new GameObject("GameManager", typeof(GameManager), typeof(AudioManager));
            var gm = new SerializedObject(gmObj.GetComponent<GameManager>());
            gm.FindProperty("currentLevelNumber").intValue = 1;
            gm.FindProperty("totalLevels").intValue = LevelProgress.LevelCount;
            gm.FindProperty("levelRegistry").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<LevelRegistry>($"{ShadowStrikeAssetBuilder.DataRoot}/LevelRegistry.asset");
            gm.FindProperty("winOnBossKill").boolValue = false;
            gm.ApplyModifiedPropertiesWithoutUndo();
            ShadowStrikeLevelBuilder.WireGameAudio(gmObj);

            GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(PlanGeometry.Prefab("GameHUD"));
            ShadowStrikeLevelBuilder.CreateEventSystem();

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(PlanGeometry.Prefab("Player"));
            player.transform.position = new Vector3(plan.SpawnX, 0f, plan.SpawnZ);
            var body = new SerializedObject(player.GetComponent<PlayerController>());
            body.FindProperty("joystick").objectReferenceValue = hud.GetComponentInChildren<VirtualJoystick>(true);
            body.ApplyModifiedPropertiesWithoutUndo();
            ShadowStrikeEndlessBuilder.AddDash(player);

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(TopDownCameraFollow), typeof(GlowSetting));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            cam.fieldOfView = CameraConfig.FieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = look.background;
            var follow = new SerializedObject(camObj.GetComponent<TopDownCameraFollow>());
            follow.FindProperty("target").objectReferenceValue = player.transform;
            follow.ApplyModifiedPropertiesWithoutUndo();
            camObj.GetComponent<TopDownCameraFollow>().SnapToTarget();
            Volume glow = new GameObject("Glow", typeof(Volume)).GetComponent<Volume>();
            glow.isGlobal = true;
            glow.sharedProfile = ShadowStrikeEndlessBuilder.GlowProfile();

            Transform shell = new GameObject("Environment").transform;
            Transform things = new GameObject("Gameplay").transform;
            var geometry = new PlanGeometry(shell, things, moves: false);
            geometry.Nav(plan);
            geometry.Floors(plan);
            foreach (LevelPlan.Wall wall in plan.Walls) geometry.Wall(wall);
            foreach (LevelPlan.Box box in plan.Boxes) geometry.Crate(box);
            foreach (LevelPlan.Item spot in plan.HidingSpots) geometry.Vent(spot);
            GameObject beam = geometry.Beam(plan.Lasers[0]);
            foreach (Renderer part in shell.GetComponentsInChildren<Renderer>(true))
            {
                if (part.sharedMaterial == geometry.SharedMat) part.sharedMaterial = look.rooms;
                else if (part.sharedMaterial == geometry.GroundMat) part.sharedMaterial = look.ground;
            }

            var guards = new List<GuardBase>();
            foreach (LevelPlan.Guard planned in plan.Guards) guards.Add(Guard(planned, things));

            // The gates look and stop sight as endless mode's do.
            Material bars = ShadowStrikeAssetBuilder.CreateUnlitMaterial("Mat_Endless_Barrier.mat", new Color(1f, 0.16f, 0.2f, 0.32f), transparent: true);
            var gates = new GameObject[GateLines.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                gates[i] = PlanGeometry.Primitive($"Gate_{i + 1}", PrimitiveType.Cube, things, bars, new Vector3(0f, 0.8f, GateLines[i]), new Vector3(2.5f, 1.6f, 0.36f));
                gates[i].AddComponent<BoxCollider>();
                gates[i].GetComponent<MeshFilter>().sharedMesh = StageKit.Barrier();
                gates[i].layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            }

            TutorialDirector director = Interface(hud.transform);
            Set(director, "gates", gates);
            Set(director, "strikeGuard", guards[0]);
            Set(director, "steamGuard", guards[1]);
            Set(director, "chimeGuard", guards[2]);
            Set(director, "superGuards", new[] { guards[3], guards[4], guards[5] });
            Set(director, "beam", beam.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Register();
        }

        // A warden at its post, or walking its round.
        private static GuardBase Guard(LevelPlan.Guard planned, Transform parent)
        {
            GameObject guard = (GameObject)PrefabUtility.InstantiatePrefab(PlanGeometry.Prefab("Guard_Sentinel"), parent);
            guard.transform.SetPositionAndRotation(new Vector3(planned.X, 0f, planned.Z), Quaternion.Euler(0f, planned.Yaw, 0f));
            GuardBase component = guard.GetComponent<GuardBase>();
            if (planned.Waypoints.Count > 0)
            {
                Transform round = new GameObject($"{guard.name}_Waypoints").transform;
                round.SetParent(parent, false);
                foreach (float[] point in planned.Waypoints)
                {
                    Transform spot = new GameObject("WP").transform;
                    spot.SetParent(round, false);
                    spot.position = new Vector3(point[0], 0f, point[1]);
                }
                var so = new SerializedObject(component);
                so.FindProperty("waypointContainer").objectReferenceValue = round;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return component;
        }

        // ------------------------------------------------------------------------------------ what is said over it

        private static TutorialDirector Interface(Transform gameHud)
        {
            UiKit.Prepare();
            GameObject canvas = UiKit.Canvas("TutorialHUD", 30);
            TutorialDirector director = canvas.AddComponent<TutorialDirector>();
            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            Image prompt = Notice("Prompt", safe, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(1000f, 200f));
            prompt.gameObject.AddComponent<PopIn>();
            Set(director, "prompt", prompt.gameObject);
            Set(director, "promptTitle", Words("Title", prompt.transform, string.Empty, 68f, UITheme.Gold, Center, new Vector2(0f, 34f), new Vector2(880f, 80f), spacing: 10f));
            TMP_Text promptLine = Words("Line", prompt.transform, string.Empty, 36f, UITheme.Text, Center, new Vector2(0f, -48f), new Vector2(900f, 84f));
            promptLine.textWrappingMode = TextWrappingModes.Normal;
            Set(director, "promptLine", promptLine);

            Image ring = Picture("Pointer", safe,
                Shape("ui_pointer_ring", 256, (x, y) => x * x + y * y <= 0.98f && x * x + y * y >= 0.82f), UITheme.Gold, Center, Vector2.zero, Vector2.one * 262f);
            Set(director, "pointer", ring.rectTransform);

            Set(director, "dashButton", EndlessHudBuilder.Dash(safe));
            Set(director, "chimeButton", (RectTransform)gameHud.Find("SafeArea/ChimeButton"));
            Set(director, "superButton", (RectTransform)gameHud.Find("SafeArea/SuperButton"));
            ring.transform.SetAsLastSibling();


            // The welcome
            RectTransform intro = Page("Intro", safe);
            Backdrop(intro, 0.94f);
            Words("TitleTop", intro, "SHADOW", 150f, UITheme.Text, Center, new Vector2(0f, 430f), new Vector2(1000f, 160f), spacing: 10f);
            Words("TitleBottom", intro, "STRIKE", 62f, UITheme.Crimson, Center, new Vector2(0f, 290f), new Vector2(700f, 76f), spacing: 66f);
            Flourish(intro, Center, new Vector2(0f, 200f), 460f, UITheme.Crimson);
            string[] creed = { "Stay unseen", "Strike without warning", "Outrun the storm" };
            for (int i = 0; i < creed.Length; i++)
            {
                Words($"Creed_{i + 1}", intro, creed[i], 52f, UITheme.Text, Center, new Vector2(0f, 60f - i * 100f), new Vector2(900f, 70f));
            }
            Set(director, "beginButton", Chief("BeginButton", intro, "LEARN", Center, new Vector2(0f, -430f), new Vector2(620f, 170f)));
            intro.gameObject.AddComponent<BackButton>(); // the phone's Back leaves from here
            Set(director, "introPage", intro.gameObject);

            // The cards, by their schools
            RectTransform cards = Page("Cards", safe);
            Backdrop(cards, 0.97f);
            Words("Heading", cards, "CARDS", 96f, UITheme.Text, Center, new Vector2(0f, 800f), new Vector2(900f, 110f), spacing: 20f);
            Words("Note", cards, "Level up during a run to pick one", 40f, UITheme.Muted, Center, new Vector2(0f, 706f), new Vector2(960f, 56f));
            (CardSchool school, string what)[] schools =
            {
                (CardSchool.Shadow, "Stealth and ambushes"), (CardSchool.Blade, "Stronger attacks"), (CardSchool.Storm, "Lightning and the storm"),
                (CardSchool.Venom, "Poison"), (CardSchool.Spirit, "Decoys and companions"), (CardSchool.Body, "Health and survival")
            };
            Sprite[] icons = ShadowStrikeUIBuilder.DraftIcons();
            for (int i = 0; i < schools.Length; i++)
            {
                (CardSchool school, string what) = schools[i];
                Color colour = CardCatalog.ColourOf(school);
                Image row = Plate($"School_{school}", cards, Center, new Vector2(0f, 560f - i * 176f), new Vector2(940f, 160f));
                Icon("Icon", row.transform, icons[(int)school], colour, new Vector2(-360f, 0f), 100f);
                Words("Name", row.transform, school.ToString().ToUpperInvariant(), 52f, colour, Center, new Vector2(100f, 30f), new Vector2(660f, 62f), TextAlignmentOptions.Left, 6f);
                Words("What", row.transform, what, 36f, UITheme.Muted, Center, new Vector2(100f, -36f), new Vector2(660f, 48f), TextAlignmentOptions.Left);
            }
            Words("Fusion", cards, "Some pairs fuse. Bosses drop relics.", 38f, UITheme.Gold, Center, new Vector2(0f, -520f), new Vector2(960f, 52f));
            Button play = Chief("PlayButton", cards, "PLAY", Center, new Vector2(0f, -690f), new Vector2(620f, 170f));
            play.gameObject.AddComponent<BackButton>(); // Back goes on into the game
            Set(director, "playButton", play);
            Set(director, "cardsPage", cards.gameObject);

            intro.gameObject.SetActive(false);
            cards.gameObject.SetActive(false);
            // Last, so that it lies over the welcome page and can be pressed from the first moment.
            Set(director, "skipButton", Plain("SkipButton", safe, "SKIP", TopRight, new Vector2(-26f, -130f), new Vector2(190f, 92f), 34f));
            return director;
        }

        private static void Register()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
