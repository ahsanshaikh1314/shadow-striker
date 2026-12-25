using UnityEngine;

namespace ShadowStrike.Level
{
    public enum SuperType { ShadowDash, Whirlwind, ShadowFlurry }

    /// <summary>Which super attacks are owned and which one is equipped. Bought with coins.</summary>
    public static class SuperShop
    {
        private const string OwnedKey = "ShadowStrike_SupersOwned";
        private const string EquippedKey = "ShadowStrike_SuperEquipped";

        public static readonly string[] Names = { "Shadow Dash", "Whirlwind", "Shadow Flurry" };
        public static readonly string[] Descriptions =
        {
            "Dash to the nearest enemy and strike it.",
            "Spin like a top and strike everyone you whirl past.",
            "Chain through four enemies with a killing blow each."
        };
        public static readonly int[] Prices = { 0, 150, 300 };

        public static bool Owns(SuperType type) => type == SuperType.ShadowDash
            || (PlayerPrefs.GetInt(OwnedKey, 0) & (1 << (int)type)) != 0;

        public static SuperType Equipped
        {
            get
            {
                var type = (SuperType)Mathf.Clamp(PlayerPrefs.GetInt(EquippedKey, 0), 0, Names.Length - 1);
                return Owns(type) ? type : SuperType.ShadowDash;
            }
        }

        /// <summary>Equips the super, buying it first if need be. False if it cannot be afforded.</summary>
        public static bool BuyOrEquip(SuperType type)
        {
            if (!Owns(type))
            {
                if (!Wallet.TrySpend(Prices[(int)type])) return false;
                PlayerPrefs.SetInt(OwnedKey, PlayerPrefs.GetInt(OwnedKey, 0) | (1 << (int)type));
            }
            PlayerPrefs.SetInt(EquippedKey, (int)type);
            PlayerPrefs.Save();
            return true;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(OwnedKey);
            PlayerPrefs.DeleteKey(EquippedKey);
        }
    }
}
