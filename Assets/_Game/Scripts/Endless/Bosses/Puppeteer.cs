using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Hides among false copies of itself. They walk, turn and throw as it does; only the real one leaves
    /// footprints, faint and soon gone, and throws the hook. Every third round they all cast threads at you at once,
    /// which hurt whoever casts them. Strike it and every copy falls apart. It changes
    /// places with a copy under cover of smoke, and other pairs pretend to. Late in the fight there are more
    /// copies, it changes places more often, and two guns rise from the floor.
    /// </summary>
    public class Puppeteer : BossGuard
    {
        private const float WalkSpeed = 2.2f;
        private const float StrollSeconds = 2.2f;
        private const float OpenSeconds = 1.6f;
        private const float MineRadius = 1.8f;
        private const float MineFuse = 1.2f;
        private const int MineDamage = 22;
        private const float HookLength = 10f;
        private const float HookFollow = 0.45f;   // the lane swings after the player,
        private const float HookHold = 0.3f;      // then holds, long enough to step out of
        private const float HookWidth = 1.2f;
        private const float HookPull = 0.3f;
        private const int HookDamage = 7;
        private const float ThreadWarning = 0.9f;
        private const float ThreadWidth = 0.9f;
        private const int ThreadDamage = 10;
        private const float CastSpeed = 28f;      // how fast the end of a thread flies
        private const float ReelSeconds = 0.18f;  // and how long it takes to come back
        private const int EarlyCopies = 4;
        private const float MoveOff = 3.5f;       // how far the real one gets from where it was
        private const float ClearOfPlayer = 3.5f;
        private const float ClearOfOthers = 2.2f;
        private const float PrintEvery = 0.8f;
        private const float PrintLasts = 2.4f;
        private const float PrintShows = 0.55f; // at its clearest
        private const int Prints = 10;

        [SerializeField] private PuppetCopy[] copies = new PuppetCopy[0];
        [SerializeField] private TurretHazard[] guns = new TurretHazard[0];
        [SerializeField] private Material mineMaterial;
        [SerializeField] private Material printMaterial;
        [SerializeField] private Material threadMaterial;

        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private static readonly Color Violet = new Color(0.9f, 0.3f, 0.9f, 1f);
        private readonly List<LineRenderer> _threads = new List<LineRenderer>();

        private readonly List<MeshRenderer> _prints = new List<MeshRenderer>();
        private readonly float[] _printAge = new float[Prints];
        private MaterialPropertyBlock _block;
        private int _nextPrint;
        private Vector3 _lastPrint;
        private bool _dragging;
        private bool _scattered;

        public override bool IgnoresBlasts => true;

        public override void BeginFight(BossArenaController arena)
        {
            _scattered = false;
            _lastPrint = transform.position;
            base.BeginFight(arena);
        }

        protected override IEnumerator Fight()
        {
            for (int round = 1; ; round++)
            {
                if (!_scattered) Scatter();
                if (SecondHalf)
                {
                    foreach (TurretHazard gun in guns) gun.gameObject.SetActive(true);
                }
                // In the first half every other round, which can be followed; later it cannot be counted on.
                if (SecondHalf || round % 2 == 0) Swap();

                Vector3 goal = SpotNear(Flat(center.position), 2f, 5f);
                foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.WalkTo(SpotNear(Flat(center.position), 2f, 5f));
                yield return WalkTo(goal, WalkSpeed, StrollSeconds);

                yield return Throw();
                if (round % 3 == 0) yield return Threads();
                else if (SecondHalf || round % 2 == 1)
                {
                    foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.Face(HookFollow + HookHold + 0.3f);
                    yield return Hook();
                }
                yield return Wait(0.7f);
            }
        }

        // Everyone goes through the motions, and whose hand the bomb leaves is left to chance.
        private IEnumerator Throw()
        {
            var hands = new List<GuardBase> { this };
            foreach (PuppetCopy copy in copies)
            {
                if (!copy.IsUp) continue;
                hands.Add(copy);
                copy.Pretend("Fire");
            }
            PlayAnimation("Fire");
            Bomb.Throw(hands[Random.Range(0, hands.Count)], Target, MineRadius, MineFuse, MineDamage, telegraphMaterial, mineMaterial);
            yield return Wait(0.45f);
            for (int i = 0; i < (SecondHalf ? 1 : 0) + Mathf.Min(2, Rank); i++)
            {
                Bomb.Throw(hands[Random.Range(0, hands.Count)], SpotNear(Target, 1.5f, 3f), MineRadius, MineFuse, MineDamage, telegraphMaterial, mineMaterial);
            }
            yield return Wait(0.35f);
        }

        // From each of them a thread to where you stand, so that it gives none of them away.
        private IEnumerator Threads()
        {
            var lanes = new List<FloorShape>();
            var casters = new List<Vector3> { transform.position };
            foreach (PuppetCopy copy in copies)
            {
                if (!copy.IsUp) continue;
                casters.Add(copy.transform.position);
                copy.Face(ThreadWarning);
                copy.Pretend("Strike");
            }
            float longest = 0f;
            foreach (Vector3 from in casters)
            {
                Vector3 way = Flat(Target - from);
                if (way.sqrMagnitude < 0.01f) continue;
                Vector3 start = new Vector3(from.x, transform.position.y, from.z);
                float length = Physics.Raycast(start + Vector3.up * 0.9f, way.normalized, out RaycastHit hit, HookLength, Walls, QueryTriggerInteraction.Ignore) ? hit.distance : HookLength;
                lanes.Add(FloorShape.Lane(start, way, length, ThreadWidth));
                longest = Mathf.Max(longest, length);
                Warn(lanes.Count - 1, lanes[lanes.Count - 1]);
            }
            yield return Wait(ThreadWarning);
            ClearMarks();
            PlayAnimation("Strike");

            // They all fly out together. One hit is all they can do between them.
            bool struck = false;
            for (float flown = 0f; flown < longest;)
            {
                float before = flown;
                flown += CastSpeed * Delta;
                for (int i = 0; i < lanes.Count; i++)
                {
                    float at = Mathf.Min(flown, lanes[i].Length);
                    ShowThread(i, lanes[i].Origin, lanes[i].Origin + lanes[i].Forward * at);
                    if (struck || !Reaches(lanes[i], before, at)) continue;
                    struck = true;
                    Harm(ThreadDamage);
                    if (!Fighting) yield break; // thorns struck back and that was the end of it
                }
                yield return null;
            }
            foreach (FloorShape lane in lanes) CharacterVfxHelper.SpawnSmokePuff(lane.Origin + lane.Forward * lane.Length, Violet, 4, 0.3f);
            for (float left = ReelSeconds; left > 0f; left -= Delta)
            {
                for (int i = 0; i < lanes.Count; i++) ShowThread(i, lanes[i].Origin, lanes[i].Origin + lanes[i].Forward * (lanes[i].Length * left / ReelSeconds));
                yield return null;
            }
            HideThreads();
        }

        // Whether the end of a thread went through the player on its way from one distance to another.
        private bool Reaches(in FloorShape lane, float from, float to)
        {
            if (Player == null || Player.IsDead || Player.IsDodging || !lane.Covers(Player.transform.position)) return false;
            float along = Vector3.Dot(Flat(Player.transform.position - lane.Origin), lane.Forward);
            return along >= from - 0.4f && along <= to + 0.4f;
        }

        // The copies come out of smoke, and the real one goes into it and comes out somewhere else, facing as they
        // do: neither where it stood when it was struck nor how it stood says which is which.
        private void Scatter()
        {
            _scattered = true;
            int count = Mathf.Min(copies.Length, SecondHalf ? copies.Length : EarlyCopies);
            Vector3 was = Flat(transform.position);
            var spots = new List<Vector3>();
            for (int i = 0; i <= count; i++) spots.Add(Fresh(spots));

            // Any of the places well away from where it was, or failing that the furthest.
            var away = spots.FindAll(s => (s - was).sqrMagnitude >= MoveOff * MoveOff);
            Vector3 mine = away.Count > 0 ? away[Random.Range(0, away.Count)] : spots[0];
            if (away.Count == 0) foreach (Vector3 spot in spots) if ((spot - was).sqrMagnitude > (mine - was).sqrMagnitude) mine = spot;
            spots.Remove(mine);

            Color smoke = new Color(0.7f, 0.4f, 0.9f, 1f); // the copies' own, so that the puffs are all alike
            CharacterVfxHelper.SpawnSmokePuff(transform.position, smoke, 8, 0.6f);
            transform.SetPositionAndRotation(new Vector3(mine.x, transform.position.y, mine.z), Quaternion.Euler(0f, 180f, 0f));
            CharacterVfxHelper.SpawnSmokePuff(transform.position, smoke, 8, 0.6f);
            _lastPrint = transform.position;
            HidePrints(); // the old trail led to the place it has left
            for (int i = 0; i < count; i++) copies[i].Deploy(spots[i]);
        }

        // A free place with room round it, clear of the others and not on top of the player.
        private Vector3 Fresh(List<Vector3> taken)
        {
            Vector3 player = Player != null ? Flat(Player.transform.position) : Flat(center.position);
            Vector3 best = Flat(center.position);
            float most = -1f;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector3 spot = SpotNear(Flat(center.position), 2f, 6f);
                float room = (spot - player).magnitude / ClearOfPlayer;
                foreach (Vector3 other in taken) room = Mathf.Min(room, (spot - other).magnitude / ClearOfOthers);
                if (room >= 1f) return spot;
                if (room <= most) continue;
                most = room;
                best = spot;
            }
            return best;
        }

        private void Swap()
        {
            var up = new List<PuppetCopy>();
            foreach (PuppetCopy copy in copies) if (copy.IsUp) up.Add(copy);
            if (up.Count == 0) return;
            PuppetCopy other = up[Random.Range(0, up.Count)];
            Color smoke = new Color(0.7f, 0.4f, 0.9f, 1f);
            Vector3 here = transform.position, there = other.transform.position;
            CharacterVfxHelper.SpawnSmokePuff(here, smoke, 10, 0.6f);
            CharacterVfxHelper.SpawnSmokePuff(there, smoke, 10, 0.6f);
            transform.position = new Vector3(there.x, here.y, there.z);
            other.MoveTo(here);
            _lastPrint = transform.position;

            // Two more puff and trade as well, so that smoke alone says nothing.
            up.Remove(other);
            if (up.Count < 2) return;
            PuppetCopy one = up[Random.Range(0, up.Count)];
            up.Remove(one);
            PuppetCopy two = up[Random.Range(0, up.Count)];
            here = one.transform.position;
            there = two.transform.position;
            CharacterVfxHelper.SpawnSmokePuff(here, smoke, 10, 0.6f);
            CharacterVfxHelper.SpawnSmokePuff(there, smoke, 10, 0.6f);
            one.MoveTo(there);
            two.MoveTo(here);
        }

        // It squares up, the lane swings after you and holds, and the hook flies down it. Caught, you are dragged in.
        private IEnumerator Hook()
        {
            yield return Square(480f, 0.6f);
            yield return AimLane(() => Target, HookLane, HookFollow, HookHold, 150f);
            FloorShape lane = HookLane();
            ClearMarks();
            PlayAnimation("Strike");

            bool caught = false;
            float flown = 0f;
            while (flown < lane.Length && !caught)
            {
                float before = flown;
                flown = Mathf.Min(lane.Length, flown + CastSpeed * Delta);
                caught = Reaches(lane, before, flown);
                ShowThread(0, lane.Origin, lane.Origin + lane.Forward * flown);
                yield return null;
            }
            if (!caught)
            {
                for (float left = ReelSeconds; left > 0f; left -= Delta)
                {
                    ShowThread(0, lane.Origin, lane.Origin + lane.Forward * (flown * left / ReelSeconds));
                    yield return null;
                }
                HideThreads();
                yield break;
            }

            CharacterVfxHelper.SpawnSmokePuff(Player.transform.position, Violet, 8, 0.5f);
            _dragging = true;
            Player.IsCarried = true;
            Vector3 from = Player.transform.position;
            Vector3 to = new Vector3(transform.position.x, from.y, transform.position.z) + lane.Forward * 1.6f;
            for (float time = 0f; time < HookPull && _dragging && !Player.IsDead; time += Delta)
            {
                Player.TeleportTo(Vector3.Lerp(from, to, (time + Delta) / HookPull));
                ShowThread(0, lane.Origin, Player.transform.position);
                yield return null;
            }
            bool held = _dragging; // false when a stun has made it let go
            LetGo();
            HideThreads();
            if (held) Harm(HookDamage); // last: thorns may strike back and end the fight from inside this
        }

        private FloorShape HookLane()
        {
            Vector3 way = Flat(transform.forward).normalized;
            return FloorShape.Lane(transform.position, way, ClearWay(way, HookLength, 0.2f, out _), HookWidth);
        }

        // ------------------------------------------------------------------------------------ threads

        // From the hand to the end, thickening to a weighted tip.
        private void ShowThread(int number, Vector3 from, Vector3 to)
        {
            if (threadMaterial == null) return;
            while (_threads.Count <= number)
            {
                var line = new GameObject($"{name}_Thread{_threads.Count}").AddComponent<LineRenderer>();
                line.sharedMaterial = threadMaterial;
                line.positionCount = 2;
                line.startWidth = 0.07f;
                line.endWidth = 0.26f;
                line.numCapVertices = 4;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                _threads.Add(line);
            }
            _threads[number].SetPosition(0, from + Vector3.up * 1.1f);
            _threads[number].SetPosition(1, to + Vector3.up * 0.7f);
            _threads[number].enabled = true;
        }

        private void HideThreads()
        {
            foreach (LineRenderer thread in _threads) if (thread != null) thread.enabled = false;
        }

        private void LetGo()
        {
            if (!_dragging) return;
            _dragging = false;
            if (Player != null) Player.IsCarried = false;
        }

        // Hit once while hidden among them, it is found out: all the copies go, and it stands open. A blow that
        // lands with no copies out, such as one begun just as it closed, only throws it clear like any boss.
        protected override void Survive()
        {
            if (!IsOpen && _scattered)
            {
                Restart();
                Collapse();
                Open(OpenSeconds);
                Steady(0.55f);
            }
            else
            {
                base.Survive();
            }
        }

        protected override void OnClosed() => _scattered = false;

        // With its copies out, a stun holds them all with no ring under any of them: it must not give the real one away.
        protected override void Dazed(float seconds)
        {
            LetGo(); // nobody is dragged about by a puppet that cannot move
            HideThreads();
            if (!_scattered)
            {
                base.Dazed(seconds);
                return;
            }
            Hold(seconds);
            foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.Freeze(seconds);
        }

        protected override void OnCancelled()
        {
            LetGo();
            HideThreads();
        }

        private void Collapse()
        {
            foreach (PuppetCopy copy in copies) copy.Collapse();
        }

        // ------------------------------------------------------------------------------------ footprints

        protected override void LateUpdate()
        {
            base.LateUpdate();
            FadePrints();
            if (!Fighting || CurrentState == GuardState.Dead || printMaterial == null) return;
            Vector3 moved = Flat(transform.position - _lastPrint);
            if (moved.magnitude < PrintEvery) return;
            _lastPrint = transform.position;
            if (moved.magnitude > 2f) return; // thrown or swapped, not walked

            if (_prints.Count < Prints) _prints.Add(CreatePrint());
            int at = _nextPrint % _prints.Count;
            _nextPrint = (_nextPrint + 1) % Prints;
            Vector3 side = Vector3.Cross(Vector3.up, moved.normalized) * (_nextPrint % 2 == 0 ? 0.16f : -0.16f);
            _prints[at].transform.SetPositionAndRotation(Flat(transform.position) + side + Vector3.up * 0.045f, Quaternion.LookRotation(Vector3.down, moved.normalized));
            _prints[at].enabled = true;
            _printAge[at] = 0f;
        }

        // Each comes up only once it has walked on, and is gone again soon after.
        private void FadePrints()
        {
            if (_prints.Count == 0 || Time.deltaTime <= 0f) return;
            _block ??= new MaterialPropertyBlock();
            Color tint = printMaterial.GetColor(Tint);
            for (int i = 0; i < _prints.Count; i++)
            {
                if (_prints[i] == null || !_prints[i].enabled) continue;
                _printAge[i] += Time.deltaTime;
                float age = _printAge[i] / PrintLasts;
                if (age >= 1f) _prints[i].enabled = false;
                _block.SetColor(Tint, new Color(tint.r, tint.g, tint.b, tint.a * PrintShows * Mathf.Sin(Mathf.Sqrt(Mathf.Clamp01(age)) * Mathf.PI)));
                _prints[i].SetPropertyBlock(_block);
            }
        }

        private MeshRenderer CreatePrint()
        {
            GameObject print = GameObject.CreatePrimitive(PrimitiveType.Quad);
            print.name = "Footprint";
            Destroy(print.GetComponent<Collider>());
            print.transform.localScale = new Vector3(0.15f, 0.3f, 1f);
            MeshRenderer part = print.GetComponent<MeshRenderer>();
            part.sharedMaterial = printMaterial;
            part.shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        private void HidePrints()
        {
            foreach (MeshRenderer print in _prints) if (print != null) print.enabled = false;
        }

        // ------------------------------------------------------------------------------------ the end of it

        private void PutAway()
        {
            foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.gameObject.SetActive(false);
            foreach (TurretHazard gun in guns) gun.gameObject.SetActive(false);
            HidePrints();
            HideThreads();
        }

        protected override void CompleteKill()
        {
            LetGo();
            base.CompleteKill();
            PutAway();
        }

        protected override void OnResetGuard()
        {
            base.OnResetGuard();
            PutAway();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            LetGo();
            HidePrints();
            HideThreads();
        }

        public override void ShiftOrigin(Vector3 delta)
        {
            base.ShiftOrigin(delta);
            _lastPrint += delta;
            HidePrints();
        }
    }
}
