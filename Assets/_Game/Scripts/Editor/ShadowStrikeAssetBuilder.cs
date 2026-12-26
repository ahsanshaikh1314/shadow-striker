using System;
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
using Object = UnityEngine.Object;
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
            Hex("#333B4A"), // 3: Paving slabs
            // Row 1
            Hex("#D93845"), // 4: Ninja Scarf / Accent
            Hex("#252B36"), // 5: Trims and joints
            Hex("#64728A"), // 6: Ledges
            Hex("#F2C94C"), // 7: Boss Gold
            // Row 2
            Hex("#2E7D52"), // 8: Unused
            Hex("#333A48"), // 9: Steel / Weapon
            Hex("#4D3620"), // 10: Crate bands
            Hex("#12151C"), // 11: Dark Visor / Trim
            // Row 3 (top)
            Hex("#8FC1FF"), // 12: Zone light (glows, as do the two after it)
            Hex("#1FB8AE"), // 13: Safe light, under a vent
            Hex("#ED8936"), // 14: Orange Accent
            Hex("#FFFFFF")  // 15: White
        };

        [MenuItem("Shadow Strike/2. Create Data, Materials & Prefabs", false, 21)]
        public static void BuildAllAssetsAndPrefabs()
        {
            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            EnsureDirectories();

            Texture2D paletteTex = CreatePaletteTexture("ShadowStrike_Palette.png");
            Material sharedMat = CreateLitMaterial("Mat_ShadowStrike_Shared.mat", paletteTex);
            Material yellowConeMat = CreateSightMaterial("Mat_VisionCone_Yellow.mat", new Color(1f, 0.85f, 0.15f, 0.30f));
            Material redConeMat = CreateSightMaterial("Mat_VisionCone_Red.mat", new Color(0.95f, 0.18f, 0.18f, 0.33f));
            Material ringMat = CreateUnlitMaterial("Mat_TargetRing.mat", new Color(1f, 0.2f, 0.24f, 0.9f), transparent: true);
            Material laserMat = CreateUnlitMaterial("Mat_LaserBeam.mat", new Color(1.7f, 0.204f, 0.255f, 1f), transparent: false);
            Material projectileMat = CreateUnlitMaterial("Mat_Projectile.mat", new Color(2f, 0.7f, 0.24f, 1f), transparent: false);
            Material shadowMat = CreateUnlitMaterial("Mat_BlobShadow.mat", new Color(0f, 0f, 0f, 0.6f), transparent: true);
            shadowMat.SetTexture("_BaseMap", SoftSpot());

            CreatePaletteMeshes();
            CharacterModelBuilder.Begin();
            StageKit.Begin();
            EffectBuilder.Build();
            if (ShadowStrikeAnimationBuilder.CanBuildBlinkCharacters()) ShadowStrikeAnimationBuilder.EnsureAllControllersAndMaterials();

            GuardSettings sentinelSettings = CreateOrUpdateGuardSettings("SentinelSettings.asset", isGunner: false, isBoss: false);
            GuardSettings gunnerSettings = CreateOrUpdateGuardSettings("GunnerSettings.asset", isGunner: true, isBoss: false);
            GuardSettings bossSettings = CreateOrUpdateGuardSettings("BossSettings.asset", isGunner: true, isBoss: true);
            WeaponSettings weaponSettings = CreateOrUpdateWeaponSettings("GunnerWeapon.asset");
            GuardSettings hunterSettings = CreateOrUpdateHunterSettings("HunterSettings.asset");
            Material orangeConeMat = CreateSightMaterial("Mat_VisionCone_Orange.mat", new Color(1f, 0.5f, 0.05f, 0.36f));
            CreateOrUpdateLevelRegistry();

            _telegraphMat = CreateSightMaterial("Mat_Telegraph.mat", new Color(1f, 0.15f, 0.12f, 0.45f), "Shadow Strike/Warning");
            Material bombMat = CreateUnlitMaterial("Mat_Bomb.mat", new Color(0.12f, 0.1f, 0.1f, 1f), transparent: false);
            Material poisonMat = CreateUnlitMaterial("Mat_Poison.mat", new Color(0.55f, 1.5f, 0.4f, 1f), transparent: false);

            Projectile projectilePrefab = BuildProjectilePrefab(ShotLook.Bullet, "Projectile.prefab", weaponSettings);
            WeaponSettings arrows = KindWeapon("ArrowWeapon.asset", 25, 11f);
            Projectile arrowPrefab = BuildProjectilePrefab(ShotLook.Arrow, "Arrow.prefab", arrows);
            BuildPlayerPrefab(sharedMat, shadowMat, CreateUnlitMaterial("Mat_Chime.mat", new Color(0.4f, 0.85f, 1f, 0.9f), transparent: true));
            BuildSentinelPrefab("Guard_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, sentinelSettings, isBoss: false);
            BuildSentinelPrefab("Guard_Boss_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, bossSettings, isBoss: true);
            BuildGunnerPrefab("Guard_Gunner.prefab", sharedMat, redConeMat, ringMat, shadowMat, gunnerSettings, weaponSettings, projectilePrefab, isBoss: false);
            BuildGunnerPrefab("Guard_Boss.prefab", sharedMat, redConeMat, ringMat, shadowMat, bossSettings, KindWeapon("BossWeapon.asset", 30, 9f), projectilePrefab, isBoss: true);
            BuildGunnerPrefab("Guard_Hunter.prefab", sharedMat, orangeConeMat, ringMat, shadowMat, hunterSettings, arrows, arrowPrefab, isBoss: false, isHunter: true);
            BuildSpecialGuards(sharedMat, ringMat, shadowMat, projectilePrefab, arrowPrefab, bombMat);
            BuildTurretPrefab(sharedMat, BuildProjectilePrefab(ShotLook.Bolt, "Shot_Bolt.prefab", KindWeapon("TurretWeapon.asset", 15, 12f)));
            _alarmLaserMat = CreateUnlitMaterial("Mat_LaserAlarm.mat", new Color(1.3f, 0.35f, 1.7f, 1f), transparent: false);
            BuildLaserPrefab("Laser_Static.prefab", sharedMat, laserMat, isOscillating: false);
            BuildLaserPrefab("Laser_Oscillating.prefab", sharedMat, laserMat, isOscillating: true);
            BuildHidingSpotPrefab(sharedMat, CreateUnlitMaterial("Mat_HideRing.mat", new Color(0.2f, 0.95f, 0.82f, 0.85f), transparent: true));
            ShadowStrikeUIBuilder.BuildHud($"{PrefabsRoot}/GameHUD.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ShadowStrikeAnimationBuilder.MendLoadedCharacters();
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

        /// <summary>The palette, or a zone's version of it with some of its sixteen colours changed.</summary>
        internal static Texture2D CreatePaletteTexture(string fileName, Dictionary<int, Color> changes = null)
        {
            string texPath = $"{ArtRoot}/{fileName}";
            const int cellSize = 16;
            const int grid = 4;
            int size = cellSize * grid;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int idx = 0; idx < PaletteColors.Length; idx++)
            {
                int col = idx % grid;
                int row = idx / grid;
                Color c = changes != null && changes.TryGetValue(idx, out Color changed) ? changed : PaletteColors[idx];
                c.a = idx >= StageKit.Glow && idx <= StageKit.Lamp ? 1f : 0f; // how strongly it glows, see Room.shader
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

        internal static Material CreateLitMaterial(string fileName, Texture2D paletteTex, Color? grime = null)
        {
            string matPath = $"{MaterialsRoot}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader litShader = Shader.Find("Shadow Strike/Room");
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
            mat.SetFloat("_Glow", 1.9f);
            mat.SetTexture("_Surface", StageKit.Surface("Walls"));
            mat.SetColor("_Grime", grime ?? new Color(0.12f, 0.17f, 0.18f));
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material CreateSightMaterial(string fileName, Color colour, string shader = "Shadow Strike/Sight")
        {
            string path = $"{MaterialsRoot}/{fileName}";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            material.renderQueue = -1; // the shader's own
            material.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material CreateUnlitMaterial(string fileName, Color color, bool transparent)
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

        /// <summary>A white spot that fades out toward its rim: shadows under feet and pools of light.</summary>
        internal static Texture2D SoftSpot()
        {
            const int Size = 64;
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float away = new Vector2(x - Size * 0.5f + 0.5f, y - Size * 0.5f + 0.5f).magnitude / (Size * 0.5f);
                    float light = Mathf.Clamp01(1f - away);
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, light * light * (3f - 2f * light)));
                }
            }
            return CharacterModelBuilder.SavePicture(picture, $"{ArtRoot}/Tex_SoftSpot.png", true, 64);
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

            LevelPlan.Vision(isBoss ? GuardKind.GunnerBoss : GuardKind.Sentinel, out float sightRange, out float sightHalf);
            asset.visionRange = sightRange;
            asset.visionHalfAngle = sightHalf;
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
            asset.chaseMoveSpeed = isBoss ? 1.8f : isGunner ? 2.2f : 3.2f;
            asset.roamMoveSpeed = isBoss ? 1.2f : 1.4f;
            asset.chaseStopDistance = isBoss ? 3f : 2.5f;
            asset.roamRadius = isBoss ? 4f : 5f;
            asset.suspiciousTurnSpeedDegPerSec = 60f;
            asset.aimWindUpTime = 0.45f;
            asset.aimLockTime = 0.15f;
            asset.aimLineLength = isGunner ? 6f : 0f;
            asset.reaimEveryShot = false;
            asset.meleeRange = 2.6f; // well beyond the 1.5 m a backstab needs
            asset.meleeWindUp = 0.45f;
            asset.meleeRecovery = 0.9f;
            asset.meleeDamage = 30;
            asset.dashWindUp = 0.6f;
            asset.dashDistance = 5f;
            asset.dashSpeed = 11f;
            asset.dashRecovery = 1.2f;
            asset.dashDamage = 35;
            asset.bombRadius = 1.8f;
            asset.bombFuse = 1.2f;
            asset.bombDamage = 40;
            asset.fireInterval = isBoss ? 0.9f : 1.0f;
            asset.attackTurnSpeedDegPerSec = isBoss ? 75f : 90f;
            asset.healthPoints = isBoss ? 770 : isGunner ? 100 : 120;
            asset.xpValue = isBoss ? 120 : 20;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        // Shorter sight than a posted Gunner and a slower fire rate, because it follows.
        private static GuardSettings CreateOrUpdateHunterSettings(string fileName)
        {
            GuardSettings asset = CreateOrUpdateGuardSettings(fileName, isGunner: true, isBoss: false);
            LevelPlan.Vision(GuardKind.Hunter, out float range, out float halfAngle);
            asset.visionRange = range;
            asset.visionHalfAngle = halfAngle;
            asset.fireInterval = 1.4f;
            asset.chaseMoveSpeed = 2.2f;
            asset.roamMoveSpeed = 1.4f;
            asset.chaseStopDistance = 2.5f;
            asset.roamRadius = 5f;
            asset.healthPoints = 130;
            asset.xpValue = 30;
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

            asset.projectileSpeed = 9f;
            asset.damage = 25;
            asset.poisonPerSecond = 0f;
            asset.poisonSeconds = 0f;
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

            var entries = new List<LevelEntry>();
            foreach (LevelPlan plan in LevelPlans.Load())
            {
                entries.Add(new LevelEntry
                {
                    levelNumber = plan.Number,
                    sceneName = $"Level_{plan.Number:D2}",
                    displayTitle = plan.Title,
                    hintText = plan.Hint
                });
            }

            registry.SetLevels(entries);
            EditorUtility.SetDirty(registry);
            return registry;
        }

        private enum ShotLook { Bullet, Rifle, Arrow, Dart, Bolt, Blade }

        // Every shot is seen by its shape and the streak it leaves, both in the colour of what fired it.
        private static Projectile BuildProjectilePrefab(ShotLook look, string prefabName, WeaponSettings weapon)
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
            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerProjectile));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{prefabName}");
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
            Texture2D saved = CharacterModelBuilder.SavePicture(picture, $"{ArtRoot}/Tex_Trail.png", true, 32);
            return StageKit.Soft("Mat_Trail", saved, new Color(1.6f, 1.6f, 1.6f, 1f), light: true, order: 13);
        }

        /// <summary>The model a skin puts on the player, in the order of SkinShop.Names, which the roles follow.</summary>
        private static GameObject BuildSkinPrefab(int skin)
        {
            var holder = new GameObject("Skin");
            Animator model = ShadowStrikeAnimationBuilder.AttachCharacter(holder.transform, CharacterRole.Player + skin);
            model.transform.SetParent(null, false);
            Object.DestroyImmediate(holder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(model.gameObject, $"{PrefabsRoot}/Skin_{skin + 1}.prefab");
            Object.DestroyImmediate(model.gameObject);
            return prefab;
        }

        private static Material CreateCloakMaterial()
        {
            string path = $"{MaterialsRoot}/Mat_Cloak.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Cloak"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static void BuildPlayerPrefab(Material sharedMat, Material shadowMat, Material chimeMat)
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

            SetLayerRecursive(root, playerLayer);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/Player.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildSentinelPrefab(string prefabName, Material sharedMat, Material coneMat, Material ringMat, Material shadowMat, GuardSettings settings, bool isBoss)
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
            CharacterRole role = isBoss ? CharacterRole.CannonBoss : isHunter ? CharacterRole.Hunter : CharacterRole.Gunner;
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
            AddGuardExtras(so, root.transform);
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        private static Material _telegraphMat;
        private static Material _alarmLaserMat;

        // Attack warnings and the hit-point pips every guard carries.
        private static void AddGuardExtras(SerializedObject guard, Transform root)
        {
            GameObject pips = new GameObject("HitPips", typeof(TextMeshPro));
            pips.transform.SetParent(root, false);
            pips.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            pips.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            TextMeshPro text = pips.GetComponent<TextMeshPro>();
            text.font = GetOrCreateTmpFont();
            text.fontSize = 6f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.35f, 0.3f, 1f);
            text.characterSpacing = 30f;
            text.rectTransform.sizeDelta = new Vector2(2f, 0.8f);
            pips.SetActive(false);

            Material gold = CreateUnlitMaterial("Mat_EliteRing.mat", new Color(1f, 0.78f, 0.2f, 0.85f), transparent: true);
            guard.FindProperty("eliteRing").objectReferenceValue = CreateRing("EliteRing", root, gold, 0.75f, 1.04f);
            guard.FindProperty("hitPips").objectReferenceValue = text;
            guard.FindProperty("telegraphMaterial").objectReferenceValue = _telegraphMat;
        }

        private static GuardSettings KindSettings(string fileName, GuardKind kind, Action<GuardSettings> tune)
        {
            GuardSettings asset = CreateOrUpdateGuardSettings(fileName, isGunner: true, isBoss: false);
            LevelPlan.Vision(kind, out float range, out float halfAngle);
            asset.visionRange = range;
            asset.visionHalfAngle = halfAngle;
            asset.aimLineLength = 0f;
            asset.aimLockTime = 0f;
            tune(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WeaponSettings KindWeapon(string fileName, int damage, float speed)
        {
            WeaponSettings asset = CreateOrUpdateWeaponSettings(fileName);
            asset.damage = damage;
            asset.projectileSpeed = speed;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // Sniper, Lookout, Spitter and Bomber are Gunners with their own numbers; the Ninja dashes instead.
        private static void BuildSpecialGuards(Material sharedMat, Material ringMat, Material shadowMat,
            Projectile projectile, Projectile arrow, Material bombMat)
        {
            WeaponSettings pellet = KindWeapon("LookoutWeapon.asset", 20, 9.5f);
            WeaponSettings rifle = KindWeapon("SniperWeapon.asset", 60, 28f);
            WeaponSettings dart = KindWeapon("SpitterWeapon.asset", 10, 8f);
            dart.poisonPerSecond = 6f;
            dart.poisonSeconds = 4f;
            EditorUtility.SetDirty(dart);
            Projectile dartPrefab = BuildProjectilePrefab(ShotLook.Dart, "PoisonDart.prefab", dart);
            Projectile riflePrefab = BuildProjectilePrefab(ShotLook.Rifle, "Shot_Rifle.prefab", rifle);

            GuardSettings sniper = KindSettings("SniperSettings.asset", GuardKind.Sniper, a =>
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
            GuardSettings lookout = KindSettings("LookoutSettings.asset", GuardKind.Lookout, a =>
            {
                a.aimWindUpTime = 0.5f;
                a.fireInterval = 1.6f;
                a.bulletsPerShot = 3;
                a.bulletSpreadDegrees = 18f;
                a.healthPoints = 80;
                a.xpValue = 20;
            });
            GuardSettings spitter = KindSettings("SpitterSettings.asset", GuardKind.Spitter, a =>
            {
                a.aimWindUpTime = 0.6f;
                a.fireInterval = 2.5f;
                a.aimLockTime = 0.2f;
                a.aimLineLength = 6f;
                a.healthPoints = 90;
                a.xpValue = 30;
            });
            GuardSettings bomber = KindSettings("BomberSettings.asset", GuardKind.Bomber, a =>
            {
                a.aimWindUpTime = 0.7f;
                a.fireInterval = 3f;
                a.healthPoints = 110;
                a.xpValue = 30;
            });
            GuardSettings ninja = KindSettings("NinjaSettings.asset", GuardKind.Ninja, a =>
            {
                a.dashWindUp = 0.5f;
                a.dashRecovery = 1f;
                a.healthPoints = 100;
                a.xpValue = 30;
            });

            // The Crescent Twins' blades, for the endless arenas.
            BuildProjectilePrefab(ShotLook.Blade, "Shot_Blade.prefab", KindWeapon("TwinWeapon.asset", 11, 8.5f));

            BuildSpecialGuard<GunnerGuard>("Guard_Sniper", CharacterRole.Sniper, sniper, rifle, riflePrefab, new Color(0.55f, 0.35f, 1f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<GunnerGuard>("Guard_Lookout", CharacterRole.Lookout, lookout, pellet, projectile, new Color(1f, 0.4f, 0.75f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<GunnerGuard>("Guard_Spitter", CharacterRole.Spitter, spitter, dart, dartPrefab, new Color(0.3f, 0.9f, 0.25f), sharedMat, ringMat, shadowMat);
            BuildSpecialGuard<BomberGuard>("Guard_Bomber", CharacterRole.Bomber, bomber, null, null, new Color(0.95f, 0.45f, 0.05f), sharedMat, ringMat, shadowMat,
                so => so.FindProperty("bombMaterial").objectReferenceValue = bombMat);
            BuildSpecialGuard<LungeGuard>("Guard_Ninja", CharacterRole.Ninja, ninja, null, null, new Color(0.15f, 0.85f, 0.85f), sharedMat, ringMat, shadowMat);

            // Nightmare's own, met nowhere else.
            WeaponSettings slugs = KindWeapon("GatlingWeapon.asset", 16, 10f);
            GuardSettings reaver = KindSettings("ReaverSettings.asset", GuardKind.Reaver, a =>
            {
                a.dashWindUp = 0.5f;
                a.dashRecovery = 0.9f;
                a.extraDashes = 1;
                a.healthPoints = 140;
                a.xpValue = 45;
            });
            GuardSettings gatling = KindSettings("GatlingSettings.asset", GuardKind.Gatling, a =>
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
            GuardSettings demolisher = KindSettings("DemolisherSettings.asset", GuardKind.Demolisher, a =>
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
            Material coneMat = CreateSightMaterial($"Mat_Cone_{name}.mat", new Color(colour.r, colour.g, colour.b, 0.32f));
            Material markerMat = CreateUnlitMaterial($"Mat_Marker_{name}.mat", colour, transparent: false);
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

            SetLayerRecursive(root, LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard));
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>Gives a placed guard extra hit points; armoured guards also stand a little larger.</summary>
        internal static void SetToughness(GameObject guardObj, int hits, bool enlarge)
        {
            if (hits <= 1) return;
            SerializedObject so = new SerializedObject(guardObj.GetComponent<GuardBase>());
            so.FindProperty("maxHits").intValue = hits;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (enlarge)
            {
                Transform visual = guardObj.transform.Find("VisualRoot");
                if (visual != null) visual.localScale *= 1.15f;
            }
        }

        /// <summary>A floor plate wired to turrets, with the wires drawn along the floor.</summary>
        internal static TurretSwitch CreateSwitch(Transform parent, Vector3 position, System.Collections.Generic.List<TurretHazard> wired)
        {
            Material live = CreateUnlitMaterial("Mat_Switch.mat", new Color(0.3f, 0.55f, 1f, 1f), transparent: false);
            Material used = CreateUnlitMaterial("Mat_SwitchUsed.mat", new Color(0.3f, 0.33f, 0.4f, 1f), transparent: false);

            GameObject root = new GameObject("TurretSwitch");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            Renderer plate = FlatBlock("Plate", root.transform, live, position + Vector3.up * 0.04f, new Vector3(1.1f, 0.08f, 1.1f));
            foreach (TurretHazard turret in wired)
            {
                Vector3 to = turret.transform.position;
                Vector3 corner = new Vector3(to.x, 0f, position.z);
                Wire(root.transform, live, position, corner);
                Wire(root.transform, live, corner, to);
            }

            TurretSwitch component = root.AddComponent<TurretSwitch>();
            SerializedObject so = new SerializedObject(component);
            SerializedProperty list = so.FindProperty("turrets");
            list.arraySize = wired.Count;
            for (int i = 0; i < wired.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = wired[i];
            so.FindProperty("plate").objectReferenceValue = plate;
            so.FindProperty("liveMaterial").objectReferenceValue = live;
            so.FindProperty("usedMaterial").objectReferenceValue = used;
            so.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static void Wire(Transform parent, Material material, Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            if (delta.magnitude < 0.05f) return;
            Renderer wire = FlatBlock("Wire", parent, material, (from + to) * 0.5f + Vector3.up * 0.02f, new Vector3(0.08f, 0.03f, delta.magnitude));
            wire.transform.rotation = Quaternion.LookRotation(delta);
        }

        private static Renderer FlatBlock(string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = size;
            MeshRenderer renderer = block.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private const string SpiderPath = "Assets/_Game/ArtSource/SpiderBot.fbx";

        private static void BuildTurretPrefab(Material sharedMat, Projectile projectile)
        {
            GuardSettings settings = CreateOrUpdateGuardSettings("TurretSettings.asset", isGunner: true, isBoss: false);
            settings.visionRange = LevelPlan.TurretRange;
            settings.visionHalfAngle = LevelPlan.TurretHalfAngle;
            EditorUtility.SetDirty(settings);
            WeaponSettings weapon = KindWeapon("TurretWeapon.asset", 15, 7f);
            Material coneMat = CreateSightMaterial("Mat_Cone_Turret.mat", new Color(0.3f, 0.55f, 1f, 0.3f));

            GameObject root = new GameObject("Turret");
            root.tag = GameTagsAndLayers.TagHazard;
            VisionSensor sensor = root.AddComponent<VisionSensor>();
            SerializedObject sensorSo = new SerializedObject(sensor);
            sensorSo.FindProperty("settings").objectReferenceValue = settings;
            sensorSo.FindProperty("obstacleLayerMask").intValue = 1 << LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            sensorSo.ApplyModifiedPropertiesWithoutUndo();

            // Its legs and body stay where they stand; the head and its eye turn with the sweep.
            var eye = new Color(0.3f, 0.6f, 1f);
            Color? Paint(string material) => material.StartsWith("Light") ? PropMesh.Matt("#4E5A78") : material.StartsWith("Dark") ? PropMesh.Matt("#1C2132") : PropMesh.Glow(eye);
            Bounds size = new PropMesh().Model(SpiderPath, Matrix4x4.identity, spot => Color.white).Bounds;
            float scale = 1.45f / Mathf.Max(size.size.x, size.size.z);
            // It sits on a post, so that its eye can be seen over the walls it stands behind.
            const float Perch = 0.7f;
            Matrix4x4 at = Matrix4x4.Translate(Vector3.up * Perch) * Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-new Vector3(size.center.x, size.min.y, size.center.z));
            GameObject stand = PropMesh.Place("Stand", root.transform, new PropMesh()
                .Model(SpiderPath, at, spot => spot.Part == "Head" ? null : Paint(spot.Material))
                .Tube(new Vector3(0f, Perch * 0.5f, 0f), 0.24f, 0.17f, Perch, PropMesh.Matt("#262C3D"))
                .Tube(new Vector3(0f, 0.06f, 0f), 0.42f, 0.36f, 0.12f, PropMesh.Matt("#1A1F2D"))
                .Tube(new Vector3(0f, Perch - 0.04f, 0f), 0.5f, 0.62f, 0.09f, PropMesh.Matt("#333B50"))
                .Ring(new Vector3(0f, Perch - 0.14f, 0f), 0.24f, 0.04f, PropMesh.Glow(eye), sides: 8).Save("Prop_SpiderBody"), Vector3.zero, Quaternion.identity, Vector3.one);
            PropMesh.Place("Head", root.transform, new PropMesh()
                .Model(SpiderPath, at, spot => spot.Part == "Head" ? Paint(spot.Material) : null).Save("Prop_SpiderHead"), Vector3.zero, Quaternion.identity, Vector3.one);
            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 1f, 0.5f);

            GameObject coneObj = new GameObject("VisionCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeVisual));
            coneObj.transform.SetParent(root.transform, false);
            coneObj.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
            VisionConeVisual cone = coneObj.GetComponent<VisionConeVisual>();
            SerializedObject coneSo = new SerializedObject(cone);
            coneSo.FindProperty("sensor").objectReferenceValue = sensor;
            coneSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject so = new SerializedObject(root.AddComponent<TurretHazard>());
            so.FindProperty("cone").objectReferenceValue = cone;
            so.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            so.FindProperty("weapon").objectReferenceValue = weapon;
            so.FindProperty("muzzle").objectReferenceValue = muzzle.transform;
            so.FindProperty("telegraphMaterial").objectReferenceValue = _telegraphMat;
            so.FindProperty("stand").objectReferenceValue = stand.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsRoot}/Turret.prefab");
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

            targetRingObj = CreateRing("TargetRing", root.transform, ringMat, 0.65f, 0.9f);

            return root;
        }

        // A flat pulsing ring, off until something turns it on.
        private static GameObject CreateRing(string name, Transform parent, Material material, float inner, float outer,
            float pulseSpeed = 8f, float pulseAmount = 0.08f)
        {
            GameObject ring = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(TargetRingVisual));
            ring.transform.SetParent(parent, false);
            ring.GetComponent<MeshRenderer>().sharedMaterial = material;
            SerializedObject so = new SerializedObject(ring.GetComponent<TargetRingVisual>());
            so.FindProperty("innerRadius").floatValue = inner;
            so.FindProperty("outerRadius").floatValue = outer;
            so.FindProperty("pulseSpeed").floatValue = pulseSpeed;
            so.FindProperty("pulseScaleAmount").floatValue = pulseAmount;
            so.ApplyModifiedPropertiesWithoutUndo();
            ring.SetActive(false);
            return ring;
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

            // A thinner thread below the main beam shows that ducking is no way past.
            Material thread = laserMat;
            GameObject low = PlanGeometry.Primitive("LowBeam", PrimitiveType.Cube, root.transform, thread, new Vector3(0f, 0.38f, 0f), new Vector3(0.05f, 0.05f, 3.6f));
            low.GetComponent<MeshRenderer>().receiveShadows = false;
            PropMesh.Place("EmitterA", root.transform, StageKit.Emitter(), new Vector3(0f, 0f, -1.85f), Quaternion.identity, Vector3.one);
            PropMesh.Place("EmitterB", root.transform, StageKit.Emitter(), new Vector3(0f, 0f, 1.85f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);

            LaserHazard hazard = root.AddComponent<LaserHazard>();
            SerializedObject so = new SerializedObject(hazard);
            so.FindProperty("isOscillating").boolValue = isOscillating;
            so.FindProperty("oscillationOffset").vector3Value = new Vector3(2.2f, 0f, 0f);
            so.FindProperty("oscillationPeriod").floatValue = 2.0f;
            so.FindProperty("plainMaterial").objectReferenceValue = laserMat;
            so.FindProperty("alarmMaterial").objectReferenceValue = _alarmLaserMat;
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

            PropMesh.Place("Grate", root.transform, StageKit.Vent(), Vector3.zero, Quaternion.identity, Vector3.one, sharedMat);
            StageKit.Steam(root.transform);

            // Waist high, where the low walls beside a vent do not cover it. Vents stand against walls whose
            // far side is 1.25 m away, so a larger ring would come out through them.
            GameObject highlight = CreateRing("ActiveHighlight", root.transform, ringMat, 1.07f, 1.21f, pulseSpeed: 3f, pulseAmount: 0.02f);
            highlight.transform.localPosition = new Vector3(0f, 1f, 0f);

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

        /// <summary>
        /// Ibarra Real Nova, from the icon pack (free licence), with Unity's own font behind it for anything it lacks. It is
        /// made once and then kept, as every text in the game points at it.
        /// </summary>
        public static TMP_FontAsset GetOrCreateTmpFont()
        {
            const string FontPath = "Assets/_Game/Art/Fonts/Ibarra_SemiBold.asset";
            TMP_FontAsset face = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (face != null) return face;
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Modern GDR - Free icons pack/01_Demo/Font/IbarraRealNova-SemiBold.ttf");
            if (source != null)
            {
                EnsureFolder("Assets/_Game/Art/Fonts");
                face = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                var letters = new System.Text.StringBuilder("\u00a0\u00b7\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u00d7\u00b0");
                for (char c = ' '; c <= '~'; c++) letters.Append(c);
                face.TryAddCharacters(letters.ToString(), out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.Log($"[Shadow Strike] The font lacks: {missing}");
                face.atlasPopulationMode = AtlasPopulationMode.Static;
                if (fallback != null) face.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                face.name = "Ibarra_SemiBold";
                AssetDatabase.CreateAsset(face, FontPath);
                face.material.name = "Ibarra_SemiBold Material";
                face.atlasTexture.name = "Ibarra_SemiBold Atlas";
                AssetDatabase.AddObjectToAsset(face.material, face);
                AssetDatabase.AddObjectToAsset(face.atlasTexture, face);
                AssetDatabase.SaveAssets();
                return face;
            }
            if (fallback != null) return fallback;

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
