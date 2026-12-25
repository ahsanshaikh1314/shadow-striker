using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// She cannot be hurt while her bells are quiet. Rings of sound run out from her, each with three gaps.
    /// Set all three bells ringing and she is stunned. She calls two Gunners to help.
    /// </summary>
    public class BellAbbess : BossGuard
    {
        private const float RingSpeed = 5f;
        private const float RingWidth = 0.7f;
        private const float RingEnd = 15f;
        private const int RingDamage = 18;
        private const float Gap = 40f;          // degrees, three to a ring
        private const float Every = 3.2f;
        private const float PairApart = 0.7f;
        private const float StunSeconds = 5f;
        private const float BellSeconds = 24f;
        private const float LateBellSeconds = 14f;
        private const float HelpAfter = 6f;

        private sealed class Ring { public float Radius, Turn; public bool Struck; }

        [SerializeField] private ArenaBell[] bells = new ArenaBell[0];

        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<GuardBase> _helpers = new List<GuardBase>();
        private float _next;
        private float _pair;
        private float _clock;
        private int _calls;

        // Open only by way of the bells.
        public override bool IsShielded => !IsOpen;

        public override void BeginFight(BossArenaController arena)
        {
            _calls = 0;
            _clock = 0f;
            _helpers.Clear();
            base.BeginFight(arena);
            foreach (ArenaBell bell in bells) bell.Listening = true;
        }

        protected override IEnumerator Fight()
        {
            _next = 0.4f;
            while (true)
            {
                _next -= Delta;
                if (_next <= 0f)
                {
                    _next = Every;
                    Send();
                    if (SecondHalf) _pair = PairApart;
                }
                if (_pair > 0f)
                {
                    _pair -= Delta;
                    if (_pair <= 0f) Send();
                }
                Spread();
                RotateTowardPosition(Target, 60f, Delta);
                yield return null;
            }
        }

        protected override void Tick()
        {
            foreach (ArenaBell bell in bells) bell.Lasts = SecondHalf ? LateBellSeconds : BellSeconds;
            _clock += Delta;
            // Once early on, and again when she is half gone if the first have fallen.
            bool helpGone = _helpers.TrueForAll(g => g == null || !g.gameObject.activeInHierarchy || g.CurrentState == GuardState.Dead);
            if ((_calls == 0 && _clock >= HelpAfter) || (_calls == 1 && SecondHalf && helpGone)) CallHelp();

            if (!IsOpen && System.Array.TrueForAll(bells, b => b.IsRinging))
            {
                PlayAnimation("Hit");
                Open(StunSeconds);
            }
        }

        private void CallHelp()
        {
            _calls++;
            _helpers.Clear();
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 at = center.position + new Vector3(side * 5f, 0f, 7.5f);
                GuardBase helper = Arena.Room.Reinforce(GuardKind.Gunner, at, 180f);
                helper.Hunt(Target);
                _helpers.Add(helper);
            }
            EndlessEvents.RaiseStatusBanner("SHE CALLS FOR HELP");
        }

        private void Send() => _rings.Add(new Ring { Turn = Random.Range(0f, 360f) });

        private void Spread()
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                Ring ring = _rings[i];
                ring.Radius += RingSpeed * Delta;
                if (ring.Radius > RingEnd)
                {
                    _rings.RemoveAt(i--);
                    ClearMarks();
                    continue;
                }
                Harm(ring);
            }
            for (int i = 0; i < _rings.Count; i++)
            {
                float inner = Mathf.Max(0f, _rings[i].Radius - RingWidth * 0.5f);
                for (int part = 0; part < 3; part++)
                {
                    Vector3 way = Quaternion.Euler(0f, _rings[i].Turn + part * 120f + 60f + Gap * 0.5f, 0f) * Vector3.forward;
                    Warn(i * 3 + part, FloorShape.Band(transform.position, way, inner, _rings[i].Radius + RingWidth * 0.5f, (120f - Gap) * 0.5f));
                }
            }
        }

        // Sound goes round pillars, so only the gaps and a dash get you through.
        private void Harm(Ring ring)
        {
            if (ring.Struck || Player == null || Player.IsDead) return;
            Vector3 offset = Flat(Player.transform.position - transform.position);
            if (Mathf.Abs(offset.magnitude - ring.Radius) > RingWidth * 0.5f) return;
            float round = Mathf.Repeat(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg - ring.Turn, 120f);
            if (round < Gap) return;
            ring.Struck = true;
            Player.TakeDamage(RingDamage);
        }

        protected override void OnCancelled() => Silence();

        private void Silence()
        {
            _rings.Clear();
            _pair = 0f;
        }

        protected override void OnClosed()
        {
            foreach (ArenaBell bell in bells) bell.Quieten();
        }

        protected override void CompleteKill()
        {
            StandBellsDown();
            base.CompleteKill();
        }

        protected override void OnResetGuard()
        {
            base.OnResetGuard();
            StandBellsDown();
            _helpers.Clear();
        }

        private void StandBellsDown()
        {
            foreach (ArenaBell bell in bells)
            {
                bell.Listening = false;
                bell.Quieten();
            }
        }
    }
}
