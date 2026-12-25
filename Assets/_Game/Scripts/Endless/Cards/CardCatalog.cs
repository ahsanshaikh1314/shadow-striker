using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>Every card in the game. To add one, write its class and list it here.</summary>
    public static class CardCatalog
    {
        public static readonly CardInfo[] All =
        {
            CardInfo.Of<AssassinsPatience>("AMBUSHER", CardSchool.Shadow, CardRarity.Common, 3),
            CardInfo.Of<SilentFootwork>("SOFT STEPS", CardSchool.Shadow, CardRarity.Common, 3),
            CardInfo.Of<SmokeShroud>("SMOKE SHROUD", CardSchool.Shadow, CardRarity.Rare, 3),
            CardInfo.Of<Vanish>("VANISH", CardSchool.Shadow, CardRarity.Rare, 3),
            CardInfo.Of<FirstBlood>("FIRST BLOOD", CardSchool.Shadow, CardRarity.Epic, 1),
            CardInfo.Of<ChainBlink>("CHAIN BLINK", CardSchool.Shadow, CardRarity.Mastery, 1),

            CardInfo.Of<KeenEdge>("KEEN EDGE", CardSchool.Blade, CardRarity.Common, 5),
            CardInfo.Of<Flow>("FLOW", CardSchool.Blade, CardRarity.Common, 3),
            CardInfo.Of<Cleave>("CLEAVE", CardSchool.Blade, CardRarity.Rare, 3),
            CardInfo.Of<Relentless>("RELENTLESS", CardSchool.Blade, CardRarity.Rare, 3),
            CardInfo.Of<Counter>("COUNTER", CardSchool.Blade, CardRarity.Epic, 1),
            CardInfo.Of<Executioner>("EXECUTIONER", CardSchool.Blade, CardRarity.Mastery, 1),

            CardInfo.Of<StaticBlade>("STATIC BLADE", CardSchool.Storm, CardRarity.Common, 3),
            CardInfo.Of<EyeOfTheStorm>("STORM RAGE", CardSchool.Storm, CardRarity.Common, 3),
            CardInfo.Of<StormLeech>("STORM LEECH", CardSchool.Storm, CardRarity.Rare, 3),
            CardInfo.Of<ThunderStep>("THUNDER STEP", CardSchool.Storm, CardRarity.Rare, 3),
            CardInfo.Of<Conductor>("CONDUCTOR", CardSchool.Storm, CardRarity.Epic, 1),
            CardInfo.Of<BlackSky>("BLACK SKY", CardSchool.Storm, CardRarity.Mastery, 1),

            CardInfo.Of<IronWill>("IRON WILL", CardSchool.Body, CardRarity.Common, 3),
            CardInfo.Of<SwiftSteps>("SWIFT STEPS", CardSchool.Body, CardRarity.Common, 3),
            CardInfo.Of<ThickSkin>("THICK SKIN", CardSchool.Body, CardRarity.Common, 3),
            CardInfo.Of<BloodOath>("BLOOD OATH", CardSchool.Body, CardRarity.Rare, 3),
            CardInfo.Of<QuickFeet>("QUICK FEET", CardSchool.Body, CardRarity.Rare, 3),
            CardInfo.Of<BladeDeflect>("BLADE DEFLECT", CardSchool.Body, CardRarity.Epic, 3),

            CardInfo.Of<EnvenomedEdge>("VENOM EDGE", CardSchool.Venom, CardRarity.Common, 3),
            CardInfo.Of<Caltrops>("CALTROPS", CardSchool.Venom, CardRarity.Common, 3),
            CardInfo.Of<Paralytic>("PARALYTIC", CardSchool.Venom, CardRarity.Rare, 3),
            CardInfo.Of<Plague>("PLAGUE", CardSchool.Venom, CardRarity.Rare, 3),
            CardInfo.Of<ToxicChime>("TOXIC CHIME", CardSchool.Venom, CardRarity.Epic, 1),
            CardInfo.Of<BlackLotus>("BLACK LOTUS", CardSchool.Venom, CardRarity.Mastery, 1),

            CardInfo.Of<AfterimageCard>("AFTERIMAGE", CardSchool.Spirit, CardRarity.Common, 3),
            CardInfo.Of<EchoChime>("ECHO CHIME", CardSchool.Spirit, CardRarity.Common, 3),
            CardInfo.Of<ShadowTwin>("SHADOW TWIN", CardSchool.Spirit, CardRarity.Rare, 3),
            CardInfo.Of<Crow>("CROW", CardSchool.Spirit, CardRarity.Rare, 3),
            CardInfo.Of<SoulHarvest>("SOUL HARVEST", CardSchool.Spirit, CardRarity.Epic, 1),
            CardInfo.Of<Procession>("PROCESSION", CardSchool.Spirit, CardRarity.Mastery, 1),

            CardInfo.Of<SpareStep>("SPARE STEP", CardSchool.Body, CardRarity.Rare, 2),
            CardInfo.Of<Momentum>("MOMENTUM", CardSchool.Blade, CardRarity.Rare, 3),
            CardInfo.Of<KillingStep>("KILLING STEP", CardSchool.Shadow, CardRarity.Common, 3),
            CardInfo.Of<Resonance>("RESONANCE", CardSchool.Spirit, CardRarity.Common, 3),
            CardInfo.Of<StormBell>("STORM BELL", CardSchool.Storm, CardRarity.Rare, 3),
            CardInfo.Of<LastStand>("LAST STAND", CardSchool.Body, CardRarity.Rare, 3),
            CardInfo.Of<Thorns>("THORNS", CardSchool.Body, CardRarity.Common, 3),
            CardInfo.Of<Bulwark>("BULWARK", CardSchool.Body, CardRarity.Common, 3),
            CardInfo.Of<LuckyEdge>("LUCKY EDGE", CardSchool.Blade, CardRarity.Common, 3),
            CardInfo.Of<GlassCannon>("GLASS CANNON", CardSchool.Blade, CardRarity.Epic, 1),
            CardInfo.Of<WindRunner>("WIND RUNNER", CardSchool.Body, CardRarity.Epic, 3),
            CardInfo.Of<Predator>("PREDATOR", CardSchool.Shadow, CardRarity.Rare, 3),
            CardInfo.Of<Virulence>("VIRULENCE", CardSchool.Venom, CardRarity.Rare, 3),
            CardInfo.Of<LightningRod>("LIGHTNING ROD", CardSchool.Storm, CardRarity.Common, 3),
            CardInfo.Of<GraveWard>("GRAVE WARD", CardSchool.Spirit, CardRarity.Rare, 3),

            CardInfo.Fusion<StormDancer>("STORM DANCER", CardSchool.Storm, "THUNDER STEP", "SPARE STEP"),
            CardInfo.Fusion<BladeCyclone>("BLADE CYCLONE", CardSchool.Blade, "MOMENTUM", "KILLING STEP"),
            CardInfo.Fusion<VenomTrail>("VENOM TRAIL", CardSchool.Venom, "VENOM EDGE", "QUICK FEET"),
            CardInfo.Fusion<WarBell>("WAR BELL", CardSchool.Spirit, "RESONANCE", "ECHO CHIME"),
            CardInfo.Fusion<Undying>("UNDYING", CardSchool.Body, "LAST STAND", "BLOOD OATH"),
            CardInfo.Fusion<BloodFog>("BLOOD FOG", CardSchool.Venom, "SMOKE SHROUD", "VENOM EDGE"),
            CardInfo.Fusion<GhostLightning>("GHOST BOLT", CardSchool.Storm, "VANISH", "STATIC BLADE"),
            CardInfo.Fusion<MirrorCounter>("MIRROR", CardSchool.Spirit, "AFTERIMAGE", "COUNTER"),
            CardInfo.Fusion<RollingThunder>("THUNDER RUSH", CardSchool.Storm, "THUNDER STEP", "FLOW"),
            CardInfo.Fusion<PlagueCrow>("PLAGUE CROW", CardSchool.Venom, "PLAGUE", "CROW"),
            CardInfo.Fusion<RedHarvest>("RED HARVEST", CardSchool.Blade, "CLEAVE", "BLOOD OATH"),

            CardInfo.Of<WhirlwindSuper>("WHIRLWIND", CardSchool.Super, CardRarity.Epic, 1),
            CardInfo.Of<FlurrySuper>("FLURRY", CardSchool.Super, CardRarity.Epic, 1)
        };

        /// <summary>Other ways to dash, given by shrines.</summary>
        public static readonly CardInfo[] DashForms =
        {
            CardInfo.Of<SmokeStep>("SMOKE STEP", CardSchool.Dash, CardRarity.Epic, 1),
            CardInfo.Of<BladeStep>("BLADE STEP", CardSchool.Dash, CardRarity.Epic, 1),
            CardInfo.Of<TwinStep>("TWIN STEP", CardSchool.Dash, CardRarity.Epic, 1),
            CardInfo.Of<PhaseStep>("PHASE STEP", CardSchool.Dash, CardRarity.Epic, 1)
        };

        /// <summary>Spoils of a boss, offered only when one falls.</summary>
        public static readonly CardInfo[] Relics =
        {
            CardInfo.Of<ShogunsCrest>("IRON CREST", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<TwinMoons>("TWIN MOONS", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<CrackedBell>("CRACKED BELL", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<Hourglass>("HOURGLASS", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<PuppetHeart>("PUPPET HEART", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<BloodContract>("BLOOD CONTRACT", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<GoldenMask>("GOLDEN MASK", CardSchool.Relic, CardRarity.Relic, 1),
            CardInfo.Of<RavenFeather>("RAVEN FEATHER", CardSchool.Relic, CardRarity.Relic, 1)
        };

        /// <summary>The schools a build can be made of, each with a mastery.</summary>
        public static readonly CardSchool[] Masters = { CardSchool.Shadow, CardSchool.Blade, CardSchool.Storm, CardSchool.Venom, CardSchool.Spirit };

        /// <summary>The card of a name, or null.</summary>
        public static CardInfo Find(string name)
        {
            foreach (CardInfo[] set in new[] { All, DashForms, Relics })
            {
                foreach (CardInfo card in set) if (card.Name == name) return card;
            }
            return null;
        }

        public static string NameOf(CardSchool school) => school.ToString().ToUpperInvariant();

        public static Color ColourOf(CardSchool school)
        {
            switch (school)
            {
                case CardSchool.Shadow: return new Color(0.66f, 0.56f, 1f, 1f);
                case CardSchool.Blade: return new Color(1f, 0.42f, 0.42f, 1f);
                case CardSchool.Storm: return new Color(0.45f, 0.78f, 1f, 1f);
                case CardSchool.Body: return new Color(0.45f, 0.9f, 0.55f, 1f);
                case CardSchool.Relic: return new Color(1f, 0.66f, 0.22f, 1f);
                case CardSchool.Venom: return new Color(0.72f, 0.95f, 0.25f, 1f);
                case CardSchool.Spirit: return new Color(0.95f, 0.66f, 0.95f, 1f);
                default: return new Color(0.35f, 0.95f, 0.9f, 1f);
            }
        }

        public static Color ColourOf(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common: return new Color(0.72f, 0.78f, 0.86f, 1f);
                case CardRarity.Rare: return new Color(0.30f, 0.80f, 0.95f, 1f);
                case CardRarity.Epic: return new Color(0.82f, 0.50f, 1f, 1f);
                case CardRarity.Relic: return new Color(1f, 0.62f, 0.2f, 1f);
                case CardRarity.Fusion: return new Color(1f, 0.45f, 0.7f, 1f);
                default: return new Color(1f, 0.80f, 0.32f, 1f);
            }
        }
    }
}
