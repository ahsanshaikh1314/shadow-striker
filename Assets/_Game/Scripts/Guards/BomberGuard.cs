using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>A Gunner that lobs bombs in place of bullets.</summary>
    public class BomberGuard : GunnerGuard
    {
        private const float MinimumThrow = 2.5f;

        [SerializeField] private Material bombMaterial;

        protected override void FireAt(Vector3 playerWorldPosition)
        {
            if ((playerWorldPosition - transform.position).magnitude < MinimumThrow)
            {
                return; // too close: a bomb here would catch the thrower
            }
            Bomb.Throw(this, playerWorldPosition, settings.bombRadius, settings.bombFuse, settings.bombDamage,
                telegraphMaterial, bombMaterial);
        }
    }
}
