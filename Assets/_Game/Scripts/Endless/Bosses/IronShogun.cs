using System.Collections;
using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Zone 1's boss. Three advancing cleaves, blade waves that split the floor, and every third turn a bull charge: lead it into a pillar and he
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
        private const float ChargeFollow = 0.5f;  // the lane swings after the player,
        private const float ChargeHold = 0.35f;   // then holds, long enough to step out of
        private const float ChargeLead = 0.7f;    // how much of a runner's way ahead he allows for
        private const float RunnerSpeed = 4f;
        private const float RunUp = 3.5f;         // less than this to the player and he steps clear first
        private const float StunSeconds = 1.5f;
        private const float SlamRadius = 3f;
        private const int SlamDamage = 19;
        private const float WaveLength = 11f;
        private const float WaveWidth = 1.1f;
        private const float WaveSpread = 28f;
        private const int WaveDamage = 15;

        [SerializeField] private Collider[] pillars = new Collider[0];

        protected override float BodyRadius => 0.8f;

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
                else if (turn % 3 == 2)
                {
                    yield return Waves();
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
                // The first is squared up to in full; after that, getting round him is the way out.
                if (blow == 0) yield return Square(300f);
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
            yield return Square(420f);
            // Ramming whatever is at his elbow gets him nowhere: he comes round it first.
            if (!OpenRun()) yield return Approach(2.3f, 3.4f, 1.2f);
            yield return Square(420f);
            yield return AimLane(Ahead, ChargeLane, ChargeFollow, ChargeHold, 200f);

            Vector3 way = Flat(transform.forward).normalized;
            float length = ClearWay(way, 16f, BodyRadius - 0.05f, out Collider end);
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

        // Where the player is heading, so that running straight on is not enough to be missed.
        private Vector3 Ahead()
        {
            if (Player == null || Player.IsHidden || Sensor.Decoy != null) return Target;
            float until = ChargeHold + Apart(Target) / ChargeSpeed;
            return Target + Player.MoveDirection * (RunnerSpeed * until * ChargeLead);
        }

        private FloorShape ChargeLane()
        {
            Vector3 way = Flat(transform.forward).normalized;
            return FloorShape.Lane(transform.position, way, ClearWay(way, 16f, BodyRadius - 0.05f, out _) + 0.6f, ChargeWidth);
        }

        // Room enough to charge at them. A pillar further off is fair bait; one at his shoulder is not.
        private bool OpenRun()
        {
            Vector3 toward = Flat(Target - transform.position);
            float far = toward.magnitude;
            if (far < 0.1f) return true;
            float clear = ClearWay(toward / far, far, BodyRadius - 0.05f, out Collider hit);
            bool pillar = hit != null && System.Array.IndexOf(pillars, hit) >= 0;
            return clear >= Mathf.Min(far - 1f, pillar ? 2f : RunUp);
        }

        // He cuts the air and the floor splits in a fan; later a second fan follows through the gaps of the first.
        private IEnumerator Waves()
        {
            int count = SecondHalf ? 5 : 3;
            var lanes = new FloorShape[count];
            for (int volley = 0; volley < (Rank >= 1 ? 2 : 1); volley++)
            {
                yield return Turn(Target, 260f, 0.3f);
                yield return Square(360f);
                Vector3 aim = Quaternion.Euler(0f, volley * WaveSpread * 0.5f, 0f) * Flat(transform.forward).normalized;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * WaveSpread, 0f) * aim;
                    lanes[i] = FloorShape.Lane(transform.position, way, ClearWay(way, WaveLength, 0.2f, out _), WaveWidth);
                    Warn(i, lanes[i]);
                }
                yield return Wait(volley == 0 ? 0.8f : 0.55f);
                ClearMarks();
                PlayAnimation("Strike");
                bool struck = false;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * WaveSpread, 0f) * aim;
                    for (float along = 2f; along < ClearWay(way, WaveLength, 0.2f, out _); along += 2.2f)
                        CharacterVfxHelper.SpawnSmokePuff(transform.position + way * along, new Color(1f, 0.55f, 0.25f, 1f), 3, 0.4f);
                    if (!struck) struck = Strikes(lanes[i], WaveDamage);
                }
                yield return Wait(0.25f);
            }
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
