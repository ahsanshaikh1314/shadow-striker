using System;
using System.Collections.Generic;
using ShadowStrike.Guards;

namespace ShadowStrike.Endless
{
    public enum RoomKind { Opener, Stealth, Fork, Gauntlet, Elite, Shrine, Boss }
    public enum SlotType { Walk, Post, Range, Elite }
    public enum HazardType { Beam, Sweep, Turret, Pool, Glass }
    public enum RewardType { Heal, Experience, RareCard, Focus, School }

    /// <summary>A marked spot in a room where a guard may stand. Who stands there changes with every visit.</summary>
    [Serializable]
    public sealed class RoomSlot
    {
        public SlotType type;
        public int lane;          // which door of a fork it lies behind
        public string kinds = string.Empty; // plan letters allowed here; empty for any
        public float[] route;     // x, z pairs in the room's own coordinates; a single pair stands still
        public float[] facings;   // degrees a standing guard looks through in turn
    }

    /// <summary>A guard to place: who, where, and how it begins its round.</summary>
    public sealed class GuardOrder
    {
        public RoomSlot Slot;
        public GuardKind Kind;
        public bool Armoured;
        public bool Elite;
        public int Start;
        public bool Backwards;

        public bool Walks => Slot.route.Length > 2;

        /// <summary>The round as x, z pairs, beginning where this guard begins.</summary>
        public float[] Route()
        {
            int count = Slot.route.Length / 2;
            var points = new float[Slot.route.Length];
            for (int i = 0; i < count; i++)
            {
                int from = ((Backwards ? Start - i : Start + i) % count + count) % count;
                points[i * 2] = Slot.route[from * 2];
                points[i * 2 + 1] = Slot.route[from * 2 + 1];
            }
            return points;
        }

        /// <summary>Where it faces at first; a walker faces the way it is about to go.</summary>
        public float Yaw()
        {
            if (!Walks) return Facings()[Start % Slot.facings.Length];
            float[] points = Route();
            return (float)(Math.Atan2(points[2] - points[0], points[3] - points[1]) * 180.0 / Math.PI);
        }

        /// <summary>The turns a standing guard makes, measured from where it first faces.</summary>
        public float[] Headings()
        {
            if (Walks) return new float[0];
            if (Slot.facings.Length == 1) return new[] { -RoomFiller.Sweep, RoomFiller.Sweep };
            float[] facings = Facings();
            var turns = new float[facings.Length];
            for (int i = 0; i < turns.Length; i++)
            {
                turns[i] = (float)Math.IEEERemainder(facings[(Start + i) % turns.Length] - Yaw(), 360.0);
            }
            return turns;
        }

        // A turn of exactly half a circle could go either way round, and rounding would pick one. Two
        // degrees less makes it clockwise, and back the way it came.
        private float[] Facings()
        {
            const float AlmostHalf = 178f;
            var facings = (float[])Slot.facings.Clone();
            for (int i = 0; i < facings.Length; i++)
            {
                int next = (i + 1) % facings.Length;
                if (Math.Abs(Math.IEEERemainder(facings[next] - facings[i], 360.0)) < 179.0) continue;
                if (next != 0) facings[next] = facings[i] + AlmostHalf;
                else facings[i] = facings[0] - AlmostHalf;
            }
            return facings;
        }
    }

    /// <summary>What a zone looks like, what is dangerous in it and who joins the enemy there.</summary>
    public sealed class ZoneTheme
    {
        public readonly string Name;
        public readonly GuardKind[] Newcomers;
        public readonly HazardType[] Hazards;
        public readonly int HazardCount;

        public ZoneTheme(string name, int hazardCount, GuardKind[] newcomers, params HazardType[] hazards)
        {
            Name = name;
            HazardCount = hazardCount;
            Newcomers = newcomers;
            Hazards = hazards;
        }
    }

    public static class EndlessZones
    {
        public static readonly ZoneTheme[] Themes =
        {
            new ZoneTheme("MOONLIT BARRACKS", 0, new[] { GuardKind.Sentinel, GuardKind.Gunner, GuardKind.Lookout }),
            new ZoneTheme("LASER VAULTS", 2, new[] { GuardKind.Hunter }, HazardType.Beam, HazardType.Sweep, HazardType.Turret),
            new ZoneTheme("POISON GARDENS", 2, new[] { GuardKind.Spitter, GuardKind.Bomber }, HazardType.Pool),
            new ZoneTheme("SNIPER ROOFTOPS", 3, new[] { GuardKind.Sniper, GuardKind.Ninja }, HazardType.Glass),
            new ZoneTheme("BLACK CITADEL", 3, new GuardKind[0],
                HazardType.Beam, HazardType.Sweep, HazardType.Turret, HazardType.Pool, HazardType.Glass)
        };

        /// <summary>From here on the zones come round again in any order, with an elite in every room.</summary>
        public static bool IsNightmare(int zone) => zone > Themes.Length;

        /// <summary>0 before Nightmare, then 1 for the first nightmare zone and one more for each after.</summary>
        public static int NightmareRank(int zone) => Math.Max(0, zone - Themes.Length);

        /// <summary>Everyone met so far: guards who join in a zone stay for the rest of the run.</summary>
        public static List<GuardKind> KindsIn(int zone)
        {
            var kinds = new List<GuardKind>();
            for (int i = 0; i < Themes.Length && i < zone; i++) kinds.AddRange(Themes[i].Newcomers);
            return kinds;
        }
    }
}
