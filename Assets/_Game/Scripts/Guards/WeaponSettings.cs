using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// ScriptableObject holding tunable projectile parameters for ranged guards.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponSettings", menuName = "Shadow Strike/Weapon Settings")]
    public class WeaponSettings : ScriptableObject
    {
        [Min(0.5f)] public float projectileSpeed = 3.5f;
        [Min(1)] public int damage = 25;
        [Min(0.25f)] public float maxLifetime = 4f;

        [Header("Poison")]
        [Min(0f)] public float poisonPerSecond = 0f;
        [Min(0f)] public float poisonSeconds = 0f;
    }
}
