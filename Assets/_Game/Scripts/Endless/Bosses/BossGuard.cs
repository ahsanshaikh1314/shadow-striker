using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// What every boss shares. A boss writes its fight as steps (an iterator) which are taken only while the
    /// game runs. A hit does not stop it: it carries on, and cannot be hurt again for a moment. While open (gold
    /// ring) it stands helpless and can be struck from any side.
    /// </summary>
    public abstract class BossGuard : GuardBase
    {
        private const float StrikeGap = 0.65f;   // between strikes on an open boss
        private const float GuardSeconds = 1.1f; // no second hit for this long on one that is not open
        private const float FirstPause = 0.6f;   // before a fight, or after being thrown clear
        private const float DazeSeconds = 1.5f;  // a chime stun holds a boss still this long,
        private const float DazeEvery = 10f;     // and only so often, so that it cannot be kept from fighting
        private const float CourtHalfX = 6.2f;   // how far from the middle of an arena a boss will go
        private const float CourtHalfZ = 10.8f;

        [SerializeField] protected Transform center;
        [SerializeField] private int health = 770;
        [SerializeField] private int experience = 120;

        private readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
        private readonly List<AttackTelegraph> _marks = new List<AttackTelegraph>();
        private readonly List<AttackTelegraph> _hints = new List<AttackTelegraph>(); // faint warnings, in a material of their own
        private readonly List<AttackTelegraph> _hexMarks = new List<AttackTelegraph>(); // Nightmare's, apart from the boss's own
        private IEnumerator _hex;
        private float _openLeft;
        private float _guardLeft;
        private float _dazeWait;
        private bool _dazeRing;

        public override int KindHealth => health;
        public override int XpValue => experience;
        public bool Fighting { get; private set; }
        public bool IsOpen => _openLeft > 0f;

        protected BossArenaController Arena { get; private set; }
        protected float Delta { get; private set; }
        /// <summary>Where the player was last seen. A hidden player is attacked there.</summary>
        protected Vector3 Target { get; private set; }
        /// <summary>Below half health, and from the start in Nightmare: known attacks come back changed.</summary>
        protected bool SecondHalf => (Arena != null && Arena.Nightmare) || HitsLeft * 2 <= FullHealth;
        /// <summary>How deep in Nightmare the fight is: every known attack grows with it.</summary>
        protected int Rank => Arena != null && Arena.Room != null ? EndlessZones.NightmareRank(Arena.Room.Zone) : 0;
        protected static int Walls => LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);

        // A boss always knows where you are, so its sight would only paint the floor its warnings are drawn on.
        protected override void Awake()
        {
            base.Awake();
            if (visionConeVisual != null) visionConeVisual.Mute();
        }

        protected override bool IsBusy => true;
        protected override bool InBossFight => Fighting && CurrentState != GuardState.Dead;
        protected override bool IsOpenFromAnySide => IsOpen || IsDazed;
        protected override bool CanBeAutoKilled() => !IsShielded && !IsGuarding;
        protected override bool IsGuarding => _guardLeft > 0f;
        // The moment's guard after a hit is against the blade's next blow, not against a super that was earned;
        // only a shield holds against that.
        public override bool IsSuperProof => IsShielded;
        public override void DropGuard()
        {
            _guardLeft = 0f;
            EndStagger();
        }

        /// <summary>The fight, over and over until the boss falls.</summary>
        protected abstract IEnumerator Fight();
        /// <summary>Runs every frame of the fight, open or not.</summary>
        protected virtual void Tick() { }
        /// <summary>Whatever was under way has been broken off.</summary>
        protected virtual void OnCancelled() { }
        protected virtual void OnClosed() { }

        public virtual void BeginFight(BossArenaController arena)
        {
            EndHex();
            Arena = arena;
            Fighting = true;
            _dazeWait = 0f;
            Target = Player != null ? Flat(Player.transform.position) : center.position;
            Restart();
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            if (!Fighting || Player == null) return;
            CurrentState = GuardState.Attack;
            Delta = deltaTime;
            if (Sensor.Decoy != null && Sensor.PlayerTransform != null) Target = Flat(Sensor.PlayerTransform.position);
            else if (!Player.IsHidden && !Player.IsDead) Target = Flat(Player.transform.position);
            Tick();
            if (IsOpen || IsDazed) return;
            Step();
            if (Rank > 0) (_hex ??= Hex()).MoveNext();
        }

        // ------------------------------------------------------------------------------------ Nightmare's own

        private const float HexRadius = 1.35f;
        private const float HexWarning = 1f;
        private const int HexDamage = 11;
        private const float HexRingSpeed = 6.5f;
        private const float HexRingWidth = 0.8f;
        private const float HexRingEnd = 13f;
        private const float HexGap = 80f; // degrees left open in the ring
        private const int HexParts = 4;   // it is drawn in so many pieces, fine enough for a pillar's shadow to show

        // Laid over whatever the boss itself is doing: ground that bursts under the player, then under where
        // they are heading, and from the third rank a ring with one way through.
        private IEnumerator Hex()
        {
            while (true)
            {
                for (float left = Mathf.Max(2.6f, 5.6f - Rank); left > 0f; left -= Delta) yield return null;

                int blasts = Mathf.Min(3, Rank);
                Vector3 last = Target;
                for (int i = 0; i < blasts; i++)
                {
                    Vector3 heading = Flat(Target - last);
                    last = Target;
                    FloorShape disc = FloorShape.Disc(Target + Vector3.ClampMagnitude(heading * 5f, 2.5f), HexRadius);
                    Hexed(i, disc);
                    for (float left = 0.35f; left > 0f; left -= Delta) yield return null;
                    StartCoroutine(Burst(i, disc));
                }

                if (Rank < 3) continue;
                for (float left = 1.2f; left > 0f; left -= Delta) yield return null;
                Vector3 from = Flat(transform.position);
                System.Func<float, float> shelter = Shadows(from, HexRingEnd + 1f); // it breaks on pillars, and shows it
                float arc = (360f - HexGap) / HexParts;
                Vector3 toPlayer = Target - from;
                float gap = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg + (Random.value < 0.5f ? 90f : -90f);
                bool struck = false;
                for (float radius = 0.5f; radius < HexRingEnd; radius += HexRingSpeed * Delta)
                {
                    for (int part = 0; part < HexParts; part++)
                    {
                        Vector3 way = Quaternion.Euler(0f, gap + HexGap * 0.5f + arc * (part + 0.5f), 0f) * Vector3.forward;
                        Hexed(blasts + part, FloorShape.Band(from, way, Mathf.Max(0f, radius - HexRingWidth * 0.5f), radius + HexRingWidth * 0.5f, arc * 0.5f, shelter));
                    }
                    if (!struck && Player != null && !Player.IsDead)
                    {
                        Vector3 offset = Flat(Player.transform.position) - from;
                        if (Mathf.Abs(offset.magnitude - radius) <= HexRingWidth * 0.5f
                            && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, gap)) > HexGap * 0.5f
                            && !Physics.Linecast(from + Vector3.up, Player.transform.position + Vector3.up, Walls, QueryTriggerInteraction.Ignore))
                        {
                            struck = true;
                            Harm(HexDamage);
                        }
                    }
                    yield return null;
                }
                for (int part = 0; part < HexParts && blasts + part < _hexMarks.Count; part++) _hexMarks[blasts + part].Hide();
            }
        }

        // Each burst counts down by itself, so that the next can already be marked.
        private IEnumerator Burst(int number, FloorShape disc)
        {
            for (float left = HexWarning; left > 0f; left -= Delta)
            {
                yield return null;
                while (GameManager.Instance != null && !GameManager.Instance.IsInputActive) yield return null;
            }
            _hexMarks[number].Hide();
            if (!Fighting || CurrentState == GuardState.Dead) yield break;
            Impact(disc);
            Strikes(disc, HexDamage, wallsShelter: false);
        }

        private void Hexed(int number, FloorShape shape)
        {
            if (telegraphMaterial == null) return;
            while (_hexMarks.Count <= number) _hexMarks.Add(AttackTelegraph.Create($"{name}_Hex{_hexMarks.Count}", telegraphMaterial));
            if (!_hexMarks[number].IsShown) EndlessEvents.RaiseBossWarning();
            shape.Draw(_hexMarks[number]);
        }

        // Kept through the boss being hit or opened: only the end of the fight clears it.
        private void EndHex()
        {
            StopAllCoroutines();
            _hex = null;
            foreach (AttackTelegraph mark in _hexMarks) if (mark != null) mark.Hide();
        }

        // An opening is counted whatever else is going on, the gaps between strikes included.
        protected override void Update()
        {
            base.Update();
            if (_guardLeft > 0f && (GameManager.Instance == null || GameManager.Instance.IsInputActive)) _guardLeft -= Time.deltaTime;
            if (_dazeWait > 0f && (GameManager.Instance == null || GameManager.Instance.IsInputActive)) _dazeWait -= Time.deltaTime;
            if (_dazeRing && !IsDazed)
            {
                _dazeRing = false;
                if (!IsOpen) ShowGoldRing(false);
            }
            if (_openLeft <= 0f || CurrentState == GuardState.Dead) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            _openLeft -= Time.deltaTime;
            if (_openLeft > 0f) return;
            ShowGoldRing(false);
            OnClosed();
        }

        private void Step()
        {
            if (_steps.Count == 0) _steps.Push(FromTheTop());
            while (_steps.Count > 0)
            {
                IEnumerator top = _steps.Peek();
                if (!top.MoveNext()) _steps.Pop();
                else if (top.Current is IEnumerator inner) _steps.Push(inner);
                else return;
            }
        }

        private IEnumerator FromTheTop()
        {
            yield return Wait(FirstPause);
            yield return Fight();
        }

        /// <summary>Drops what is under way and begins the fight's steps again.</summary>
        protected void Restart()
        {
            _steps.Clear();
            ClearMarks();
            OnCancelled();
        }

        /// <summary>Leaves the boss helpless where it stands, open from any side.</summary>
        protected void Open(float seconds)
        {
            EndHex(); // an opening is a breathing space
            _openLeft = seconds;
            ShowGoldRing(true);
            ClearMarks();
            OnCancelled();
        }

        // ------------------------------------------------------------------------------------ being hit

        /// <summary>False while a chime stun would find nothing to hold, such as a Twin gone in smoke.</summary>
        protected virtual bool CanBeDazed => true;

        // Stuns in general do nothing to a boss. A chime's holds it where it is, mid-move, for a moment.
        public override void Daze(float seconds)
        {
            if (!Fighting || CurrentState == GuardState.Dead || IsOpen || _dazeWait > 0f || !CanBeDazed) return;
            _dazeWait = DazeEvery;
            Dazed(Mathf.Min(seconds, DazeSeconds));
        }

        protected virtual void Dazed(float seconds)
        {
            Hold(seconds);
            CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.35f, 1f), 10, 0.6f);
            if (IsShielded) return; // the ring says it can be struck
            _dazeRing = true;
            ShowGoldRing(true);
        }

        protected override void Survive()
        {
            // Thrown back and begun again at every hit, a boss could be kept from ever finishing an attack.
            if (IsOpen) Steady(StrikeGap);
            else _guardLeft = GuardSeconds * RunModifiers.Active.RecoveryMultiplier;
        }

        protected override void OnStaggered() => Restart();
        protected override void Resume() { }
        public override void Stun(float seconds) { }

        public override void Jolt(int damage, Vector3 from, float seconds)
        {
            if (!IsInvulnerable) Sap(damage, from);
        }

        protected override void CompleteKill()
        {
            EndHex();
            Fighting = false;
            _openLeft = 0f;
            _guardLeft = 0f;
            _dazeRing = false;
            Restart();
            base.CompleteKill();
        }

        protected override void OnResetGuard()
        {
            EndHex();
            Fighting = false;
            _openLeft = 0f;
            _guardLeft = 0f;
            _dazeWait = 0f;
            _dazeRing = false;
            Restart();
            ShowGoldRing(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndHex();
            ClearMarks();
        }

        public override void ShiftOrigin(Vector3 delta)
        {
            base.ShiftOrigin(delta);
            Target += delta;
            EndHex();
            Restart(); // an attack half made is given up rather than moved
        }

        // ------------------------------------------------------------------------------------ tools for the fights

        /// <summary>How far this boss's middle is kept from walls and pillars.</summary>
        protected virtual float BodyRadius => 0.45f;

        private static readonly Collider[] Touching = new Collider[8];

        // Bosses are moved by hand, so nothing else stops a broad one from sinking into what it stands against.
        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!Fighting || CurrentState == GuardState.Dead) return;
            Vector3 middle = transform.position + Vector3.up * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(middle, BodyRadius, Touching, Walls, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Vector3 away = Flat(middle - Touching[i].ClosestPoint(middle));
                float apart = away.magnitude;
                if (apart > 0.001f && apart < BodyRadius) transform.position += away / apart * (BodyRadius - apart);
            }
        }

        protected IEnumerator Wait(float seconds)
        {
            for (float left = seconds; left > 0f; left -= Delta) yield return null;
        }

        protected IEnumerator Turn(Vector3 toward, float degreesPerSecond, float seconds)
        {
            for (float left = seconds; left > 0f; left -= Delta)
            {
                RotateTowardPosition(toward, degreesPerSecond, Delta);
                yield return null;
            }
        }

        /// <summary>
        /// Turns until it faces the player, however far round that is. A turn of a fixed length falls short
        /// of anyone behind, and what follows is aimed at empty floor.
        /// </summary>
        protected IEnumerator Square(float degreesPerSecond, float most = 0.8f)
        {
            for (float time = 0f; time < most; time += Delta)
            {
                if (Vector3.Angle(Flat(transform.forward), Flat(Target - transform.position)) <= 3f) yield break;
                RotateTowardPosition(Target, degreesPerSecond, Delta);
                yield return null;
            }
        }

        /// <summary>
        /// A warning that swings after what it is aimed at for a while, then holds still long enough to be stepped
        /// out of. Afterwards <paramref name="shape"/> gives the shape as it was last drawn.
        /// </summary>
        protected IEnumerator AimLane(System.Func<Vector3> at, System.Func<FloorShape> shape, float follow, float hold, float degreesPerSecond)
        {
            for (float left = follow; left > 0f; left -= Delta)
            {
                RotateTowardPosition(at(), degreesPerSecond, Delta);
                Warn(0, shape());
                yield return null;
            }
            Warn(0, shape());
            yield return Wait(hold);
        }

        /// <summary>Walks toward the player until within reach, or for so long.</summary>
        protected IEnumerator Approach(float reach, float speed, float most)
        {
            float repath = 0f;
            for (float time = 0f; time < most && Apart(Target) > reach; time += Delta)
            {
                Vector3 goal = new Vector3(Target.x, transform.position.y, Target.z);
                Vector3 way = goal - transform.position;
                // Straight at them when nothing is in the way: planning afresh all the time makes it falter.
                if (ClearWay(way.normalized, way.magnitude, BodyRadius, out _) >= way.magnitude - 0.01f)
                {
                    RotateTowardPosition(goal, TurnSpeedDegPerSec, Delta);
                    transform.position = Vector3.MoveTowards(transform.position, goal, speed * Delta);
                    repath = 0f;
                }
                else
                {
                    repath -= Delta;
                    if (repath <= 0f)
                    {
                        repath = 0.4f;
                        PlanPathTo(Target);
                    }
                    if (!FollowPath(speed, true, Delta)) break;
                }
                yield return null;
            }
        }

        protected IEnumerator WalkTo(Vector3 goal, float speed, float most)
        {
            PlanPathTo(goal);
            for (float time = 0f; time < most && FollowPath(speed, true, Delta); time += Delta) yield return null;
        }

        protected float Apart(Vector3 point) => Flat(point - transform.position).magnitude;

        /// <summary>A spot inside the arena that somebody could stand on.</summary>
        protected bool IsFree(Vector3 point)
        {
            Vector3 offset = point - center.position;
            return Mathf.Abs(offset.x) <= CourtHalfX && Mathf.Abs(offset.z) <= CourtHalfZ
                && !Physics.CheckCapsule(point + Vector3.up * 0.5f, point + Vector3.up * 1.4f, 0.45f, Walls, QueryTriggerInteraction.Ignore);
        }

        /// <summary>A free spot somewhere between two distances from a point.</summary>
        protected Vector3 SpotNear(Vector3 point, float nearest, float furthest)
        {
            for (int attempt = 0; attempt < 16; attempt++)
            {
                Vector3 spot = point + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(nearest, furthest);
                if (IsFree(spot)) return spot;
            }
            return Flat(center.position);
        }

        /// <summary>
        /// How far something spreading along the floor from a point gets on each bearing before a wall or pillar
        /// stops it, for a ring to be drawn with their shadows in it.
        /// </summary>
        protected static System.Func<float, float> Shadows(Vector3 from, float reach)
        {
            const int Ways = 180;
            var clear = new float[Ways];
            Vector3 eye = Flat(from) + Vector3.up;
            for (int i = 0; i < Ways; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / Ways, 0f) * Vector3.forward;
                clear[i] = Physics.Raycast(eye, way, out RaycastHit hit, reach, Walls, QueryTriggerInteraction.Ignore) ? hit.distance : reach;
            }
            return degrees => clear[Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) * Ways / 360f) % Ways];
        }

        /// <summary>How far something this wide can go that way before a wall or pillar.</summary>
        protected float ClearWay(Vector3 direction, float most, float radius, out Collider inTheWay)
        {
            inTheWay = null;
            if (!Physics.SphereCast(transform.position + Vector3.up * 0.9f, radius, direction, out RaycastHit hit, most, Walls, QueryTriggerInteraction.Ignore)) return most;
            inTheWay = hit.collider;
            return Mathf.Max(0f, hit.distance - 0.1f);
        }

        /// <summary>Draws a warning; each number is a separate one.</summary>
        protected void Warn(int number, FloorShape shape)
        {
            if (telegraphMaterial == null) return;
            while (_marks.Count <= number) _marks.Add(AttackTelegraph.Create($"{name}_Mark{_marks.Count}", telegraphMaterial));
            if (!_marks[number].IsShown) EndlessEvents.RaiseBossWarning();
            shape.Draw(_marks[number]);
        }

        protected void Unwarn(int number)
        {
            if (number < _marks.Count && _marks[number] != null) _marks[number].Hide();
        }

        /// <summary>A quiet warning, with no sound of its own. Numbered apart from the loud ones.</summary>
        protected void Hint(int number, FloorShape shape, Material material)
        {
            if (material == null) return;
            while (_hints.Count <= number) _hints.Add(AttackTelegraph.Create($"{name}_Hint{_hints.Count}", material));
            shape.Draw(_hints[number]);
        }

        protected void ClearMarks()
        {
            foreach (AttackTelegraph mark in _marks) if (mark != null) mark.Hide();
            foreach (AttackTelegraph hint in _hints) if (hint != null) hint.Hide();
        }

        /// <summary>What is seen as a marked patch is struck.</summary>
        protected void Impact(in FloorShape shape) => FloorImpact.Play(shape, telegraphMaterial);

        /// <summary>Hurts the player if they are in the shape, and no wall or pillar is in between.</summary>
        protected bool Strikes(in FloorShape shape, int damage, bool wallsShelter = true)
        {
            if (Player == null || Player.IsDead || !shape.Covers(Player.transform.position)) return false;
            if (wallsShelter && Physics.Linecast(shape.Origin + Vector3.up, Player.transform.position + Vector3.up, Walls, QueryTriggerInteraction.Ignore)) return false;
            Harm(damage);
            return true;
        }

        /// <summary>Hurts the player in this boss's name.</summary>
        protected void Harm(int damage)
        {
            using (DamageTag.As(Arena != null ? Arena.Title : "A BOSS")) Player.TakeDamage(damage);
        }

        protected void PlayAnimation(string trigger)
        {
            if (CharacterAnimator == null) return;
            foreach (AnimatorControllerParameter parameter in CharacterAnimator.parameters)
            {
                if (parameter.name != trigger) continue;
                CharacterAnimator.SetTrigger(parameter.nameHash);
                return;
            }
        }

        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
