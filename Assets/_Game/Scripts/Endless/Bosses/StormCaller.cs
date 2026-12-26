using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// He blinks between five pads, calling bolts that follow you, turning beams of lightning, or a cage of
    /// bolts with one side left open. After every
    /// third blink he has to ground himself, and that is the time to strike.
    /// </summary>
    public class StormCaller : BossGuard
    {
        private const float BoltRadius = 1.3f;
        private const float BoltWarning = 0.9f;
        private const float BoltEvery = 0.45f;
        private const int BoltDamage = 15;
        private const float ChargedSeconds = 4f;
        private const int ChargedDamage = 7;
        private const float BeamLength = 12f;
        private const float BeamWidth = 0.9f;
        private const float BeamTurn = 30f;     // degrees a second
        private const float BeamWarning = 0.8f;
        private const float BeamSeconds = 4f;
        private const int BeamDamage = 13;
        private const float GroundSeconds = 1.8f;
        private const int CageBolts = 8;
        private const float CageRadius = 2.6f;
        private const float CageWarning = 1.1f;
        private const int FirstChargedMark = 8; // the marks before it are for bolts and beams

        private sealed class Charged { public FloorShape Shape; public float Left; public int Mark; }

        [SerializeField] private Transform[] pads = new Transform[0];

        private readonly List<Charged> _charged = new List<Charged>();
        private Lightning _lightning;
        private StormPad _on;     // the dais he stands on, lit while he does
        private int _blinks;
        private int _nextCharged;

        public override void BeginFight(BossArenaController arena)
        {
            _blinks = 0;
            if (_lightning == null) _lightning = FindAnyObjectByType<Lightning>();
            base.BeginFight(arena);
        }

        protected override IEnumerator Fight()
        {
            while (true)
            {
                Blink();
                _blinks++;
                yield return Turn(Target, 360f, 0.5f);
                if (_blinks % 3 == 0) yield return Cage();
                else if (_blinks % 3 == 1) yield return Bolts();
                else yield return Beams();
                if (_blinks % 3 == 0)
                {
                    Open(GroundSeconds);
                    yield return null;
                }
                yield return Wait(0.6f);
            }
        }

        // One of the two pads furthest from the player, other than the one he is on.
        private void Blink()
        {
            Transform best = null, second = null;
            foreach (Transform pad in pads)
            {
                if (Apart(pad.position) < 0.5f) continue;
                float far = Flat(pad.position - Target).sqrMagnitude;
                if (best == null || far > Flat(best.position - Target).sqrMagnitude) { second = best; best = pad; }
                else if (second == null || far > Flat(second.position - Target).sqrMagnitude) second = pad;
            }
            Transform to = second != null && Random.value < 0.5f ? second : best;
            if (to == null) return;
            Color spark = new Color(0.45f, 0.75f, 1f, 1f);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, spark, 10, 0.6f);
            transform.position = new Vector3(to.position.x, transform.position.y, to.position.z);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, spark, 10, 0.6f);
            Leave();
            _on = to.GetComponent<StormPad>();
            if (_on != null) _on.Wake(_lightning);
        }

        private void Leave()
        {
            if (_on != null) _on.Rest();
            _on = null;
        }

        protected override void CompleteKill()
        {
            Leave();
            base.CompleteKill();
        }

        protected override void OnResetGuard()
        {
            Leave();
            base.OnResetGuard();
        }

        private IEnumerator Bolts()
        {
            int count = (SecondHalf ? 5 : 4) + Mathf.Min(3, Rank); // no more marks than the charged ones leave free
            var shapes = new FloorShape[count];
            var fall = new float[count];
            PlayAnimation("Fire");
            float clock = 0f;
            for (int thrown = 0, landed = 0; landed < count; clock += Delta)
            {
                if (thrown < count && clock >= thrown * BoltEvery)
                {
                    shapes[thrown] = FloorShape.Disc(Target, BoltRadius);
                    fall[thrown] = clock + BoltWarning;
                    Warn(thrown, shapes[thrown]);
                    thrown++;
                }
                while (landed < thrown && clock >= fall[landed])
                {
                    Unwarn(landed);
                    Vector3 at = shapes[landed].Origin;
                    if (_lightning != null) _lightning.Arc(at + Vector3.up * 6f, at);
                    Impact(shapes[landed]);
                    Strikes(shapes[landed], BoltDamage, wallsShelter: false);
                    if (SecondHalf) Charge(shapes[landed]);
                    landed++;
                }
                yield return null;
            }
        }

        // A ring of bolts round where you stand, and then one in the middle: leave by the gap.
        private IEnumerator Cage()
        {
            Vector3 middle = Target;
            int gap = Random.Range(0, CageBolts);
            var shapes = new FloorShape[CageBolts - 1];
            PlayAnimation("Fire");
            for (int i = 0; i < shapes.Length; i++)
            {
                float round = (gap + 1 + i) * 360f / CageBolts;
                shapes[i] = FloorShape.Disc(middle + Quaternion.Euler(0f, round, 0f) * Vector3.forward * CageRadius, BoltRadius);
                Warn(i, shapes[i]);
            }
            yield return Wait(CageWarning);
            bool struck = false;
            for (int i = 0; i < shapes.Length; i++)
            {
                Unwarn(i);
                if (_lightning != null) _lightning.Arc(shapes[i].Origin + Vector3.up * 6f, shapes[i].Origin);
                Impact(shapes[i]);
                if (!struck) struck = Strikes(shapes[i], BoltDamage, wallsShelter: false);
            }
            FloorShape last = FloorShape.Disc(middle, BoltRadius);
            Warn(0, last);
            yield return Wait(BoltWarning * 0.7f);
            Unwarn(0);
            if (_lightning != null) _lightning.Arc(middle + Vector3.up * 6f, middle);
            Impact(last);
            Strikes(last, BoltDamage, wallsShelter: false);
        }

        private void Charge(FloorShape shape)
        {
            var patch = new Charged { Shape = shape, Left = ChargedSeconds, Mark = FirstChargedMark + _nextCharged };
            _nextCharged = (_nextCharged + 1) % 10;
            _charged.RemoveAll(c => c.Mark == patch.Mark);
            _charged.Add(patch);
            Warn(patch.Mark, shape);
        }

        protected override void Tick()
        {
            for (int i = _charged.Count - 1; i >= 0; i--)
            {
                Charged patch = _charged[i];
                patch.Left -= Delta;
                if (patch.Left > 0f)
                {
                    Strikes(patch.Shape, ChargedDamage, wallsShelter: false);
                    continue;
                }
                Unwarn(patch.Mark);
                _charged.RemoveAt(i);
            }
        }

        private IEnumerator Beams()
        {
            int count = (SecondHalf ? 4 : 2) + (Rank >= 2 ? 1 : 0);
            float angle = Mathf.Atan2(Target.x - transform.position.x, Target.z - transform.position.z) * Mathf.Rad2Deg + 180f / count;
            float turn = Random.value < 0.5f ? BeamTurn : -BeamTurn;
            PlayAnimation("Fire");
            float crackle = 0f;
            // The lightning itself is the warning, so nothing is drawn on the floor: thin at first, then at full strength.
            EndlessEvents.RaiseBossWarning();
            for (float clock = 0f; clock < BeamWarning + BeamSeconds; clock += Delta)
            {
                bool live = clock >= BeamWarning;
                if (live) angle += turn * Delta;
                crackle -= Delta;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, angle + i * 360f / count, 0f) * Vector3.forward;
                    if (live) Strikes(FloorShape.Lane(transform.position, way, BeamLength, BeamWidth), BeamDamage);
                    if (crackle > 0f || _lightning == null) continue;
                    Vector3 end = transform.position + way * ClearWay(way, BeamLength, 0.1f, out _);
                    _lightning.Arc(transform.position, end, live ? 1.5f : 0.4f);
                    if (live) _lightning.Arc(transform.position, end);
                }
                if (crackle <= 0f) crackle = 0.12f;
                yield return null;
            }
        }

        protected override void OnCancelled() => _charged.Clear();
    }
}
