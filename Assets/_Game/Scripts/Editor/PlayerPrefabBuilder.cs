using ShadowStrike.Core;
using ShadowStrike.Player;
using ShadowStrike.Progress;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowStrike.Editor
{
    /// <summary>The player and the models the skins put on them.</summary>
    internal static class PlayerPrefabBuilder
    {
        /// <summary>The model a skin puts on the player, in the order of SkinShop.Names, which the roles follow.</summary>
        private static GameObject BuildSkinPrefab(int skin)
        {
            var holder = new GameObject("Skin");
            Animator model = ShadowStrikeAnimationBuilder.AttachCharacter(holder.transform, CharacterRole.Player + skin);
            model.transform.SetParent(null, false);
            Object.DestroyImmediate(holder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(model.gameObject, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/Skin_{skin + 1}.prefab");
            Object.DestroyImmediate(model.gameObject);
            return prefab;
        }

        private static Material CreateCloakMaterial()
        {
            string path = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_Cloak.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Cloak"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        internal static void BuildPlayerPrefab(Material sharedMat, Material shadowMat, Material chimeMat)
        {
            GameObject root = new GameObject("Player");
            root.tag = GameTagsAndLayers.TagPlayer;
            int playerLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerPlayer);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.4f;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            Animator playerAnimator = null;
            if (ShadowStrikeAnimationBuilder.CanBuildBlinkCharacters())
            {
                playerAnimator = ShadowStrikeAnimationBuilder.AttachCharacter(visualRoot.transform, CharacterRole.Player);
            }
            else
            {
                PrefabKit.CreateMeshPart("Body", visualRoot.transform, PrefabKit.LoadMesh("Mesh_NinjaBody.asset"), sharedMat, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.7f, 0.7f));
                PrefabKit.CreateMeshPart("Head", visualRoot.transform, PrefabKit.LoadMesh("Mesh_SkinHead.asset"), sharedMat, new Vector3(0f, 1.55f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
                PrefabKit.CreateMeshPart("Hood", visualRoot.transform, PrefabKit.LoadMesh("Mesh_Visor.asset"), sharedMat, new Vector3(0f, 1.62f, -0.02f), new Vector3(0.58f, 0.42f, 0.58f));
                PrefabKit.CreateMeshPart("Scarf", visualRoot.transform, PrefabKit.LoadMesh("Mesh_NinjaScarf.asset"), sharedMat, new Vector3(0f, 1.32f, -0.15f), new Vector3(0.45f, 0.14f, 0.55f));
            }
            PrefabKit.CreateBlobShadow(root.transform, shadowMat, 0.95f);

            PlayerController controller = root.AddComponent<PlayerController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("animator").objectReferenceValue = playerAnimator;
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject abilities = new SerializedObject(root.AddComponent<PlayerAbilities>());
            abilities.FindProperty("chimeMaterial").objectReferenceValue = chimeMat;
            abilities.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject ghost = new SerializedObject(root.AddComponent<GhostLook>());
            ghost.FindProperty("ghostMaterial").objectReferenceValue = CreateCloakMaterial();
            ghost.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject skin = new SerializedObject(root.AddComponent<PlayerSkin>());
            SerializedProperty models = skin.FindProperty("models");
            models.arraySize = SkinShop.Names.Length;
            for (int i = 0; i < models.arraySize; i++) models.GetArrayElementAtIndex(i).objectReferenceValue = BuildSkinPrefab(i);
            skin.ApplyModifiedPropertiesWithoutUndo();

            PrefabKit.SetLayerRecursive(root, playerLayer);
            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/Player.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
