using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Experience and levels, and the choices they pay for: a weapon at the start, then cards whenever a level
    /// is gained or a boss falls.
    /// </summary>
    public class EndlessProgressionController : MonoBehaviour, IResettable
    {
        // The schools' icons come first.
        private static readonly int FirstWeaponIcon = System.Enum.GetValues(typeof(CardSchool)).Length;

        private enum Question { None, Weapon, Cards }

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private XpOrbs orbs;
        [SerializeField] private Loadout loadout;

        private CombatFeedback _feedback;

        private const float CalmSeconds = 0.6f; // how long nobody must be after the player before cards open

        private readonly Queue<HandKind> _pending = new Queue<HandKind>();
        private CardDeck _deck;
        private List<CardInfo> _hand;
        private HandKind _handKind;
        private CardSchool? _handSchool;
        private Question _open;
        private bool _weaponDue;
        private int _rerolls;
        private int _zone;
        private bool _rareNext;
        private CardSchool? _schoolNext;

        private float _streakTimer;
        private float _feverTimer;
        private float _calmTimer;

        // How the current room is going, for the stamps it pays on the way out.
        private int _room;
        private EndlessChunkDefinition _roomKind;
        private float _roomClock;
        private bool _wasSeen;
        private bool _wasHurt;
        private int _lastHealth;

        public int RunLevel { get; private set; } = 1;
        public int CurrentXP { get; private set; }
        public int XPToNextLevel { get; private set; }
        public int TotalKills { get; private set; }
        public int BossesDefeated { get; private set; }
        public int StreakCount { get; private set; }

        private void Awake()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
            }
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
            if (orbs == null) orbs = FindAnyObjectByType<XpOrbs>();
            if (loadout == null) loadout = FindAnyObjectByType<Loadout>();
            _feedback = FindAnyObjectByType<CombatFeedback>();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardDefeated += HandleGuardDefeated;
            GameEvents.OnPlayerSpotted += HandleSpotted;
            GameEvents.OnPlayerHPChanged += HandleHealth;
            EndlessEvents.OnRoomEntered += HandleRoomEntered;
            EndlessEvents.OnBossBeaten += HandleBossBeaten;
            if (orbs != null) orbs.Collected += GrantXP;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardDefeated -= HandleGuardDefeated;
            GameEvents.OnPlayerSpotted -= HandleSpotted;
            GameEvents.OnPlayerHPChanged -= HandleHealth;
            EndlessEvents.OnRoomEntered -= HandleRoomEntered;
            EndlessEvents.OnBossBeaten -= HandleBossBeaten;
            if (orbs != null) orbs.Collected -= GrantXP;
        }

        private void Update()
        {
            if (config == null)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            if (_weaponDue)
            {
                AskForWeapon();
                return;
            }

            _roomClock += Time.deltaTime;

            if (_streakTimer > 0f)
            {
                _streakTimer -= Time.deltaTime;
                if (_streakTimer <= 0f)
                {
                    StreakCount = 0;
                    EndlessEvents.RaiseStreakChanged(0, 1f);
                }
            }

            if (_feverTimer > 0f)
            {
                _feverTimer -= Time.deltaTime;
                if (_feverTimer <= 0f) loadout.Fevered = false;
            }

            // Cards wait for a quiet moment, so they never cut into a fight.
            bool hunted = GuardBase.AnyoneAware || TurretHazard.AnyTracking || (player != null && player.IsDead);
            _calmTimer = hunted ? 0f : _calmTimer + Time.deltaTime;
            if (!IsDraftOpen && _pending.Count > 0 && _calmTimer >= CalmSeconds) DealNext();
        }

        public void ResetState()
        {
            // A run set up by its number for testing deals the same cards each time too.
            _deck = new CardDeck(new System.Random(streamer != null && streamer.Seed.HasValue ? streamer.Seed.Value : Random.Range(0, int.MaxValue)));
            _pending.Clear();
            _open = Question.None;
            _weaponDue = true;
            _calmTimer = 0f;
            _rareNext = false;
            _schoolNext = null;
            _rerolls = config.rerollsPerZone;
            _zone = 1;
            EnterRoom(0);

            RunLevel = 1;
            CurrentXP = 0;
            XPToNextLevel = config != null ? config.XpToLevelUp(RunLevel) : 60;
            TotalKills = 0;
            BossesDefeated = 0;
            StreakCount = 0;
            _streakTimer = 0f;
            _feverTimer = 0f;

            EndlessEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, RunLevel);
            EndlessEvents.RaiseStreakChanged(0, 1f);
        }

        /// <summary>False until the run has begun in earnest.</summary>
        public bool HasChosenWeapon => !_weaponDue && _open != Question.Weapon;

        public void Store(RunSave save)
        {
            save.level = RunLevel;
            save.xp = CurrentXP;
            save.kills = TotalKills;
            save.bosses = BossesDefeated;
            save.rerolls = _rerolls;
            save.rareNext = _rareNext || (_open == Question.Cards && _handKind == HandKind.Rare);
            save.schoolNext = _open == Question.Cards && _handSchool != null ? (int)_handSchool.Value : _schoolNext != null ? (int)_schoolNext.Value : -1;

            // A hand on the table has not been answered, so it is owed still.
            var owed = new List<int>();
            if (_open == Question.Cards) owed.Add((int)(_handKind == HandKind.Rare ? HandKind.Level : _handKind));
            foreach (HandKind kind in _pending) owed.Add((int)kind);
            save.pending = owed.ToArray();
        }

        /// <summary>Takes up a run that was put by. Call after ResetState and before its rooms are laid.</summary>
        public void Restore(RunSave save)
        {
            _weaponDue = false;
            _zone = save.zone;
            _room = save.room;
            RunLevel = save.level;
            CurrentXP = save.xp;
            XPToNextLevel = config.XpToLevelUp(RunLevel);
            TotalKills = save.kills;
            BossesDefeated = save.bosses;
            _rerolls = save.rerolls;
            _rareNext = save.rareNext;
            _schoolNext = save.schoolNext >= 0 ? (CardSchool?)save.schoolNext : null;
            foreach (int kind in save.pending) _pending.Enqueue((HandKind)kind);
            EndlessEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, RunLevel);
        }

        public void GrantXP(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentXP += amount;
            bool levelled = false;
            while (CurrentXP >= XPToNextLevel)
            {
                CurrentXP -= XPToNextLevel;
                RunLevel++;
                XPToNextLevel = config.XpToLevelUp(RunLevel);
                _pending.Enqueue(HandKind.Level);
                levelled = true;

                // Every level makes the player a little stronger, whatever card follows.
                if (player != null && !player.IsDead)
                {
                    player.ApplyMaxHPDelta(config.healthPerLevel, healDelta: false);
                    player.Heal(config.healPerLevel);
                }
            }

            EndlessEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, RunLevel);
            if (!levelled) return;
            loadout.SetLevel(RunLevel);
            EndlessEvents.RaiseLevelUp(RunLevel);
        }

        // ------------------------------------------------------------------------------------ choices

        /// <summary>True while the player is choosing.</summary>
        public bool IsDraftOpen => _open != Question.None;

        private void AskForWeapon()
        {
            _weaponDue = false;
            _open = Question.Weapon;
            var draft = new Draft
            {
                Title = "CHOOSE A BLADE",
                Records = true
            };
            for (int i = 0; i < Weapon.All.Length; i++)
            {
                Weapon weapon = Weapon.All[i];
                draft.Choices.Add(new Draft.Choice
                {
                    Name = weapon.Name, Tag = weapon.Feel, Text = weapon.Text, Icon = FirstWeaponIcon + i,
                    Colour = new Color(0.95f, 0.79f, 0.30f, 1f), TagColour = CardCatalog.ColourOf(CardRarity.Common)
                });
            }
            EndlessEvents.RaiseDraftOpened(draft);
        }

        /// <summary>The player's answer to whatever was asked last.</summary>
        public void Answer(int choice)
        {
            if (_open == Question.Weapon)
            {
                loadout.Equip(Weapon.All[Mathf.Clamp(choice, 0, Weapon.All.Length - 1)]);
            }
            else if (_open == Question.Cards)
            {
                if (choice == Draft.Rerolled && _rerolls > 0 && _handKind != HandKind.Relic)
                {
                    _rerolls--;
                    Deal(_hand);
                    return;
                }
                if (choice >= 0 && choice < _hand.Count) loadout.Add(_hand[choice]);
                else player.Heal(config.healPerSkip);
            }
            _open = Question.None;
            DealNext();
        }

        // Opens the next hand that is owed, if any.
        private void DealNext()
        {
            while (_pending.Count > 0 && !player.IsDead)
            {
                _handKind = _pending.Dequeue();
                _handSchool = null;
                if (_handKind == HandKind.Level)
                {
                    // What a door promised is kept for the next ordinary hand.
                    if (_schoolNext != null) _handSchool = _schoolNext;
                    else if (_rareNext) _handKind = HandKind.Rare;
                    if (_schoolNext != null) _schoolNext = null;
                    else _rareNext = false;
                }
                if (Deal(null)) return;
                player.Heal(config.healPerLevel); // every card is at its highest rank, so the level pays in health
            }
        }

        private bool Deal(List<CardInfo> instead)
        {
            if (_handKind == HandKind.Relic)
            {
                _hand = _deck.Relics(loadout);
                if (_hand.Count == 0) _handKind = HandKind.Boss; // every relic is held: rare cards instead
            }
            if (_handKind != HandKind.Relic) _hand = _deck.Deal(loadout, _handKind, _handSchool, _zone, instead);
            if (_hand.Count == 0) return false;
            CardLog.Offer(_hand);

            _open = Question.Cards;
            var draft = new Draft
            {
                Title = _handSchool != null ? CardCatalog.NameOf(_handSchool.Value) : _handKind == HandKind.Relic ? "RELIC"
                    : _handKind == HandKind.Boss ? "SPOILS" : "LEVEL UP",
                Note = DescribeBuild(),
                Reroll = _rerolls > 0 && _handKind != HandKind.Relic ? $"REROLL ({_rerolls})" : null,
                Skip = $"SKIP: +{config.healPerSkip} HP"
            };
            foreach (CardInfo card in _hand)
            {
                int rank = loadout.RankOf(card) + 1;
                draft.Choices.Add(new Draft.Choice
                {
                    Name = card.Name, Text = card.Text(rank),
                    Tag = card.Rarity == CardRarity.Common || card.Rarity == CardRarity.Relic ? string.Empty : card.Rarity.ToString().ToUpperInvariant(),
                    Colour = CardCatalog.ColourOf(card.School), TagColour = CardCatalog.ColourOf(card.Rarity), Icon = (int)card.School,
                    Rank = card.Ranks > 1 ? rank : 0, Ranks = card.Ranks, Shines = card.Rarity >= CardRarity.Epic
                });
            }
            EndlessEvents.RaiseDraftOpened(draft);
            return true;
        }

        // How far each school is from its mastery.
        private string DescribeBuild()
        {
            var text = new System.Text.StringBuilder();
            foreach (CardSchool school in CardCatalog.Masters)
            {
                int held = loadout.CardsIn(school);
                if (held == 0) continue;
                bool mastered = false;
                foreach (Card card in loadout.Cards) mastered |= card.Info.School == school && card.Info.Rarity == CardRarity.Mastery;
                if (text.Length > 0) text.Append("    ");
                text.Append($"<color=#{ColorUtility.ToHtmlStringRGB(CardCatalog.ColourOf(school))}>{CardCatalog.NameOf(school)} ")
                    .Append(mastered ? "MASTERED" : $"{Mathf.Min(held, CardDeck.CardsForMastery)}/{CardDeck.CardsForMastery}").Append("</color>");
            }
            return text.ToString();
        }

        /// <summary>A way of dashing the player does not have.</summary>
        public CardInfo DashToOffer()
        {
            var left = new List<CardInfo>();
            foreach (CardInfo form in CardCatalog.DashForms) if (loadout.RankOf(form) == 0) left.Add(form);
            return left.Count > 0 ? left[Random.Range(0, left.Count)] : null;
        }

        public void TakeDash(CardInfo form)
        {
            loadout.Add(form);
            EndlessEvents.RaiseStatusBanner($"{form.Name}: {Plain(form.Text(1))}");
        }

        private static string Plain(string text) => System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty);

        /// <summary>A card the player holds that can still grow, or null.</summary>
        public CardInfo CardToSharpen()
        {
            var growing = new List<CardInfo>();
            foreach (Card card in loadout.Cards) if (card.Rank < card.Info.Ranks) growing.Add(card.Info);
            return growing.Count > 0 ? growing[Random.Range(0, growing.Count)] : null;
        }

        /// <summary>
        /// Raises a card by a rank and answers which. The player may have raised it to the top in the meantime, in
        /// which case another grows instead; null if none can.
        /// </summary>
        public CardInfo Sharpen(CardInfo card)
        {
            if (loadout.RankOf(card) >= card.Ranks) card = CardToSharpen();
            if (card != null) loadout.Add(card);
            return card;
        }

        /// <summary>The next ordinary hand will come from one school.</summary>
        public void PromiseSchool(CardSchool school)
        {
            _schoolNext = school;
            EndlessEvents.RaiseStatusBanner($"NEXT: THREE {CardCatalog.NameOf(school)} CARDS");
        }

        /// <summary>Pays out what a door or a shrine promised.</summary>
        public void Give(RewardType reward, Vector3 from)
        {
            switch (reward)
            {
                case RewardType.Heal:
                    if (player != null) player.Heal(Mathf.RoundToInt(player.MaxHP * config.rewardHeal));
                    GameEvents.RaisePlayerHealed();
                    break;
                case RewardType.Experience:
                    int worth = Mathf.RoundToInt(XPToNextLevel * config.rewardExperience);
                    if (orbs != null) orbs.Burst(from, worth, 12);
                    else GrantXP(worth);
                    break;
                case RewardType.RareCard:
                    _rareNext = true;
                    EndlessEvents.RaiseStatusBanner("YOUR NEXT CARDS WILL BE RARE");
                    break;
                case RewardType.Focus:
                    PlayerAbilities abilities = player != null ? player.GetComponent<PlayerAbilities>() : null;
                    if (abilities == null) break;
                    abilities.FillMeter();
                    abilities.AddCharge();
                    break;
            }
        }

        private void HandleSpotted() => _wasSeen = true;

        // Any loss counts against "untouched", poison included.
        private void HandleHealth(int current, int max)
        {
            _wasHurt |= current < _lastHealth;
            _lastHealth = current;
        }

        // Reaching the next room pays for the last one.
        private void HandleRoomEntered(int room)
        {
            if (config == null) return;
            if (room > _room) PayForRoom();
            EnterRoom(room);
            int zone = config.ZoneOf(room);
            if (zone <= _zone) return;
            _zone = zone;
            _rerolls = Mathf.Min(config.mostRerolls, _rerolls + config.rerollsPerZone);
        }

        private void EnterRoom(int room)
        {
            _room = room;
            _roomKind = streamer != null && streamer.CurrentRoom != null ? streamer.CurrentRoom.Definition : null;
            _roomClock = 0f;
            _wasSeen = false;
            _wasHurt = false;
        }

        // Three stamps for a room well played. Shrines and arenas are not that kind of room.
        private void PayForRoom()
        {
            string stamps = string.Empty;
            float share = 1f;
            if (_roomKind != null && _roomKind.kind != RoomKind.Shrine && _roomKind.kind != RoomKind.Boss)
            {
                if (!_wasSeen) Stamp("UNSEEN");
                if (_roomClock <= _roomKind.bestSeconds * config.swiftSlack) Stamp("SWIFT");
                if (!_wasHurt) Stamp("UNTOUCHED");
            }

            int worth = Mathf.RoundToInt(config.xpPerRoom * share * config.XpWorth(_room));
            if (orbs != null && player != null) orbs.Burst(player.transform.position, worth, 5);
            else GrantXP(worth);
            if (stamps.Length > 0 && _feedback != null && player != null)
            {
                _feedback.Say(player.transform.position, $"{stamps}+{worth} XP", new Color(0.75f, 0.68f, 1f, 1f), 1.7f);
            }

            void Stamp(string named)
            {
                share += config.xpPerStamp;
                stamps += named + "\n";
            }
        }

        // Counted once a fight, so that a pair of bosses is still one.
        private void HandleBossBeaten()
        {
            BossesDefeated++;
            _pending.Enqueue(HandKind.Relic);
        }

        private void HandleGuardDefeated(GuardBase guard, bool ambush)
        {
            if (config == null)
            {
                return;
            }

            bool isBoss = guard.IsBoss;
            TotalKills++;
            StreakCount++;
            _streakTimer = config.streakWindowSeconds;

            bool feverTriggered = false;
            if (StreakCount >= config.feverStreakThreshold && _feverTimer <= 0f)
            {
                _feverTimer = config.feverDurationSeconds;
                feverTriggered = true;
                loadout.Fevered = true;
                EndlessEvents.RaiseStatusBanner("SHADOW FEVER!");
            }
            else if (StreakCount >= config.feverStreakThreshold)
            {
                _feverTimer = config.feverDurationSeconds;
            }

            float streakMult = 1f + Mathf.Min(0.3f, (StreakCount - 1) * 0.1f) + (_feverTimer > 0f ? 0.2f : 0f);
            EndlessEvents.RaiseStreakChanged(StreakCount, streakMult);

            int room = streamer != null ? streamer.CurrentRoomIndex : 0;
            int gained = Mathf.RoundToInt(guard.XpValue * (guard.IsElite ? config.xpElite : guard.IsArmoured ? config.xpArmoured : 1f) * config.XpWorth(room)
                * streakMult);

            if (orbs != null) orbs.Burst(guard.transform.position, gained, isBoss ? 12 : guard.IsElite ? 9 : 4);
            else GrantXP(gained);

            if (feverTriggered)
            {
                EndlessEvents.RaiseStreakChanged(StreakCount, streakMult);
            }
        }
    }
}
