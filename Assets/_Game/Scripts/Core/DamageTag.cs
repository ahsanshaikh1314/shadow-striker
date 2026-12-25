using System;
using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Says where harm comes from while it is being done, so that a run can tell what it dealt and what
    /// killed it: <c>using (DamageTag.As("LASER")) player.TakeDamage(10);</c>
    /// </summary>
    public readonly struct DamageTag : IDisposable
    {
        public static string Current { get; private set; }

        private readonly string _before;

        private DamageTag(string before) => _before = before;

        public static DamageTag As(string source)
        {
            var tag = new DamageTag(Current);
            Current = source;
            return tag;
        }

        public void Dispose() => Current = _before;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }
}
