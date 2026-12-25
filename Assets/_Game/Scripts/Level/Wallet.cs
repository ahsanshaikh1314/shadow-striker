using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Persistent in-game coins. Deliberately scarce: a small starting balance plus one-time star rewards.
    /// </summary>
    public static class Wallet
    {
        public const int StartingCoins = 50;
        private const string CoinsKey = "ShadowStrike_Coins";

        public static int Balance => Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, StartingCoins));

        public static void Add(int amount)
        {
            if (amount > 0)
            {
                Save(Balance + amount);
            }
        }

        public static bool TrySpend(int amount)
        {
            if (amount <= 0 || Balance < amount)
            {
                return false;
            }

            Save(Balance - amount);
            return true;
        }

        public static void Reset() => Save(StartingCoins);

        private static void Save(int balance)
        {
            PlayerPrefs.SetInt(CoinsKey, balance);
            PlayerPrefs.Save();
            GameEvents.RaiseCoinsChanged(balance);
        }
    }
}
