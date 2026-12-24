using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessBossGuard : GunnerGuard
    {
        private Transform[] _repositionPoints;

        public int MaxPips { get; private set; } = 2;
        public int RemainingPips { get; private set; } = 2;

        public void ConfigureForMilestone(int milestoneIndex, Transform[] arenaPoints)
        {
            MaxPips = Mathf.Clamp(1 + milestoneIndex, 2, 4);
            RemainingPips = MaxPips;
            _repositionPoints = arenaPoints;
            EndlessEvents.RaiseBossMilestoneUpdated(true, RemainingPips, MaxPips);
        }

        public override void TakeHit(int damage)
        {
            RemainingPips -= Mathf.Max(1, damage);

            if (RemainingPips > 0)
            {
                ResetDyingState();
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.95f, 0.79f, 0.30f, 1f), 10, 0.7f);

                if (_repositionPoints != null && _repositionPoints.Length > 0)
                {
                    Vector3 refPos = Player != null ? Player.transform.position : transform.position;
                    Transform bestPoint = _repositionPoints[0];
                    float bestSqr = -1f;

                    for (int i = 0; i < _repositionPoints.Length; i++)
                    {
                        if (_repositionPoints[i] == null) continue;
                        float sqr = (_repositionPoints[i].position - refPos).sqrMagnitude;
                        if (sqr > bestSqr)
                        {
                            bestSqr = sqr;
                            bestPoint = _repositionPoints[i];
                        }
                    }

                    if (bestPoint != null)
                    {
                        transform.position = new Vector3(bestPoint.position.x, transform.position.y, bestPoint.position.z);
                    }
                }

                // Having leapt clear, it turns on whoever struck it.
                if (Player != null) SearchFor(Player.transform.position);

                EndlessEvents.RaiseBossMilestoneUpdated(true, RemainingPips, MaxPips);
                EndlessEvents.RaiseStatusBanner($"ARMOR BROKEN! {RemainingPips} LEFT");
                return;
            }

            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, MaxPips);
            RemainingPips = 0;
            CompleteKill();
        }
    }
}

