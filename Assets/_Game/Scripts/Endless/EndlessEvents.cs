using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public static class EndlessEvents
    {
        public static event Action<int, int, int> OnXPChanged;                       // xp, xpToNext, runLevel
        public static event Action<IReadOnlyList<EndlessBuffDefinition>> OnBuffChoicesReady;
        public static event Action<EndlessBuffDefinition> OnBuffSelected;
        public static event Action<int, int, int> OnRunMetricsChanged;               // distanceMeters, tier, kills
        public static event Action<float> OnStormProximityChanged;                   // normalized danger 0..1
        public static event Action<bool, int, int> OnBossMilestoneUpdated;           // active, pipsLeft, maxPips
        public static event Action<int, float> OnStreakChanged;                      // streakCount, multiplier
        public static event Action<string> OnStatusBanner;                           // transient callout text

        public static void RaiseXPChanged(int xp, int xpToNext, int runLevel) => OnXPChanged?.Invoke(xp, xpToNext, runLevel);
        public static void RaiseBuffChoicesReady(IReadOnlyList<EndlessBuffDefinition> choices) => OnBuffChoicesReady?.Invoke(choices);
        public static void RaiseBuffSelected(EndlessBuffDefinition buff) => OnBuffSelected?.Invoke(buff);
        public static void RaiseRunMetricsChanged(int distanceMeters, int tier, int kills) => OnRunMetricsChanged?.Invoke(distanceMeters, tier, kills);
        public static void RaiseStormProximityChanged(float danger01) => OnStormProximityChanged?.Invoke(danger01);
        public static void RaiseBossMilestoneUpdated(bool active, int pipsLeft, int maxPips) => OnBossMilestoneUpdated?.Invoke(active, pipsLeft, maxPips);
        public static void RaiseStreakChanged(int streakCount, float multiplier) => OnStreakChanged?.Invoke(streakCount, multiplier);
        public static void RaiseStatusBanner(string message) => OnStatusBanner?.Invoke(message);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnXPChanged = null;
            OnBuffChoicesReady = null;
            OnBuffSelected = null;
            OnRunMetricsChanged = null;
            OnStormProximityChanged = null;
            OnBossMilestoneUpdated = null;
            OnStreakChanged = null;
            OnStatusBanner = null;
        }
    }
}

