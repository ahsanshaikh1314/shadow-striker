using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>Which cards the player has ever been offered, and which they have taken, for the buff tree.</summary>
    public static class CardLog
    {
        private const string SeenKey = "ShadowStrike_Cards_Seen";
        private const string UsedKey = "ShadowStrike_Cards_Used";

        public static bool Seen(string name) => Has(SeenKey, name) || Has(UsedKey, name);
        public static bool Used(string name) => Has(UsedKey, name);

        public static void Offer(IEnumerable<CardInfo> hand)
        {
            foreach (CardInfo card in hand) Note(SeenKey, card.Name);
        }

        public static void Take(CardInfo card) => Note(UsedKey, card.Name);

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.DeleteKey(UsedKey);
        }

        // Names are kept between bars, so that none is found inside another.
        private static bool Has(string key, string name) => PlayerPrefs.GetString(key, "|").Contains($"|{name}|");

        private static void Note(string key, string name)
        {
            if (Has(key, name)) return;
            PlayerPrefs.SetString(key, PlayerPrefs.GetString(key, "|") + name + "|");
        }
    }
}
