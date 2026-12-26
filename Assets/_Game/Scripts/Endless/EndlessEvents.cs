using System;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public static class EndlessEvents
    {
        public static event Action<int, int, int> OnXPChanged;                       // xp, xpToNext, runLevel
        public static event Action<Draft> OnDraftOpened;                             // a choice for the player; the game waits
        public static event Action<int> OnDraftAnswered;                             // the number chosen, or one of Draft's
        public static event Action<string> OnStatusesChanged;                        // what the cards have ready, a line each
        public static event Action<int, int, int> OnRunMetricsChanged;               // distanceMeters, tier, kills
        public static event Action<float> OnStormProximityChanged;                   // normalized danger 0..1
        public static event Action<float, float, StormStage, float> OnStormChanged;  // metres away, furthest it falls behind, stage, seconds to the next
        public static event Action<int> OnRoomEntered;                               // room index, from 0
        public static event Action<EndlessChunkInstance> OnGateOpened;               // a seal broken, a prize taken or a boss beaten
        public static event Action OnPrizeTaken;                                     // from a fork or a shrine
        public static event Action<string, Transform> OnObjectiveChanged;            // what to do here, and the gate once it is open
        public static event Action<int> OnLevelUp;                                   // new level
        public static event Action<bool, int, int> OnBossMilestoneUpdated;           // active, health left, full health
        public static event Action<string, string> OnBossIntro;                      // the boss's name and a hint
        public static event Action OnBossBeaten;                                     // once a fight, however many bosses
        public static event Action OnBossWarning;                                    // a new warning has been drawn
        public static event Action<int, float> OnStreakChanged;                      // streakCount, multiplier
        public static event Action<string> OnStatusBanner;
        public static event Action<int> OnNightmare; // the rank just entered                           // transient callout text

        public static void RaiseXPChanged(int xp, int xpToNext, int runLevel) => OnXPChanged?.Invoke(xp, xpToNext, runLevel);
        public static void RaiseDraftOpened(Draft draft) => OnDraftOpened?.Invoke(draft);
        public static void RaiseDraftAnswered(int choice) => OnDraftAnswered?.Invoke(choice);
        public static void RaiseStatusesChanged(string lines) => OnStatusesChanged?.Invoke(lines);
        public static void RaiseRunMetricsChanged(int distanceMeters, int tier, int kills) => OnRunMetricsChanged?.Invoke(distanceMeters, tier, kills);
        public static void RaiseStormProximityChanged(float danger01) => OnStormProximityChanged?.Invoke(danger01);
        public static void RaiseStormChanged(float gap, float leash, StormStage stage, float secondsToNext) => OnStormChanged?.Invoke(gap, leash, stage, secondsToNext);
        public static void RaiseRoomEntered(int room) => OnRoomEntered?.Invoke(room);
        public static void RaiseGateOpened(EndlessChunkInstance room) => OnGateOpened?.Invoke(room);
        public static void RaisePrizeTaken() => OnPrizeTaken?.Invoke();
        public static void RaiseObjectiveChanged(string text, Transform gate) => OnObjectiveChanged?.Invoke(text, gate);
        public static void RaiseLevelUp(int level) => OnLevelUp?.Invoke(level);
        public static void RaiseBossMilestoneUpdated(bool active, int pipsLeft, int maxPips) => OnBossMilestoneUpdated?.Invoke(active, pipsLeft, maxPips);
        public static void RaiseBossIntro(string title, string hint) => OnBossIntro?.Invoke(title, hint);
        public static void RaiseBossBeaten() => OnBossBeaten?.Invoke();
        public static void RaiseBossWarning() => OnBossWarning?.Invoke();
        public static void RaiseStreakChanged(int streakCount, float multiplier) => OnStreakChanged?.Invoke(streakCount, multiplier);
        public static void RaiseNightmare(int rank) => OnNightmare?.Invoke(rank);
        public static void RaiseStatusBanner(string message) => OnStatusBanner?.Invoke(message);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnXPChanged = null;
            OnDraftOpened = null;
            OnDraftAnswered = null;
            OnStatusesChanged = null;
            OnRunMetricsChanged = null;
            OnStormProximityChanged = null;
            OnStormChanged = null;
            OnRoomEntered = null;
            OnGateOpened = null;
            OnPrizeTaken = null;
            OnObjectiveChanged = null;
            OnLevelUp = null;
            OnBossMilestoneUpdated = null;
            OnBossIntro = null;
            OnBossBeaten = null;
            OnBossWarning = null;
            OnStreakChanged = null;
            OnStatusBanner = null;
        }
    }
}

