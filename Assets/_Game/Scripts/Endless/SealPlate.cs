using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>A golden floor plate that breaks the room's seal: the quiet answer to a sealed gate.</summary>
    public class SealPlate : MonoBehaviour
    {
        private const float StepRadius = 0.8f;

        [SerializeField] private Material liveMaterial;
        [SerializeField] private Material usedMaterial;

        private PlayerController _player;

        public bool IsPressed { get; private set; }

        private void Awake() => _player = FindAnyObjectByType<PlayerController>();

        public void Rearm()
        {
            IsPressed = false;
            Light(liveMaterial);
        }

        // The plate and the line to the gate, which are all that hangs under it, go dull and shine together.
        private void Light(Material material)
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.sharedMaterial = material;
        }

        private void Update()
        {
            if (IsPressed || _player == null || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > StepRadius * StepRadius) return;
            IsPressed = true;
            Light(usedMaterial);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 8, 0.7f);
        }
    }
}
