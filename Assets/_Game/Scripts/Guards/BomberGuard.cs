using ShadowStrike.Core;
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
            // More than one lands in a row across the way to the thrower, each a moment's step from the next.
            int count = settings.bombsPerThrow + RunModifiers.Active.ExtraBombs;
            Vector3 toward = playerWorldPosition - transform.position;
            Vector3 across = Vector3.Cross(Vector3.up, toward.normalized) * (settings.bombRadius * 1.5f);
            for (int i = 0; i < count; i++)
            {
                Vector3 spot = playerWorldPosition + across * (i == 0 ? 0 : (i + 1) / 2 * (i % 2 == 1 ? 1 : -1));
                Bomb.Throw(this, spot, settings.bombRadius, settings.bombFuse + 0.12f * i, settings.bombDamage, telegraphMaterial, bombMaterial);
            }
        }
    }
}
