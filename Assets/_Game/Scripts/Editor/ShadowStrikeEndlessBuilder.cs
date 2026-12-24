using System.Collections.Generic;
using System.IO;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Procedurally generates all Endless Mode ScriptableObjects, chunk prefabs,
    /// StormWall prefab, and EndlessMode.unity scene.
    /// </summary>
    public static class ShadowStrikeEndlessBuilder
    {
        private const string EndlessDataRoot = "Assets/_Game/Data/Endless";
        private const string EndlessPrefabsRoot = "Assets/_Game/Prefabs/Endless";
        public const string EndlessScenePath = "Assets/_Game/Scenes/EndlessMode.unity";

        private class BuilderAssets
        {
            public Material SharedMat;
            public Material StormTrailMat;
            public Material StormEdgeMat;
            public Material BarrierMat;
            public Mesh FloorMesh;
            public Mesh WallMesh;
            public Mesh CrateMesh;
            public GameObject SentinelPrefab;
            public GameObject GunnerPrefab;
            public GameObject BossPrefab;
            public GameObject StaticLaserPrefab;
            public GameObject OscillatingLaserPrefab;
            public GameObject HidingSpotPrefab;
            public GameObject SniperPrefab;
            public GameObject LookoutPrefab;
            public GameObject NinjaPrefab;
            public GameObject BomberPrefab;
            public GameObject SpitterPrefab;
            public GameObject TurretPrefab;
            public int ObstacleLayer;
        }

        [MenuItem("Shadow Strike/Endless/Build Endless Mode Assets & Scene", false, 30)]
        public static void BuildAllEndless()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ShadowStrikeProjectSetup.EnsureTagsAndLayers();
            EnsureDirectories();

            BuilderAssets assets = LoadBuilderAssets();

            List<EndlessBuffDefinition> buffs = CreateAllBuffs();
            List<EndlessChunkDefinition> chunks = CreateStandardChunks(assets);
            EndlessChunkDefinition bossChunk = CreateBossArenaChunk(assets);
            GameObject stormPrefab = CreateStormWallPrefab(assets);

            EndlessModeConfig config = CreateOrUpdateModeConfig(buffs, chunks, bossChunk);
            BuildEndlessScene();
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Shadow Strike] Endless Mode assets, prefabs, and EndlessMode.unity generated successfully.");
        }

        private static void EnsureDirectories()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder("Assets/_Game/Data");
            EnsureFolder(EndlessDataRoot);
            EnsureFolder("Assets/_Game/Prefabs");
            EnsureFolder(EndlessPrefabsRoot);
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

        private static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/{name}.prefab");

        private static BuilderAssets LoadBuilderAssets()
        {
            return new BuilderAssets
            {
                SharedMat = AssetDatabase.LoadAssetAtPath<Material>($"{ShadowStrikeAssetBuilder.MaterialsRoot}/Mat_ShadowStrike_Shared.mat"),
                StormTrailMat = CreateUnlitMaterial("Mat_Endless_StormTrail.mat", new Color(0.08f, 0.02f, 0.04f, 0.92f), transparent: true),
                StormEdgeMat = CreateUnlitMaterial("Mat_Endless_StormEdge.mat", new Color(0.95f, 0.14f, 0.20f, 1f), transparent: false),
                BarrierMat = CreateUnlitMaterial("Mat_Endless_Barrier.mat", new Color(0.95f, 0.18f, 0.20f, 0.45f), transparent: true),
                FloorMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Floor.asset"),
                WallMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Wall.asset"),
                CrateMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/Mesh_Crate.asset"),
                SentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Sentinel.prefab"),
                GunnerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Gunner.prefab"),
                BossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Guard_Boss.prefab"),
                StaticLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Static.prefab"),
                OscillatingLaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Laser_Oscillating.prefab"),
                HidingSpotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/HidingSpot.prefab"),
                ObstacleLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle),
                SniperPrefab = Prefab("Guard_Sniper"),
                LookoutPrefab = Prefab("Guard_Lookout"),
                NinjaPrefab = Prefab("Guard_Ninja"),
                BomberPrefab = Prefab("Guard_Bomber"),
                SpitterPrefab = Prefab("Guard_Spitter"),
                TurretPrefab = Prefab("Turret")
            };
        }

        private static Material CreateUnlitMaterial(string fileName, Color color, bool transparent)
        {
            string matPath = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{fileName}";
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

        private static List<EndlessBuffDefinition> CreateAllBuffs()
        {
            Color commonCol = new Color(0.55f, 0.78f, 0.90f, 1f);
            Color rareCol = new Color(0.22f, 0.70f, 0.67f, 1f);
            Color epicCol = new Color(0.75f, 0.42f, 0.95f, 1f);
            Color relicCol = new Color(0.95f, 0.79f, 0.30f, 1f);

            var list = new List<EndlessBuffDefinition>
            {
                CreateBuff("Buff_SwiftSteps", "SWIFT STEPS", "+12% movement speed.", BuffRarity.Common, commonCol, 3, 1.2f, b =>
                {
                    b.moveSpeedAdd = 0.12f;
                }),
                CreateBuff("Buff_IronWill", "IRON WILL", "+25 max health and heal 25.", BuffRarity.Common, commonCol, 3, 1.0f, b =>
                {
                    b.bonusMaxHP = 25;
                }),
                CreateBuff("Buff_SilentFootwork", "SILENT FOOTWORK", "-15% guard vision range and -20% Sentinel alert fill rate.", BuffRarity.Common, commonCol, 3, 1.1f, b =>
                {
                    b.visionRangeMultDelta = -0.15f;
                    b.sentinelFillRateMultDelta = -0.20f;
                }),
                CreateBuff("Buff_QuickBlade", "QUICK BLADE", "-20% assassination wind-up and +15% XP gain.", BuffRarity.Common, commonCol, 3, 1.1f, b =>
                {
                    b.killWindUpMultDelta = -0.20f;
                    b.xpMultAdd = 0.15f;
                }),
                CreateBuff("Buff_PhantomReach", "PHANTOM REACH", "+0.55m kill range and wider back-arc assassination angle.", BuffRarity.Rare, rareCol, 2, 0.85f, b =>
                {
                    b.killRangeAdd = 0.55f;
                    b.backArcDotBonus = 0.20f;
                }),
                CreateBuff("Buff_ChainBlink", "CHAIN BLINK", "Kills blink behind the nearest guard within 3.5m for an instant chain strike.", BuffRarity.Epic, epicCol, 2, 0.65f, b =>
                {
                    b.specialEffect = BuffEffectType.ChainBlink;
                    b.specialValue = 3.5f;
                }),
                CreateBuff("Buff_SmokeShroud", "SMOKE SHROUD", "Kills drop a 2.5s stealth smoke shroud at your feet.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.specialEffect = BuffEffectType.SmokeShroud;
                    b.specialValue = 2.5f;
                }),
                CreateBuff("Buff_BladeDeflect", "BLADE DEFLECT", "While moving, reflect an incoming projectile back to kill its shooter (1.5s cd).", BuffRarity.Epic, epicCol, 2, 0.65f, b =>
                {
                    b.specialEffect = BuffEffectType.BladeDeflect;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_ShadowSurge", "SHADOW SURGE", "Leaving a hiding spot grants a 2.0s speed burst and halves nearby Sentinel awareness.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.specialEffect = BuffEffectType.ShadowSurge;
                    b.specialValue = 2.0f;
                }),
                CreateBuff("Buff_StormLeech", "STORM LEECH", "Kills stall the Shadow Storm +0.5s longer and push it back 1.5m.", BuffRarity.Rare, rareCol, 2, 0.8f, b =>
                {
                    b.stormStallBonus = 0.5f;
                    b.stormPushbackOnKill = 1.5f;
                    b.specialEffect = BuffEffectType.StormLeech;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_EmpStep", "EMP STEP", "Approaching a laser disables it for 1.5s (8s cooldown).", BuffRarity.Rare, rareCol, 2, 0.75f, b =>
                {
                    b.specialEffect = BuffEffectType.EmpStep;
                    b.specialValue = 1.5f;
                }),
                CreateBuff("Buff_ShogunSoul", "SHOGUN SOUL", "Relic: +25 max health, +10% speed, +0.4m kill range, and +25% XP.", BuffRarity.BossRelic, relicCol, 2, 1.0f, b =>
                {
                    b.bonusMaxHP = 25;
                    b.moveSpeedAdd = 0.10f;
                    b.killRangeAdd = 0.40f;
                    b.xpMultAdd = 0.25f;
                })
            };

            return list;
        }

        private static EndlessBuffDefinition CreateBuff(
            string assetName,
            string displayName,
            string description,
            BuffRarity rarity,
            Color accent,
            int maxStacks,
            float weight,
            System.Action<EndlessBuffDefinition> configure)
        {
            string path = $"{EndlessDataRoot}/{assetName}.asset";
            EndlessBuffDefinition asset = AssetDatabase.LoadAssetAtPath<EndlessBuffDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EndlessBuffDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.buffId = assetName;
            asset.displayName = displayName;
            asset.description = description;
            asset.rarity = rarity;
            asset.cardAccentColor = accent;
            asset.maxStacks = maxStacks;
            asset.selectionWeight = weight;
            asset.moveSpeedAdd = 0f;
            asset.bonusMaxHP = 0;
            asset.killRangeAdd = 0f;
            asset.backArcDotBonus = 0f;
            asset.killWindUpMultDelta = 0f;
            asset.visionRangeMultDelta = 0f;
            asset.sentinelFillRateMultDelta = 0f;
            asset.xpMultAdd = 0f;
            asset.stormStallBonus = 0f;
            asset.stormPushbackOnKill = 0f;
            asset.specialEffect = BuffEffectType.None;
            asset.specialValue = 0f;

            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static List<EndlessChunkDefinition> CreateStandardChunks(BuilderAssets assets)
        {
            var defs = new List<EndlessChunkDefinition>
            {
                BuildStandardChunk("Chunk_01_PatrolHall", EndlessChunkKind.Standard, 1, 1.2f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 9.5f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 17.5f));
                    AddCrate(root, assets, new Vector3(-2.2f, 0.9f, 9f), new Vector3(2.4f, 1.8f, 1.6f));
                    AddCrate(root, assets, new Vector3(2.2f, 0.9f, 16f), new Vector3(2.4f, 1.8f, 1.6f));
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(-2.5f, 0f, 11.5f), 90f,
                        new Vector3(-2.5f, 0f, 11.5f), new Vector3(2.5f, 0f, 11.5f));
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(2.5f, 0f, 19.5f), -90f,
                        new Vector3(2.5f, 0f, 19.5f), new Vector3(-2.5f, 0f, 19.5f));
                }),
                BuildStandardChunk("Chunk_02_TwinCrates", EndlessChunkKind.Standard, 1, 1.1f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 10.5f));
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 17.5f));
                    AddCrate(root, assets, new Vector3(0f, 0.9f, 8.5f), new Vector3(2.2f, 1.8f, 2.2f));
                    AddCrate(root, assets, new Vector3(-2.6f, 0.9f, 15.5f), new Vector3(2.2f, 1.8f, 2.0f));
                    AddCrate(root, assets, new Vector3(2.6f, 0.9f, 15.5f), new Vector3(2.2f, 1.8f, 2.0f));
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(0f, 0f, 12.5f), 180f,
                        new Vector3(-3.0f, 0f, 12.5f), new Vector3(3.0f, 0f, 12.5f));
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(-2.6f, 0f, 19.5f), 90f);
                    SpawnGuard(root, assets.LookoutPrefab, new Vector3(2.6f, 0f, 19.5f), -90f);
                }),
                BuildStandardChunk("Chunk_03_LaserCorridor", EndlessChunkKind.Standard, 1, 1.0f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 10f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 17f));
                    SpawnLaser(root, assets.StaticLaserPrefab, new Vector3(1.6f, 0f, 7.5f), 90f);
                    SpawnLaser(root, assets.StaticLaserPrefab, new Vector3(-1.6f, 0f, 14.5f), 90f);
                    AddCrate(root, assets, new Vector3(-2.4f, 0.9f, 11f), new Vector3(2.2f, 1.8f, 1.6f));
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(0f, 0f, 18.5f), 180f,
                        new Vector3(-2.8f, 0f, 18.5f), new Vector3(2.8f, 0f, 18.5f));
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(0f, 0f, 21.5f), 180f);
                }),
                BuildStandardChunk("Chunk_04_SweepingGrid", EndlessChunkKind.LaserSprint, 2, 0.9f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 9.5f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 15.5f));
                    AddCrate(root, assets, new Vector3(-3.2f, 0.9f, 12f), new Vector3(1.8f, 1.8f, 2.0f));
                    AddCrate(root, assets, new Vector3(3.2f, 0.9f, 12f), new Vector3(1.8f, 1.8f, 2.0f));
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 6.5f), 90f, 0f);
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 12.5f), 90f, 1.0f);
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 18.5f), 90f, 0.5f);
                }),
                BuildStandardChunk("Chunk_05_CrossfireWard", EndlessChunkKind.Standard, 2, 1.0f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 11f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 18f));
                    AddCrate(root, assets, new Vector3(0f, 0.9f, 9.5f), new Vector3(2.6f, 1.8f, 2.0f));
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(-3.2f, 0f, 15.5f), 165f);
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(3.2f, 0f, 15.5f), -165f);
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(0f, 0f, 20.5f), 180f,
                        new Vector3(-3.2f, 0f, 20.5f), new Vector3(3.2f, 0f, 20.5f));
                }),
                BuildStandardChunk("Chunk_06_AmbushHall", EndlessChunkKind.AmbushHall, 2, 0.85f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 9.5f));
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 15f));
                    AddCrate(root, assets, new Vector3(-2.5f, 0.9f, 8.5f), new Vector3(2.0f, 1.8f, 2.2f));
                    AddCrate(root, assets, new Vector3(2.5f, 0.9f, 15.5f), new Vector3(2.0f, 1.8f, 2.2f));
                    ShadowStrikeAssetBuilder.SetToughness(SpawnGuard(root, assets.SentinelPrefab, new Vector3(-2.5f, 0f, 11.5f), 0f), 2, true);
                    SpawnGuard(root, assets.NinjaPrefab, new Vector3(2.5f, 0f, 12.5f), 180f);
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(0f, 0f, 17.5f), 180f,
                        new Vector3(-3.0f, 0f, 17.5f), new Vector3(3.0f, 0f, 17.5f));
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(0f, 0f, 21f), 180f);
                }),
                BuildStandardChunk("Chunk_07_LaserGauntlet", EndlessChunkKind.Standard, 3, 1.0f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 11f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 18f));
                    SpawnLaser(root, assets.StaticLaserPrefab, new Vector3(0f, 0f, 6.5f), 90f);
                    AddCrate(root, assets, new Vector3(0f, 0.9f, 12f), new Vector3(2.4f, 1.8f, 1.8f));
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 15.5f), 90f, 0f);
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 20.5f), 90f, 1.0f);
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(-2.6f, 0f, 13.5f), 90f);
                    SpawnGuard(root, assets.SpitterPrefab, new Vector3(-2.8f, 0f, 22f), 170f);
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(2.8f, 0f, 22f), -170f);
                }),
                BuildStandardChunk("Chunk_08_ShogunCourtyard", EndlessChunkKind.Standard, 3, 1.0f, assets, root =>
                {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 9.5f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 18.5f));
                    AddCrate(root, assets, new Vector3(-2.8f, 0.9f, 7.5f), new Vector3(2.2f, 1.8f, 1.8f));
                    AddCrate(root, assets, new Vector3(2.8f, 0.9f, 7.5f), new Vector3(2.2f, 1.8f, 1.8f));
                    AddCrate(root, assets, new Vector3(-2.8f, 0.9f, 16.5f), new Vector3(2.2f, 1.8f, 1.8f));
                    AddCrate(root, assets, new Vector3(2.8f, 0.9f, 16.5f), new Vector3(2.2f, 1.8f, 1.8f));
                    SpawnLaser(root, assets.OscillatingLaserPrefab, new Vector3(0f, 0f, 13.5f), 90f, 0.5f);
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(-3.0f, 0f, 11.5f), 90f);
                    SpawnGuard(root, assets.SentinelPrefab, new Vector3(3.0f, 0f, 11.5f), -90f);
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(-3.2f, 0f, 20.5f), 170f);
                    SpawnGuard(root, assets.GunnerPrefab, new Vector3(3.2f, 0f, 20.5f), -170f);
                })
            };

            defs.Add(BuildStandardChunk("Chunk_09_TurretHall", EndlessChunkKind.Standard, 2, 0.9f, assets, root =>
            {
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 8f));
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 17f));
                TurretHazard turret = SpawnTurret(root, assets, new Vector3(5.6f, 0f, 15f), 270f);
                ShadowStrikeAssetBuilder.CreateSwitch(root, new Vector3(-4f, 0f, 7f), new List<TurretHazard> { turret });
                AddCrate(root, assets, new Vector3(-2.2f, 0.9f, 15f), new Vector3(2f, 1.8f, 1.6f));
                SpawnGuard(root, assets.SentinelPrefab, new Vector3(-3f, 0f, 19f), 90f);
                SpawnGuard(root, assets.SentinelPrefab, new Vector3(2.5f, 0f, 21f), 180f);
            }));
            defs.Add(BuildStandardChunk("Chunk_10_BombYard", EndlessChunkKind.Standard, 3, 0.9f, assets, root =>
            {
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 12f));
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 18f));
                AddCrate(root, assets, new Vector3(-2.5f, 0.9f, 9f), new Vector3(2.2f, 1.8f, 1.8f));
                AddCrate(root, assets, new Vector3(2.5f, 0.9f, 16f), new Vector3(2.2f, 1.8f, 1.8f));
                SpawnGuard(root, assets.BomberPrefab, new Vector3(0f, 0f, 20f), 180f);
                SpawnGuard(root, assets.SentinelPrefab, new Vector3(-3f, 0f, 14f), 90f);
            }));
            defs.Add(BuildStandardChunk("Chunk_11_VenomWalk", EndlessChunkKind.Standard, 3, 0.9f, assets, root =>
            {
                    SpawnHidingSpot(root, assets, new Vector3(-5.2f, 0f, 10f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 15.5f));
                AddCrate(root, assets, new Vector3(0f, 0.9f, 12f), new Vector3(2.4f, 1.8f, 1.8f));
                SpawnGuard(root, assets.SpitterPrefab, new Vector3(3f, 0f, 20f), 180f);
                SpawnGuard(root, assets.SentinelPrefab, new Vector3(-3f, 0f, 15f), 90f);
            }));
            defs.Add(BuildStandardChunk("Chunk_12_SniperLane", EndlessChunkKind.Standard, 4, 0.8f, assets, root =>
            {
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 11f));
                    SpawnHidingSpot(root, assets, new Vector3(5.2f, 0f, 18f));
                // One sniper at the far end, with two crates to break its lane.
                AddCrate(root, assets, new Vector3(0f, 0.9f, 8f), new Vector3(2f, 1.8f, 1.4f));
                AddCrate(root, assets, new Vector3(0f, 0.9f, 15f), new Vector3(2f, 1.8f, 1.4f));
                SpawnGuard(root, assets.SniperPrefab, new Vector3(0f, 0f, 22f), 180f);
                SpawnGuard(root, assets.SentinelPrefab, new Vector3(-3.5f, 0f, 18f), 90f);
                SpawnTurret(root, assets, new Vector3(-5.6f, 0f, 12f), 90f);
            }));

            return defs;
        }

        private static EndlessChunkDefinition BuildStandardChunk(
            string chunkName,
            EndlessChunkKind kind,
            int minTier,
            float weight,
            BuilderAssets assets,
            System.Action<Transform> populate)
        {
            GameObject root = new GameObject(chunkName);
            root.AddComponent<EndlessChunkInstance>();

            BuildChunkCorridorBounds(root.transform, assets, 12f, 24f);
            populate?.Invoke(root.transform);

            string prefabPath = $"{EndlessPrefabsRoot}/{chunkName}.prefab";
            GameObject prefabObj = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            string defPath = $"{EndlessDataRoot}/Def_{chunkName}.asset";
            EndlessChunkDefinition def = AssetDatabase.LoadAssetAtPath<EndlessChunkDefinition>(defPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<EndlessChunkDefinition>();
                AssetDatabase.CreateAsset(def, defPath);
            }

            def.chunkId = chunkName;
            def.kind = kind;
            def.minTier = minTier;
            def.weight = weight;
            def.lengthZ = 24f;
            def.prefab = prefabObj.GetComponent<EndlessChunkInstance>();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static EndlessChunkDefinition CreateBossArenaChunk(BuilderAssets assets)
        {
            const string chunkName = "Chunk_BossArena";
            GameObject root = new GameObject(chunkName);
            root.AddComponent<EndlessChunkInstance>();

            float width = 14f;
            float length = 28f;
            BuildChunkCorridorBounds(root.transform, assets, width, length);

            // Funnel walls at Z=0 and Z=28 leaving a 4m wide center doorway (X in [-2, +2])
            AddWall(root.transform, assets, "Funnel_Entry_L", new Vector3(-4.5f, 1.25f, 0.5f), new Vector3(5f, 2.5f, 0.8f));
            AddWall(root.transform, assets, "Funnel_Entry_R", new Vector3(4.5f, 1.25f, 0.5f), new Vector3(5f, 2.5f, 0.8f));
            AddWall(root.transform, assets, "Funnel_Exit_L", new Vector3(-4.5f, 1.25f, 27.5f), new Vector3(5f, 2.5f, 0.8f));
            AddWall(root.transform, assets, "Funnel_Exit_R", new Vector3(4.5f, 1.25f, 27.5f), new Vector3(5f, 2.5f, 0.8f));

            // 4 Cover Crates & 2 Hiding Spots
            AddCrate(root.transform, assets, new Vector3(-3.0f, 0.9f, 9f), new Vector3(2.2f, 1.8f, 2.0f));
            AddCrate(root.transform, assets, new Vector3(3.0f, 0.9f, 9f), new Vector3(2.2f, 1.8f, 2.0f));
            AddCrate(root.transform, assets, new Vector3(-3.0f, 0.9f, 19f), new Vector3(2.2f, 1.8f, 2.0f));
            AddCrate(root.transform, assets, new Vector3(3.0f, 0.9f, 19f), new Vector3(2.2f, 1.8f, 2.0f));
            SpawnHidingSpot(root.transform, assets, new Vector3(-6.2f, 0f, 14f));
            SpawnHidingSpot(root.transform, assets, new Vector3(6.2f, 0f, 14f));

            // Rear & Exit Barriers
            GameObject rearBarrier = CreateBarrier(root.transform, assets, "RearBarrier", new Vector3(0f, 1.25f, 0.5f), new Vector3(4.2f, 2.5f, 0.6f));
            rearBarrier.SetActive(false);
            GameObject exitBarrier = CreateBarrier(root.transform, assets, "ExitBarrier", new Vector3(0f, 1.25f, 27.5f), new Vector3(4.2f, 2.5f, 0.6f));
            exitBarrier.SetActive(true);

            // 4 Corner Reposition Points
            Transform[] reposPoints = new Transform[4];
            Vector3[] cornerPos =
            {
                new Vector3(-4.5f, 0f, 8f),
                new Vector3(4.5f, 0f, 8f),
                new Vector3(-4.5f, 0f, 20f),
                new Vector3(4.5f, 0f, 20f)
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject pt = new GameObject($"BossRepos_{i + 1}");
                pt.transform.SetParent(root.transform, false);
                pt.transform.position = cornerPos[i];
                reposPoints[i] = pt.transform;
            }

            // Endless Boss Guard converted from Guard_Boss.prefab
            GameObject bossObj = (GameObject)PrefabUtility.InstantiatePrefab(assets.BossPrefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(bossObj, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            bossObj.transform.position = new Vector3(0f, 0f, 22f);
            bossObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // The campaign boss prefab uses HunterGuard, so copy the shared fields only and
            // leave the script reference alone.
            GunnerGuard oldGunner = bossObj.GetComponent<GunnerGuard>();
            EndlessBossGuard endlessBoss = bossObj.AddComponent<EndlessBossGuard>();
            CopySharedFields(oldGunner, endlessBoss);
            Object.DestroyImmediate(oldGunner);

            // EntryTrigger + BossArenaController
            GameObject triggerObj = new GameObject("EntryTrigger", typeof(BoxCollider), typeof(BossArenaController));
            triggerObj.transform.SetParent(root.transform, false);
            triggerObj.transform.position = new Vector3(0f, 1.0f, 2.5f);
            BoxCollider trigCol = triggerObj.GetComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector3(12f, 2.5f, 1.5f);

            BossArenaController controller = triggerObj.GetComponent<BossArenaController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("rearBarrier").objectReferenceValue = rearBarrier;
            ctrlSo.FindProperty("exitBarrier").objectReferenceValue = exitBarrier;
            ctrlSo.FindProperty("boss").objectReferenceValue = endlessBoss;
            SerializedProperty ptsProp = ctrlSo.FindProperty("repositionPoints");
            ptsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                ptsProp.GetArrayElementAtIndex(i).objectReferenceValue = reposPoints[i];
            }
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = $"{EndlessPrefabsRoot}/{chunkName}.prefab";
            GameObject prefabObj = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            string defPath = $"{EndlessDataRoot}/Def_{chunkName}.asset";
            EndlessChunkDefinition def = AssetDatabase.LoadAssetAtPath<EndlessChunkDefinition>(defPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<EndlessChunkDefinition>();
                AssetDatabase.CreateAsset(def, defPath);
            }

            def.chunkId = chunkName;
            def.kind = EndlessChunkKind.BossArena;
            def.minTier = 1;
            def.weight = 1f;
            def.lengthZ = length;
            def.prefab = prefabObj.GetComponent<EndlessChunkInstance>();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void CopySharedFields(Object source, Object destination)
        {
            SerializedObject from = new SerializedObject(source);
            SerializedObject to = new SerializedObject(destination);
            SerializedProperty property = from.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                if (property.name != "m_Script" && to.FindProperty(property.propertyPath) != null)
                {
                    to.CopyFromSerializedProperty(property);
                }
            }
            to.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateStormWallPrefab(BuilderAssets assets)
        {
            GameObject root = new GameObject("StormWall");

            GameObject trail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trail.name = "ShadowTrail";
            trail.transform.SetParent(root.transform, false);
            trail.transform.position = new Vector3(0f, 0.08f, -9f);
            trail.transform.localScale = new Vector3(16f, 0.04f, 18f);
            Object.DestroyImmediate(trail.GetComponent<Collider>());
            MeshRenderer trailMr = trail.GetComponent<MeshRenderer>();
            trailMr.sharedMaterial = assets.StormTrailMat;
            trailMr.shadowCastingMode = ShadowCastingMode.Off;
            trailMr.receiveShadows = false;

            GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.name = "LeadingEdge";
            edge.transform.SetParent(root.transform, false);
            edge.transform.position = new Vector3(0f, 0.12f, 0f);
            edge.transform.localScale = new Vector3(16f, 0.08f, 0.4f);
            Object.DestroyImmediate(edge.GetComponent<Collider>());
            MeshRenderer edgeMr = edge.GetComponent<MeshRenderer>();
            edgeMr.sharedMaterial = assets.StormEdgeMat;
            edgeMr.shadowCastingMode = ShadowCastingMode.Off;
            edgeMr.receiveShadows = false;

            string prefabPath = $"{EndlessPrefabsRoot}/StormWall.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static EndlessModeConfig CreateOrUpdateModeConfig(
            List<EndlessBuffDefinition> buffs,
            List<EndlessChunkDefinition> chunks,
            EndlessChunkDefinition bossChunk)
        {
            string path = $"{EndlessDataRoot}/EndlessModeConfig.asset";
            EndlessModeConfig config = AssetDatabase.LoadAssetAtPath<EndlessModeConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EndlessModeConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            config.buffCatalog = new List<EndlessBuffDefinition>(buffs);
            config.chunkCatalog = new List<EndlessChunkDefinition>(chunks);
            config.bossArenaDefinition = bossChunk;
            EditorUtility.SetDirty(config);
            return config;
        }

        private static void BuildEndlessScene()
        {
            AssetDatabase.SaveAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Opening a new scene unloads unused assets, so load these afterwards.
            EndlessModeConfig config = AssetDatabase.LoadAssetAtPath<EndlessModeConfig>($"{EndlessDataRoot}/EndlessModeConfig.asset");
            GameObject stormPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EndlessPrefabsRoot}/StormWall.prefab");

            // Lighting (zero real-time shadows)
            GameObject lightObj = new GameObject("Directional Light", typeof(Light), typeof(UniversalAdditionalLightData));
            Light dirLight = lightObj.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.6f;
            dirLight.color = new Color(1f, 0.97f, 0.92f, 1f);
            dirLight.shadows = LightShadows.None;
            lightObj.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            // GameManager + AudioManager
            LevelRegistry registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>($"{ShadowStrikeAssetBuilder.DataRoot}/LevelRegistry.asset");
            GameObject gmObj = new GameObject("GameManager", typeof(GameManager), typeof(AudioManager));
            GameManager gm = gmObj.GetComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("currentLevelNumber").intValue = 1;
            gmSo.FindProperty("totalLevels").intValue = LevelProgress.LevelCount;
            gmSo.FindProperty("levelRegistry").objectReferenceValue = registry;
            gmSo.FindProperty("useInPlaceRestart").boolValue = true;
            gmSo.FindProperty("winOnBossKill").boolValue = false;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            ShadowStrikeLevelBuilder.WireGameAudio(gmObj);

            // GameHUD + EventSystem
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/GameHUD.prefab");
            GameObject hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            VirtualJoystick joystick = hudObj.GetComponentInChildren<VirtualJoystick>(true);
            CreateEventSystem();

            // Player
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShadowStrikeAssetBuilder.PrefabsRoot}/Player.prefab");
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.transform.position = new Vector3(0f, 0f, 2f);
            PlayerController player = playerObj.GetComponent<PlayerController>();
            SerializedObject playerSo = new SerializedObject(player);
            playerSo.FindProperty("joystick").objectReferenceValue = joystick;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            // Main Camera
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(TopDownCameraFollow));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
            TopDownCameraFollow camFollow = camObj.GetComponent<TopDownCameraFollow>();
            SerializedObject camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camFollow.SnapToTarget();

            // EndlessHUD Canvas
            EndlessHUDController endlessHud = BuildEndlessHUDCanvas();

            // StormWall instance
            GameObject stormObj = (GameObject)PrefabUtility.InstantiatePrefab(stormPrefab);
            Transform leadingEdge = stormObj.transform.Find("LeadingEdge");

            // EndlessSystem
            GameObject sysObj = new GameObject(
                "EndlessSystem",
                typeof(EndlessRunManager),
                typeof(EndlessWorldStreamer),
                typeof(ShadowStormController),
                typeof(EndlessProgressionController),
                typeof(EndlessSpecialEffects),
                typeof(EndlessDebugHarness));

            EndlessRunManager runMgr = sysObj.GetComponent<EndlessRunManager>();
            EndlessWorldStreamer streamer = sysObj.GetComponent<EndlessWorldStreamer>();
            ShadowStormController storm = sysObj.GetComponent<ShadowStormController>();
            EndlessProgressionController prog = sysObj.GetComponent<EndlessProgressionController>();
            EndlessSpecialEffects fx = sysObj.GetComponent<EndlessSpecialEffects>();
            EndlessDebugHarness debug = sysObj.GetComponent<EndlessDebugHarness>();

            SerializedObject stormSo = new SerializedObject(storm);
            stormSo.FindProperty("config").objectReferenceValue = config;
            stormSo.FindProperty("playerTransform").objectReferenceValue = playerObj.transform;
            stormSo.FindProperty("playerController").objectReferenceValue = player;
            stormSo.FindProperty("stormVisualRoot").objectReferenceValue = stormObj.transform;
            stormSo.FindProperty("leadingEdgeRenderer").objectReferenceValue = leadingEdge != null ? leadingEdge.GetComponent<Renderer>() : null;
            stormSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject streamerSo = new SerializedObject(streamer);
            streamerSo.FindProperty("config").objectReferenceValue = config;
            streamerSo.FindProperty("player").objectReferenceValue = player;
            streamerSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            streamerSo.FindProperty("stormController").objectReferenceValue = storm;
            streamerSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject progSo = new SerializedObject(prog);
            progSo.FindProperty("config").objectReferenceValue = config;
            progSo.FindProperty("player").objectReferenceValue = player;
            progSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject fxSo = new SerializedObject(fx);
            fxSo.FindProperty("config").objectReferenceValue = config;
            fxSo.FindProperty("player").objectReferenceValue = player;
            fxSo.FindProperty("streamer").objectReferenceValue = streamer;
            fxSo.FindProperty("storm").objectReferenceValue = storm;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject runSo = new SerializedObject(runMgr);
            runSo.FindProperty("config").objectReferenceValue = config;
            runSo.FindProperty("player").objectReferenceValue = player;
            runSo.FindProperty("streamer").objectReferenceValue = streamer;
            runSo.FindProperty("storm").objectReferenceValue = storm;
            runSo.FindProperty("progression").objectReferenceValue = prog;
            runSo.FindProperty("specialEffects").objectReferenceValue = fx;
            runSo.FindProperty("endlessHud").objectReferenceValue = endlessHud;
            runSo.FindProperty("directionalLight").objectReferenceValue = dirLight;
            runSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject dbgSo = new SerializedObject(debug);
            dbgSo.FindProperty("progression").objectReferenceValue = prog;
            dbgSo.FindProperty("streamer").objectReferenceValue = streamer;
            dbgSo.FindProperty("player").objectReferenceValue = player;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, EndlessScenePath);
        }

        private static EndlessHUDController BuildEndlessHUDCanvas()
        {
            TMP_FontAsset font = LoadTmpFont();
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShadowStrikeAssetBuilder.ArtRoot}/UI_White.png");

            GameObject canvasObj = new GameObject("EndlessHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(EndlessHUDController));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Storm Vignette (full-screen bottom tint, non-raycast)
            GameObject vigObj = CreateRect("StormVignette", canvasObj.transform, new Vector2(0f, 0f), new Vector2(1f, 0.35f));
            Image vigImg = vigObj.AddComponent<Image>();
            vigImg.color = new Color(0.85f, 0.08f, 0.14f, 0f);
            vigImg.raycastTarget = false;

            GameObject safe = CreateRect("SafeArea", canvasObj.transform, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeAreaFitter>();

            // Top Run Bar (below GameHUD HP pips)
            GameObject topBar = CreateRect("TopRunBar", safe.transform, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.91f));
            TMP_Text distTxt = CreateHudText("DistanceText", topBar.transform, font, "0m", 38, new Vector2(0f, 0.35f), new Vector2(0.35f, 1f), TextAlignmentOptions.Left, Color.white);
            TMP_Text tierTxt = CreateHudText("TierText", topBar.transform, font, "ZONE 1", 28, new Vector2(0.35f, 0.35f), new Vector2(0.68f, 1f), TextAlignmentOptions.Center, new Color(0.22f, 0.70f, 0.67f, 1f));
            TMP_Text lvlTxt = CreateHudText("LevelText", topBar.transform, font, "LV 1", 32, new Vector2(0.68f, 0.35f), new Vector2(1f, 1f), TextAlignmentOptions.Right, new Color(0.95f, 0.79f, 0.30f, 1f));

            GameObject xpBg = CreateRect("XPBarBg", topBar.transform, new Vector2(0f, 0.05f), new Vector2(1f, 0.25f));
            Image xpBgImg = xpBg.AddComponent<Image>();
            xpBgImg.color = new Color(0.12f, 0.14f, 0.20f, 0.85f);
            xpBgImg.raycastTarget = false;

            GameObject xpFill = CreateRect("XPBarFill", xpBg.transform, Vector2.zero, Vector2.one);
            Image xpFillImg = xpFill.AddComponent<Image>();
            xpFillImg.sprite = whiteSprite;
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0f;
            xpFillImg.color = new Color(0.22f, 0.70f, 0.67f, 1f);
            xpFillImg.raycastTarget = false;

            // Streak Badge
            GameObject streakObj = CreateRect("StreakBadge", safe.transform, new Vector2(0.04f, 0.79f), new Vector2(0.46f, 0.83f));
            Image streakBg = streakObj.AddComponent<Image>();
            streakBg.color = new Color(0.85f, 0.24f, 0.28f, 0.90f);
            streakBg.raycastTarget = false;
            TMP_Text streakTxt = CreateHudText("StreakText", streakObj.transform, font, "2x STREAK", 24, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white);

            // Boss Armor Pip Bar
            GameObject bossBar = CreateRect("BossPipBar", safe.transform, new Vector2(0.25f, 0.78f), new Vector2(0.75f, 0.83f));
            HorizontalLayoutGroup hlg = bossBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            Image[] bossPips = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject pip = new GameObject($"BossPip_{i}", typeof(RectTransform), typeof(Image));
                pip.transform.SetParent(bossBar.transform, false);
                bossPips[i] = pip.GetComponent<Image>();
                bossPips[i].color = new Color(0.95f, 0.79f, 0.30f, 1f);
                bossPips[i].raycastTarget = false;
            }

            // Status Banner
            GameObject bannerObj = CreateRect("StatusBanner", safe.transform, new Vector2(0.10f, 0.70f), new Vector2(0.90f, 0.76f));
            Image bannerBg = bannerObj.AddComponent<Image>();
            bannerBg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            bannerBg.raycastTarget = false;
            TMP_Text bannerTxt = CreateHudText("BannerText", bannerObj.transform, font, string.Empty, 30, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, new Color(0.95f, 0.79f, 0.30f, 1f));

            // Buff Draft Modal
            GameObject modalObj = CreateRect("BuffDraftModal", safe.transform, Vector2.zero, Vector2.one);
            Image modalBg = modalObj.AddComponent<Image>();
            modalBg.color = new Color(0f, 0f, 0f, 0.80f);

            CreateHudText("DraftHeader", modalObj.transform, font, "CHOOSE SHADOW TECHNIQUE", 44, new Vector2(0.05f, 0.802f), new Vector2(0.95f, 0.838f), TextAlignmentOptions.Center, Color.white);

            Button[] cardBtns = new Button[3];
            Image[] cardAccents = new Image[3];
            TMP_Text[] cardRarities = new TMP_Text[3];
            TMP_Text[] cardTitles = new TMP_Text[3];
            TMP_Text[] cardDescs = new TMP_Text[3];
            TMP_Text[] cardStacks = new TMP_Text[3];

            for (int i = 0; i < 3; i++)
            {
                float top = 0.80f - i * 0.24f;
                float bottom = top - 0.21f;
                GameObject card = CreateRect($"BuffCard_{i}", modalObj.transform, new Vector2(0.08f, bottom), new Vector2(0.92f, top));
                Image cardBg = card.AddComponent<Image>();
                cardBg.color = new Color(0.14f, 0.17f, 0.24f, 1f);
                cardBtns[i] = card.AddComponent<Button>();

                GameObject accent = CreateRect("AccentBar", card.transform, new Vector2(0f, 0f), new Vector2(0.03f, 1f));
                cardAccents[i] = accent.AddComponent<Image>();
                cardAccents[i].raycastTarget = false;

                cardRarities[i] = CreateHudText("Rarity", card.transform, font, "RARE", 22, new Vector2(0.06f, 0.72f), new Vector2(0.55f, 0.94f), TextAlignmentOptions.Left, Color.cyan);
                cardStacks[i] = CreateHudText("Rank", card.transform, font, "RANK 0/3", 22, new Vector2(0.55f, 0.72f), new Vector2(0.95f, 0.94f), TextAlignmentOptions.Right, new Color(0.75f, 0.80f, 0.88f, 1f));
                cardTitles[i] = CreateHudText("Title", card.transform, font, "BUFF NAME", 36, new Vector2(0.06f, 0.44f), new Vector2(0.95f, 0.72f), TextAlignmentOptions.Left, Color.white);
                cardDescs[i] = CreateHudText("Desc", card.transform, font, "Description", 26, new Vector2(0.06f, 0.08f), new Vector2(0.95f, 0.44f), TextAlignmentOptions.TopLeft, new Color(0.85f, 0.88f, 0.94f, 1f));
                cardDescs[i].textWrappingMode = TextWrappingModes.Normal;
            }

            // Run Summary Strip (clear of the Fail panel, which fills the middle of the screen)
            GameObject summaryObj = CreateRect("RunSummaryStrip", safe.transform, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.79f));
            Image summaryBg = summaryObj.AddComponent<Image>();
            summaryBg.color = new Color(0.10f, 0.13f, 0.18f, 0.92f);
            summaryBg.raycastTarget = false;
            TMP_Text summaryTxt = CreateHudText("SummaryText", summaryObj.transform, font, string.Empty, 30, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center, Color.white);

            EndlessHUDController hud = canvasObj.GetComponent<EndlessHUDController>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("distanceText").objectReferenceValue = distTxt;
            so.FindProperty("tierText").objectReferenceValue = tierTxt;
            so.FindProperty("levelText").objectReferenceValue = lvlTxt;
            so.FindProperty("xpFillImage").objectReferenceValue = xpFillImg;
            so.FindProperty("streakBadge").objectReferenceValue = streakObj;
            so.FindProperty("streakText").objectReferenceValue = streakTxt;
            so.FindProperty("stormVignetteImage").objectReferenceValue = vigImg;
            so.FindProperty("bossPipBarRoot").objectReferenceValue = bossBar;
            SetArrayProp(so.FindProperty("bossPipImages"), bossPips);
            so.FindProperty("bannerRoot").objectReferenceValue = bannerObj;
            so.FindProperty("bannerText").objectReferenceValue = bannerTxt;
            so.FindProperty("draftModalRoot").objectReferenceValue = modalObj;
            SetArrayProp(so.FindProperty("cardButtons"), cardBtns);
            SetArrayProp(so.FindProperty("cardAccentBars"), cardAccents);
            SetArrayProp(so.FindProperty("cardRarityTexts"), cardRarities);
            SetArrayProp(so.FindProperty("cardTitleTexts"), cardTitles);
            SetArrayProp(so.FindProperty("cardDescTexts"), cardDescs);
            SetArrayProp(so.FindProperty("cardStackTexts"), cardStacks);
            so.FindProperty("summaryRoot").objectReferenceValue = summaryObj;
            so.FindProperty("summaryText").objectReferenceValue = summaryTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static void RegisterSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == EndlessScenePath)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(EndlessScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void BuildChunkCorridorBounds(Transform parent, BuilderAssets assets, float width, float length)
        {
            // Each chunk paths on its own grid, which travels with it.
            GameObject nav = new GameObject("NavGrid", typeof(ShadowStrike.Level.NavGrid));
            nav.transform.SetParent(parent, false);
            SerializedObject navSo = new SerializedObject(nav.GetComponent<ShadowStrike.Level.NavGrid>());
            navSo.FindProperty("width").floatValue = width;
            navSo.FindProperty("length").floatValue = length;
            navSo.FindProperty("origin").vector2Value = new Vector2(-width * 0.5f, 0f);
            navSo.ApplyModifiedPropertiesWithoutUndo();

            float halfW = width * 0.5f;
            float centerZ = length * 0.5f;

            GameObject floor = new GameObject("Floor", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(0f, -0.25f, centerZ);
            floor.transform.localScale = new Vector3(width + 1f, 0.5f, length);
            floor.GetComponent<MeshFilter>().sharedMesh = assets.FloorMesh;
            MeshRenderer mr = floor.GetComponent<MeshRenderer>();
            mr.sharedMaterial = assets.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            AddWall(parent, assets, "Wall_Left", new Vector3(-halfW - 0.5f, 1.25f, centerZ), new Vector3(1f, 2.5f, length));
            AddWall(parent, assets, "Wall_Right", new Vector3(halfW + 0.5f, 1.25f, centerZ), new Vector3(1f, 2.5f, length));
        }

        private static void AddWall(Transform parent, BuilderAssets assets, string name, Vector3 pos, Vector3 scale)
        {
            GameObject wall = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.layer = assets.ObstacleLayer;
            wall.GetComponent<MeshFilter>().sharedMesh = assets.WallMesh;
            MeshRenderer mr = wall.GetComponent<MeshRenderer>();
            mr.sharedMaterial = assets.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void AddCrate(Transform parent, BuilderAssets assets, Vector3 pos, Vector3 scale)
        {
            GameObject crate = new GameObject("CoverObstacle", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            crate.transform.SetParent(parent, false);
            crate.transform.position = pos;
            crate.transform.localScale = scale;
            crate.layer = assets.ObstacleLayer;
            crate.GetComponent<MeshFilter>().sharedMesh = assets.CrateMesh;
            MeshRenderer mr = crate.GetComponent<MeshRenderer>();
            mr.sharedMaterial = assets.SharedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static GameObject CreateBarrier(Transform parent, BuilderAssets assets, string name, Vector3 pos, Vector3 scale)
        {
            GameObject barrier = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            barrier.transform.SetParent(parent, false);
            barrier.transform.position = pos;
            barrier.transform.localScale = scale;
            barrier.layer = assets.ObstacleLayer;
            barrier.GetComponent<MeshFilter>().sharedMesh = assets.WallMesh;
            MeshRenderer mr = barrier.GetComponent<MeshRenderer>();
            mr.sharedMaterial = assets.BarrierMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return barrier;
        }

        private static GameObject SpawnGuard(Transform parent, GameObject prefab, Vector3 pos, float yawDeg, params Vector3[] waypoints)
        {
            GameObject guardObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            guardObj.transform.position = pos;
            guardObj.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (prefab.name == "Guard_Sniper")
            {
                SerializedObject sweep = new SerializedObject(guardObj.GetComponent<GuardBase>());
                SerializedProperty headings = sweep.FindProperty("lookHeadings");
                headings.arraySize = 2;
                headings.GetArrayElementAtIndex(0).floatValue = -LevelPlan.SniperSweep;
                headings.GetArrayElementAtIndex(1).floatValue = LevelPlan.SniperSweep;
                sweep.ApplyModifiedPropertiesWithoutUndo();
            }

            if (waypoints != null && waypoints.Length > 0)
            {
                GameObject wpContainer = new GameObject($"{guardObj.name}_Waypoints");
                wpContainer.transform.SetParent(parent, false);
                for (int i = 0; i < waypoints.Length; i++)
                {
                    GameObject wp = new GameObject($"WP_{i + 1}");
                    wp.transform.SetParent(wpContainer.transform, false);
                    wp.transform.position = waypoints[i];
                }

                GuardBase guard = guardObj.GetComponent<GuardBase>();
                SerializedObject so = new SerializedObject(guard);
                so.FindProperty("waypointContainer").objectReferenceValue = wpContainer.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return guardObj;
        }

        private static TurretHazard SpawnTurret(Transform parent, BuilderAssets assets, Vector3 pos, float yawDeg)
        {
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(assets.TurretPrefab, parent);
            obj.transform.position = pos;
            obj.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            return obj.GetComponent<TurretHazard>();
        }

        private static void SpawnLaser(Transform parent, GameObject prefab, Vector3 pos, float yawDeg, float phaseOffset = 0f)
        {
            GameObject laserObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            laserObj.transform.position = pos;
            laserObj.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (phaseOffset != 0f)
            {
                SerializedObject so = new SerializedObject(laserObj.GetComponent<ShadowStrike.Hazards.LaserHazard>());
                so.FindProperty("phaseOffsetSeconds").floatValue = phaseOffset;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SpawnHidingSpot(Transform parent, BuilderAssets assets, Vector3 pos)
        {
            GameObject spotObj = (GameObject)PrefabUtility.InstantiatePrefab(assets.HidingSpotPrefab, parent);
            spotObj.transform.position = pos;
        }

        private static void CreateEventSystem()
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

        private static TMP_FontAsset LoadTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{ShadowStrikeAssetBuilder.ArtRoot}/Fonts/ShadowStrike_TMP_Font.asset");
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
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

        private static TMP_Text CreateHudText(string name, Transform parent, TMP_FontAsset font, string textValue, int fontSize, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align, Color color)
        {
            GameObject obj = CreateRect(name, parent, anchorMin, anchorMax);
            TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = textValue;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static void SetArrayProp<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}

