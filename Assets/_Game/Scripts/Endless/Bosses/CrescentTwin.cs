using System.Collections;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// One of a pair. One vanishes and dashes through you, the other throws fans and whirls blades all round; every third dash they cross.
    /// A dash that misses leaves its twin open. The one left alone takes up both, and faster.
    /// </summary>
    public class CrescentTwin : BossGuard
    {
        private const float Vanished = 0.7f;
        private const float DashWarning = 0.55f;
        private const float DashSpeed = 14f;
        private const float DashLength = 7f;
        private const int DashDamage = 16;
        private const float MissOpen = 1f;
        private const int Blades = 5;
        private const float BladeSpread = 14f;
        private const int Whirled = 10;
        private const int SpinDamage = 12;      // the ring at its feet: the blades still in the twin's hands
        private const float SpokeStart = 1.8f;  // the faint lines the blades of a whirl will fly along:
        private const float SpokeEnd = 6f;      // from the edge of the ring at its feet to here,
        private const float SpokeWidth = 0.22f; // this wide

        [SerializeField] private CrescentTwin partner;
        [SerializeField] private bool throws;
        [SerializeField] private Projectile bladePrefab;
        [SerializeField] private WeaponSettings blades;
        [SerializeField] private Material spokeMaterial;

        private bool _gone;
        private float? _cross; // the side to dash from, when the other twin calls for both at once
        private int _dashes;
        private int _throws;

        private int Thrown => Blades + 2 * Mathf.Min(2, Rank);
        private bool Alone => partner == null || partner.CurrentState == GuardState.Dead;
        private float Haste => Alone ? 0.7f : 1f;
        public override bool IsShielded => _gone;
        protected override bool CanBeDazed => !_gone;

        public override void BeginFight(BossArenaController arena)
        {
            _dashes = 0;
            _throws = 0;
            _cross = null;
            base.BeginFight(arena);
            if (bladePrefab != null) Projectile.Prewarm(bladePrefab, (Blades + 4) * 8);
        }

        protected override IEnumerator Fight()
        {
            if (_cross == null && throws) yield return Wait(1.6f);
            while (true)
            {
                if (_cross != null)
                {
                    float side = _cross.Value;
                    _cross = null;
                    yield return Dash(side);
                }
                else if (Alone)
                {
                    yield return Dash(0f);
                    yield return Wait(0.4f);
                    yield return Volley();
                }
                else if (throws)
                {
                    yield return Volley();
                }
                else if (++_dashes % 3 == 0 && !partner.IsOpen && !partner.IsStaggered)
                {
                    partner.Cross(90f);
                    yield return Wait(0.6f); // as long as the other takes to begin again
                    yield return Dash(0f);
                }
                else
                {
                    yield return Dash(0f);
                }
                yield return Wait(1.5f * Haste);
            }
        }

        private void Cross(float side)
        {
            Restart();
            _cross = side;
        }

        // Gone in smoke, back somewhere behind the player, and straight through where they stand.
        private IEnumerator Dash(float side)
        {
            Color smoke = new Color(0.55f, 0.5f, 0.85f, 1f);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, smoke, 10, 0.6f);
            Show(false);
            yield return Wait(Vanished * Haste);

            Vector3 behind = Player != null ? -Flat(Player.transform.forward) : Vector3.back;
            Vector3 spot = Flat(transform.position);
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                Vector3 at = Target + Quaternion.Euler(0f, side + turn, 0f) * behind * 3.8f;
                if (!IsFree(at)) continue;
                spot = at;
                break;
            }
            transform.position = new Vector3(spot.x, transform.position.y, spot.z);
            Vector3 way = Flat(Target - spot);
            way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(way);
            Show(true);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, smoke, 10, 0.6f);

            float length = ClearWay(way, DashLength, 0.35f, out _);
            Warn(0, FloorShape.Lane(transform.position, way, length + 0.5f, 1.1f));
            yield return Wait(DashWarning);

            PlayAnimation("Strike");
            bool struck = false;
            for (float left = length; left > 0.01f;)
            {
                float step = Mathf.Min(left, DashSpeed * Delta);
                transform.position += way * step;
                left -= step;
                if (!struck && Player != null && Apart(Player.transform.position) <= 0.9f)
                {
                    struck = true;
                    Harm(DashDamage);
                    CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, new Color(1f, 0.3f, 0.45f, 1f), 1.3f);
                }
                yield return null;
            }
            ClearMarks();

            if (!struck)
            {
                Open(MissOpen);
                yield return null;
                yield break;
            }
            yield return Wait(0.6f);
        }

        private IEnumerator Volley() => ++_throws % 3 == 0 ? Whirl() : Fan();

        // Blades all round, then again through the gaps. Each ring shows faintly where it will go.
        private IEnumerator Whirl()
        {
            int count = Whirled + 2 * Mathf.Min(2, Rank);
            float step = 360f / count;
            float start = Random.Range(0f, step);
            var ways = new Vector3[count];
            var reach = new float[count];
            for (int round = 0; round < (SecondHalf ? 3 : 2); round++)
            {
                for (int i = 0; i < count; i++)
                {
                    ways[i] = Quaternion.Euler(0f, start + (i + round * 0.5f) * step, 0f) * Vector3.forward;
                    reach[i] = Physics.Raycast(transform.position + Vector3.up, ways[i], out RaycastHit hit, SpokeEnd, Walls, QueryTriggerInteraction.Ignore) ? hit.distance : SpokeEnd;
                }
                Warn(0, FloorShape.Disc(transform.position, SpokeStart));
                float wait = (round == 0 ? 0.7f : 0.5f) * Haste;
                for (float left = wait; left > 0f; left -= Delta)
                {
                    float grown = Mathf.Clamp01((wait - left) / (wait * 0.6f));
                    for (int i = 0; i < count; i++)
                    {
                        float length = (reach[i] - SpokeStart) * grown;
                        if (length > 0f) Hint(i, FloorShape.Lane(transform.position + ways[i] * SpokeStart, ways[i], length, SpokeWidth), spokeMaterial);
                    }
                    yield return null;
                }
                ClearMarks();
                PlayAnimation("Fire");
                for (int i = 0; i < count; i++) Projectile.Spawn(bladePrefab, transform.position + ways[i] * 0.75f + Vector3.up, ways[i], blades);
                // Whoever is inside the ring as they leave is cut.
                FloorShape spin = FloorShape.Disc(transform.position, SpokeStart);
                Impact(spin);
                for (int i = 0; i < 4; i++) CharacterVfxHelper.SpawnSlashArc(transform.position, Quaternion.Euler(0f, i * 90f + start, 0f), new Color(1f, 0.55f, 0.75f, 1f), SpokeStart);
                Strikes(spin, SpinDamage);
            }
        }

        private IEnumerator Fan()
        {
            yield return WalkTo(SpotNear(Target, 4.5f, 6.5f), 3.4f, 1.4f);
            int count = Thrown;
            // Deep in Nightmare a second fan follows, aimed afresh and set between the gaps of the first.
            for (int fan = 0; fan < (Rank >= 2 ? 2 : 1); fan++)
            {
                yield return Turn(Target, 360f, 0.25f);
                Vector3 aim = Quaternion.Euler(0f, fan * BladeSpread * 0.5f, 0f) * transform.forward;
                Warn(0, FloorShape.Wedge(transform.position, aim, 6f, BladeSpread * (count - 1) * 0.5f));
                yield return Wait((fan == 0 ? 0.6f : 0.4f) * Haste);
                ClearMarks();
                PlayAnimation("Fire");
                Vector3 from = transform.position + aim * 0.75f + Vector3.up;
                for (int i = 0; i < count; i++)
                {
                    Projectile.Spawn(bladePrefab, from, Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * BladeSpread, 0f) * aim, blades);
                }
            }
        }

        private void Show(bool show)
        {
            _gone = !show;
            if (VisualRoot != null) VisualRoot.SetActive(show);
        }

        protected override void OnCancelled()
        {
            if (_gone) Show(true);
        }

        protected override void CompleteKill()
        {
            base.CompleteKill();
            if (VisualRoot != null) VisualRoot.SetActive(true);
        }
    }
}
