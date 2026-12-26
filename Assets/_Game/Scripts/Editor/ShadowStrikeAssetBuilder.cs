using System.IO;
using ShadowStrike.Guards;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Makes the shared materials, tuning data and every gameplay and UI prefab, in order. The work is in the
    /// builders beside this one: MaterialBuilder, FontBuilder, GuardDataBuilder, ProjectileBuilder,
    /// PlayerPrefabBuilder, GuardPrefabBuilder, HazardPrefabBuilder and PrefabKit.
    /// </summary>
    public static class ShadowStrikeAssetBuilder
    {
        public const string ArtRoot = "Assets/_Game/Art";
        public const string MaterialsRoot = "Assets/_Game/Art/Materials";
        public const string MeshesRoot = "Assets/_Game/Art/Meshes";
        public const string DataRoot = "Assets/_Game/Data";
        public const string PrefabsRoot = "Assets/_Game/Prefabs";

        // Made during the build and used by more than one builder.
        internal static Material TelegraphMaterial;  // attack warnings
        internal static Material AlarmLaserMaterial; // purple beams that raise the alarm

        [MenuItem("Shadow Strike/2. Create Data, Materials & Prefabs", false, 21)]
        public static void BuildAllAssetsAndPrefabs()
        {
            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            EnsureDirectories();

            Texture2D paletteTex = MaterialBuilder.CreatePaletteTexture("ShadowStrike_Palette.png");
            Material sharedMat = MaterialBuilder.CreateLitMaterial("Mat_ShadowStrike_Shared.mat", paletteTex);
            Material yellowConeMat = MaterialBuilder.CreateSightMaterial("Mat_VisionCone_Yellow.mat", new Color(1f, 0.85f, 0.15f, 0.30f));
            Material redConeMat = MaterialBuilder.CreateSightMaterial("Mat_VisionCone_Red.mat", new Color(0.95f, 0.18f, 0.18f, 0.33f));
            Material ringMat = MaterialBuilder.CreateUnlitMaterial("Mat_TargetRing.mat", new Color(1f, 0.2f, 0.24f, 0.9f), transparent: true);
            Material laserMat = MaterialBuilder.CreateUnlitMaterial("Mat_LaserBeam.mat", new Color(1.7f, 0.204f, 0.255f, 1f), transparent: false);
            Material projectileMat = MaterialBuilder.CreateUnlitMaterial("Mat_Projectile.mat", new Color(2f, 0.7f, 0.24f, 1f), transparent: false);
            Material shadowMat = MaterialBuilder.CreateUnlitMaterial("Mat_BlobShadow.mat", new Color(0f, 0f, 0f, 0.6f), transparent: true);
            shadowMat.SetTexture("_BaseMap", MaterialBuilder.SoftSpot());

            MaterialBuilder.CreatePaletteMeshes();
            CharacterModelBuilder.Begin();
            StageKit.Begin();
            EffectBuilder.Build();
            if (ShadowStrikeAnimationBuilder.CanBuildBlinkCharacters()) ShadowStrikeAnimationBuilder.EnsureAllControllersAndMaterials();

            GuardSettings sentinelSettings = GuardDataBuilder.CreateOrUpdateGuardSettings("SentinelSettings.asset", isGunner: false, isBoss: false);
            GuardSettings gunnerSettings = GuardDataBuilder.CreateOrUpdateGuardSettings("GunnerSettings.asset", isGunner: true, isBoss: false);
            GuardSettings bossSettings = GuardDataBuilder.CreateOrUpdateGuardSettings("BossSettings.asset", isGunner: true, isBoss: true);
            WeaponSettings weaponSettings = GuardDataBuilder.CreateOrUpdateWeaponSettings("GunnerWeapon.asset");
            GuardSettings hunterSettings = GuardDataBuilder.CreateOrUpdateHunterSettings("HunterSettings.asset");
            Material orangeConeMat = MaterialBuilder.CreateSightMaterial("Mat_VisionCone_Orange.mat", new Color(1f, 0.5f, 0.05f, 0.36f));

            TelegraphMaterial = MaterialBuilder.CreateSightMaterial("Mat_Telegraph.mat", new Color(1f, 0.15f, 0.12f, 0.45f), "Shadow Strike/Warning");
            Material bombMat = MaterialBuilder.CreateUnlitMaterial("Mat_Bomb.mat", new Color(0.12f, 0.1f, 0.1f, 1f), transparent: false);
            Material poisonMat = MaterialBuilder.CreateUnlitMaterial("Mat_Poison.mat", new Color(0.55f, 1.5f, 0.4f, 1f), transparent: false);

            Projectile projectilePrefab = ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Bullet, "Projectile.prefab", weaponSettings);
            WeaponSettings arrows = GuardDataBuilder.KindWeapon("ArrowWeapon.asset", 25, 11f);
            Projectile arrowPrefab = ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Arrow, "Arrow.prefab", arrows);
            PlayerPrefabBuilder.BuildPlayerPrefab(sharedMat, shadowMat, MaterialBuilder.CreateUnlitMaterial("Mat_Chime.mat", new Color(0.4f, 0.85f, 1f, 0.9f), transparent: true));
            GuardPrefabBuilder.BuildSentinelPrefab("Guard_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, sentinelSettings, isBoss: false);
            GuardPrefabBuilder.BuildSentinelPrefab("Guard_Boss_Sentinel.prefab", sharedMat, yellowConeMat, ringMat, shadowMat, bossSettings, isBoss: true);
            GuardPrefabBuilder.BuildGunnerPrefab("Guard_Gunner.prefab", sharedMat, redConeMat, ringMat, shadowMat, gunnerSettings, weaponSettings, projectilePrefab, isBoss: false);
            GuardPrefabBuilder.BuildGunnerPrefab("Guard_Boss.prefab", sharedMat, redConeMat, ringMat, shadowMat, bossSettings, GuardDataBuilder.KindWeapon("BossWeapon.asset", 30, 9f), projectilePrefab, isBoss: true);
            GuardPrefabBuilder.BuildGunnerPrefab("Guard_Hunter.prefab", sharedMat, orangeConeMat, ringMat, shadowMat, hunterSettings, arrows, arrowPrefab, isBoss: false, isHunter: true);
            GuardPrefabBuilder.BuildSpecialGuards(sharedMat, ringMat, shadowMat, projectilePrefab, arrowPrefab, bombMat);
            HazardPrefabBuilder.BuildTurretPrefab(sharedMat, ProjectileBuilder.BuildProjectilePrefab(ProjectileBuilder.ShotLook.Bolt, "Shot_Bolt.prefab", GuardDataBuilder.KindWeapon("TurretWeapon.asset", 15, 12f)));
            AlarmLaserMaterial = MaterialBuilder.CreateUnlitMaterial("Mat_LaserAlarm.mat", new Color(1.3f, 0.35f, 1.7f, 1f), transparent: false);
            HazardPrefabBuilder.BuildLaserPrefab("Laser_Static.prefab", sharedMat, laserMat, isOscillating: false);
            HazardPrefabBuilder.BuildLaserPrefab("Laser_Oscillating.prefab", sharedMat, laserMat, isOscillating: true);
            HazardPrefabBuilder.BuildHidingSpotPrefab(sharedMat, MaterialBuilder.CreateUnlitMaterial("Mat_HideRing.mat", new Color(0.2f, 0.95f, 0.82f, 0.85f), transparent: true));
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

        internal static void EnsureFolder(string path)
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
    }
}
