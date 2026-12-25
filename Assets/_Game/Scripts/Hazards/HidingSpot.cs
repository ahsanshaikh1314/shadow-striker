using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>
    /// Hiding spot trigger. While inside, the player is hidden from VisionSensor checks and can strike
    /// a guard that comes close, from any side. A ring round the leaves shows that it is in use.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HidingSpot : MonoBehaviour, IResettable
    {
        [Header("Feedback")]
        [SerializeField] private GameObject activeHighlight;

        private PlayerController _occupant;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            col.isTrigger = true;

            if (activeHighlight != null)
            {
                activeHighlight.SetActive(false);
            }
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
        }

        private void OnDisable()
        {
            ForceEvictOccupant();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                return;
            }

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null && _occupant != player)
            {
                _occupant = player;
                _occupant.EnterHidingSpot();
                SetHighlight(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                return;
            }

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null && _occupant == player)
            {
                _occupant.ExitHidingSpot();
                _occupant = null;
                SetHighlight(false);
            }
        }

        public void ForceEvictOccupant()
        {
            if (_occupant != null)
            {
                _occupant.ExitHidingSpot();
                _occupant = null;
            }
            SetHighlight(false);
        }

        public void ResetState()
        {
            ForceEvictOccupant();
        }

        private void SetHighlight(bool active)
        {
            if (activeHighlight != null && activeHighlight.activeSelf != active)
            {
                activeHighlight.SetActive(active);
            }
        }
    }
}
