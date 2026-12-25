using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Shadow: strike before anyone knows you are there.

    public sealed class AssassinsPatience : Card
    {
        private static float More(int rank) => 0.5f * rank;

        public override string Text(int rank) => $"Ambushes do {Percent(More(rank))} more damage.";
        public override void Apply(RunModifiers mods) => mods.AmbushMultiplier *= 1f + More(Rank);
    }

    public sealed class SilentFootwork : Card
    {
        private static float Shorter(int rank) => 0.15f * rank;
        private static float Slower(int rank) => 0.25f * rank;

        public override string Text(int rank) => $"Guards see {Percent(Shorter(rank))} less far, and Wardens take longer to be sure of you.";
        public override void Apply(RunModifiers mods)
        {
            mods.VisionRangeMultiplier *= 1f - Shorter(Rank);
            mods.SentinelFillRateMultiplier *= 1f - Slower(Rank);
        }
    }

    public sealed class SmokeShroud : Card
    {
        private static float Lasts(int rank) => 2.5f + 1.5f * rank;

        public override string Text(int rank) => $"Kills leave smoke that hides you for {Seconds(Lasts(rank))}.";
        public override void Killed(GuardBase guard, bool ambush) => Run.Smoke(Run.Player.transform.position, Lasts(Rank));
    }

    public sealed class Vanish : Card
    {
        private float _left;

        private static float Lasts(int rank) => 1f + rank;

        public override string Text(int rank) => $"An ambush kill makes you invisible for {Seconds(Lasts(rank))}.";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (!ambush) return;
            if (_left <= 0f) Run.Player.EnterHidingSpot();
            _left = Lasts(Rank);
            Run.Ghost.Show(_left);
        }

        public override void Tick(float deltaTime)
        {
            if (_left <= 0f) return;
            _left -= deltaTime;
            if (_left <= 0f) Run.Player.ExitHidingSpot();
        }

        public override void Drop()
        {
            if (_left > 0f) Run.Player.ExitHidingSpot();
            _left = 0f;
        }

        public override int StatusKey => _left > 0f ? 1 : 0;
        public override string Status => "INVISIBLE";
    }

    public sealed class FirstBlood : Card
    {
        private const int Strikes = 3;

        private int _left;

        public override string Text(int rank) => $"Your first {Number(Strikes)} strikes in every room are ambushes, from any side.";
        public override void Gained() => _left = Strikes;
        public override void RoomEntered() => _left = Strikes;
        public override bool OpensAnySide(GuardBase guard) => _left > 0;

        public override void Swinging(ref Blow blow)
        {
            if (_left <= 0) return;
            _left--;
            blow.Ambush = true;
        }

        public override int StatusKey => _left;
        public override string Status => $"FIRST BLOOD x{_left}";
    }

    /// <summary>Shadow's mastery.</summary>
    public sealed class ChainBlink : Card
    {
        private const float Reach = 7f;
        private const float Pause = 0.14f; // long enough to see each link
        private const int Links = 5;

        private int _links;
        private float _wait;
        private bool _blinking;

        public override string Text(int rank) =>
            $"An ambush kill blinks you to the next guard within {Number("7 m")} and strikes it, up to {Number(Links)} times.";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (!ambush) return;
            if (!_blinking) _links = Links;
            if (_links > 0) _wait = Pause;
        }

        public override void Tick(float deltaTime)
        {
            if (_wait <= 0f) return;
            _wait -= deltaTime;
            if (_wait > 0f || Run.Player.IsDead) return;

            Vector3 here = Run.Player.transform.position;
            foreach (GuardBase guard in Run.Near(here, Reach))
            {
                if (guard.IsBoss || !Run.TryFindSpotBehind(guard, out Vector3 behind)) continue;
                _links--;
                _blinking = true;
                Color flash = new Color(0.55f, 0.45f, 1f, 1f);
                CharacterVfxHelper.SpawnSmokePuff(here, flash, 6, 0.35f);
                Run.Ghost.Show(0.3f);
                Run.Player.Dodge(0.35f);
                Run.Player.TeleportTo(behind);
                CharacterVfxHelper.SpawnSmokePuff(behind, flash, 6, 0.35f);
                Run.StrikeNow(guard);
                _blinking = false;
                return;
            }
        }

        public override void Drop() => _wait = 0f;
    }
}
