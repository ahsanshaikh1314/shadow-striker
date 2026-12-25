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
    /// Hides among false copies of itself. Only the real one leaves footprints and throws the hook. Strike the
    /// real one and every copy falls apart. Late in the fight there are more copies, they swap places, and two
    /// guns rise from the floor.
    /// </summary>
    public class Puppeteer : BossGuard
    {
        private const float WalkSpeed = 2.2f;
        private const float StrollSeconds = 2.2f;
        private const float OpenSeconds = 3f;
        private const float MineRadius = 1.8f;
        private const float MineFuse = 1.2f;
        private const int MineDamage = 30;
        private const float HookLength = 10f;
        private const float HookWarning = 0.7f;
        private const float HookPull = 0.3f;
        private const int HookDamage = 10;
        private const int EarlyCopies = 3;
        private const float PrintEvery = 0.55f;
        private const int Prints = 28;

        [SerializeField] private PuppetCopy[] copies = new PuppetCopy[0];
        [SerializeField] private TurretHazard[] guns = new TurretHazard[0];
        [SerializeField] private Material mineMaterial;
        [SerializeField] private Material printMaterial;

        private readonly List<Transform> _prints = new List<Transform>();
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
                    Swap();
                }

                Vector3 goal = SpotNear(Flat(center.position), 2f, 5f);
                foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.WalkTo(SpotNear(Flat(center.position), 2f, 5f));
                yield return WalkTo(goal, WalkSpeed, StrollSeconds);

                PlayAnimation("Fire");
                Bomb.Throw(this, Target, MineRadius, MineFuse, MineDamage, telegraphMaterial, mineMaterial);
                yield return Wait(0.8f);
                yield return Hook();
                yield return Wait(0.8f);
            }
        }

        private void Scatter()
        {
            _scattered = true;
            int count = Mathf.Min(copies.Length, SecondHalf ? copies.Length : EarlyCopies);
            for (int i = 0; i < count; i++) copies[i].Deploy(SpotNear(Flat(center.position), 2.5f, 5f));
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
        }

        private IEnumerator Hook()
        {
            yield return Turn(Target, 360f, 0.3f);
            Vector3 way = Flat(transform.forward).normalized;
            FloorShape lane = FloorShape.Lane(transform.position, way, ClearWay(way, HookLength, 0.2f, out _), 0.9f);
            Warn(0, lane);
            yield return Wait(HookWarning);
            ClearMarks();
            PlayAnimation("Strike");
            if (Player == null || Player.IsDead || Player.IsDodging || !lane.Covers(Player.transform.position)) yield break;

            _dragging = true;
            Player.IsCarried = true;
            Vector3 from = Player.transform.position;
            Vector3 to = new Vector3(transform.position.x, from.y, transform.position.z) + way * 1.6f;
            for (float time = 0f; time < HookPull && _dragging; time += Delta)
            {
                Player.TeleportTo(Vector3.Lerp(from, to, (time + Delta) / HookPull));
                yield return null;
            }
            LetGo();
            Player.TakeDamage(HookDamage);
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

        protected override void OnCancelled() => LetGo();

        private void Collapse()
        {
            foreach (PuppetCopy copy in copies) copy.Collapse();
        }

        // ------------------------------------------------------------------------------------ footprints

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!Fighting || CurrentState == GuardState.Dead || printMaterial == null) return;
            Vector3 moved = Flat(transform.position - _lastPrint);
            if (moved.magnitude < PrintEvery) return;
            _lastPrint = transform.position;
            if (moved.magnitude > 2f) return; // thrown or swapped, not walked

            if (_prints.Count < Prints) _prints.Add(CreatePrint());
            Transform print = _prints[_nextPrint % _prints.Count];
            _nextPrint = (_nextPrint + 1) % Prints;
            Vector3 side = Vector3.Cross(Vector3.up, moved.normalized) * (_nextPrint % 2 == 0 ? 0.18f : -0.18f);
            print.SetPositionAndRotation(Flat(transform.position) + side + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.down, moved.normalized));
            print.gameObject.SetActive(true);
        }

        private Transform CreatePrint()
        {
            GameObject print = GameObject.CreatePrimitive(PrimitiveType.Quad);
            print.name = "Footprint";
            Destroy(print.GetComponent<Collider>());
            print.transform.localScale = new Vector3(0.18f, 0.34f, 1f);
            MeshRenderer part = print.GetComponent<MeshRenderer>();
            part.sharedMaterial = printMaterial;
            part.shadowCastingMode = ShadowCastingMode.Off;
            return print.transform;
        }

        private void HidePrints()
        {
            foreach (Transform print in _prints) if (print != null) print.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------------------------ the end of it

        private void PutAway()
        {
            foreach (PuppetCopy copy in copies) if (copy.IsUp) copy.gameObject.SetActive(false);
            foreach (TurretHazard gun in guns) gun.gameObject.SetActive(false);
            HidePrints();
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
        }

        public override void ShiftOrigin(Vector3 delta)
        {
            base.ShiftOrigin(delta);
            _lastPrint += delta;
            HidePrints();
        }
    }
}
