using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A choice put to the player: what the HUD should show, and nothing about what it means. The answer comes
    /// back as the number of the choice.
    /// </summary>
    public sealed class Draft
    {
        public const int Skipped = -1;
        public const int Rerolled = -2;

        public sealed class Choice
        {
            public string Name;
            public string Tag;
            public string Text;
            public Color Colour;     // of the school or weapon
            public Color TagColour;  // of the rarity
            public int Icon;         // in the order of EndlessHUDController's icons
            public int Rank;         // reached by taking it; zero for no ranks
            public int Ranks;
            public bool Shines;      // rare enough to be revealed with a flash
        }

        public string Title;
        public string Note = string.Empty;
        public readonly List<Choice> Choices = new List<Choice>();
        public string Reroll; // null for no such button
        public string Skip;
        public bool Records; // offer a look at the records
    }
}
