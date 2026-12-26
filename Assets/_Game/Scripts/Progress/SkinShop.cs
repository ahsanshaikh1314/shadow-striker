using UnityEngine;

namespace ShadowStrike.Progress
{
    /// <summary>Who the player looks like. Skins are bought with coins and change nothing but looks.</summary>
    public static class SkinShop
    {
        private const string OwnedKey = "ShadowStrike_SkinsOwned";
        private const string WornKey = "ShadowStrike_SkinWorn";

        // In the order of PlayerSkin's and MenuStage's models.
        public static readonly string[] Names = { "CYBER NINJA", "KUNOICHI", "WHITE SAMURAI" };
        public static readonly int[] Prices = { 0, 250, 500 };

        private const string LightOwnedKey = "ShadowStrike_LightBladesOwned";
        private const string LightWornKey = "ShadowStrike_LightBladesWorn";

        /// <summary>Blades of light in place of steel, for every weapon and every skin.</summary>
        public const string LightBladesName = "LIGHT BLADES";
        public const int LightBladesPrice = 200;

        public static bool OwnsLightBlades => PlayerPrefs.GetInt(LightOwnedKey, 0) != 0;
        public static bool LightBlades => OwnsLightBlades && PlayerPrefs.GetInt(LightWornKey, 0) != 0;

        /// <summary>Buys the light blades and takes them up, or once owned swaps between them and steel. False if they cannot be afforded.</summary>
        public static bool BuyOrSwapLightBlades()
        {
            bool wear = !LightBlades;
            if (!OwnsLightBlades)
            {
                if (!Wallet.TrySpend(LightBladesPrice)) return false;
                PlayerPrefs.SetInt(LightOwnedKey, 1);
                wear = true;
            }
            PlayerPrefs.SetInt(LightWornKey, wear ? 1 : 0);
            PlayerPrefs.Save();
            return true;
        }

        public static bool Owns(int skin) => skin == 0 || (PlayerPrefs.GetInt(OwnedKey, 0) & (1 << skin)) != 0;

        public static int Worn
        {
            get
            {
                int skin = Mathf.Clamp(PlayerPrefs.GetInt(WornKey, 0), 0, Names.Length - 1);
                return Owns(skin) ? skin : 0;
            }
        }

        /// <summary>Puts a skin on, buying it first if need be. False if it cannot be afforded.</summary>
        public static bool BuyOrWear(int skin)
        {
            if (!Owns(skin))
            {
                if (!Wallet.TrySpend(Prices[skin])) return false;
                PlayerPrefs.SetInt(OwnedKey, PlayerPrefs.GetInt(OwnedKey, 0) | (1 << skin));
            }
            PlayerPrefs.SetInt(WornKey, skin);
            PlayerPrefs.Save();
            return true;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(OwnedKey);
            PlayerPrefs.DeleteKey(WornKey);
            PlayerPrefs.DeleteKey(LightOwnedKey);
            PlayerPrefs.DeleteKey(LightWornKey);
        }
    }
}
