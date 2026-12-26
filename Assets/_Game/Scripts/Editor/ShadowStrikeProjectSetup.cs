using ShadowStrike.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Configures Unity Tags, Physics Layers, Collision Matrix, Android IL2CPP ARM64 Portrait
    /// PlayerSettings, and Mobile URP settings matching Sections 2, 9, and 13 of the design doc.
    /// </summary>
    public static class ShadowStrikeProjectSetup
    {
        private static readonly string[] RequiredTags =
        {
            GameTagsAndLayers.TagPlayer,
            GameTagsAndLayers.TagGuard,
            GameTagsAndLayers.TagHazard,
            GameTagsAndLayers.TagHidingSpot,
            GameTagsAndLayers.TagProjectile
        };

        private static readonly (int index, string name)[] RequiredLayers =
        {
            (6, GameTagsAndLayers.LayerObstacle),
            (7, GameTagsAndLayers.LayerPlayer),
            (8, GameTagsAndLayers.LayerGuard),
            (9, GameTagsAndLayers.LayerProjectile),
            (10, GameTagsAndLayers.LayerGlass)
        };

        [MenuItem("Shadow Strike/Build Everything (Full Setup)", false, 0)]
        public static void BuildEverything()
        {
            ConfigureProjectSettings();
            ShadowStrikeAssetBuilder.BuildAllAssetsAndPrefabs();
            ShadowStrikeMenuBuilder.BuildMainMenuScene();
            ShadowStrikeEndlessBuilder.BuildAllEndless();
            ValidateSetup();
            Debug.Log("[Shadow Strike] Full setup complete: settings, data assets, prefabs, the main menu, endless mode and the tutorial are ready.");
        }

        [MenuItem("Shadow Strike/1. Configure Tags, Layers & Android Settings", false, 20)]
        public static void ConfigureProjectSettings()
        {
            EnsureTagsAndLayers();
            ConfigurePhysicsMatrix();
            ConfigurePlayerSettings();
            ConfigureMobileUrpAsset();
            AssetDatabase.SaveAssets();
            Debug.Log("[Shadow Strike] Configured tags, layers, physics matrix, Android Portrait IL2CPP ARM64, and URP settings.");
        }

        [MenuItem("Shadow Strike/4. Validate Project Setup", false, 23)]
        public static void ValidateSetup()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            int missingTags = 0;
            foreach (string requiredTag in RequiredTags)
            {
                if (!ArrayContainsString(tagsProp, requiredTag))
                {
                    Debug.LogError($"[Shadow Strike Validation] Missing tag: {requiredTag}");
                    missingTags++;
                }
            }

            int missingLayers = 0;
            foreach ((int _, string layerName) in RequiredLayers)
            {
                if (LayerMask.NameToLayer(layerName) < 0)
                {
                    Debug.LogError($"[Shadow Strike Validation] Missing layer: {layerName}");
                    missingLayers++;
                }
            }

            int unanimated = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ShadowStrikeAssetBuilder.PrefabsRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Animator animator in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Animator>(true))
                {
                    if (animator.runtimeAnimatorController != null && animator.avatar != null) continue;
                    Debug.LogError($"[Shadow Strike Validation] {path} has lost its animations and would stand in a T-pose. Restart Unity, then build again.");
                    unanimated++;
                }
            }

            if (missingTags == 0 && missingLayers == 0 && unanimated == 0)
            {
                Debug.Log("[Shadow Strike Validation] All tags, layers, and character animations passed validation.");
            }
        }

        public static void EnsureTagsAndLayers()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            foreach (string tag in RequiredTags)
            {
                if (!ArrayContainsString(tagsProp, tag))
                {
                    int idx = tagsProp.arraySize;
                    tagsProp.InsertArrayElementAtIndex(idx);
                    tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
                }
            }

            foreach ((int index, string layerName) in RequiredLayers)
            {
                if (index < layersProp.arraySize)
                {
                    SerializedProperty sp = layersProp.GetArrayElementAtIndex(index);
                    if (string.IsNullOrEmpty(sp.stringValue))
                    {
                        sp.stringValue = layerName;
                    }
                }
            }

            tagManager.ApplyModifiedProperties();
        }

        private static void ConfigurePhysicsMatrix()
        {
            int projLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerProjectile);
            int guardLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard);

            if (projLayer >= 0 && guardLayer >= 0)
            {
                Physics.IgnoreLayerCollision(projLayer, guardLayer, true);
                Physics.IgnoreLayerCollision(projLayer, projLayer, true);
            }
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ShadowStrikeTeam";
            PlayerSettings.productName = "Shadow Strike";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.shadowstrike.stealthgame");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            ApplyAppIcon();
        }

        private const string IconRoot = "Assets/_Game/ArtSource/Icon";

        /// <summary>
        /// Puts the game's icon in the player settings: the whole picture where a single one is wanted, and for
        /// Android's adaptive icon the picture drawn small over its own dark, so that a round launcher does not
        /// cut into it.
        /// </summary>
        [MenuItem("Shadow Strike/Set App Icon", false, 30)]
        public static void ApplyAppIcon()
        {
            Texture2D whole = IconPicture("AppIcon"), front = IconPicture("AppIcon_Foreground"), back = IconPicture("AppIcon_Background");
            if (whole == null || front == null || back == null)
            {
                Debug.LogWarning($"[Shadow Strike] The app icon's pictures are missing from {IconRoot}; the icon is left as it was.");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { whole }, IconKind.Any); // the default, for every platform
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon icon in icons)
                {
                    if (icon.maxLayerCount > 1) icon.SetTextures(back, front);
                    else icon.SetTextures(whole);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Shadow Strike] App icon set.");
        }

        // Kept sharp: the build resizes it to every size a launcher asks for.
        private static Texture2D IconPicture(string name)
        {
            string path = $"{IconRoot}/{name}.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ConfigureMobileUrpAsset()
        {
            Object rpAsset = AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/Mobile_RPAsset.asset");
            if (rpAsset == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(rpAsset);
            SerializedProperty mainLightShadows = so.FindProperty("m_MainLightShadowsSupported");
            SerializedProperty anyShadows = so.FindProperty("m_AnyShadowsSupported");
            SerializedProperty srpBatcher = so.FindProperty("m_UseSRPBatcher");

            if (mainLightShadows != null) mainLightShadows.boolValue = false;
            if (anyShadows != null) anyShadows.boolValue = false;
            if (srpBatcher != null) srpBatcher.boolValue = true;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(rpAsset);
        }

        private static bool ArrayContainsString(SerializedProperty arrayProp, string value)
        {
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                if (arrayProp.GetArrayElementAtIndex(i).stringValue == value)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
