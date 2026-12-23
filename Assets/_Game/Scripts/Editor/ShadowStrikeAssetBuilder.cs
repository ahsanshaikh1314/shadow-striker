using System.Collections.Generic;
using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Generates the shared color palette, URP materials, palette-UV meshes,
    /// ScriptableObject tuning assets, and all gameplay/UI prefabs.
    /// </summary>
    public static class ShadowStrikeAssetBuilder
    {
        public const string ArtRoot = "Assets/_Game/Art";
        public const string MaterialsRoot = "Assets/_Game/Art/Materials";
        public const string MeshesRoot = "Assets/_Game/Art/Meshes";
        public const string DataRoot = "Assets/_Game/Data";
        public const string PrefabsRoot = "Assets/_Game/Prefabs";

        private static readonly Color[] PaletteColors =
        {
            // Row 0 (bottom)
            Hex("#252B36"), // 0: Floor Slate
            Hex("#4A5568"), // 1: Wall Concrete
            Hex("#8C6239"), // 2: Crate / Cover
            Hex("#1A1F2E"), // 3: Ninja Suit
            // Row 1
            Hex("#D93845"), // 4: Ninja Scarf / Accent
            Hex("#E5AD24"), // 5: Sentinel Armor
            Hex("#B83036"), // 6: Gunner Armor
            Hex("#F2C94C"), // 7: Boss Gold
            // Row 2
            Hex("#2E7D52"), // 8: Hiding Foliage
            Hex("#333A48"), // 9: Steel / Weapon
            Hex("#EAC7A7"), // 10: Skin
            Hex("#12151C"), // 11: Dark Visor / Trim
            // Row 3 (top)
            Hex("#E2E8F0"), // 12: Light Accent
            Hex("#38B2AC"), // 13: Teal Highlight
            Hex("#ED8936"), // 14: Orange Accent
            Hex("#FFFFFF")  // 15: White
        };

        [MenuItem("Shadow Strike/2. Create Data, Materials & Prefabs", false, 21)]
        public static void BuildAllAssetsAndPrefabs()
        {
            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            EnsureDirectories();

            Texture2D paletteTex = CreatePaletteTexture();
            Material sharedMat = CreateSharedLitMaterial(paletteTex);
            Material yellowConeMat = CreateUnlitMaterial("Mat_VisionCone_Yellow.mat", new Color(1f, 0.85f, 0.15f, 0.30f), transparent: true);
            Material redConeMat = CreateUnlitMaterial("Mat_VisionCone_Red.mat", new Color(0.95f, 0.18f, 0.18f, 0.33f), transparent: true);
            Material ringMat = CreateUnlitMaterial("Mat_TargetRing.mat", new Color(1f, 0.2f, 0.24f, 0.9f), transparent: true);
            Material laserMat = CreateUnlitMaterial("Mat_LaserBeam.mat", new Color(1f, 0.12f, 0.15f, 1f), transparent: false);
            Material projectileMat = CreateUnlitMaterial("Mat_Projectile.mat", new Color(1f, 0.35f, 0.12f, 1f), transparent: false);
            Material shadowMat = CreateUnlitMaterial("Mat_BlobShadow.mat", new Color(0f, 0f, 0f, 0.35f), transparent: true);

            CreatePaletteMeshes();

            GuardSettings sentinelSettings = CreateOrUpdateGuardSettings("SentinelSettings.asset", isGunner: false, isBoss: false);
            GuardSettings gunnerSettings = CreateOrUpdateGuardSettings("GunnerSettings.asset", isGunner: true, isBoss: false);
            GuardSettings bossSettings = CreateOrUpdateGuardSettings("BossSettings.asset", isGunner: true, isBoss: true);
            WeaponSettings weaponSettings = CreateOrUpdateWeaponSettings("GunnerWeapon.asset");
            GuardSettings hunterSettings = CreateOrUpdateHunterSettings("HunterSettings.asset");
            Material orangeConeMat = CreateUnlitMaterial("Mat_VisionCone_Orange.mat", new Color(1f, 0.5f, 0.05f, 0.36f), transparent: true);
            CreateOrUpdateLevelRegistry();

            Projectile projectilePrefab = BuildProjectilePrefab(projectileMat);
            BuildPlayerPrefab(sharedMat, shadowMat);
            BuildSentinelPrefab("Guard_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, sentinelSettings, isBoss: false);
            BuildSentinelPrefab("Guard_Boss_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, bossSettings, isBoss: true);
            BuildGunnerPrefab("Guard_Gunner.prefab", sharedMat, redConeMat, ringMat, shadowMat, gunnerSettings, weaponSettings, projectilePrefab, isBoss: false);
            BuildGunnerPrefab("Guard_Boss.prefab", sharedMat, redConeMat, ringMat, shadowMat, bossSettings, weaponSettings, projectilePrefab, isBoss: true);
            BuildGunnerPrefab("Guard_Hunter.prefab", sharedMat, orangeConeMat, ringMat, shadowMat, hunterSettings, weaponSettings, projectilePrefab, isBoss: false, isHunter: true);
            BuildLaserPrefab("Laser_Static.prefab", sharedMat, laserMat, isOscillating: false);
            BuildLaserPrefab("Laser_Oscillating.prefab", sharedMat, laserMat, isOscillating: true);
            BuildHidingSpotPrefab(sharedMat, ringMat);
            BuildGameHUDPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Materials, meshes, ScriptableObjects, and prefabs generated.");
        }

        private static void EnsureDirectories()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder(ArtRoot);
            EnsureFolder(MaterialsRoot);
            EnsureFolder(MeshesRoot);
            EnsureFolder(DataRoot);
            EnsureFolder(PrefabsRoot);
            EnsureFolder("Assets/_Game/Scenes");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }

        private static Texture2D CreatePaletteTexture()
        {
            string texPath = $"{ArtRoot}/ShadowStrike_Palette.png";
            const int cellSize = 16;
            const int grid = 4;
            int size = cellSize * grid;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int idx = 0; idx < PaletteColors.Length; idx++)
            {
                int col = idx % grid;
                int row = idx / grid;
                Color c = PaletteColors[idx];
                for (int y = row * cellSize; y < (row + 1) * cellSize; y++)
                {
                    for (int x = col * cellSize; x < (col + 1) * cellSize; x++)
                    {
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();

            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(texPath) is TextureImporter importer)
            {
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static Material CreateSharedLitMaterial(Texture2D paletteTex)
        {
            string matPath = $"{MaterialsRoot}/Mat_ShadowStrike_Shared.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = litShader;
            }

            mat.SetTexture("_BaseMap", paletteTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateUnlitMaterial(string fileName, Color color, bool transparent)
        {
            string matPath = $"{MaterialsRoot}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlitShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = unlitShader;
            }

            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePaletteMeshes()
        {
            SavePalettePrimitiveMesh("Mesh_Floor.asset", PrimitiveType.Cube, 0);
            SavePalettePrimitiveMesh("Mesh_Wall.asset", PrimitiveType.Cube, 1);
            SavePalettePrimitiveMesh("Mesh_Crate.asset", PrimitiveType.Cube, 2);
            SavePalettePrimitiveMesh("Mesh_NinjaBody.asset", PrimitiveType.Capsule, 3);
            SavePalettePrimitiveMesh("Mesh_NinjaScarf.asset", PrimitiveType.Cube, 4);
            SavePalettePrimitiveMesh("Mesh_SentinelBody.asset", PrimitiveType.Capsule, 5);
            SavePalettePrimitiveMesh("Mesh_GunnerBody.asset", PrimitiveType.Capsule, 6);
            SavePalettePrimitiveMesh("Mesh_BossCrown.asset", PrimitiveType.Cube, 7);
            SavePalettePrimitiveMesh("Mesh_HidingBush.asset", PrimitiveType.Cube, 8);
            SavePalettePrimitiveMesh("Mesh_WeaponSteel.asset", PrimitiveType.Cube, 9);
            SavePalettePrimitiveMesh("Mesh_SkinHead.asset", PrimitiveType.Sphere, 10);
            SavePalettePrimitiveMesh("Mesh_Visor.asset", PrimitiveType.Cube, 11);
        }

        private static Mesh SavePalettePrimitiveMesh(string assetName, PrimitiveType primitiveType, int paletteIndex)
        {
            string meshPath = $"{MeshesRoot}/{assetName}";
            GameObject temp = GameObject.CreatePrimitive(primitiveType);
            Mesh sourceMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Mesh cloned = Object.Instantiate(sourceMesh);
            Object.DestroyImmediate(temp);

            int col = paletteIndex % 4;
            int row = paletteIndex / 4;
            Vector2 uvCenter = new Vector2((col + 0.5f) / 4f, (row + 0.5f) / 4f);

            Vector2[] uvs = new Vector2[cloned.vertexCount];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = uvCenter;
            }
            cloned.uv = uvs;

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(cloned, existing);
                Object.DestroyImmediate(cloned);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(cloned, meshPath);
            return cloned;
        }

        private static Mesh LoadMesh(string assetName)
        {
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshesRoot}/{assetName}");
        }

        private static GuardSettings CreateOrUpdateGuardSettings(string fileName, bool isGunner, bool isBoss)
        {
            string path = $"{DataRoot}/{fileName}";
            GuardSettings asset = AssetDatabase.LoadAssetAtPath<GuardSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GuardSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.visionRange = isBoss ? 8.5f : 8f;
            asset.visionHalfAngle = isBoss ? 40f : 35f;
            asset.eyeHeight = 1.2f;
            asset.visionStaggerInterval = 5;
            asset.patrolMoveSpeed = isBoss ? 1.8f : 2.5f;
            asset.turnSpeedDegPerSec = 360f;
            asset.waypointPauseDuration = 1.0f;
            asset.waypointReachThreshold = 0.15f;
            asset.lookTurnSpeedDegPerSec = 90f;
            asset.lookPauseDuration = 1.6f;
            asset.killRange = 1.5f;
            asset.backArcDotThreshold = -0.3f;
            asset.killWindUpDuration = 0.18f;
            asset.meterFillRate = 0.5f;
            asset.meterDecayRate = 1.0f;
            asset.suspiciousTurnSpeedDegPerSec = 60f;
            asset.aimWindUpTime = 0.25f;
            asset.fireInterval = isBoss ? 0.9f : 1.0f;
            asset.attackTurnSpeedDegPerSec = isBoss ? 75f : 90f;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        // Shorter sight than a posted Gunner and a slower fire rate, because it follows.
        private static GuardSettings CreateOrUpdateHunterSettings(string fileName)
        {
            GuardSettings asset = CreateOrUpdateGuardSettings(fileName, isGunner: true, isBoss: false);
            asset.visionRange = 7f;
            asset.fireInterval = 1.4f;
            asset.chaseMoveSpeed = 2.2f;
            asset.roamMoveSpeed = 1.4f;
            asset.chaseStopDistance = 2.5f;
            asset.roamRadius = 5f;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WeaponSettings CreateOrUpdateWeaponSettings(string fileName)
        {
            string path = $"{DataRoot}/{fileName}";
            WeaponSettings asset = AssetDatabase.LoadAssetAtPath<WeaponSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.projectileSpeed = 3.5f;
            asset.damage = 1;
            asset.maxLifetime = 4f;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static LevelRegistry CreateOrUpdateLevelRegistry()
        {
            string path = $"{DataRoot}/LevelRegistry.asset";
            LevelRegistry registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>(path);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<LevelRegistry>();
                AssetDatabase.CreateAsset(registry, path);
            }

            var entries = new List<LevelEntry>
            {
                new LevelEntry { levelNumber = 1, sceneName = "Level_01", displayTitle = "First Shadow", hintText = "Strike from behind. Wait for the guard to turn away." },
                new LevelEntry { levelNumber = 2, sceneName = "Level_02", displayTitle = "Patrol Timing", hintText = "Follow a patrol, then strike its back." },
                new LevelEntry { levelNumber = 3, sceneName = "Level_03", displayTitle = "Laser Gate", hintText = "Slip through the gap beside each beam." },
                new LevelEntry { levelNumber = 4, sceneName = "Level_04", displayTitle = "Sweeping Beams", hintText = "Wait for the beam to swing clear." },
                new LevelEntry { levelNumber = 5, sceneName = "Level_05", displayTitle = "Under Fire", hintText = "Gunners turn slowly. Circle behind them." },
                new LevelEntry { levelNumber = 6, sceneName = "Level_06", displayTitle = "Vanish", hintText = "Orange Hunters give chase. Outrun their sight." },
                new LevelEntry { levelNumber = 7, sceneName = "Level_07", displayTitle = "Crossfire", hintText = "Break line of sight to stop the shooting." },
                new LevelEntry { levelNumber = 8, sceneName = "Level_08", displayTitle = "Laser Gauntlet", hintText = "One room at a time. Watch, then move." },
                new LevelEntry { levelNumber = 9, sceneName = "Level_09", displayTitle = "Inner Sanctum", hintText = "Clear every guard for an extra star." },
                new LevelEntry { levelNumber = 10, sceneName = "Level_10", displayTitle = "Shogun Keep", hintText = "Finish the final contract." }
            };

            registry.SetLevels(entries);
            EditorUtility.SetDirty(registry);
            return registry;
        }

        private static Projectile BuildProjectilePrefab(Material projectileMat)
        {
            GameObject root = new GameObject("Projectile");
            root.tag = GameTagsAndLayers.TagProjectile;
            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerProjectile));

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.2f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 0.3f;
            MeshRenderer mr = visual.GetComponent<MeshRenderer>();
            mr.sharedMaterial = projectileMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            Projectile proj = root.AddComponent<Projectile>();
            WeaponSettings weaponSettings = AssetDatabase.LoadAssetAtPath<WeaponSettings>($"{DataRoot}/GunnerWeapon.asset");
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("defaultWeaponSettings").objectReferenceValue = weaponSettings;
            so.FindProperty("obstacleLayerMask").intValue = 1 << LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/Projectile.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<Projectile>();
        }

        private static void BuildPlayerPrefab(Material sharedMat, Material shadowMat)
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
                playerAnimator = ShadowStrikeAnimationBuilder.AttachBlinkCharacter(visualRoot.transform, BlinkCharacterRole.Player, sharedMat);
            }
            else
            {
                CreateMeshPart("Body", visualRoot.transform, LoadMesh("Mesh_NinjaBody.asset"), sharedMat, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.7f, 0.7f));
                CreateMeshPart("Head", visualRoot.transform, LoadMesh("Mesh_SkinHead.asset"), sharedMat, new Vector3(0f, 1.55f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
                CreateMeshPart("Hood", visualRoot.transform, LoadMesh("Mesh_Visor.asset"), sharedMat, new Vector3(0f, 1.62f, -0.02f), new Vector3(0.58f, 0.42f, 0.58f));
                CreateMeshPart("Scarf", visualRoot.transform, LoadMesh("Mesh_NinjaScarf.asset"), sharedMat, new Vector3(0f, 1.32f, -0.15f), new Vector3(0.45f, 0.14f, 0.55f));
            }
            CreateBlobShadow(root.transform, shadowMat, 0.95f);

            PlayerController controller = root.AddComponent<PlayerController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("animator").objectReferenceValue = playerAnimator;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, playerLayer);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/Player.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildSentinelPrefab(string prefabName, Material sharedMat, Material coneMat, Material ringMat, Material shadowMat, GuardSettings settings, bool isBoss)
        {
            string objName = isBoss ? "Guard_Boss_Sentinel" : "Guard_Sentinel";
            BlinkCharacterRole role = isBoss ? BlinkCharacterRole.BossSentinel : BlinkCharacterRole.Sentinel;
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
            so.ApplyModifiedPropertiesWithoutUndo();

            canvasObj.SetActive(false);

            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        private static void BuildGunnerPrefab(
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
            BlinkCharacterRole role = isBoss ? BlinkCharacterRole.BossGunner : BlinkCharacterRole.Gunner;
            GameObject root = CreateGuardShell(objName, sharedMat, coneMat, ringMat, shadowMat, settings,
                "Mesh_GunnerBody.asset", role, isBoss, out GameObject visualRoot, out Animator guardAnimator, out VisionConeVisual cone, out GameObject targetRing);

            if (guardAnimator == null)
            {
                // Weapon barrel fallback when Blink model is absent
                CreateMeshPart("Weapon", visualRoot.transform, LoadMesh("Mesh_WeaponSteel.asset"), sharedMat,
                    new Vector3(0.32f, 1.0f, 0.45f), new Vector3(0.14f, 0.14f, 0.7f));
            }

            GameObject spawnPoint = new GameObject("ProjectileSpawnPoint");
            spawnPoint.transform.SetParent(root.transform, false);
            spawnPoint.transform.localPosition = new Vector3(0.32f, 1.0f, 0.9f);

            GunnerGuard gunner = isHunter ? root.AddComponent<HunterGuard>() : root.AddComponent<GunnerGuard>();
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
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{prefabName}");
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
            BlinkCharacterRole role,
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

            visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            float bodyScale = isBoss ? 1.22f : 1.0f;
            visualRoot.transform.localScale = Vector3.one * bodyScale;

            guardAnimator = null;
            if (ShadowStrikeAnimationBuilder.CanBuildBlinkCharacters())
            {
                guardAnimator = ShadowStrikeAnimationBuilder.AttachBlinkCharacter(visualRoot.transform, role, sharedMat);
            }
            else
            {
                CreateMeshPart("Body", visualRoot.transform, LoadMesh(bodyMeshName), sharedMat, new Vector3(0f, 0.78f, 0f), new Vector3(0.75f, 0.75f, 0.75f));
                CreateMeshPart("Head", visualRoot.transform, LoadMesh("Mesh_SkinHead.asset"), sharedMat, new Vector3(0f, 1.58f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
                CreateMeshPart("Visor", visualRoot.transform, LoadMesh("Mesh_Visor.asset"), sharedMat, new Vector3(0f, 1.62f, 0.16f), new Vector3(0.46f, 0.16f, 0.25f));

                if (isBoss)
                {
                    CreateMeshPart("BossCrown", visualRoot.transform, LoadMesh("Mesh_BossCrown.asset"), sharedMat, new Vector3(0f, 1.96f, 0f), new Vector3(0.45f, 0.22f, 0.45f));
                }
            }

            CreateBlobShadow(visualRoot.transform, shadowMat, 1.0f);

            GameObject coneObj = new GameObject("VisionCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeVisual));
            coneObj.transform.SetParent(root.transform, false);
            coneObj.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
            coneVisual = coneObj.GetComponent<VisionConeVisual>();
            SerializedObject coneSo = new SerializedObject(coneVisual);
            coneSo.FindProperty("sensor").objectReferenceValue = sensor;
            coneSo.ApplyModifiedPropertiesWithoutUndo();

            targetRingObj = new GameObject("TargetRing", typeof(MeshFilter), typeof(MeshRenderer), typeof(TargetRingVisual));
            targetRingObj.transform.SetParent(root.transform, false);
            targetRingObj.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            targetRingObj.SetActive(false);

            return root;
        }

        private static AlertMarkVisual CreateAlertMark(Transform parent)
        {
            GameObject mark = new GameObject("AlertMark", typeof(TextMeshPro));
            mark.transform.SetParent(parent, false);
            mark.transform.localPosition = new Vector3(0f, 2.9f, 0f);

            TextMeshPro text = mark.GetComponent<TextMeshPro>();
            text.font = GetOrCreateTmpFont();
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

        private static void BuildLaserPrefab(string prefabName, Material sharedMat, Material laserMat, bool isOscillating)
        {
            GameObject root = new GameObject(isOscillating ? "Laser_Oscillating" : "Laser_Static");
            root.tag = GameTagsAndLayers.TagHazard;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(0.24f, 1.3f, 3.6f);

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "LaserBeam";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            beam.transform.localScale = new Vector3(0.12f, 0.12f, 3.6f);
            MeshRenderer beamMr = beam.GetComponent<MeshRenderer>();
            beamMr.sharedMaterial = laserMat;
            beamMr.shadowCastingMode = ShadowCastingMode.Off;

            CreateMeshPart("EmitterA", root.transform, LoadMesh("Mesh_WeaponSteel.asset"), sharedMat, new Vector3(0f, 0.5f, -1.85f), new Vector3(0.32f, 1.0f, 0.32f));
            CreateMeshPart("EmitterB", root.transform, LoadMesh("Mesh_WeaponSteel.asset"), sharedMat, new Vector3(0f, 0.5f, 1.85f), new Vector3(0.32f, 1.0f, 0.32f));

            LaserHazard hazard = root.AddComponent<LaserHazard>();
            SerializedObject so = new SerializedObject(hazard);
            so.FindProperty("isOscillating").boolValue = isOscillating;
            so.FindProperty("oscillationOffset").vector3Value = new Vector3(2.2f, 0f, 0f);
            so.FindProperty("oscillationPeriod").floatValue = 2.0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        private static void BuildHidingSpotPrefab(Material sharedMat, Material ringMat)
        {
            GameObject root = new GameObject("HidingSpot");
            root.tag = GameTagsAndLayers.TagHidingSpot;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(1.5f, 1.7f, 1.5f);

            CreateMeshPart("FoliageBase", root.transform, LoadMesh("Mesh_HidingBush.asset"), sharedMat, new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 1.1f, 1.5f));
            CreateMeshPart("FoliageTop", root.transform, LoadMesh("Mesh_HidingBush.asset"), sharedMat, new Vector3(0f, 1.1f, 0f), new Vector3(1.15f, 0.45f, 1.15f));

            GameObject highlight = new GameObject("ActiveHighlight", typeof(MeshFilter), typeof(MeshRenderer), typeof(TargetRingVisual));
            highlight.transform.SetParent(root.transform, false);
            highlight.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
            highlight.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            highlight.SetActive(false);

            HidingSpot spot = root.AddComponent<HidingSpot>();
            SerializedObject so = new SerializedObject(spot);
            so.FindProperty("activeHighlight").objectReferenceValue = highlight;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/HidingSpot.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildGameHUDPrefab()
        {
            TMP_FontAsset uiFont = GetOrCreateTmpFont();
            Sprite whiteSprite = CreateWhiteSprite();

            GameObject canvasObj = new GameObject("GameHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Safe area wrapper
            GameObject safeArea = CreateUIRect("SafeArea", canvasObj.transform, Vector2.zero, Vector2.one);
            safeArea.AddComponent<SafeAreaFitter>();

            // Top bar
            GameObject topBar = CreateUIRect("TopBar", safeArea.transform, new Vector2(0f, 1f), new Vector2(1f, 1f));
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -16f);
            topRect.sizeDelta = new Vector2(-48f, 140f);

            TextMeshProUGUI levelText = CreateText("LevelLabel", topBar.transform, uiFont, "LEVEL 01", 40, TextAlignmentOptions.TopLeft, Color.white);
            levelText.enableAutoSizing = true;
            levelText.fontSizeMin = 24;
            levelText.fontSizeMax = 42;
            RectTransform lvlRect = levelText.GetComponent<RectTransform>();
            lvlRect.anchorMin = new Vector2(0f, 0.52f);
            lvlRect.anchorMax = new Vector2(0.58f, 1f);
            lvlRect.offsetMin = Vector2.zero;
            lvlRect.offsetMax = Vector2.zero;

            TextMeshProUGUI hintText = CreateText("HintLabel", topBar.transform, uiFont, "Sneak behind guards to auto-kill.", 26, TextAlignmentOptions.BottomLeft, new Color(0.82f, 0.86f, 0.92f, 0.95f));
            hintText.enableAutoSizing = true;
            hintText.fontSizeMin = 16;
            hintText.fontSizeMax = 28;
            RectTransform hintRect = hintText.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(0.58f, 0.5f);
            hintRect.offsetMin = Vector2.zero;
            hintRect.offsetMax = Vector2.zero;

            // HP Pips
            Image[] hpPips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject pipObj = CreateUIRect($"HP_Pip_{i + 1}", topBar.transform, new Vector2(1f, 0.65f), new Vector2(1f, 0.65f));
                RectTransform pipRect = pipObj.GetComponent<RectTransform>();
                pipRect.sizeDelta = new Vector2(44f, 44f);
                pipRect.anchoredPosition = new Vector2(-150f - (2 - i) * 56f, 0f);
                Image pipImg = pipObj.AddComponent<Image>();
                pipImg.sprite = whiteSprite;
                pipImg.color = new Color(0.95f, 0.25f, 0.28f, 1f);
                hpPips[i] = pipImg;
            }

            Button pauseBtn = CreateUIButton("PauseButton", topBar.transform, uiFont, "II", 34, new Color(0.18f, 0.21f, 0.28f, 0.88f));
            RectTransform pauseBtnRect = pauseBtn.GetComponent<RectTransform>();
            pauseBtnRect.anchorMin = new Vector2(1f, 0.5f);
            pauseBtnRect.anchorMax = new Vector2(1f, 0.5f);
            pauseBtnRect.pivot = new Vector2(1f, 0.5f);
            pauseBtnRect.sizeDelta = new Vector2(92f, 92f);
            pauseBtnRect.anchoredPosition = Vector2.zero;

            // Hidden badge
            GameObject hiddenBadge = CreateUIRect("HiddenBadge", safeArea.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            RectTransform hbRect = hiddenBadge.GetComponent<RectTransform>();
            hbRect.anchoredPosition = new Vector2(0f, -185f);
            hbRect.sizeDelta = new Vector2(260f, 56f);
            Image hbBg = hiddenBadge.AddComponent<Image>();
            hbBg.color = new Color(0.15f, 0.55f, 0.38f, 0.9f);
            TextMeshProUGUI hbTxt = CreateText("Label", hiddenBadge.transform, uiFont, "HIDDEN", 30, TextAlignmentOptions.Center, Color.white);
            StretchFull(hbTxt.GetComponent<RectTransform>());
            hiddenBadge.SetActive(false);

            // Bottom-third Virtual Joystick Touch Zone
            GameObject joyZone = CreateUIRect("JoystickZone", safeArea.transform, new Vector2(0f, 0f), new Vector2(1f, 0.34f));
            Image joyZoneImg = joyZone.AddComponent<Image>();
            joyZoneImg.color = new Color(1f, 1f, 1f, 0.001f);

            GameObject joyBg = CreateUIRect("JoystickBackground", joyZone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            joyBg.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 220f);
            Image joyBgImg = joyBg.AddComponent<Image>();
            joyBgImg.color = new Color(1f, 1f, 1f, 0.16f);
            joyBgImg.raycastTarget = false;

            GameObject joyHandle = CreateUIRect("JoystickHandle", joyBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            joyHandle.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 96f);
            Image joyHandleImg = joyHandle.AddComponent<Image>();
            joyHandleImg.color = new Color(1f, 1f, 1f, 0.65f);
            joyHandleImg.raycastTarget = false;

            VirtualJoystick joystick = joyZone.AddComponent<VirtualJoystick>();
            SerializedObject joySo = new SerializedObject(joystick);
            joySo.FindProperty("background").objectReferenceValue = joyBg.GetComponent<RectTransform>();
            joySo.FindProperty("handle").objectReferenceValue = joyHandle.GetComponent<RectTransform>();
            joySo.ApplyModifiedPropertiesWithoutUndo();

            // Coins and paid heal, just above the joystick zone
            Button healBtn = CreateUIButton("HealButton", safeArea.transform, uiFont, "+1 HP  (50)", 32, new Color(0.16f, 0.52f, 0.36f, 0.95f));
            RectTransform healRect = healBtn.GetComponent<RectTransform>();
            healRect.anchorMin = new Vector2(1f, 0.34f);
            healRect.anchorMax = new Vector2(1f, 0.34f);
            healRect.pivot = new Vector2(1f, 0f);
            healRect.sizeDelta = new Vector2(300f, 100f);
            healRect.anchoredPosition = new Vector2(-24f, 16f);

            TextMeshProUGUI coinsText = CreateText("CoinsLabel", safeArea.transform, uiFont, "COINS 50", 32, TextAlignmentOptions.BottomRight, new Color(0.95f, 0.82f, 0.28f, 1f));
            RectTransform coinsRect = coinsText.GetComponent<RectTransform>();
            coinsRect.anchorMin = new Vector2(1f, 0.34f);
            coinsRect.anchorMax = new Vector2(1f, 0.34f);
            coinsRect.pivot = new Vector2(1f, 0f);
            coinsRect.sizeDelta = new Vector2(300f, 50f);
            coinsRect.anchoredPosition = new Vector2(-24f, 126f);

            // Pause Panel
            GameObject pausePanel = CreateOverlayPanel("PausePanel", safeArea.transform, new Color(0.05f, 0.07f, 0.1f, 0.84f));
            TextMeshProUGUI pauseTitle = CreateText("Title", pausePanel.transform, uiFont, "PAUSED", 64, TextAlignmentOptions.Center, Color.white);
            SetCenteredRect(pauseTitle.GetComponent<RectTransform>(), new Vector2(0f, 240f), new Vector2(600f, 100f));
            Button resumeBtn = CreatePanelButton("ResumeButton", pausePanel.transform, uiFont, "RESUME", new Vector2(0f, 60f), new Color(0.18f, 0.65f, 0.52f, 1f));
            Button pRestartBtn = CreatePanelButton("RestartButton", pausePanel.transform, uiFont, "RESTART", new Vector2(0f, -90f), new Color(0.32f, 0.36f, 0.45f, 1f));
            Button pMenuBtn = CreatePanelButton("MenuButton", pausePanel.transform, uiFont, "MAIN MENU", new Vector2(0f, -240f), new Color(0.24f, 0.26f, 0.32f, 1f));

            // Win Panel
            GameObject winPanel = CreateOverlayPanel("WinPanel", safeArea.transform, new Color(0.05f, 0.12f, 0.10f, 0.88f));
            TextMeshProUGUI winTitle = CreateText("Title", winPanel.transform, uiFont, "MISSION COMPLETE", 58, TextAlignmentOptions.Center, new Color(0.95f, 0.82f, 0.28f, 1f));
            SetCenteredRect(winTitle.GetComponent<RectTransform>(), new Vector2(0f, 520f), new Vector2(860f, 100f));
            TextMeshProUGUI winSub = CreateText("Subtitle", winPanel.transform, uiFont, "Target eliminated.", 34, TextAlignmentOptions.Center, Color.white);
            SetCenteredRect(winSub.GetComponent<RectTransform>(), new Vector2(0f, 420f), new Vector2(800f, 80f));
            TextMeshProUGUI winDetail = CreateText("ResultLabel", winPanel.transform, uiFont, "", 34, TextAlignmentOptions.Center, Color.white);
            SetCenteredRect(winDetail.GetComponent<RectTransform>(), new Vector2(0f, 220f), new Vector2(860f, 300f));
            Button nextBtn = CreatePanelButton("NextLevelButton", winPanel.transform, uiFont, "NEXT LEVEL", new Vector2(0f, 0f), new Color(0.18f, 0.68f, 0.52f, 1f));
            Button wReplayBtn = CreatePanelButton("ReplayButton", winPanel.transform, uiFont, "REPLAY", new Vector2(0f, -150f), new Color(0.32f, 0.36f, 0.45f, 1f));
            Button wMenuBtn = CreatePanelButton("MenuButton", winPanel.transform, uiFont, "MAIN MENU", new Vector2(0f, -300f), new Color(0.24f, 0.26f, 0.32f, 1f));

            // Fail Panel (One-tap restart)
            GameObject failPanel = CreateOverlayPanel("FailPanel", safeArea.transform, new Color(0.18f, 0.04f, 0.05f, 0.88f));
            Button failOneTapBtn = failPanel.AddComponent<Button>();
            failOneTapBtn.targetGraphic = failPanel.GetComponent<Image>();

            TextMeshProUGUI failTitle = CreateText("Title", failPanel.transform, uiFont, "DETECTED", 66, TextAlignmentOptions.Center, new Color(1f, 0.35f, 0.35f, 1f));
            SetCenteredRect(failTitle.GetComponent<RectTransform>(), new Vector2(0f, 200f), new Vector2(820f, 100f));
            TextMeshProUGUI failReason = CreateText("ReasonLabel", failPanel.transform, uiFont, "SPOTTED BY SENTINEL", 36, TextAlignmentOptions.Center, Color.white);
            SetCenteredRect(failReason.GetComponent<RectTransform>(), new Vector2(0f, 90f), new Vector2(820f, 80f));
            TextMeshProUGUI tapPrompt = CreateText("TapPrompt", failPanel.transform, uiFont, "TAP ANYWHERE TO RETRY", 40, TextAlignmentOptions.Center, new Color(0.95f, 0.86f, 0.42f, 1f));
            SetCenteredRect(tapPrompt.GetComponent<RectTransform>(), new Vector2(0f, -80f), new Vector2(820f, 90f));
            Button failMenuBtn = CreatePanelButton("MenuButton", failPanel.transform, uiFont, "MAIN MENU", new Vector2(0f, -290f), new Color(0.24f, 0.26f, 0.32f, 1f));

            HUDController hud = canvasObj.AddComponent<HUDController>();
            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("levelLabel").objectReferenceValue = levelText;
            hudSo.FindProperty("hintLabel").objectReferenceValue = hintText;
            SerializedProperty pipsProp = hudSo.FindProperty("hpPips");
            pipsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                pipsProp.GetArrayElementAtIndex(i).objectReferenceValue = hpPips[i];
            }
            hudSo.FindProperty("hiddenBadge").objectReferenceValue = hiddenBadge;
            hudSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            hudSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            hudSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            hudSo.FindProperty("failPanel").objectReferenceValue = failPanel;
            hudSo.FindProperty("failReasonLabel").objectReferenceValue = failReason;
            hudSo.FindProperty("winSubtitleLabel").objectReferenceValue = winSub;
            hudSo.FindProperty("winDetailLabel").objectReferenceValue = winDetail;
            hudSo.FindProperty("healButton").objectReferenceValue = healBtn;
            hudSo.FindProperty("healButtonLabel").objectReferenceValue = healBtn.GetComponentInChildren<TextMeshProUGUI>();
            hudSo.FindProperty("coinsLabel").objectReferenceValue = coinsText;
            hudSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            hudSo.FindProperty("pauseRestartButton").objectReferenceValue = pRestartBtn;
            hudSo.FindProperty("pauseMenuButton").objectReferenceValue = pMenuBtn;
            hudSo.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
            hudSo.FindProperty("winReplayButton").objectReferenceValue = wReplayBtn;
            hudSo.FindProperty("winMenuButton").objectReferenceValue = wMenuBtn;
            hudSo.FindProperty("failOneTapRestartButton").objectReferenceValue = failOneTapBtn;
            hudSo.FindProperty("failMenuButton").objectReferenceValue = failMenuBtn;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(canvasObj, $"{PrefabsRoot}/GameHUD.prefab");
            Object.DestroyImmediate(canvasObj);
        }

        private static GameObject CreateMeshPart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale)
        {
            GameObject obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return obj;
        }

        private static void CreateBlobShadow(Transform parent, Material shadowMat, float diameter)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "BlobShadow";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(parent, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(diameter, diameter, 1f);
            MeshRenderer mr = shadow.GetComponent<MeshRenderer>();
            mr.sharedMaterial = shadowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static GameObject CreateUIRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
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

        public static TMP_FontAsset GetOrCreateTmpFont()
        {
            TMP_FontAsset liberationSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (liberationSdf != null)
            {
                return liberationSdf;
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            EnsureFolder("Assets/_Game");
            EnsureFolder(ArtRoot);
            EnsureFolder($"{ArtRoot}/Fonts");

            string fontPath = $"{ArtRoot}/Fonts/ShadowStrike_TMP_Font.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (existing != null)
            {
                return existing;
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (sourceFont == null)
            {
                return null;
            }

            TMP_FontAsset tmpFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (tmpFont == null)
            {
                return null;
            }

            tmpFont.name = "ShadowStrike_TMP_Font";
            AssetDatabase.CreateAsset(tmpFont, fontPath);

            if (tmpFont.material != null)
            {
                tmpFont.material.name = "ShadowStrike_TMP_Font Material";
                AssetDatabase.AddObjectToAsset(tmpFont.material, fontPath);
            }
            if (tmpFont.atlasTexture != null)
            {
                tmpFont.atlasTexture.name = "ShadowStrike_TMP_Font Atlas";
                AssetDatabase.AddObjectToAsset(tmpFont.atlasTexture, fontPath);
            }

            EditorUtility.SetDirty(tmpFont);
            AssetDatabase.SaveAssets();
            return tmpFont;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, string content, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI txt = obj.GetComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateUIButton(string name, Transform parent, TMP_FontAsset font, string label, int fontSize, Color bgColor)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = bgColor;
            TextMeshProUGUI txt = CreateText("Label", obj.transform, font, label, fontSize, TextAlignmentOptions.Center, Color.white);
            StretchFull(txt.GetComponent<RectTransform>());
            return obj.GetComponent<Button>();
        }

        private static Button CreatePanelButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 anchoredPos, Color bgColor)
        {
            Button btn = CreateUIButton(name, parent, font, label, 36, bgColor);
            SetCenteredRect(btn.GetComponent<RectTransform>(), anchoredPos, new Vector2(460f, 108f));
            return btn;
        }

        private static GameObject CreateOverlayPanel(string name, Transform parent, Color bgColor)
        {
            GameObject panel = CreateUIRect(name, parent, Vector2.zero, Vector2.one);
            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            return panel;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetCenteredRect(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private static Sprite CreateWhiteSprite()
        {
            string path = $"{ArtRoot}/UI_White.png";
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

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            if (layer < 0)
            {
                return;
            }
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
