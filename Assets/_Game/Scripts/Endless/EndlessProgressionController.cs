using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessProgressionController : MonoBehaviour, IResettable
    {
        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private XpOrbs orbs;

        private CombatFeedback _feedback;

        private const float CalmSeconds = 0.6f; // how long nobody must be after the player before cards open

        private readonly Dictionary<EndlessBuffDefinition, int> _ownedBuffs = new Dictionary<EndlessBuffDefinition, int>();
        private readonly Queue<bool> _pendingDrafts = new Queue<bool>();
        private readonly List<EndlessBuffDefinition> _draftPool = new List<EndlessBuffDefinition>();
        private readonly List<EndlessBuffDefinition> _draftChoices = new List<EndlessBuffDefinition>(3);

        private float _streakTimer;
        private float _feverTimer;
        private int _pityCounter;
        private bool _isDraftOpen;
        private float _calmTimer;
        private bool _rareNext;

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
            _feedback = FindAnyObjectByType<CombatFeedback>();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardDefeated += HandleGuardDefeated;
            GameEvents.OnPlayerSpotted += HandleSpotted;
            GameEvents.OnPlayerHPChanged += HandleHealth;
            EndlessEvents.OnRoomEntered += HandleRoomEntered;
            if (orbs != null) orbs.Collected += GrantXP;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardDefeated -= HandleGuardDefeated;
            GameEvents.OnPlayerSpotted -= HandleSpotted;
            GameEvents.OnPlayerHPChanged -= HandleHealth;
            EndlessEvents.OnRoomEntered -= HandleRoomEntered;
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
                if (_feverTimer <= 0f)
                {
                    RecomputeModifiers();
                }
            }

            // Cards wait for a quiet moment, so they never cut into a fight.
            bool hunted = GuardBase.AnyoneAware || TurretHazard.AnyTracking || (player != null && player.IsDead);
            _calmTimer = hunted ? 0f : _calmTimer + Time.deltaTime;
            if (!_isDraftOpen && _pendingDrafts.Count > 0 && _calmTimer >= CalmSeconds)
            {
                TryOpenNextDraft();
            }
        }

        public void ResetState()
        {
            _ownedBuffs.Clear();
            _pendingDrafts.Clear();
            _isDraftOpen = false;
            _calmTimer = 0f;
            _rareNext = false;
            EnterRoom(0);

            RunLevel = 1;
            CurrentXP = 0;
            XPToNextLevel = config != null ? config.XpToLevelUp(RunLevel) : 60;
            TotalKills = 0;
            BossesDefeated = 0;
            StreakCount = 0;
            _streakTimer = 0f;
            _feverTimer = 0f;
            _pityCounter = 0;

            RecomputeModifiers();

            EndlessEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, RunLevel);
            EndlessEvents.RaiseStreakChanged(0, 1f);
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
                _pendingDrafts.Enqueue(false);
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
            RecomputeModifiers();
            EndlessEvents.RaiseLevelUp(RunLevel);
        }

        public int GetBuffStacks(EndlessBuffDefinition buff)
        {
            return buff != null && _ownedBuffs.TryGetValue(buff, out int count) ? count : 0;
        }

        public void ApplySelectedBuff(EndlessBuffDefinition buff)
        {
            _isDraftOpen = false;

            if (buff != null) AddRank(buff);

            if (_pendingDrafts.Count > 0 &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                TryOpenNextDraft();
            }
        }

        public void AddRank(EndlessBuffDefinition buff)
        {
            _ownedBuffs.TryGetValue(buff, out int existing);
            _ownedBuffs[buff] = existing + 1;

            if (buff.bonusMaxHP != 0 && player != null)
            {
                player.ApplyMaxHPDelta(buff.bonusMaxHP, healDelta: true);
            }

            RecomputeModifiers();
        }

        /// <summary>A card the player holds that can still grow, or null.</summary>
        public EndlessBuffDefinition CardToSharpen()
        {
            var growing = new List<EndlessBuffDefinition>();
            foreach (KeyValuePair<EndlessBuffDefinition, int> owned in _ownedBuffs)
            {
                if (owned.Value > 0 && owned.Value < owned.Key.maxStacks) growing.Add(owned.Key);
            }
            return growing.Count > 0 ? growing[Random.Range(0, growing.Count)] : null;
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
                    int worth = Mathf.RoundToInt(XPToNextLevel * config.rewardExperience * RunModifiers.Active.XpMultiplier);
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

        /// <summary>True while the player is choosing a card.</summary>
        public bool IsDraftOpen => _isDraftOpen;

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

            int worth = Mathf.RoundToInt(config.xpPerRoom * share * config.XpWorth(_room) * RunModifiers.Active.XpMultiplier);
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
                RecomputeModifiers();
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
                * streakMult * RunModifiers.Active.XpMultiplier);

            if (isBoss)
            {
                BossesDefeated++;
                _pendingDrafts.Enqueue(true);
            }

            if (orbs != null) orbs.Burst(guard.transform.position, gained, isBoss ? 12 : guard.IsElite ? 9 : 4);
            else GrantXP(gained);

            if (feverTriggered)
            {
                EndlessEvents.RaiseStreakChanged(StreakCount, streakMult);
            }
        }

        private void TryOpenNextDraft()
        {
            while (_pendingDrafts.Count > 0)
            {
                bool bossRelicOnly = _pendingDrafts.Dequeue();
                RollDraftChoices(bossRelicOnly);
                if (_draftChoices.Count == 0 && bossRelicOnly) RollDraftChoices(false);

                if (_draftChoices.Count > 0)
                {
                    _isDraftOpen = true;
                    EndlessEvents.RaiseBuffChoicesReady(_draftChoices);
                    return;
                }

                // Every card is at its highest rank, so the level pays in health instead.
                if (player != null) player.Heal(config.healPerLevel);
            }
        }

        private void RollDraftChoices(bool bossRelicOnly)
        {
            _draftChoices.Clear();
            _draftPool.Clear();

            if (config == null || config.buffCatalog == null)
            {
                return;
            }

            for (int i = 0; i < config.buffCatalog.Count; i++)
            {
                EndlessBuffDefinition def = config.buffCatalog[i];
                if (def == null) continue;

                int stacks = GetBuffStacks(def);
                if (stacks >= def.maxStacks) continue;

                if (bossRelicOnly)
                {
                    if (def.rarity == BuffRarity.BossRelic || def.rarity == BuffRarity.Epic)
                    {
                        _draftPool.Add(def);
                    }
                }
                else
                {
                    if (def.rarity != BuffRarity.BossRelic)
                    {
                        _draftPool.Add(def);
                    }
                }
            }

            if (_draftPool.Count == 0)
            {
                return;
            }

            // A promised rare hand: common cards only fill up what is missing.
            if (_rareNext && !bossRelicOnly)
            {
                _rareNext = false;
                while (_draftChoices.Count < 3)
                {
                    EndlessBuffDefinition rare = PickWeighted(b => b.rarity != BuffRarity.Common);
                    if (rare == null) break;
                    _draftChoices.Add(rare);
                    _draftPool.Remove(rare);
                }
                _pityCounter = 0;
            }

            bool forceRareOrEpic = !bossRelicOnly && _draftChoices.Count == 0 && (++_pityCounter >= 3);
            if (forceRareOrEpic)
            {
                EndlessBuffDefinition pityPick = PickWeighted(b => b.rarity == BuffRarity.Rare || b.rarity == BuffRarity.Epic);
                if (pityPick != null)
                {
                    _draftChoices.Add(pityPick);
                    _draftPool.Remove(pityPick);
                    _pityCounter = 0;
                }
            }

            while (_draftChoices.Count < 3 && _draftPool.Count > 0)
            {
                EndlessBuffDefinition pick = PickWeighted(null);
                if (pick == null) break;

                if (pick.rarity == BuffRarity.Rare || pick.rarity == BuffRarity.Epic)
                {
                    _pityCounter = 0;
                }

                _draftChoices.Add(pick);
                _draftPool.Remove(pick);
            }
        }

        private EndlessBuffDefinition PickWeighted(System.Predicate<EndlessBuffDefinition> filter)
        {
            float totalWeight = 0f;
            for (int i = 0; i < _draftPool.Count; i++)
            {
                if (filter == null || filter(_draftPool[i]))
                {
                    totalWeight += Mathf.Max(0.01f, _draftPool[i].selectionWeight);
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float roll = Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < _draftPool.Count; i++)
            {
                if (filter != null && !filter(_draftPool[i])) continue;

                accum += Mathf.Max(0.01f, _draftPool[i].selectionWeight);
                if (roll <= accum)
                {
                    return _draftPool[i];
                }
            }

            return null;
        }

        private void RecomputeModifiers()
        {
            RunModifiers mods = RunModifiers.Active;

            // Preserve mode toggles & tier multipliers managed by EndlessRunManager
            bool isEndless = mods.IsEndlessMode;
            float patrolMult = mods.GuardPatrolSpeedMultiplier;
            float fireMult = mods.GuardFireIntervalMultiplier;
            float enemyDamage = mods.EnemyDamageMultiplier;

            mods.ResetToNeutral();

            mods.IsEndlessMode = isEndless;
            mods.GuardPatrolSpeedMultiplier = patrolMult;
            mods.GuardFireIntervalMultiplier = fireMult;
            mods.EnemyDamageMultiplier = enemyDamage;
            mods.StrikeBonus = config != null ? config.strikePerLevel * (RunLevel - 1) : 0f;

            float[] effectValues = new float[7];
            int[] effectStacks = new int[7];

            foreach (KeyValuePair<EndlessBuffDefinition, int> kvp in _ownedBuffs)
            {
                EndlessBuffDefinition def = kvp.Key;
                int stacks = kvp.Value;
                if (def == null || stacks <= 0) continue;

                mods.MoveSpeedMultiplier += def.moveSpeedAdd * stacks;
                mods.KillRangeBonus += def.killRangeAdd * stacks;
                mods.BackArcDotBonus += def.backArcDotBonus * stacks;
                mods.KillWindUpMultiplier = Mathf.Max(0.25f, mods.KillWindUpMultiplier + def.killWindUpMultDelta * stacks);
                mods.VisionRangeMultiplier = Mathf.Max(0.45f, mods.VisionRangeMultiplier + def.visionRangeMultDelta * stacks);
                mods.SentinelFillRateMultiplier = Mathf.Max(0.35f, mods.SentinelFillRateMultiplier + def.sentinelFillRateMultDelta * stacks);
                mods.XpMultiplier += def.xpMultAdd * stacks;
                mods.BonusStormStall += def.stormStallBonus * stacks;
                mods.StormPushbackOnKill += def.stormPushbackOnKill * stacks;
                mods.StrikeBonus += def.strikeAdd * stacks;
                mods.AmbushMultiplier += def.ambushAdd * stacks;
                mods.HealOnKill += def.healOnKill * stacks;

                if (def.specialEffect != BuffEffectType.None)
                {
                    int idx = (int)def.specialEffect;
                    effectStacks[idx] += stacks;
                    effectValues[idx] += def.specialValue * stacks;
                }
            }

            if (_feverTimer > 0f)
            {
                mods.TempSpeedBonus += 0.15f;
            }

            for (int i = 1; i < effectStacks.Length; i++)
            {
                mods.SetEffect((BuffEffectType)i, effectStacks[i], effectValues[i]);
            }
        }
    }
}

