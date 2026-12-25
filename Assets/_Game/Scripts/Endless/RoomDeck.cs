using System;
using System.Collections.Generic;

namespace ShadowStrike.Endless
{
    /// <summary>What the deck has to know about a room to place it in a run.</summary>
    public sealed class RoomCard
    {
        public string Id;
        public string Shape;
        public RoomKind Kind;
        public int MinZone;
        public float In;
        public float Out;
    }

    /// <summary>
    /// The order of rooms in a run. Every zone keeps the same rhythm: opener, stealth, fork, peak, shrine,
    /// boss. Rooms are dealt from shuffled piles, so one comes back only after the others of its kind.
    /// Free of UnityEngine so that thousands of runs can be checked at once.
    /// </summary>
    public sealed class RoomDeck
    {
        public const int RoomsPerZone = 6;
        private const float Straying = 12f; // furthest from the middle a doorway may drift, in metres

        private readonly IReadOnlyList<RoomCard> _cards;
        private readonly Random _rng;
        private readonly Dictionary<int, List<RoomCard>> _piles = new Dictionary<int, List<RoomCard>>();
        private readonly Dictionary<int, RoomCard> _latest = new Dictionary<int, RoomCard>();
        private readonly List<int> _themes = new List<int>(); // by zone
        private string _lastShape;

        public RoomDeck(IReadOnlyList<RoomCard> cards, Random rng)
        {
            _cards = cards;
            _rng = rng;
        }

        /// <summary>The themes dealt so far, by zone.</summary>
        public IReadOnlyList<int> Themes => _themes;

        /// <summary>Takes up a run that was put by: its zones, and the room it was left in.</summary>
        public void Restore(IEnumerable<int> themes, int room, RoomCard card)
        {
            _themes.Clear();
            _themes.AddRange(themes);
            _latest[room % RoomsPerZone] = card;
            _lastShape = card.Shape;
        }

        /// <summary>Zones count from 1, rooms from 0.</summary>
        public static int ZoneOf(int room) => Math.Max(0, room) / RoomsPerZone + 1;

        /// <summary>The next room and whether it is built mirrored, given where its entrance has to be.</summary>
        public RoomCard Next(int room, float entranceX, out bool mirrored)
        {
            RoomCard card = Draw(room % RoomsPerZone, ZoneOf(room));
            float drift = card.Out - card.In;
            bool asIs = Math.Abs(entranceX + drift) <= Straying, flipped = Math.Abs(entranceX - drift) <= Straying;
            mirrored = asIs == flipped ? _rng.Next(2) == 0 : flipped;
            _lastShape = card.Shape;
            return card;
        }

        /// <summary>Which look and dangers a zone has: in order at first, then dealt at random.</summary>
        public int ThemeOf(int zone)
        {
            int count = EndlessZones.Themes.Length;
            while (_themes.Count < zone)
            {
                var round = new List<int>();
                for (int i = 0; i < count; i++) round.Insert(_themes.Count == 0 ? i : _rng.Next(i + 1), i);
                if (_themes.Count > 0 && round[0] == _themes[_themes.Count - 1]) round.Reverse();
                _themes.AddRange(round);
            }
            return _themes[zone - 1];
        }

        private static bool Fits(RoomCard card, int step)
        {
            switch (step)
            {
                case 0: return card.Kind == RoomKind.Opener;
                case 1: return card.Kind == RoomKind.Stealth;
                case 2: return card.Kind == RoomKind.Fork;
                case 3: return card.Kind == RoomKind.Gauntlet || card.Kind == RoomKind.Elite;
                case 4: return card.Kind == RoomKind.Shrine;
                default: return card.Kind == RoomKind.Boss;
            }
        }

        private RoomCard Draw(int step, int zone)
        {
            if (!_piles.TryGetValue(step, out List<RoomCard> pile)) _piles[step] = pile = new List<RoomCard>();
            _latest.TryGetValue(step, out RoomCard latest);
            RoomCard card = Take(pile, zone, _lastShape, latest);
            if (card == null)
            {
                // Only what this zone may not use yet is left, so put the rest back in.
                foreach (RoomCard candidate in _cards)
                {
                    if (Fits(candidate, step) && !pile.Contains(candidate)) pile.Insert(_rng.Next(pile.Count + 1), candidate);
                }
                card = Take(pile, zone, _lastShape, latest) ?? Take(pile, zone, _lastShape, null) ?? Take(pile, zone, null, null);
            }
            if (card == null) throw new InvalidOperationException($"no room for step {step} of zone {zone}");
            _latest[step] = card;
            return card;
        }

        private static RoomCard Take(List<RoomCard> pile, int zone, string notShape, RoomCard notThis)
        {
            foreach (RoomCard card in pile)
            {
                if (card.MinZone > zone || card.Shape == notShape || card == notThis) continue;
                pile.Remove(card);
                return card;
            }
            return null;
        }
    }
}
