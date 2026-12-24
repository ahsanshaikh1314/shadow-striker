using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessProgressionController : MonoBehaviour, IResettable
    {
        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;

        private readonly Dictionary<EndlessBuffDefinition, int> _ownedBuffs = new Dictionary<EndlessBuffDefinition, int>();
        private readonly Queue<bool> _pendingDrafts = new Queue<bool>();
        private readonly List<EndlessBuffDefinition> _draftPool = new List<EndlessBuffDefinition>();
        private readonly List<EndlessBuffDefinition> _draftChoices = new List<EndlessBuffDefinition>(3);

        private float _streakTimer;
        private float _feverTimer;
        private int _pityCounter;
        private bool _isDraftOpen;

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
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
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

            if (!_isDraftOpen && _pendingDrafts.Count > 0 &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                TryOpenNextDraft();
            }
        }

        public void ResetState()
        {
            _ownedBuffs.Clear();
            _pendingDrafts.Clear();
            _isDraftOpen = false;

            RunLevel = 1;
            CurrentXP = 0;
            XPToNextLevel = EndlessModeConfig.GetXPRequiredForLevel(RunLevel);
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
            while (CurrentXP >= XPToNextLevel)
            {
                CurrentXP -= XPToNextLevel;
                RunLevel++;
                XPToNextLevel = EndlessModeConfig.GetXPRequiredForLevel(RunLevel);
                _pendingDrafts.Enqueue(false);
            }

            EndlessEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, RunLevel);

            if (!_isDraftOpen && _pendingDrafts.Count > 0 &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                TryOpenNextDraft();
            }
        }

        public int GetBuffStacks(EndlessBuffDefinition buff)
        {
            return buff != null && _ownedBuffs.TryGetValue(buff, out int count) ? count : 0;
        }

        public void ApplySelectedBuff(EndlessBuffDefinition buff)
        {
            _isDraftOpen = false;

            if (buff != null)
            {
                _ownedBuffs.TryGetValue(buff, out int existing);
                _ownedBuffs[buff] = existing + 1;

                if (buff.bonusMaxHP != 0 && player != null)
                {
                    player.ApplyMaxHPDelta(buff.bonusMaxHP, healDelta: true);
                }

                RecomputeModifiers();
            }

            if (_pendingDrafts.Count > 0 &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                TryOpenNextDraft();
            }
        }

        public bool HasPendingDraft => _isDraftOpen || _pendingDrafts.Count > 0;

        private void HandleGuardKilled(bool isBoss)
        {
            if (config == null)
            {
                return;
            }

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

            float streakMult = 1f + Mathf.Min(0.5f, (StreakCount - 1) * 0.1f) + (_feverTimer > 0f ? 0.5f : 0f);
            EndlessEvents.RaiseStreakChanged(StreakCount, streakMult);

            int baseXp = isBoss ? config.xpPerBoss : config.xpPerSentinel;
            int gained = Mathf.RoundToInt(baseXp * streakMult * RunModifiers.Active.XpMultiplier);

            if (isBoss)
            {
                BossesDefeated++;
                _pendingDrafts.Enqueue(true);
            }

            GrantXP(gained);

            if (feverTriggered)
            {
                EndlessEvents.RaiseStreakChanged(StreakCount, streakMult);
            }
        }

        private void TryOpenNextDraft()
        {
            if (_pendingDrafts.Count == 0)
            {
                return;
            }

            bool bossRelicOnly = _pendingDrafts.Dequeue();
            RollDraftChoices(bossRelicOnly);

            if (_draftChoices.Count == 0 && bossRelicOnly)
            {
                RollDraftChoices(false);
            }

            if (_draftChoices.Count == 0)
            {
                return;
            }

            _isDraftOpen = true;
            EndlessEvents.RaiseBuffChoicesReady(_draftChoices);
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

            bool forceRareOrEpic = !bossRelicOnly && (++_pityCounter >= 3);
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
            bool nonLethalAlert = mods.NonLethalSentinelAlert;
            bool laserDamage = mods.LaserDamageInsteadOfInstantFail;
            float patrolMult = mods.GuardPatrolSpeedMultiplier;
            float fireMult = mods.GuardFireIntervalMultiplier;

            mods.ResetToNeutral();

            mods.IsEndlessMode = isEndless;
            mods.NonLethalSentinelAlert = nonLethalAlert;
            mods.LaserDamageInsteadOfInstantFail = laserDamage;
            mods.GuardPatrolSpeedMultiplier = patrolMult;
            mods.GuardFireIntervalMultiplier = fireMult;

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

