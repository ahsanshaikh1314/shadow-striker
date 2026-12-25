using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>The keys the player holds in the current attempt.</summary>
    public static class KeyRing
    {
        private static readonly HashSet<string> Held = new HashSet<string>();

        public static bool Has(string colour) => Held.Contains(colour);
        public static void Add(string colour) => Held.Add(colour);
        public static void Remove(string colour) => Held.Remove(colour);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Held.Clear();
    }
}
