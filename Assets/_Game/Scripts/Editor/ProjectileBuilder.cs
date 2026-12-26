using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>Every shot: its shape and the streak it leaves.</summary>
    internal static class ProjectileBuilder
    {
        internal enum ShotLook { Bullet, Rifle, Arrow, Dart, Bolt, Blade }

        // Every shot is seen by its shape and the streak it leaves, both in the colour of what fired it.
        internal static Projectile BuildProjectilePrefab(ShotLook look, string prefabName, WeaponSettings weapon)
        {
            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabName));
            root.tag = GameTagsAndLayers.TagProjectile;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.2f;

            Color tint;
            float trailSeconds, trailWidth, spin = 0f;
            var model = new PropMesh();
            switch (look)
            {
                case ShotLook.Rifle:
                    tint = new Color(0.66f, 0.45f, 1f);
                    (trailSeconds, trailWidth) = (0.16f, 0.13f);
                    model.Tube(Vector3.zero, 0.04f, 0.04f, 0.6f, PropMesh.Glow(tint), new Vector3(90f, 0f, 0f), 6)
                        .Tube(new Vector3(0f, 0f, 0.38f), 0.04f, 0f, 0.16f, PropMesh.Glow(Color.white), new Vector3(90f, 0f, 0f), 6);
                    break;
                case ShotLook.Arrow:
                    tint = new Color(1f, 0.55f, 0.18f);
                    (trailSeconds, trailWidth) = (0.1f, 0.07f);
                    model.Box(new Vector3(0f, 0f, -0.02f), new Vector3(0.03f, 0.03f, 0.72f), PropMesh.Matt("#A5774A"))
                        .Tube(new Vector3(0f, 0f, 0.43f), 0.075f, 0f, 0.2f, PropMesh.Glow(tint, 0.6f), new Vector3(90f, 0f, 0f), 4)
                        .Box(new Vector3(0f, 0f, -0.34f), new Vector3(0.16f, 0.012f, 0.16f), PropMesh.Glow(tint, 0.35f))
                        .Box(new Vector3(0f, 0f, -0.34f), new Vector3(0.012f, 0.16f, 0.16f), PropMesh.Glow(tint, 0.35f));
                    break;
                case ShotLook.Dart:
                    tint = new Color(0.45f, 1f, 0.3f);
                    (trailSeconds, trailWidth) = (0.2f, 0.2f);
                    model.Ball(new Vector3(0f, 0f, 0.06f), 0.11f, PropMesh.Glow(tint), 8)
                        .Tube(new Vector3(0f, 0f, -0.14f), 0f, 0.09f, 0.26f, PropMesh.Glow(tint, 0.6f), new Vector3(90f, 0f, 0f), 8);
                    break;
                case ShotLook.Bolt:
                    tint = new Color(0.35f, 0.66f, 1f);
                    (trailSeconds, trailWidth) = (0.12f, 0.14f);
                    model.Box(Vector3.zero, new Vector3(0.08f, 0.08f, 0.4f), PropMesh.Glow(tint), new Vector3(0f, 0f, 45f))
                        .Box(new Vector3(0f, 0f, 0.02f), new Vector3(0.18f, 0.03f, 0.1f), PropMesh.Glow(Color.white))
                        .Box(new Vector3(0f, 0f, 0.02f), new Vector3(0.03f, 0.18f, 0.1f), PropMesh.Glow(Color.white));
                    break;
                case ShotLook.Blade:
                    tint = new Color(1f, 0.75f, 0.3f);
                    (trailSeconds, trailWidth, spin) = (0.14f, 0.3f, 1100f);
                    // A crescent: short pieces round two thirds of a circle, thick in the middle.
                    for (int i = -4; i <= 4; i++)
                    {
                        float turn = i * 24f, thick = 0.13f - Mathf.Abs(i) * 0.024f;
                        model.Box(Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 0f, 0.27f), new Vector3(0.125f, 0.035f, thick + 0.03f), PropMesh.Glow(tint, 0.8f), new Vector3(0f, turn, 0f));
                    }
                    break;
                default:
                    tint = new Color(1f, 0.6f, 0.2f);
                    (trailSeconds, trailWidth) = (0.11f, 0.13f);
                    model.Tube(Vector3.zero, 0.065f, 0.065f, 0.22f, PropMesh.Glow(tint), new Vector3(90f, 0f, 0f), 8)
                        .Tube(new Vector3(0f, 0f, 0.17f), 0.065f, 0f, 0.12f, PropMesh.Glow(Color.white), new Vector3(90f, 0f, 0f), 8);
                    break;
            }

            GameObject visual = PropMesh.Place("Visual", root.transform, model.Save($"Prop_Shot_{look}"), Vector3.zero, Quaternion.identity, Vector3.one);

            var trail = new GameObject("Trail", typeof(TrailRenderer)).GetComponent<TrailRenderer>();
            trail.transform.SetParent(root.transform, false);
            trail.transform.localPosition = new Vector3(0f, 0f, look == ShotLook.Blade ? 0f : -0.12f);
            trail.time = trailSeconds;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.1f);
            trail.widthMultiplier = trailWidth;
            trail.minVertexDistance = 0.05f;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) }, new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = fade;
            trail.sharedMaterial = TrailMaterial();
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;

            Projectile proj = root.AddComponent<Projectile>();
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("defaultWeaponSettings").objectReferenceValue = weapon;
            so.FindProperty("obstacleLayerMask").intValue = 1 << LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            so.FindProperty("tint").colorValue = tint;
            so.FindProperty("visual").objectReferenceValue = visual.transform;
            so.FindProperty("spin").floatValue = spin;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerProjectile));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
            return saved.GetComponent<Projectile>();
        }

        // Soft across, so that a streak has no hard edge.
        private static Material TrailMaterial()
        {
            var picture = new Texture2D(4, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                float across = 1f - Mathf.Abs((y + 0.5f) / 16f - 1f);
                for (int x = 0; x < 4; x++) picture.SetPixel(x, y, new Color(1f, 1f, 1f, across * across * (3f - 2f * across)));
            }
            Texture2D saved = CharacterModelBuilder.SavePicture(picture, $"{ShadowStrikeAssetBuilder.ArtRoot}/Tex_Trail.png", true, 32);
            return StageKit.Soft("Mat_Trail", saved, new Color(1.6f, 1.6f, 1.6f, 1f), light: true, order: 13);
        }
    }
}
