using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// The endless boss: a gunner with a health bar that leaps to the far corner each time it is hit,
    /// then turns on whoever struck it.
    /// </summary>
    public class EndlessBossGuard : GunnerGuard
    {
        private Transform[] _repositionPoints;

        public void BeginFight(Transform[] arenaPoints)
        {
            _repositionPoints = arenaPoints;
            EndlessEvents.RaiseBossMilestoneUpdated(true, HitsLeft, FullHealth);
        }

        public override void TakeHit(int damage)
        {
            if (CurrentState == GuardState.Dead || Wound(damage)) return;

            ResetDyingState();
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.95f, 0.79f, 0.30f, 1f), 10, 0.7f);
            LeapClear();
            if (Player != null) SearchFor(Player.transform.position);
        }

        // Lightning and cleaves hurt a boss, but only the blade makes it leap, and nothing holds it still.
        public override void Jolt(int damage, Vector3 from, float seconds)
        {
            if (CurrentState != GuardState.Dead) Wound(damage);
        }

        public override void Stun(float seconds) { }

        // True if that was the end of it.
        private bool Wound(int damage)
        {
            Hurt(damage);
            bool fallen = HitsLeft <= 0;
            EndlessEvents.RaiseBossMilestoneUpdated(!fallen, HitsLeft, FullHealth);
            if (fallen) CompleteKill();
            return fallen;
        }

        private void LeapClear()
        {
            if (_repositionPoints == null) return;
            Vector3 from = Player != null ? Player.transform.position : transform.position;
            Transform best = null;
            foreach (Transform point in _repositionPoints)
            {
                if (point != null && (best == null
                    || (point.position - from).sqrMagnitude > (best.position - from).sqrMagnitude)) best = point;
            }
            if (best != null) transform.position = new Vector3(best.position.x, transform.position.y, best.position.z);
        }
    }
}
