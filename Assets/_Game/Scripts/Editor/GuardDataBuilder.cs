using System;
using ShadowStrike.Guards;
using UnityEditor;
using UnityEngine;

namespace ShadowStrike.Editor
{
    /// <summary>Each guard kind's numbers and each weapon's, saved as data assets.</summary>
    internal static class GuardDataBuilder
    {
        internal static GuardSettings CreateOrUpdateGuardSettings(string fileName, bool isGunner, bool isBoss)
        {
            string path = $"{ShadowStrikeAssetBuilder.DataRoot}/{fileName}";
            GuardSettings asset = AssetDatabase.LoadAssetAtPath<GuardSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GuardSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            FloorPlan.Vision(isBoss ? GuardKind.GunnerBoss : GuardKind.Sentinel, out float sightRange, out float sightHalf);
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
            asset.killWindUpDuration = 0.06f; // the strike lands as the blade moves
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
        internal static GuardSettings CreateOrUpdateHunterSettings(string fileName)
        {
            GuardSettings asset = CreateOrUpdateGuardSettings(fileName, isGunner: true, isBoss: false);
            FloorPlan.Vision(GuardKind.Hunter, out float range, out float halfAngle);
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

        internal static WeaponSettings CreateOrUpdateWeaponSettings(string fileName)
        {
            string path = $"{ShadowStrikeAssetBuilder.DataRoot}/{fileName}";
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

        internal static GuardSettings KindSettings(string fileName, GuardKind kind, Action<GuardSettings> tune)
        {
            GuardSettings asset = CreateOrUpdateGuardSettings(fileName, isGunner: true, isBoss: false);
            FloorPlan.Vision(kind, out float range, out float halfAngle);
            asset.visionRange = range;
            asset.visionHalfAngle = halfAngle;
            asset.aimLineLength = 0f;
            asset.aimLockTime = 0f;
            tune(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        internal static WeaponSettings KindWeapon(string fileName, int damage, float speed)
        {
            WeaponSettings asset = CreateOrUpdateWeaponSettings(fileName);
            asset.damage = damage;
            asset.projectileSpeed = speed;
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
