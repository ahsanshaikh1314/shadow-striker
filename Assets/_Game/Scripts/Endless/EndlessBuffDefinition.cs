using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public enum BuffRarity { Common, Rare, Epic, BossRelic }

    [CreateAssetMenu(menuName = "Shadow Strike/Endless/Buff Definition")]
    public class EndlessBuffDefinition : ScriptableObject
    {
        public string buffId;
        public string displayName;
        [TextArea] public string description;
        public BuffRarity rarity = BuffRarity.Common;
        public Color cardAccentColor = new Color(0.22f, 0.70f, 0.67f, 1f);
        public int maxStacks = 3;
        public float selectionWeight = 1f;

        [Header("Stat Modifiers")]
        public float moveSpeedAdd;
        public int bonusMaxHP;
        public float killRangeAdd;
        public float backArcDotBonus;
        public float killWindUpMultDelta;
        public float visionRangeMultDelta;
        public float sentinelFillRateMultDelta;
        public float xpMultAdd;
        [Tooltip("Added share of a strike: 0.2 is 20% more damage.")]
        public float strikeAdd;
        [Tooltip("Added to the ambush multiplier, which starts at 2.")]
        public float ambushAdd;
        public int healOnKill;
        public float stormStallBonus;
        public float stormPushbackOnKill;

        [Header("Special Run-Defining Effect")]
        public BuffEffectType specialEffect = BuffEffectType.None;
        public float specialValue;
    }
}

