using System.Collections.Generic;
using System.Text;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// What the player carries through a run: a weapon and the cards picked along the way. It works out what a
    /// strike does, passes on what happens to the cards that care, and gives them the tools they act with.
    /// </summary>
    public class Loadout : MonoBehaviour, IResettable, IBlade
    {
        public const float JoltSeconds = 0.5f;
        public const float BoltRadius = 1.6f;

        private const float FeverSpeed = 0.15f;
        private const float StatusInterval = 0.1f;
        private const int SmokeClouds = 3;

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private ShadowStormController storm;
        [SerializeField] private Lightning lightning;
        [SerializeField] private Material smokeFloorMaterial;
        [SerializeField] private Material poisonMaterial;
        [SerializeField] private Material spikeMaterial;
        [SerializeField] private Material afterimageMaterial;
        [SerializeField] private Material crowMaterial;

        private readonly List<Card> _cards = new List<Card>();
        private readonly List<SmokeCloud> _smoke = new List<SmokeCloud>();
        private int _nextSmoke;
        private readonly List<FloorPatch> _patches = new List<FloorPatch>();
        private Afterimage _afterimage;
        private Transform _crow;
        private GuardBase _marked;
        private int _walls;
        private bool _unseen;
        private float _statusTimer;
        private int _shownStatus;

        public Weapon Weapon { get; private set; } = Weapon.All[0];
        public IReadOnlyList<Card> Cards => _cards;
        public PlayerController Player => player;
        public PlayerDash Dash { get; private set; }
        public GhostLook Ghost { get; private set; }
        public ShadowStormController Storm => storm;
        public Lightning Lightning => lightning;

        /// <summary>The player's level; each one sharpens every strike a little.</summary>
        public int Level { get; private set; } = 1;
        /// <summary>The zone the player is in.</summary>
        public int Zone { get; private set; } = 1;
        /// <summary>A kill streak is under way.</summary>
        public bool Fevered { get; set; }

        private void Awake()
        {
            Dash = player.GetComponent<PlayerDash>();
            Ghost = player.GetComponent<GhostLook>();
            _walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            for (int i = 0; i < SmokeClouds; i++) _smoke.Add(SmokeCloud.Create(transform, smokeFloorMaterial));
        }

        private void OnEnable()
        {
            GameEvents.OnGuardDefeated += HandleGuardDefeated;
            EndlessEvents.OnRoomEntered += HandleRoomEntered;
            storm.BoltLanded += HandleStormBolt;
            Dash.Ended += HandleDashEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardDefeated -= HandleGuardDefeated;
            EndlessEvents.OnRoomEntered -= HandleRoomEntered;
            storm.BoltLanded -= HandleStormBolt;
            Dash.Ended -= HandleDashEnded;
        }

        public void ResetState()
        {
            foreach (Card card in _cards) card.Drop();
            _cards.Clear();
            foreach (SmokeCloud cloud in _smoke) cloud.Clear();
            foreach (FloorPatch patch in _patches) patch.Clear();
            if (_afterimage != null) _afterimage.Clear();
            Mark(null);
            Level = 1;
            Zone = 1;
            Fevered = false;
            _shownStatus = 0;
            EndlessEvents.RaiseStatusesChanged(string.Empty);
            RunModifiers.Active.Blade = this;
            Equip(Weapon.All[0]);
        }

        public void Equip(Weapon weapon)
        {
            Weapon = weapon;
            weapon.ShowIn(player.Visual);
            Recompute();
        }

        public void SetLevel(int level)
        {
            Level = level;
            Recompute();
        }

        public void Store(RunSave save)
        {
            save.weapon = Weapon.Name;
            save.cards = new string[_cards.Count];
            save.ranks = new int[_cards.Count];
            save.kept = new int[_cards.Count];
            for (int i = 0; i < _cards.Count; i++)
            {
                save.cards[i] = _cards[i].Info.Name;
                save.ranks[i] = _cards[i].Rank;
                save.kept[i] = _cards[i].Kept;
            }
        }

        /// <summary>Puts a saved hand back. What a card gave only once, such as health, is already in the save.</summary>
        public void Restore(RunSave save)
        {
            Level = save.level;
            Zone = save.zone;
            Equip(System.Array.Find(Weapon.All, w => w.Name == save.weapon) ?? Weapon.All[0]);
            for (int i = 0; i < save.cards.Length; i++)
            {
                CardInfo info = CardCatalog.Find(save.cards[i]);
                if (info == null) continue;
                Card card = info.Make(this);
                card.Rank = Mathf.Clamp(save.ranks[i], 1, info.Ranks);
                _cards.Add(card);
                card.Resume(save.kept[i]);
            }
            Recompute();
        }

        /// <summary>Takes a card, or adds a rank to it.</summary>
        public void Add(CardInfo info)
        {
            Card card = _cards.Find(c => c.Info == info);
            if (card == null)
            {
                // Only one super fits, and one way to dash; the old one can be offered again.
                if (info.School == CardSchool.Super || info.School == CardSchool.Dash) _cards.RemoveAll(c => c.Info.School == info.School);
                _cards.Add(card = info.Make(this));
            }
            card.Rank++;
            CardLog.Take(info);
            Recompute();
            card.Gained();
        }

        public int RankOf(CardInfo info)
        {
            foreach (Card card in _cards) if (card.Info == info) return card.Rank;
            return 0;
        }

        public bool Holds(string name) => _cards.Exists(c => c.Info.Name == name);

        /// <summary>The card of a kind, or null.</summary>
        public T Find<T>() where T : Card
        {
            foreach (Card card in _cards) if (card is T found) return found;
            return null;
        }

        /// <summary>Different cards held from a school, its mastery and fusions aside.</summary>
        public int CardsIn(CardSchool school)
        {
            int count = 0;
            foreach (Card card in _cards)
            {
                if (card.Info.School == school && card.Info.Rarity != CardRarity.Mastery && card.Info.Rarity != CardRarity.Fusion) count++;
            }
            return count;
        }

        // Everything that holds at all times, added up from nothing so that no change can leave a trace.
        private void Recompute()
        {
            RunModifiers mods = RunModifiers.Active;
            mods.ResetGrowth();
            Weapon.Apply(mods);
            mods.StrikeBonus = config.strikePerLevel * (Level - 1);
            foreach (Card card in _cards) card.Apply(mods);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            float speed = Fevered ? FeverSpeed : 0f, strike = 0f;
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Tick(Time.deltaTime);
                _cards[i].Live(ref speed, ref strike);
            }
            RunModifiers.Active.LiveSpeed = speed;
            RunModifiers.Active.LiveStrike = strike;

            _statusTimer -= Time.deltaTime;
            if (_statusTimer > 0f) return;
            _statusTimer = StatusInterval;
            ShowStatuses();
        }

        private void ShowStatuses()
        {
            int key = 0;
            foreach (Card card in _cards) key = key * 31 + card.StatusKey;
            if (key == _shownStatus) return;
            _shownStatus = key;

            var lines = new StringBuilder();
            foreach (Card card in _cards)
            {
                if (card.StatusKey == 0) continue;
                lines.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(CardCatalog.ColourOf(card.Info.School))).Append('>')
                    .Append(card.Status).Append("</color>\n");
            }
            EndlessEvents.RaiseStatusesChanged(lines.ToString());
        }

        // ------------------------------------------------------------------------------------ the strike

        public bool OpensAnySide(GuardBase guard)
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].OpensAnySide(guard)) return true;
            return false;
        }

        public int Swing(GuardBase guard, ref bool ambush)
        {
            _unseen = !GuardBase.AnyoneAware;
            var blow = new Blow { Guard = guard, Ambush = ambush, Power = 1f };
            for (int i = 0; i < _cards.Count; i++) _cards[i].Swinging(ref blow);
            ambush = blow.Ambush;
            return RunModifiers.Active.StrikeDamage(blow.Power, blow.Ambush);
        }

        public void Land(GuardBase guard, int damage, bool ambush)
        {
            if (Weapon.Arc > 0f) SweepArc(guard);
            var blow = new Blow { Guard = guard, Ambush = ambush, Power = 1f, Damage = damage };
            for (int i = 0; i < _cards.Count; i++) _cards[i].Landed(in blow);
        }

        public bool Deflect()
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Deflects()) return true;
            return false;
        }

        public int Soak(int damage)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].Struck();
            for (int i = 0; i < _cards.Count && damage > 0; i++) damage = _cards[i].Soak(damage);
            return damage;
        }

        public bool Rescue()
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Rescues()) return true;
            return false;
        }

        public void Chimed(Vector3 point, float radius)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].Chimed(point, radius);
        }

        // Everyone else in front takes the same swing.
        private void SweepArc(GuardBase struck)
        {
            Vector3 here = player.transform.position;
            CharacterVfxHelper.SpawnSlashArc(here, player.transform.rotation, new Color(0.1f, 1f, 0.86f, 1f), Weapon.Arc, CharacterVfxHelper.PlayerBlade);
            foreach (GuardBase guard in Near(here, Weapon.Arc, struck))
            {
                using var tag = DamageTag.As("SWEEP");
                if (Vector3.Dot(player.transform.forward, (guard.transform.position - here).normalized) < -0.2f) continue;
                bool ambush = guard.IsUnaware;
                guard.HitAtOnce(RunModifiers.Active.StrikeDamage(1f, ambush), ambush, _unseen, here);
            }
        }

        // ------------------------------------------------------------------------------------ what happens

        private void HandleGuardDefeated(GuardBase guard, bool ambush)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].Killed(guard, ambush);
        }

        private void HandleRoomEntered(int room)
        {
            Zone = config.ZoneOf(room);
            for (int i = 0; i < _cards.Count; i++) _cards[i].RoomEntered();
        }

        private void HandleStormBolt(Vector3 at)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].StormBolt(at);
        }

        private void HandleDashEnded(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            if (passed.Count > 0) Dash.Shorten(Weapon.DashShare);
            for (int i = 0; i < _cards.Count; i++) _cards[i].Dashed(from, to, passed);
        }

        // ------------------------------------------------------------------------------------ tools for the cards

        /// <summary>Living guards within reach of a spot with nothing solid between, nearest first.</summary>
        public List<GuardBase> Near(Vector3 at, float reach, GuardBase except = null)
        {
            var found = new List<GuardBase>();
            Vector3 chest = Vector3.up * 1.1f;
            foreach (GuardBase guard in GuardBase.All)
            {
                if (guard == except || guard.IsKilledOrDying || guard.IsInvulnerable) continue;
                if (Flat(guard.transform.position - at).sqrMagnitude > reach * reach) continue;
                if (Physics.Linecast(at + chest, guard.transform.position + chest, _walls, QueryTriggerInteraction.Ignore)) continue;
                found.Add(guard);
            }
            found.Sort((a, b) => Flat(a.transform.position - at).sqrMagnitude.CompareTo(Flat(b.transform.position - at).sqrMagnitude));
            return found;
        }

        /// <summary>A full strike with no wind-up.</summary>
        public void StrikeNow(GuardBase guard)
        {
            bool ambush = guard.IsUnaware;
            int damage = Swing(guard, ref ambush);
            player.PlayKillStrike(guard.transform.position);
            guard.HitAtOnce(damage, ambush, _unseen, player.transform.position);
            Land(guard, damage, ambush);
        }

        /// <summary>The player's own lightning: it strikes a spot at once and harms guards only.</summary>
        public void Bolt(Vector3 at, float share) => storm.PlayerBolt(at, BoltRadius, spot => Blast(spot, BoltRadius, share));

        /// <summary>Hurts every guard round a spot for a share of a strike.</summary>
        public void Blast(Vector3 at, float radius, float share)
        {
            int damage = RunModifiers.Active.StrikeDamage(share, false);
            using var tag = DamageTag.As("LIGHTNING");
            foreach (GuardBase guard in Near(at, radius)) guard.Jolt(damage, player.transform.position, JoltSeconds);
        }

        public void Smoke(Vector3 at, float seconds)
        {
            _smoke[_nextSmoke].Spread(at, seconds);
            _nextSmoke = (_nextSmoke + 1) % _smoke.Count;
        }

        /// <summary>Leaves something on the floor that works on each guard who comes into it.</summary>
        public void Patch(Vector3 at, float radius, float seconds, bool spikes, System.Action<GuardBase> effect)
        {
            FloorPatch patch = _patches.Find(p => p.IsFree);
            if (patch == null) _patches.Add(patch = FloorPatch.Create(transform, poisonMaterial, spikeMaterial));
            patch.Lay(at, radius, seconds, spikes, effect);
        }

        public void Decoy(Vector3 at, float seconds)
        {
            if (_afterimage == null) _afterimage = Afterimage.Create(this, afterimageMaterial);
            _afterimage.Appear(at, seconds);
        }

        /// <summary>Puts the crow over a guard, or away with null.</summary>
        public void Mark(GuardBase guard)
        {
            _marked = guard;
            if (guard == null)
            {
                if (_crow != null) _crow.gameObject.SetActive(false);
                return;
            }
            if (_crow == null)
            {
                GameObject crow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(crow.GetComponent<Collider>());
                crow.name = "Crow";
                crow.transform.SetParent(transform, false);
                crow.transform.localScale = new Vector3(0.4f, 0.12f, 0.2f);
                crow.GetComponent<MeshRenderer>().sharedMaterial = crowMaterial;
                _crow = crow.transform;
            }
            _crow.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_marked == null || _crow == null) return;
            _crow.SetPositionAndRotation(_marked.transform.position + Vector3.up * (3.3f + 0.12f * Mathf.Sin(Time.time * 5f)),
                Quaternion.Euler(0f, Time.time * 140f, 25f));
        }

        /// <summary>Open floor at a guard's back that the player could step to without crossing a wall.</summary>
        public bool TryFindSpotBehind(GuardBase guard, out Vector3 spot)
        {
            Vector3 back = Flat(-guard.transform.forward).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            foreach (float shift in new[] { 0f, 0.6f, -0.6f })
            {
                spot = guard.transform.position + back * 0.9f + side * shift;
                if (!Physics.CheckCapsule(spot + Vector3.up * 0.45f, spot + Vector3.up * 1.4f, 0.36f, _walls, QueryTriggerInteraction.Ignore)
                    && !Physics.Linecast(guard.transform.position + Vector3.up, spot + Vector3.up, _walls, QueryTriggerInteraction.Ignore)) return true;
            }
            spot = Vector3.zero;
            return false;
        }

        public void ShiftOrigin(Vector3 delta)
        {
            foreach (SmokeCloud cloud in _smoke) cloud.transform.position += delta;
            foreach (FloorPatch patch in _patches) patch.ShiftOrigin(delta);
            if (_afterimage != null) _afterimage.ShiftOrigin(delta);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
