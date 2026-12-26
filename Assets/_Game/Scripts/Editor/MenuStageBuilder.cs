using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Progress;
using ShadowStrike.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShadowStrike.Editor
{
    /// <summary>The corridor behind the main menu, with the player's character in it, and the menus' sounds.</summary>
    internal static class MenuStageBuilder
    {
        private const string SoundsPath = "Assets/_Game/Resources/UiSounds.asset";

        public static MenuStage Build(Camera camera)
        {
            ZoneLook look = EndlessRoomBuilder.BuildLooks()[0];
            Transform set = new GameObject("Stage").transform;

            var floor = new Vector3(12f, 0.5f, 26f);
            PropMesh.Place("Floor", set, StageKit.FloorBlock(), new Vector3(0f, -0.25f, 4f), Quaternion.identity, floor, look.ground);
            foreach (float side in new[] { -1f, 1f })
            {
                var wall = new Vector3(0.5f, 2.5f, 15f);
                Piece(set, StageKit.WallOf(wall), new Vector3(side * 3.1f, 0f, 1.5f), wall, look.rooms);
                var end = new Vector3(3.4f, 2.5f, 0.5f);
                Piece(set, StageKit.WallOf(end), new Vector3(side * 3.1f, 0f, 8.8f), end, look.rooms);
                var pillar = new Vector3(0.62f, 2.75f, 0.62f);
                Piece(set, StageKit.PillarOf(pillar), new Vector3(side * 2.8f, 0f, 4.2f), pillar, look.rooms);
                var crate = new Vector3(1f, 1f, 1f);
                Piece(set, StageKit.CrateOf(crate), new Vector3(side * 2.2f, 0f, 5.6f), crate, look.rooms);
                PropMesh.Place("LanternStand", set, StageKit.LanternStand(), new Vector3(side * 2.2f, 1f, 5.6f), Quaternion.identity, Vector3.one, look.rooms);
                PropMesh.Place("Lantern", set, StageKit.Lantern(), new Vector3(side * 2.2f, 1.26f, 5.6f), Quaternion.identity, new Vector3(0.34f, 0.42f, 0.34f), look.accent);
            }
            PropMesh.Place("Torii", set, StageKit.ToriiOf(FloorPlan.PassageWidth, 2.5f, true), new Vector3(0f, 0f, 8.6f), Quaternion.identity, Vector3.one, look.rooms);
            Transform vent = new GameObject("Vent").transform;
            vent.SetParent(set, false);
            vent.localPosition = new Vector3(-1.5f, 0f, 2.7f);
            PropMesh.Place("Grate", vent, StageKit.Vent(), Vector3.zero, Quaternion.identity, Vector3.one, look.rooms);
            StageKit.Steam(vent);

            Transform turntable = new GameObject("Turntable").transform;
            turntable.SetParent(set, false);
            turntable.localRotation = Quaternion.Euler(0f, 196f, 0f);
            StageKit.Skirt(set, Vector3.zero, new Vector3(0.36f, 0f, 0.36f));
            var models = new GameObject[SkinShop.Names.Length];
            for (int i = 0; i < models.Length; i++)
            {
                models[i] = (GameObject)PrefabUtility.InstantiatePrefab(PlanGeometry.Prefab($"Skin_{i + 1}"), turntable);
                models[i].GetComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Game/Animations/MenuAnimator.controller");
                CharacterLooks.CloseUp(models[i].GetComponentInChildren<SkinnedMeshRenderer>(), CharacterRole.Player + i);
                models[i].SetActive(i == 0);
            }

            Light sun = new GameObject("Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.color = look.light;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(38f, 24f, 0f);

            camera.backgroundColor = look.background;
            camera.fieldOfView = 40f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, -5.6f), Quaternion.Euler(7.5f, 0f, 0f));
            camera.gameObject.AddComponent<GlowSetting>();
            Volume glow = new GameObject("Glow", typeof(Volume)).GetComponent<Volume>();
            glow.isGlobal = true;
            glow.sharedProfile = ShadowStrikeEndlessBuilder.GlowProfile();

            MenuStage stage = set.gameObject.AddComponent<MenuStage>();
            SerializedObject so = new SerializedObject(stage);
            PlanGeometry.Fill(so.FindProperty("models"), models);
            so.FindProperty("turntable").objectReferenceValue = turntable;
            so.ApplyModifiedPropertiesWithoutUndo();
            return stage;
        }

        // Stands a piece made for a block of this size on the floor.
        private static void Piece(Transform set, Mesh mesh, Vector3 foot, Vector3 size, Material material)
        {
            PropMesh.Place(mesh.name, set, mesh, foot + Vector3.up * size.y * 0.5f, Quaternion.identity, size, material);
            StageKit.Skirt(set, foot, size);
        }

        /// <summary>Clips from the UI sound pack, picked by their length and pitch; in the order of UiSound.</summary>
        public static void BuildSounds()
        {
            string[] numbers = { "014", "018", "016", "020", "023" };
            Directory.CreateDirectory(Path.GetDirectoryName(SoundsPath));
            UiSounds sounds = AssetDatabase.LoadAssetAtPath<UiSounds>(SoundsPath);
            if (sounds == null)
            {
                AssetDatabase.Refresh();
                sounds = ScriptableObject.CreateInstance<UiSounds>();
                AssetDatabase.CreateAsset(sounds, SoundsPath);
            }
            var clips = new AudioClip[numbers.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                string[] found = AssetDatabase.FindAssets($"WAV_UI-{numbers[i]} t:AudioClip", new[] { "Assets/Timofei Shukshin" });
                if (found.Length > 0) clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(found[0]));
                else Debug.LogError($"[Shadow Strike] UI sound {numbers[i]} is missing");
            }
            SerializedObject so = new SerializedObject(sounds);
            PlanGeometry.Fill(so.FindProperty("clips"), clips);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
