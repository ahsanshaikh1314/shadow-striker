using System.Collections;
using ShadowStrike.Core;
using ShadowStrike.Player;
using TMPro;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Coins on the floor. They go into the wallet the moment they are picked up, and each one pays
    /// once ever, so restarting cannot farm them.
    /// </summary>
    public class CoinPickup : MonoBehaviour, IResettable
    {
        public const int Value = 5;
        private const float PickupRadius = 0.8f;
        private const float PopupSeconds = 0.9f;
        private const float PopupRise = 1.2f;

        [SerializeField] private int index;
        [SerializeField] private GameObject visual;
        [SerializeField] private TMP_Text popup;

        private PlayerController _player;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            ResetState();
        }

        private void Update()
        {
            if (!visual.activeSelf || _player == null || _player.IsDead
                || GameManager.Instance == null || !GameManager.Instance.IsInputActive)
            {
                return;
            }

            visual.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= PickupRadius * PickupRadius)
            {
                GameManager.Instance.CollectPickup(index);
                visual.SetActive(false);
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 4, 0.25f);
                if (popup != null) StartCoroutine(ShowPopup());
            }
        }

        // "+5" rising and fading over the spot.
        private IEnumerator ShowPopup()
        {
            popup.gameObject.SetActive(true);
            popup.text = $"+{Value}";
            Camera view = Camera.main;
            Vector3 from = transform.position + Vector3.up * 1.6f;
            for (float time = 0f; time < PopupSeconds; time += Time.deltaTime)
            {
                float t = time / PopupSeconds;
                popup.transform.position = from + Vector3.up * (PopupRise * t);
                if (view != null) popup.transform.rotation = view.transform.rotation;
                popup.alpha = 1f - t * t;
                yield return null;
            }
            popup.gameObject.SetActive(false);
        }

        public void ResetState()
        {
            StopAllCoroutines();
            if (popup != null) popup.gameObject.SetActive(false);
            int level = GameManager.Instance != null ? GameManager.Instance.CurrentLevelNumber : 0;
            visual.SetActive((LevelProgress.GetPickups(level) & (1 << index)) == 0);
        }
    }
}
