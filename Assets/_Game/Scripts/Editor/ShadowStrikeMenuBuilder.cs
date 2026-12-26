using System.Collections.Generic;
using ShadowStrike.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Builds MainMenu.unity and lists the game's scenes in EditorBuildSettings, and holds the pieces every
    /// scene with the game in it needs: its sounds and its event system.
    /// </summary>
    public static class ShadowStrikeMenuBuilder
    {
        private const string MenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";

        [MenuItem("Shadow Strike/3. Build Main Menu", false, 22)]
        public static void BuildMainMenuScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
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

            MenuStageBuilder.BuildSounds();
            ShadowStrikeUIBuilder.BuildMainMenu(MenuStageBuilder.Build(cam));

            EditorSceneManager.SaveScene(scene, MenuScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Built the main menu and updated EditorBuildSettings.");
        }

        // The menu first, then whichever of the others has been built.
        private static void RegisterScenes()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuScenePath, true) };
            foreach (string path in new[] { ShadowStrikeEndlessBuilder.EndlessScenePath, TutorialBuilder.ScenePath })
            {
                if (System.IO.File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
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
            audioSo.FindProperty("failClip").objectReferenceValue = ShadowStrikeAudioBuilder.Fail();
            audioSo.FindProperty("spottedClip").objectReferenceValue = ShadowStrikeAudioBuilder.Spotted();
            audioSo.FindProperty("healClip").objectReferenceValue = ShadowStrikeAudioBuilder.Heal();
            audioSo.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateEventSystem()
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
