using System;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public enum CardSchool { Shadow, Blade, Storm, Body, Super, Relic, Venom, Spirit, Dash } // the order of the HUD's icons
    public enum CardRarity { Common, Rare, Epic, Mastery, Relic, Fusion }

    /// <summary>What a card is, before anyone holds it.</summary>
    public sealed class CardInfo
    {
        private readonly Func<Card> _make;
        private readonly Card _sample;

        public readonly string Name;
        public readonly CardSchool School;
        public readonly CardRarity Rarity;
        public readonly int Ranks;
        /// <summary>The cards a fusion is made of; empty for every other card.</summary>
        public readonly string[] Needs;

        private CardInfo(string name, CardSchool school, CardRarity rarity, int ranks, Func<Card> make, string[] needs)
        {
            Needs = needs;
            Name = name;
            School = school;
            Rarity = rarity;
            Ranks = ranks;
            _make = make;
            _sample = make();
        }

        public static CardInfo Of<T>(string name, CardSchool school, CardRarity rarity, int ranks) where T : Card, new() =>
            new CardInfo(name, school, rarity, ranks, () => new T(), Array.Empty<string>());

        public static CardInfo Fusion<T>(string name, CardSchool school, string first, string second) where T : Card, new() =>
            new CardInfo(name, school, CardRarity.Fusion, 1, () => new T(), new[] { first, second });

        /// <summary>What it does at a rank, counted from 1.</summary>
        public string Text(int rank) => _sample.Text(rank);

        public Card Make(Loadout run)
        {
            Card card = _make();
            card.Info = this;
            card.Run = run;
            return card;
        }
    }

    /// <summary>One strike, as the cards see it.</summary>
    public struct Blow
    {
        public GuardBase Guard;
        public bool Ambush;
        public float Power; // multiplies the damage
        public int Damage;  // known once it has landed
    }

    /// <summary>
    /// A card in the player's hand. Each kind overrides only the moments it cares about, and keeps its numbers
    /// next to the words that describe them.
    /// </summary>
    public abstract class Card
    {
        public CardInfo Info { get; internal set; }
        public int Rank { get; internal set; }
        protected internal Loadout Run { get; internal set; }

        public abstract string Text(int rank);

        /// <summary>Adds what the card gives at all times. Called afresh whenever anything changes.</summary>
        public virtual void Apply(RunModifiers mods) { }
        /// <summary>A rank has just been added.</summary>
        public virtual void Gained() { }
        /// <summary>Anything the card must remember when a run is put by.</summary>
        public virtual int Kept => 0;
        /// <summary>The card is back in the hand of a run taken up again.</summary>
        public virtual void Resume(int kept) { }
        /// <summary>The run is over: undo anything still going on.</summary>
        public virtual void Drop() { }

        public virtual void RoomEntered() { }
        public virtual void Tick(float deltaTime) { }
        /// <summary>Adds bonuses that come and go. Asked every frame.</summary>
        public virtual void Live(ref float speed, ref float strike) { }

        public virtual bool OpensAnySide(GuardBase guard) => false;
        public virtual void Swinging(ref Blow blow) { }
        public virtual void Landed(in Blow blow) { }
        public virtual void Killed(GuardBase guard, bool ambush) { }
        public virtual void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed) { }
        public virtual void StormBolt(Vector3 at) { }
        public virtual bool Deflects() => false;
        /// <summary>Something has hit the player, whether or not a shield is about to take all of it.</summary>
        public virtual void Struck() { }
        /// <summary>A hit is about to land; answers how much of it gets through.</summary>
        public virtual int Soak(int damage) => damage;
        /// <summary>A blow is about to kill; true if it does not.</summary>
        public virtual bool Rescues() => false;
        public virtual void Chimed(Vector3 point, float radius) { }

        /// <summary>Words for the HUD while the card has something ready. The key changes whenever they would.</summary>
        public virtual int StatusKey => 0;
        public virtual string Status => null;

        // Numbers stand out in the text, so a rank can be judged at a glance.
        protected static string Number(string value) => $"<color=#FFD86B>{value}</color>";
        protected static string Number(int value) => Number(value.ToString());
        protected static string Percent(float share) => Number($"{Mathf.RoundToInt(share * 100f)}%");
        protected static string Seconds(float value) => Number($"{value:0.#} s");
    }
}
