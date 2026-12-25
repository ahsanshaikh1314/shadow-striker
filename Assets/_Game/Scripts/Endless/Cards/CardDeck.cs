using System;
using System.Collections.Generic;
using ShadowStrike.Core;

namespace ShadowStrike.Endless
{
    public enum HandKind { Level, Rare, Boss, Relic }

    /// <summary>
    /// Deals the cards to choose from. It leans toward what the player already holds, so that a build can come
    /// together, and makes sure rare cards do not stay away for long.
    /// </summary>
    public sealed class CardDeck
    {
        public const int HandSize = 3;
        /// <summary>Different cards of a school to hold before its mastery is offered.</summary>
        public const int CardsForMastery = 3;

        private const int PatienceForRare = 2; // no more hands than this without one
        private const float HeldWeight = 1.6f;
        private const float SchoolWeight = 1.4f;

        private readonly Random _rng;
        private readonly List<CardInfo> _pool = new List<CardInfo>();
        private int _handsWithoutRare;

        public CardDeck(Random rng) => _rng = rng;

        /// <summary>Relics the player does not hold, as many as a hand takes.</summary>
        public List<CardInfo> Relics(Loadout held)
        {
            var left = new List<CardInfo>();
            foreach (CardInfo relic in CardCatalog.Relics) if (held.RankOf(relic) == 0) left.Insert(_rng.Next(left.Count + 1), relic);
            int size = HandSize + RunModifiers.Active.ExtraChoices;
            if (left.Count > size) left.RemoveRange(size, left.Count - size);
            return left;
        }

        /// <summary>
        /// A hand of up to three; fewer only when hardly anything is left to gain. Given a hand to deal instead of,
        /// it avoids those cards if there are enough others.
        /// </summary>
        public List<CardInfo> Deal(Loadout held, HandKind kind, CardSchool? only, int zone, List<CardInfo> instead = null)
        {
            int size = HandSize + RunModifiers.Active.ExtraChoices;
            _pool.Clear();
            foreach (CardInfo card in CardCatalog.All)
            {
                if (held.RankOf(card) >= card.Ranks) continue;
                if (card.Rarity == CardRarity.Mastery && held.CardsIn(card.School) < CardsForMastery) continue;
                if (!System.Array.TrueForAll(card.Needs, held.Holds)) continue;
                _pool.Add(card);
            }
            // The two supers replace each other, so on their own they would be offered for ever.
            if (_pool.TrueForAll(c => c.School == CardSchool.Super)) _pool.Clear();
            if (instead != null && _pool.Count >= instead.Count + size) _pool.RemoveAll(c => c.Rarity != CardRarity.Mastery && instead.Contains(c));

            var hand = new List<CardInfo>();
            bool Draw(Predicate<CardInfo> fits)
            {
                CardInfo card = Pick(held, zone, c => !hand.Contains(c) && fits(c));
                if (card == null) return false;
                hand.Add(card);
                return true;
            }

            // An open mastery is always on offer: it is what the build has been working toward.
            Draw(c => c.Rarity == CardRarity.Mastery && (only == null || c.School == only));

            _handsWithoutRare++;
            if (only != null)
            {
                while (hand.Count < size && Draw(c => c.School == only)) { }
            }
            else if (kind != HandKind.Level)
            {
                if (kind == HandKind.Boss && hand.Count == 0) Draw(c => c.Rarity == CardRarity.Epic);
                while (hand.Count < size && Draw(c => c.Rarity != CardRarity.Common)) { }
            }
            else if (_handsWithoutRare >= PatienceForRare)
            {
                Draw(c => c.Rarity != CardRarity.Common);
            }

            // One card at least that feeds the build.
            if (hand.Count < size && !hand.Exists(c => IsBuilding(held, c.School))) Draw(c => IsBuilding(held, c.School));
            while (hand.Count < size && Draw(c => true)) { }

            if (hand.Exists(c => c.Rarity != CardRarity.Common)) _handsWithoutRare = 0;
            for (int i = hand.Count - 1; i > 0; i--)
            {
                int other = _rng.Next(i + 1);
                (hand[i], hand[other]) = (hand[other], hand[i]);
            }
            return hand;
        }

        private static bool IsBuilding(Loadout held, CardSchool school) =>
            Array.IndexOf(CardCatalog.Masters, school) >= 0 && held.CardsIn(school) > 0;

        private CardInfo Pick(Loadout held, int zone, Predicate<CardInfo> fits)
        {
            float total = 0f;
            foreach (CardInfo card in _pool) if (fits(card)) total += Weight(held, card, zone);
            if (total <= 0f) return null;

            float roll = (float)_rng.NextDouble() * total;
            CardInfo last = null;
            foreach (CardInfo card in _pool)
            {
                if (!fits(card)) continue;
                last = card;
                roll -= Weight(held, card, zone);
                if (roll <= 0f) break;
            }
            return last;
        }

        // Rarer cards turn up a little more often in each zone.
        private static float Weight(Loadout held, CardInfo card, int zone)
        {
            float weight = card.Rarity == CardRarity.Common ? 10f : card.Rarity == CardRarity.Rare ? 5f + 0.5f * zone : 2f + 0.3f * zone;
            if (card.Rarity == CardRarity.Fusion) weight *= 4f; // it is only in the pool once it has been earned
            if (held.RankOf(card) > 0) weight *= HeldWeight;
            if (IsBuilding(held, card.School)) weight *= SchoolWeight;
            return weight;
        }
    }
}
