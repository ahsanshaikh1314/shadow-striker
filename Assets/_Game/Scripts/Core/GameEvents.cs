using System;
using UnityEngine;

namespace ShadowStrike.Core
{
    public enum FailReason
    {
        LaserContact,
        OutOfHealth
    }

    /// <summary>
    /// Lightweight static event layer decoupling gameplay systems (hit, kill, win, fail, UI).
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int, int> OnPlayerHPChanged;
        public static event Action<int> OnPlayerHit;
        public static event Action<bool> OnPlayerHiddenChanged;
        public static event Action<bool> OnGuardKilled;
        public static event Action<int> OnLevelStarted;
        public static event Action<int> OnLevelCleared;
        public static event Action<FailReason> OnLevelFailed;
        public static event Action<bool> OnGamePausedChanged;
        public static event Action OnPlayerSpotted;
        public static event Action OnPlayerHealed;
        public static event Action<int> OnCoinsChanged;
        public static event Action OnStealthKill;
        public static event Action OnAlarmRaised;
        public static event Action OnAbilitiesChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnPlayerHPChanged = null;
            OnPlayerHit = null;
            OnPlayerHiddenChanged = null;
            OnGuardKilled = null;
            OnLevelStarted = null;
            OnLevelCleared = null;
            OnLevelFailed = null;
            OnGamePausedChanged = null;
            OnPlayerSpotted = null;
            OnPlayerHealed = null;
            OnCoinsChanged = null;
            OnStealthKill = null;
            OnAlarmRaised = null;
            OnAbilitiesChanged = null;
        }

        public static void RaisePlayerHPChanged(int currentHP, int maxHP) => OnPlayerHPChanged?.Invoke(currentHP, maxHP);
        public static void RaisePlayerHit(int damage) => OnPlayerHit?.Invoke(damage);
        public static void RaisePlayerHiddenChanged(bool isHidden) => OnPlayerHiddenChanged?.Invoke(isHidden);
        public static void RaiseGuardKilled(bool isBoss) => OnGuardKilled?.Invoke(isBoss);
        public static void RaiseLevelStarted(int levelNumber) => OnLevelStarted?.Invoke(levelNumber);
        public static void RaiseLevelCleared(int levelNumber) => OnLevelCleared?.Invoke(levelNumber);
        public static void RaiseLevelFailed(FailReason reason) => OnLevelFailed?.Invoke(reason);
        public static void RaiseGamePausedChanged(bool isPaused) => OnGamePausedChanged?.Invoke(isPaused);
        public static void RaisePlayerSpotted() => OnPlayerSpotted?.Invoke();
        public static void RaisePlayerHealed() => OnPlayerHealed?.Invoke();
        public static void RaiseCoinsChanged(int balance) => OnCoinsChanged?.Invoke(balance);
        public static void RaiseStealthKill() => OnStealthKill?.Invoke();
        public static void RaiseAlarmRaised() => OnAlarmRaised?.Invoke();
        public static void RaiseAbilitiesChanged() => OnAbilitiesChanged?.Invoke();
    }
}
