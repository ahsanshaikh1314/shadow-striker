using System;
using System.Collections.Generic;
using ShadowStrike.Guards;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Fills a room's marked spots from a budget that grows with every room, so the same room is never
    /// the same twice. Free of UnityEngine: the route check fills rooms with exactly this code.
    /// </summary>
    public static class RoomFiller
    {
        public const int MaxGuards = 6;
        public const float Sweep = 35f; // a guard with one way to look scans this far to either side

        private const int EliteCost = 4;
        private const int ArmourCost = 1;
        private const float ChampionChance = 0.12f; // for each zone, from the second on

        private const int MostChampions = 2;     // in one room, deep in Nightmare
        private const float NightmarePoints = 2f; // more to spend for each rank, up to the third

        /// <summary>What a room may spend on guards: 5 in the first, 14 from the fourth zone on.</summary>
        public static float Points(int room) => Math.Min(14f, 5f + room * 0.42f);

        private static int Cost(GuardKind kind) =>
            kind == GuardKind.Sentinel || kind == GuardKind.Gunner || kind == GuardKind.Lookout ? 2 : 3;

        // An opener is a warm-up, and beams do much of a gauntlet's work.
        private static float Share(RoomKind kind) => kind == RoomKind.Opener ? 0.85f : kind == RoomKind.Gauntlet ? 0.6f : 1f;

        private static int Limit(GuardKind kind)
        {
            switch (kind)
            {
                case GuardKind.Sniper:
                case GuardKind.Bomber: return 1;
                case GuardKind.Ninja:
                case GuardKind.Hunter:
                case GuardKind.Spitter: return 2;
                default: return MaxGuards;
            }
        }

        /// <summary>
        /// Picks who stands where. <paramref name="least"/> guards are placed whatever they cost, so there
        /// are always enough to break the seal.
        /// </summary>
        public static List<GuardOrder> Guards(IReadOnlyList<RoomSlot> slots, int lane, RoomKind kind, int room, int zone,
            ZoneTheme theme, int least, Random rng)
        {
            int rank = EndlessZones.NightmareRank(zone);
            float points = (Points(room) + NightmarePoints * Math.Min(3, rank)) * Share(kind);
            List<GuardKind> known = EndlessZones.KindsIn(zone);
            var orders = new List<GuardOrder>();
            var open = new List<RoomSlot>();
            foreach (RoomSlot slot in slots)
            {
                if (slot.lane != lane) continue;
                if (slot.type == SlotType.Elite)
                {
                    GuardOrder elite = Order(slot, known, theme, orders, rng);
                    elite.Elite = true;
                    points -= Cost(elite.Kind) + EliteCost;
                    orders.Add(elite);
                }
                else
                {
                    open.Insert(rng.Next(open.Count + 1), slot);
                }
            }

            // Champions are not only met in their own halls.
            bool withChampion = zone >= 2 && (kind == RoomKind.Stealth || kind == RoomKind.Gauntlet) && points >= EliteCost + 2
                && rng.NextDouble() < ChampionChance * zone;
            if (withChampion) points -= EliteCost;

            // Sometimes many ordinary guards, sometimes fewer in armour.
            float armour = zone >= 2 ? points * 0.35f * (float)rng.NextDouble() : 0f;
            foreach (RoomSlot slot in open)
            {
                if (orders.Count >= MaxGuards || (orders.Count >= least && points - armour < 2f)) break;
                GuardOrder order = Order(slot, known, theme, orders, rng);
                order.Elite = withChampion && orders.Count == 0;
                points -= Cost(order.Kind);
                orders.Add(order);
            }

            if (zone >= 2)
            {
                foreach (GuardOrder order in orders)
                {
                    if (points < ArmourCost) break;
                    if (order.Elite || rng.Next(3) == 0) continue;
                    order.Armoured = true;
                    points -= ArmourCost;
                }
            }

            // Nightmare has a champion in every room, and two from its second rank.
            var plain = orders.FindAll(o => !o.Elite);
            for (int champions = orders.Count - plain.Count; champions < Math.Min(rank, MostChampions) && plain.Count > 0; champions++)
            {
                GuardOrder champion = plain[rng.Next(plain.Count)];
                plain.Remove(champion);
                champion.Elite = true;
                champion.Armoured = false;
            }
            if (rank > 0) Toughen(orders, rank, rng);
            return orders;
        }

        // Nightmare sends its own in place of familiar faces: reavers from the first rank, gatlings from the
        // second, demolishers from the third. None sees further or wider than whoever it replaces, so a way
        // that was unseen stays unseen.
        private static void Toughen(List<GuardOrder> orders, int rank, Random rng)
        {
            float chance = Math.Min(0.85f, 0.4f + 0.15f * rank);
            var shown = new List<GuardKind>(); // one of each that can appear is sure to
            foreach (GuardOrder order in orders)
            {
                GuardKind? heavy = Heavier(order.Kind, rank, rng);
                if (heavy == null) continue;
                if (shown.Contains(heavy.Value) && rng.NextDouble() >= chance) continue;
                shown.Add(heavy.Value);
                order.Kind = heavy.Value;
            }
        }

        /// <summary>Who takes a guard's place at a rank of Nightmare, or null to leave them.</summary>
        public static GuardKind? Heavier(GuardKind kind, int rank, Random rng)
        {
            switch (kind)
            {
                case GuardKind.Sentinel: return rank >= 1 ? GuardKind.Reaver : (GuardKind?)null;
                case GuardKind.Gunner:
                    if (rank >= 3 && rng.Next(2) == 0) return GuardKind.Demolisher;
                    return rank >= 2 ? GuardKind.Gatling : (GuardKind?)null;
                case GuardKind.Spitter:
                case GuardKind.Bomber: return rank >= 3 ? GuardKind.Demolisher : (GuardKind?)null;
                default: return null;
            }
        }

        private static GuardOrder Order(RoomSlot slot, List<GuardKind> known, ZoneTheme theme, List<GuardOrder> sofar, Random rng)
        {
            int spots = Math.Max(1, slot.route.Length > 2 ? slot.route.Length / 2 : slot.facings.Length);
            return new GuardOrder
            {
                Slot = slot,
                Kind = Pick(slot, known, theme, sofar, rng),
                Start = rng.Next(spots),
                Backwards = slot.route.Length > 4 && rng.Next(2) == 0
            };
        }

        private static GuardKind Pick(RoomSlot slot, List<GuardKind> known, ZoneTheme theme, List<GuardOrder> sofar, Random rng)
        {
            var weights = new List<KeyValuePair<GuardKind, float>>();
            float total = 0f;
            foreach (GuardKind kind in known)
            {
                float weight = Weight(kind, slot.type);
                if (slot.kinds.Length > 0) weight = slot.kinds.IndexOf(Letter(kind)) >= 0 ? 1f : 0f;
                if (weight <= 0f || sofar.FindAll(o => o.Kind == kind).Count >= Limit(kind)) continue;
                if (Array.IndexOf(theme.Newcomers, kind) >= 0) weight *= 2.5f; // a zone shows off its own
                weights.Add(new KeyValuePair<GuardKind, float>(kind, weight));
                total += weight;
            }

            double roll = rng.NextDouble() * total;
            foreach (KeyValuePair<GuardKind, float> entry in weights)
            {
                roll -= entry.Value;
                if (roll <= 0.0) return entry.Key;
            }
            return slot.type == SlotType.Range ? GuardKind.Gunner : GuardKind.Sentinel;
        }

        /// <summary>Whether a kind can ever turn up on this spot.</summary>
        public static bool MayStand(GuardKind kind, RoomSlot slot)
        {
            if (kind == GuardKind.SentinelBoss || kind == GuardKind.GunnerBoss) return false;
            return slot.kinds.Length > 0 ? slot.kinds.IndexOf(Letter(kind)) >= 0 : Weight(kind, slot.type) > 0f;
        }

        private static float Weight(GuardKind kind, SlotType slot)
        {
            if (slot == SlotType.Range) return kind == GuardKind.Sniper ? 5f : kind == GuardKind.Gunner || kind == GuardKind.Spitter ? 1f : 0f;
            switch (kind)
            {
                case GuardKind.Sentinel: return slot == SlotType.Walk ? 3f : 2.2f;
                case GuardKind.Gunner: return slot == SlotType.Walk ? 1.6f : 2.2f;
                case GuardKind.Sniper: return 0f; // only where there is a long view
                case GuardKind.Lookout: return 1.6f;
                case GuardKind.Bomber: return slot == SlotType.Elite ? 0f : 1f;
                default: return 1.3f;
            }
        }

        /// <summary>The letter a kind has in the floor plans.</summary>
        public static char Letter(GuardKind kind)
        {
            switch (kind)
            {
                case GuardKind.Gunner:
                case GuardKind.Gatling: return 'G';
                case GuardKind.Hunter: return 'H';
                case GuardKind.Sniper: return 'N';
                case GuardKind.Lookout: return 'W';
                case GuardKind.Ninja: return 'J';
                case GuardKind.Bomber:
                case GuardKind.Demolisher: return 'M';
                case GuardKind.Spitter: return 'P';
                default: return 'S';
            }
        }

        /// <summary>Which of a room's marked hazards are switched on: the zone's own kinds, up to its number.</summary>
        public static List<int> Hazards(IReadOnlyList<HazardType> marked, RoomKind kind, ZoneTheme theme, Random rng)
        {
            int most = kind == RoomKind.Opener ? theme.HazardCount - 1 : theme.HazardCount; // a zone opens gently
            var picked = new List<int>();
            for (int i = 0; i < marked.Count; i++)
            {
                if (Array.IndexOf(theme.Hazards, marked[i]) >= 0) picked.Insert(rng.Next(picked.Count + 1), i);
            }
            most = Math.Max(0, most);
            if (picked.Count > most) picked.RemoveRange(most, picked.Count - most);
            picked.Sort();
            return picked;
        }
    }
}
