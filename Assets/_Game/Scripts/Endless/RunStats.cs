using ShadowStrike.Core;

namespace ShadowStrike.Endless
{
    /// <summary>What hurt the player last, for the end of a run.</summary>
    public sealed class RunStats
    {
        public string LastHarm { get; private set; }

        public void Clear() => LastHarm = null;

        public void Listen(bool on)
        {
            if (on)
            {
                GameEvents.OnPlayerHit += Taken;
                GameEvents.OnPlayerPoisoned += Poisoned;
                return;
            }
            GameEvents.OnPlayerHit -= Taken;
            GameEvents.OnPlayerPoisoned -= Poisoned;
        }

        private void Taken(int damage) => LastHarm = DamageTag.Current ?? "THE DARK";

        private void Poisoned(int damage) => LastHarm = "POISON";
    }
}
