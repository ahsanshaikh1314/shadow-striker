using System.Collections.Generic;
using System.Linq;
using System.Text;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>What a run has dealt and taken, by where it came from, for the summary at its end.</summary>
    public sealed class RunStats
    {
        private const int Shown = 4; // sources listed on each side

        private readonly Dictionary<string, int> _dealt = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _taken = new Dictionary<string, int>();

        /// <summary>What hurt the player last.</summary>
        public string LastHarm { get; private set; }

        public void Clear()
        {
            _dealt.Clear();
            _taken.Clear();
            LastHarm = null;
        }

        public void Listen(bool on)
        {
            if (on)
            {
                GameEvents.OnGuardDamaged += Dealt;
                GameEvents.OnPlayerHit += Taken;
                GameEvents.OnPlayerPoisoned += Poisoned;
                return;
            }
            GameEvents.OnGuardDamaged -= Dealt;
            GameEvents.OnPlayerHit -= Taken;
            GameEvents.OnPlayerPoisoned -= Poisoned;
        }

        // The last blow counts only for what was left to take, or an execution would swell the figures.
        private void Dealt(GuardBase guard, int damage, bool ambush)
        {
            Add(_dealt, guard.HurtByPoison ? "POISON" : DamageTag.Current ?? "BLADE", Mathf.Min(damage, guard.FullHealth));
        }

        private void Taken(int damage)
        {
            LastHarm = DamageTag.Current ?? "THE DARK";
            Add(_taken, LastHarm, damage);
        }

        private void Poisoned(int damage) => Add(_taken, "POISON", damage);

        private static void Add(Dictionary<string, int> totals, string source, int amount)
        {
            totals.TryGetValue(source, out int sofar);
            totals[source] = sofar + amount;
        }

        public string Describe()
        {
            var text = new StringBuilder();
            Side(text, "DAMAGE DEALT", _dealt);
            Side(text, "DAMAGE TAKEN", _taken);
            return text.ToString();
        }

        private static void Side(StringBuilder text, string title, Dictionary<string, int> totals)
        {
            float all = totals.Values.Sum();
            if (all <= 0f) return;
            text.Append("<color=#9FB4D8>").Append(title).Append("</color>\n");
            text.Append(string.Join("   ", totals.OrderByDescending(e => e.Value).Take(Shown)
                .Select(e => $"{e.Key} {Mathf.RoundToInt(e.Value * 100f / all)}%"))).Append('\n');
        }
    }
}
