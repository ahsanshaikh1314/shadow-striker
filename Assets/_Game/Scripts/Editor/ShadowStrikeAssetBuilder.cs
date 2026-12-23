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
            ShadowStrikeUIBuilder.BuildHud($"{PrefabsRoot}/GameHUD.prefab");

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
            // Bosses fire a three-bullet fan and chase more heavily than Hunters.
            asset.bulletsPerShot = isBoss ? 3 : 1;
            asset.bulletSpreadDegrees = 14f;
            asset.chaseMoveSpeed = isBoss ? 1.8f : 2.2f;
            asset.roamMoveSpeed = isBoss ? 1.2f : 1.4f;
            asset.chaseStopDistance = isBoss ? 3f : 2.5f;
            asset.roamRadius = isBoss ? 4f : 5f;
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
