using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// She cannot be hurt while her bells are quiet. Rings of sound run out from her, each with three gaps, and
    /// break on whatever stands in their way: behind a pillar or a bell is shelter. Now and then she tolls,
    /// and sound falls from above on wherever you stand, three times over.
    /// Set all three bells ringing and she is stunned. She calls two Gunners to help.
    /// </summary>
    public class BellAbbess : BossGuard
    {
        private const float RingSpeed = 5f;
        private const float RingWidth = 0.7f;
        private const float RingEnd = 15f;
        private const int RingDamage = 13;
        private const float Gap = 40f;          // degrees, three to a ring
        private const float Every = 3.2f;
        private const float PairApart = 0.7f;
        private const float StunSeconds = 3f;
        private const float BellSeconds = 24f;
        private const float LateBellSeconds = 14f;
        private const float HelpAfter = 6f;
        private const float TollEvery = 9f;
        private const float TollRadius = 1.5f;
        private const float TollWarning = 0.9f;
        private const int TollDamage = 12;
        private const int TollMark = 40; // past any the rings use

        private sealed class Ring { public float Radius, Turn; public bool Struck; }

        [SerializeField] private ArenaBell[] bells = new ArenaBell[0];

        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<GuardBase> _helpers = new List<GuardBase>();
        // How far a ring gets each way before something stops it. She never moves, so once a fight is enough.
        private const int Ways = 180;
        private readonly float[] _clear = new float[Ways];
        private System.Func<float, float> _clearAt;
        private float _next;
        private float _pair;
        private float _tollIn, _tollLeft;
        private int _tolls; // still to fall
        private FloorShape _toll;
        private int _follow; // rings still to come close behind the last
        private float _clock;
        private int _calls;

        // Open only by way of the bells.
        public override bool IsShielded => !IsOpen;

        public override void BeginFight(BossArenaController arena)
        {
            _calls = 0;
            _clock = 0f;
            _helpers.Clear();
            Listen();
            base.BeginFight(arena);
            foreach (ArenaBell bell in bells) bell.Listening = true;
        }

        private void Listen()
        {
            Vector3 from = Flat(transform.position) + Vector3.up;
            for (int i = 0; i < Ways; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / Ways, 0f) * Vector3.forward;
                _clear[i] = Physics.Raycast(from, way, out RaycastHit hit, RingEnd + 1f, Walls, QueryTriggerInteraction.Ignore) ? hit.distance : RingEnd + 1f;
            }
            _clearAt = degrees => _clear[Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) * Ways / 360f) % Ways];
        }

        protected override IEnumerator Fight()
        {
            _next = 0.4f;
            _tollIn = TollEvery * 0.6f;
            while (true)
            {
                _next -= Delta;
                if (_next <= 0f)
                {
                    _next = Every;
                    Send();
                    if (SecondHalf) _follow = Rank >= 2 ? 2 : 1;
                    _pair = PairApart;
                }
                if (_follow > 0)
                {
                    _pair -= Delta;
                    if (_pair <= 0f)
                    {
                        Send();
                        _follow--;
                        _pair = PairApart;
                    }
                }
                Spread();
                Toll();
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
            foreach (float side in Rank >= 1 ? new[] { -1f, 0f, 1f } : new[] { -1f, 1f })
            {
                Vector3 at = center.position + new Vector3(side * 5f, 0f, 7.5f);
                GuardBase helper = Arena.Room.Reinforce(Rank >= 2 ? GuardKind.Gatling : GuardKind.Gunner, at, 180f);
                helper.Hunt(Target);
                _helpers.Add(helper);
            }
            EndlessEvents.RaiseStatusBanner("SHE CALLS FOR HELP");
        }

        private void Toll()
        {
            if (_tolls > 0)
            {
                _tollLeft -= Delta;
                if (_tollLeft > 0f)
                {
                    Warn(TollMark, _toll);
                    return;
                }
                Unwarn(TollMark);
                ShadowStrike.Core.CharacterVfxHelper.SpawnSmokePuff(_toll.Origin, new Color(1f, 0.82f, 0.4f, 1f), 12, TollRadius * 0.6f);
                Strikes(_toll, TollDamage, wallsShelter: false);
                if (--_tolls > 0) Mark();
                return;
            }
            _tollIn -= Delta;
            if (_tollIn > 0f) return;
            _tollIn = TollEvery;
            _tolls = 3 + Mathf.Min(2, Rank);
            Mark();
        }

        private void Mark()
        {
            _toll = FloorShape.Disc(Target, TollRadius);
            _tollLeft = TollWarning;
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
                    Warn(i * 3 + part, FloorShape.Band(transform.position, way, inner, _rings[i].Radius + RingWidth * 0.5f, (120f - Gap) * 0.5f, _clearAt));
                }
            }
        }

        // A gap, a dash or something solid in between gets you through.
        private void Harm(Ring ring)
        {
            if (ring.Struck || Player == null || Player.IsDead) return;
            Vector3 offset = Flat(Player.transform.position - transform.position);
            if (Mathf.Abs(offset.magnitude - ring.Radius) > RingWidth * 0.5f) return;
            float round = Mathf.Repeat(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg - ring.Turn, 120f);
            if (round < Gap) return;
            if (_clearAt(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg) < offset.magnitude - 0.3f) return;
            ring.Struck = true;
            Harm(RingDamage);
        }

        protected override void OnCancelled() => Silence();

        private void Silence()
        {
            _rings.Clear();
            _pair = 0f;
            _follow = 0;
            _tolls = 0;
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
