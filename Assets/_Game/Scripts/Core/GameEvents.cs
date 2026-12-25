using System;
using ShadowStrike.Guards;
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
        public static event Action OnLeaving; // the player is on the way out to the menu
        public static event Action OnAbilitiesChanged;
        public static event Action<GuardBase, int, bool> OnGuardDamaged; // guard, damage, struck unaware
        public static event Action<GuardBase, bool> OnGuardDefeated;     // guard, struck unaware; follows OnGuardKilled
        public static event Action<Vector3> OnBoltCalled;                // a champion calls lightning on a spot
        public static event Action<int> OnPlayerPoisoned;                // health poison has just taken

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
            OnLeaving = null;
            OnAbilitiesChanged = null;
            OnGuardDamaged = null;
            OnGuardDefeated = null;
            OnBoltCalled = null;
            OnPlayerPoisoned = null;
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
        public static void RaiseLeaving() => OnLeaving?.Invoke();
        public static void RaiseAlarmRaised() => OnAlarmRaised?.Invoke();
        public static void RaiseAbilitiesChanged() => OnAbilitiesChanged?.Invoke();
        public static void RaiseGuardDamaged(GuardBase guard, int damage, bool ambush) => OnGuardDamaged?.Invoke(guard, damage, ambush);
        public static void RaisePlayerPoisoned(int damage) => OnPlayerPoisoned?.Invoke(damage);
        public static void RaiseBoltCalled(Vector3 at) => OnBoltCalled?.Invoke(at);
        public static void RaiseGuardDefeated(GuardBase guard, bool ambush) => OnGuardDefeated?.Invoke(guard, ambush);
    }
}
