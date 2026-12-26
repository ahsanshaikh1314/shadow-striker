using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>A floor plate that powers down the turrets wired to it when the player steps on it.</summary>
    public class TurretSwitch : MonoBehaviour, IResettable
    {
        private const float StepRadius = 0.8f;

        [SerializeField] private TurretHazard[] turrets = new TurretHazard[0];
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
            Light(usedMaterial);
            foreach (TurretHazard turret in turrets)
            {
                if (turret != null) turret.PowerDown(float.MaxValue);
            }
        }

        public void ResetState()
        {
            _used = false;
            Light(liveMaterial);
        }

        // The plate and the wires drawn from it, which are all that hangs under it, go dark and come on together.
        private void Light(Material material)
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.sharedMaterial = material;
        }
    }
}
