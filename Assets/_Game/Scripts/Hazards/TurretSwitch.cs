using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>A floor plate that powers down the turrets wired to it when the player steps on it.</summary>
    public class TurretSwitch : MonoBehaviour, IResettable
    {
        private const float StepRadius = 0.8f;
        private const float EndlessOffSeconds = 10f;

        [SerializeField] private TurretHazard[] turrets = new TurretHazard[0];
        [SerializeField] private Renderer plate;
        [SerializeField] private Material liveMaterial;
        [SerializeField] private Material usedMaterial;

        private PlayerController _player;
        private bool _used;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            GameManager.Instance?.RegisterResettable(this);
        }

        private void Update()
        {
            if (_used || _player == null || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;

            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > StepRadius * StepRadius) return;

            _used = true;
            if (plate != null) plate.sharedMaterial = usedMaterial;
            // Endless chunks come round again, so there the power only stays off for a while.
            float seconds = RunModifiers.Active.IsEndlessMode ? EndlessOffSeconds : float.MaxValue;
            foreach (TurretHazard turret in turrets)
            {
                if (turret != null) turret.PowerDown(seconds);
            }
        }

        public void ResetState()
        {
            _used = false;
            if (plate != null) plate.sharedMaterial = liveMaterial;
        }
    }
}
