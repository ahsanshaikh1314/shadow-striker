using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Takes the pictures of bosses and skins that menus show, from the models themselves. It needs a graphics card:
    /// a build without one keeps the pictures it has.
    /// </summary>
    internal static class PortraitBuilder
    {
        private const int Size = 256;

        /// <summary>In the order of EndlessProgress.Bosses.</summary>
        public static readonly CharacterRole[] Bosses = { CharacterRole.Shogun, CharacterRole.CrimsonTwin, CharacterRole.Abbess, CharacterRole.StormCaller, CharacterRole.Puppeteer };

        public static Sprite Of(CharacterRole role)
        {
            string file = $"ui_face_{role}";
            Sprite kept = UiKit.Load(file);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return kept;

            // In a scene of its own, so that nothing of the one being built is in the picture.
            var stage = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Sitter");
            EditorSceneManager.MoveGameObjectToScene(root, stage);
            Animator sitter = ShadowStrikeAnimationBuilder.AttachCharacter(root.transform, role);
            var camera = new GameObject("Camera", typeof(Camera), typeof(UniversalAdditionalCameraData)).GetComponent<Camera>();
            var light = new GameObject("Light", typeof(Light)).GetComponent<Light>();
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            Mesh posed = null;
            PlayableGraph graph = default;
            try
            {
                EditorSceneManager.MoveGameObjectToScene(camera.gameObject, stage);
                EditorSceneManager.MoveGameObjectToScene(light.gameObject, stage);
                AnimationClip pose = ShadowStrikeAnimationBuilder.Clip("Movement/Idle.fbx", "Idle");
                if (pose != null)
                {
                    AnimationPlayableUtilities.PlayClip(sitter, pose, out graph).SetTime(0.3f);
                    graph.Evaluate();
                    SkinnedMeshRenderer skin = sitter.GetComponentInChildren<SkinnedMeshRenderer>();
                    posed = new Mesh();
                    skin.BakeMesh(posed, true);
                    skin.enabled = false;
                    var still = new GameObject("Still", typeof(MeshFilter), typeof(MeshRenderer));
                    still.transform.SetParent(skin.transform, false);
                    still.GetComponent<MeshFilter>().sharedMesh = posed;
                    still.GetComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
                }

                light.type = LightType.Directional;
                light.intensity = 2f;
                light.transform.rotation = Quaternion.Euler(28f, 215f, 0f);
                float top = CharacterLooks.TopOf(role);
                camera.scene = stage;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.fieldOfView = 24f;
                camera.targetTexture = target;
                camera.transform.rotation = Quaternion.Euler(4f, 160f, 0f);
                Transform head = sitter.GetBoneTransform(HumanBodyBones.Head);
                Vector3 look = (head != null ? head.position : Vector3.up * top * 0.88f) + Vector3.down * top * 0.05f;
                camera.transform.position = look - camera.transform.forward * top * 1.45f;
                camera.Render();

                RenderTexture before = RenderTexture.active;
                RenderTexture.active = target;
                var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                RenderTexture.active = before;
                // The figure fades out below the chest, so that it can stand in any frame.
                Color[] pixels = picture.GetPixels();
                for (int i = 0; i < pixels.Length; i++) pixels[i].a *= Mathf.SmoothStep(0f, 1f, i / Size / (Size * 0.3f));
                picture.SetPixels(pixels);
                return UiKit.Save(file, picture, Vector4.zero);
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
                camera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
                if (posed != null) Object.DestroyImmediate(posed);
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }
    }
}
