using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// ScriptableObject holding tunable parameters for guards and their vision sensors.
    /// </summary>
    [CreateAssetMenu(fileName = "GuardSettings", menuName = "Shadow Strike/Guard Settings")]
    public class GuardSettings : ScriptableObject
    {
        [Header("Vision Sensor")]
        [Min(0.5f)] public float visionRange = 8f;
        [Range(5f, 175f)] public float visionHalfAngle = 35f;
        [Min(0.1f)] public float eyeHeight = 1.2f;
        [Tooltip("Each guard checks vision once every N FixedUpdate ticks to stay within the 30 FPS mobile budget.")]
        [Min(1)] public int visionStaggerInterval = 5;

        [Header("Patrol")]
        [Min(0.1f)] public float patrolMoveSpeed = 2.5f;
        [Min(30f)] public float turnSpeedDegPerSec = 360f;
        [Min(0f)] public float waypointPauseDuration = 1.0f;
        [Min(0.05f)] public float waypointReachThreshold = 0.15f;

        [Header("Look Around (stationary guards)")]
        [Min(10f)] public float lookTurnSpeedDegPerSec = 90f;
        [Min(0f)] public float lookPauseDuration = 1.6f;

        [Header("Auto-Kill")]
        [Min(0.5f)] public float killRange = 1.5f;
        [Range(-1f, 0f)] public float backArcDotThreshold = -0.3f;
        [Min(0f)] public float killWindUpDuration = 0.18f;

        [Header("Sentinel Awareness")]
        [Min(0.05f)] public float meterFillRate = 0.5f;
        [Min(0.05f)] public float meterDecayRate = 1.0f;
        [Tooltip("How fast a suspicious Sentinel turns toward the player. Keep low enough to be out-circled up close.")]
        [Min(10f)] public float suspiciousTurnSpeedDegPerSec = 60f;

        [Header("Gunner Combat")]
        [Min(0f)] public float aimWindUpTime = 0.25f;
        [Min(0.1f)] public float fireInterval = 1.0f;
        [Tooltip("Turn rate while engaging. Must be slower than a circling player so the back arc can be reached.")]
        [Min(10f)] public float attackTurnSpeedDegPerSec = 90f;

        [Tooltip("Seconds at the end of the aim during which the shooter no longer turns.")]
        [Min(0f)] public float aimLockTime = 0f;
        [Tooltip("Length of the aim line drawn on the floor; 0 draws none.")]
        [Min(0f)] public float aimLineLength = 0f;

        [Tooltip("Aim again, with the warning line, before every shot.")]
        public bool reaimEveryShot;

        [Header("Melee (Warden)")]
        [Min(0.5f)] public float meleeRange = 2.6f;
        [Min(0.05f)] public float meleeWindUp = 0.45f;
        [Min(0f)] public float meleeRecovery = 0.9f;
        [Min(0)] public int meleeDamage = 30;

        [Header("Dash (Ninja)")]
        [Min(0.1f)] public float dashWindUp = 0.6f;
        [Min(1f)] public float dashDistance = 5f;
        [Min(1f)] public float dashSpeed = 11f;
        [Min(0.1f)] public float dashRecovery = 1.2f;
        [Min(0)] public int dashDamage = 35;

        [Header("Bomb")]
        [Min(0.5f)] public float bombRadius = 1.8f;
        [Min(0.2f)] public float bombFuse = 1.2f;
        [Min(0)] public int bombDamage = 40;
        [Min(1)] public int bombsPerThrow = 1;

        [Tooltip("Further dashes a Ninja chains on straight after its first.")]
        [Min(0)] public int extraDashes;

        [Header("Volley")]
        [Min(1)] public int bulletsPerShot = 1;
        [Tooltip("Degrees between neighbouring bullets in a volley.")]
        [Range(0f, 45f)] public float bulletSpreadDegrees = 14f;

        [Header("Endless mode")]
        [Tooltip("Health in the first room; it grows from there. The campaign counts hits instead.")]
        [Min(1)] public int healthPoints = 100;
        [Min(0)] public int xpValue = 20;

        [Header("Hunter (chasing guards)")]
        [Tooltip("Keep well below the player's speed so it can be outrun.")]
        [Min(0.1f)] public float chaseMoveSpeed = 2.2f;
        [Min(0.1f)] public float roamMoveSpeed = 1.4f;
        [Min(1f)] public float chaseStopDistance = 2.5f;
        [Min(1f)] public float roamRadius = 5f;
    }
}
