using System.Collections;
using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Zone 1's boss. Three advancing cleaves, and every third turn a bull charge: lead it into a pillar and he
    /// is stunned. Camp behind a pillar late in the fight and he brings the ground down on you.
    /// </summary>
    public class IronShogun : BossGuard
    {
        private const float CleaveRadius = 2.8f;
        private const float CleaveHalfAngle = 60f;
        private const int CleaveDamage = 16;
        private const int ChargeDamage = 22;
        private const float ChargeSpeed = 12f;
        private const float ChargeWidth = 1.4f;
        private const float StunSeconds = 2.5f;
        private const float SlamRadius = 3f;
        private const int SlamDamage = 19;

        [SerializeField] private Collider[] pillars = new Collider[0];

        protected override IEnumerator Fight()
        {
            for (int turn = 1; ; turn++)
            {
                if (SecondHalf && Physics.Linecast(transform.position + Vector3.up, Target + Vector3.up, Walls, QueryTriggerInteraction.Ignore))
                {
                    yield return Slam();
                }
                else if (turn % 3 == 0)
                {
                    int charges = (SecondHalf ? 2 : 1) + (Rank >= 2 ? 1 : 0);
                    for (int i = 0; i < charges && !IsOpen; i++) yield return Charge();
                }
                else
                {
                    yield return Cleaves();
                }
                yield return Wait(0.7f);
            }
        }

        private IEnumerator Cleaves()
        {
            yield return Approach(2.3f, 3f, 3f);
            int blows = 3 + Mathf.Min(2, Rank);
            for (int blow = 0; blow < blows; blow++)
            {
                yield return Turn(Target, 220f, 0.25f);
                FloorShape shape = FloorShape.Wedge(transform.position, transform.forward, CleaveRadius, CleaveHalfAngle);
                Warn(0, shape);
                yield return Wait(blow == 0 ? 0.65f : 0.5f);
                ClearMarks();
                PlayAnimation("Strike");
                CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, new Color(1f, 0.55f, 0.25f, 1f), CleaveRadius);
                Strikes(shape, CleaveDamage);
                if (blow < blows - 1) yield return Approach(2f, 6f, 0.2f);
            }
        }

        private IEnumerator Charge()
        {
            yield return Turn(Target, 260f, 0.35f);
            Vector3 way = Flat(transform.forward).normalized;
            float length = ClearWay(way, 16f, 0.45f, out Collider end);
            Warn(0, FloorShape.Lane(transform.position, way, length + 0.6f, ChargeWidth));
            yield return Wait(0.8f);

            bool struck = false;
            for (float left = length; left > 0.01f;)
            {
                float step = Mathf.Min(left, ChargeSpeed * Delta);
                transform.position += way * step;
                left -= step;
                if (!struck && Player != null && Apart(Player.transform.position) <= 1f)
                {
                    struck = true;
                    Harm(ChargeDamage);
                }
                yield return null;
            }
            ClearMarks();

            if (end != null && System.Array.IndexOf(pillars, end) >= 0)
            {
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.4f, 1f), 14, 1f);
                Open(StunSeconds);
                yield return null;
                yield break;
            }
            yield return Wait(0.6f);
        }

        private IEnumerator Slam()
        {
            FloorShape shape = FloorShape.Disc(Target, SlamRadius + 0.3f * Mathf.Min(3, Rank));
            Warn(0, shape);
            yield return Wait(0.9f);
            ClearMarks();
            PlayAnimation("Strike");
            CharacterVfxHelper.SpawnSmokePuff(shape.Origin, new Color(1f, 0.55f, 0.2f, 1f), 16, SlamRadius * 0.6f);
            Strikes(shape, SlamDamage, wallsShelter: false);
        }
    }
}
