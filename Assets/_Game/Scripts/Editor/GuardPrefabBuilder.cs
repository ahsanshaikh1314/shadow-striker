using System;
using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ShadowStrike.Editor
{
    /// <summary>Every guard's prefab: body, sight, rings, warnings and weapon.</summary>
    internal static class GuardPrefabBuilder
    {
        internal static void BuildSentinelPrefab(string prefabName, Material sharedMat, Material coneMat, Material ringMat, Material shadowMat, GuardSettings settings, bool isBoss)
        {
            string objName = isBoss ? "Guard_Boss_Sentinel" : "Guard_Sentinel";
            CharacterRole role = isBoss ? CharacterRole.Shogun : CharacterRole.Warden;
            GameObject root = CreateGuardShell(objName, sharedMat, coneMat, ringMat, shadowMat, settings,
                "Mesh_SentinelBody.asset", role, isBoss: isBoss, out GameObject visualRoot, out Animator guardAnimator, out VisionConeVisual cone, out GameObject targetRing);

            // World-space awareness meter above head
            GameObject canvasObj = new GameObject("AwarenessMeterCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(root.transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            canvasObj.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(140f, 26f);

            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bgObj.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.85f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(bgObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.sprite = CreateWhiteSprite();

            SentinelGuard sentinel = root.AddComponent<SentinelGuard>();
            SerializedObject so = new SerializedObject(sentinel);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("isBoss").boolValue = isBoss;
            so.FindProperty("visionConeVisual").objectReferenceValue = cone;
            so.FindProperty("targetRingIndicator").objectReferenceValue = targetRing;
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("animator").objectReferenceValue = guardAnimator;
            so.FindProperty("meterCanvasRoot").objectReferenceValue = canvasObj;
            so.FindProperty("meterFillImage").objectReferenceValue = fillImg;
            so.FindProperty("alertMark").objectReferenceValue = CreateAlertMark(root.transform);
            AddGuardExtras(so, root.transform);
            so.ApplyModifiedPropertiesWithoutUndo();

            canvasObj.SetActive(false);

            PrefabKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        internal static void BuildGunnerPrefab(
            string prefabName,
            Material sharedMat,
            Material coneMat,
            Material ringMat,
            Material shadowMat,
            GuardSettings settings,
            WeaponSettings weaponSettings,
            Projectile projectilePrefab,
            bool isBoss,
            bool isHunter = false)
        {
            string objName = isBoss ? "Guard_Boss" : isHunter ? "Guard_Hunter" : "Guard_Gunner";
            CharacterRole role = isBoss ? CharacterRole.CannonBoss : isHunter ? CharacterRole.Hunter : CharacterRole.Gunner;
            GameObject root = CreateGuardShell(objName, sharedMat, coneMat, ringMat, shadowMat, settings,
                "Mesh_GunnerBody.asset", role, isBoss, out GameObject visualRoot, out Animator guardAnimator, out VisionConeVisual cone, out GameObject targetRing);

            if (guardAnimator == null)
            {
                // Weapon barrel fallback when Blink model is absent
                PrefabKit.CreateMeshPart("Weapon", visualRoot.transform, PrefabKit.LoadMesh("Mesh_WeaponSteel.asset"), sharedMat,
                    new Vector3(0.32f, 1.0f, 0.45f), new Vector3(0.14f, 0.14f, 0.7f));
            }

            GameObject spawnPoint = new GameObject("ProjectileSpawnPoint");
            spawnPoint.transform.SetParent(root.transform, false);
            spawnPoint.transform.localPosition = new Vector3(0.32f, 1.0f, 0.9f);

            GunnerGuard gunner = isHunter || isBoss ? root.AddComponent<HunterGuard>() : root.AddComponent<GunnerGuard>();
            SerializedObject so = new SerializedObject(gunner);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("isBoss").boolValue = isBoss;
            so.FindProperty("visionConeVisual").objectReferenceValue = cone;
            so.FindProperty("targetRingIndicator").objectReferenceValue = targetRing;
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("animator").objectReferenceValue = guardAnimator;
            so.FindProperty("weaponSettings").objectReferenceValue = weaponSettings;
            so.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            so.FindProperty("projectileSpawnPoint").objectReferenceValue = spawnPoint.transform;
            so.FindProperty("alertMark").objectReferenceValue = CreateAlertMark(root.transform);
            AddGuardExtras(so, root.transform);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        // Attack warnings and the champion's ring every guard carries.
        private static void AddGuardExtras(SerializedObject guard, Transform root)
        {
            Material gold = MaterialBuilder.CreateUnlitMaterial("Mat_EliteRing.mat", new Color(1f, 0.78f, 0.2f, 0.85f), transparent: true);
            guard.FindProperty("eliteRing").objectReferenceValue = PrefabKit.CreateRing("EliteRing", root, gold, 0.75f, 1.04f);
            guard.FindProperty("telegraphMaterial").objectReferenceValue = ShadowStrikeAssetBuilder.TelegraphMaterial;
        }

        // Sniper, Lookout, Spitter and Bomber are Gunners with their own numbers; the Ninja dashes instead.
        internal static void BuildSpecialGuards(Material sharedMat, Material ringMat, Material shadowMat,
            Projectile projectile, Projectile arrow, Material bombMat)
        {
            WeaponSettings pellet = GuardDataBuilder.KindWeapon("LookoutWeapon.asset", 20, 9.5f);
            WeaponSettings rifle = GuardDataBuilder.KindWeapon("SniperWeapon.asset", 60, 28f);
            WeaponSettings dart = GuardDataBuilder.KindWeapon("SpitterWeapon.asset", 10, 8f);
            dart.poisonPerSecond = 6f;
            dart.poisonSeconds = 4f;
            EditorUtility.SetDirty(dart);
            Projectile dartPrefab = ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Dart, "PoisonDart.prefab", dart);
            Projectile riflePrefab = ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Rifle, "Shot_Rifle.prefab", rifle);

            GuardSettings sniper = GuardDataBuilder.KindSettings("SniperSettings.asset", GuardKind.Sniper, a =>
            {
                a.lookTurnSpeedDegPerSec = 25f;
                a.attackTurnSpeedDegPerSec = 45f;
                a.aimWindUpTime = 1.35f;
                a.aimLockTime = 0.35f;
                a.aimLineLength = 10.4f;
                a.fireInterval = 2.5f;
                a.reaimEveryShot = true;
                a.healthPoints = 80;
                a.xpValue = 30;
            });
            GuardSettings lookout = GuardDataBuilder.KindSettings("LookoutSettings.asset", GuardKind.Lookout, a =>
            {
                a.aimWindUpTime = 0.5f;
                a.fireInterval = 1.6f;
                a.bulletsPerShot = 3;
                a.bulletSpreadDegrees = 18f;
                a.healthPoints = 80;
                a.xpValue = 20;
            });
            GuardSettings spitter = GuardDataBuilder.KindSettings("SpitterSettings.asset", GuardKind.Spitter, a =>
            {
                a.aimWindUpTime = 0.6f;
                a.fireInterval = 2.5f;
                a.aimLockTime = 0.2f;
                a.aimLineLength = 6f;
                a.healthPoints = 90;
                a.xpValue = 30;
            });
            GuardSettings bomber = GuardDataBuilder.KindSettings("BomberSettings.asset", GuardKind.Bomber, a =>
            {
                a.aimWindUpTime = 0.7f;
                a.fireInterval = 3f;
                a.healthPoints = 110;
                a.xpValue = 30;
            });
            GuardSettings ninja = GuardDataBuilder.KindSettings("NinjaSettings.asset", GuardKind.Ninja, a =>
            {
                a.dashWindUp = 0.5f;
                a.dashRecovery = 1f;
                a.healthPoints = 100;
                a.xpValue = 30;
            });

            // The Crescent Twins' blades, for the endless arenas.
            ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Blade, "Shot_Blade.prefab", GuardDataBuilder.KindWeapon("TwinWeapon.asset", 11, 8.5f));

            BuildSpecialGuard<GunnerGuard>("Guard_Sniper", CharacterRole.Sniper, sniper, rifle, riflePrefab, new Color(0.55f, 0.35f, 1f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<GunnerGuard>("Guard_Lookout", CharacterRole.Lookout, lookout, pellet, projectile, new Color(1f, 0.4f, 0.75f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<GunnerGuard>("Guard_Spitter", CharacterRole.Spitter, spitter, dart, dartPrefab, new Color(0.3f, 0.9f, 0.25f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<BomberGuard>("Guard_Bomber", CharacterRole.Bomber, bomber, null, null, new Color(0.95f, 0.45f, 0.05f), sharedMat, ringMat, shadowMat,
                so => so.FindProperty("bombMaterial").objectReferenceValue = bombMat);
            BuildSpecialGuard<LungeGuard>("Guard_Ninja", CharacterRole.Ninja, ninja, null, null, new Color(0.15f, 0.85f, 0.85f), sharedMat, ringMat, shadowMat);

            // Nightmare's own, met nowhere else.
            WeaponSettings slugs = GuardDataBuilder.KindWeapon("GatlingWeapon.asset", 16, 10f);
            GuardSettings reaver = GuardDataBuilder.KindSettings("ReaverSettings.asset", GuardKind.Reaver, a =>
            {
                a.dashWindUp = 0.5f;
                a.dashRecovery = 0.9f;
                a.extraDashes = 1;
                a.healthPoints = 140;
                a.xpValue = 45;
            });
            GuardSettings gatling = GuardDataBuilder.KindSettings("GatlingSettings.asset", GuardKind.Gatling, a =>
            {
                a.aimWindUpTime = 0.7f;
                a.fireInterval = 2.2f;
                a.bulletsPerShot = 5;
                a.bulletSpreadDegrees = 12f;
                a.aimLockTime = 0.2f;
                a.aimLineLength = 6f;
                a.healthPoints = 160;
                a.xpValue = 45;
            });
            GuardSettings demolisher = GuardDataBuilder.KindSettings("DemolisherSettings.asset", GuardKind.Demolisher, a =>
            {
                a.aimWindUpTime = 0.8f;
                a.fireInterval = 3.2f;
                a.bombsPerThrow = 3;
                a.healthPoints = 180;
                a.xpValue = 45;
            });
            BuildSpecialGuard<LungeGuard>("Guard_Reaver", CharacterRole.Reaver, reaver, null, null, new Color(1f, 0.1f, 0.25f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<GunnerGuard>("Guard_Gatling", CharacterRole.Gatling, gatling, slugs, projectile, new Color(1f, 0.85f, 0.1f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<BomberGuard>("Guard_Demolisher", CharacterRole.Demolisher, demolisher, null, null, new Color(1f, 1f, 1f), sharedMat, ringMat, shadowMat,
                so => so.FindProperty("bombMaterial").objectReferenceValue = bombMat);
        }

        // The cone colour is repeated on a marker above the head, so each kind reads at a glance.
        private static void BuildSpecialGuard<T>(string name, CharacterRole role, GuardSettings settings, WeaponSettings weapon, Projectile projectile,
            Color colour, Material sharedMat, Material ringMat, Material shadowMat, Action<SerializedObject> extra = null)
            where T : GuardBase
        {
            Material coneMat = MaterialBuilder.CreateSightMaterial($"Mat_Cone_{name}.mat", new Color(colour.r, colour.g, colour.b, 0.32f));
            Material markerMat = MaterialBuilder.CreateUnlitMaterial($"Mat_Marker_{name}.mat", colour, transparent: false);
            GameObject root = CreateGuardShell(name, sharedMat, coneMat, ringMat, shadowMat, settings,
                "Mesh_GunnerBody.asset", role, false, out GameObject visualRoot, out Animator guardAnimator,
                out VisionConeVisual cone, out GameObject targetRing);

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "KindMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(visualRoot.transform, false);
            marker.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            marker.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            marker.transform.localScale = Vector3.one * 0.16f;
            MeshRenderer markerRenderer = marker.GetComponent<MeshRenderer>();
            markerRenderer.sharedMaterial = markerMat;
            markerRenderer.shadowCastingMode = ShadowCastingMode.Off;

            T guard = root.AddComponent<T>();
            SerializedObject so = new SerializedObject(guard);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("visionConeVisual").objectReferenceValue = cone;
            so.FindProperty("targetRingIndicator").objectReferenceValue = targetRing;
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("animator").objectReferenceValue = guardAnimator;
            so.FindProperty("alertMark").objectReferenceValue = CreateAlertMark(root.transform);
            AddGuardExtras(so, root.transform);
            if (guard is GunnerGuard)
            {
                GameObject muzzle = new GameObject("ProjectileSpawnPoint");
                muzzle.transform.SetParent(root.transform, false);
                muzzle.transform.localPosition = new Vector3(0.32f, 1.0f, 0.9f);
                so.FindProperty("weaponSettings").objectReferenceValue = weapon;
                so.FindProperty("projectilePrefab").objectReferenceValue = projectile;
                so.FindProperty("projectileSpawnPoint").objectReferenceValue = muzzle.transform;
            }
            extra?.Invoke(so);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateGuardShell(
            string name,
            Material sharedMat,
            Material coneMat,
            Material ringMat,
            Material shadowMat,
            GuardSettings settings,
            string bodyMeshName,
            CharacterRole role,
            bool isBoss,
            out GameObject visualRoot,
            out Animator guardAnimator,
            out VisionConeVisual coneVisual,
            out GameObject targetRingObj)
        {
            GameObject root = new GameObject(name);
            root.tag = GameTagsAndLayers.TagGuard;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.42f;

            VisionSensor sensor = root.AddComponent<VisionSensor>();
            SerializedObject sensorSo = new SerializedObject(sensor);
            sensorSo.FindProperty("settings").objectReferenceValue = settings;
            sensorSo.FindProperty("obstacleLayerMask").intValue = 1 << LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            sensorSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<HitFlash>();
            visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            float bodyScale = 1f; // a role's own size is part of its look
            visualRoot.transform.localScale = Vector3.one * bodyScale;

            guardAnimator = null;
            if (ShadowStrikeAnimationBuilder.CanBuildBlinkCharacters())
            {
                guardAnimator = ShadowStrikeAnimationBuilder.AttachCharacter(visualRoot.transform, role);
            }
            else
            {
                PrefabKit.CreateMeshPart("Body", visualRoot.transform, PrefabKit.LoadMesh(bodyMeshName), sharedMat, new Vector3(0f, 0.78f, 0f), new Vector3(0.75f, 0.75f, 0.75f));
                PrefabKit.CreateMeshPart("Head", visualRoot.transform, PrefabKit.LoadMesh("Mesh_SkinHead.asset"), sharedMat, new Vector3(0f, 1.58f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
                PrefabKit.CreateMeshPart("Visor", visualRoot.transform, PrefabKit.LoadMesh("Mesh_Visor.asset"), sharedMat, new Vector3(0f, 1.62f, 0.16f), new Vector3(0.46f, 0.16f, 0.25f));

                if (isBoss)
                {
                    PrefabKit.CreateMeshPart("BossCrown", visualRoot.transform, PrefabKit.LoadMesh("Mesh_BossCrown.asset"), sharedMat, new Vector3(0f, 1.96f, 0f), new Vector3(0.45f, 0.22f, 0.45f));
                }
            }

            PrefabKit.CreateBlobShadow(visualRoot.transform, shadowMat, 1.0f);

            GameObject coneObj = new GameObject("VisionCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeVisual));
            coneObj.transform.SetParent(root.transform, false);
            coneObj.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
            coneVisual = coneObj.GetComponent<VisionConeVisual>();
            SerializedObject coneSo = new SerializedObject(coneVisual);
            coneSo.FindProperty("sensor").objectReferenceValue = sensor;
            coneSo.ApplyModifiedPropertiesWithoutUndo();

            targetRingObj = PrefabKit.CreateRing("TargetRing", root.transform, ringMat, 0.65f, 0.9f);

            return root;
        }

        private static AlertMarkVisual CreateAlertMark(Transform parent)
        {
            GameObject mark = new GameObject("AlertMark", typeof(TextMeshPro));
            mark.transform.SetParent(parent, false);
            mark.transform.localPosition = new Vector3(0f, 2.9f, 0f);

            TextMeshPro text = mark.GetComponent<TextMeshPro>();
            text.font = FontBuilder.GetOrCreateTmpFont();
            text.text = "!";
            text.fontSize = 12f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.82f, 0.2f, 1f);
            text.rectTransform.sizeDelta = new Vector2(1.5f, 1.5f);

            AlertMarkVisual visual = mark.AddComponent<AlertMarkVisual>();
            mark.SetActive(false);
            return visual;
        }

        private static Sprite CreateWhiteSprite()
        {
            string path = $"{ShadowStrikeAssetBuilder.ArtRoot}/UI_White.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
