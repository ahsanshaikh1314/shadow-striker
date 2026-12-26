using System;
using ShadowStrike.Core;
using ShadowStrike.Player;
using TMPro;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>A prize floating over a stand. Walking up to it takes it.</summary>
    public class RewardPedestal : MonoBehaviour
    {
        private const float Reach = 1.1f;

        [SerializeField] private Transform hover;
        [SerializeField] private GameObject[] icons = new GameObject[0]; // in the order of RewardType, then a card's rank
        [SerializeField] private TextMeshPro label;

        private PlayerController _player;
        private Action _taken;

        public const int RankIcon = 5;
        public bool IsOffering => _taken != null;

        private void Awake() => _player = FindAnyObjectByType<PlayerController>();

        public void Offer(int icon, string text, Color colour, Action taken)
        {
            gameObject.SetActive(true);
            _taken = taken;
            for (int i = 0; i < icons.Length; i++) icons[i].SetActive(i == icon);
            label.text = text;
            label.color = colour;
        }

        public void Withdraw()
        {
            _taken = null;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_taken == null || _player == null || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            hover.localPosition = Vector3.up * (1.1f + 0.12f * Mathf.Sin(Time.time * 2.4f));
            hover.Rotate(0f, 80f * Time.deltaTime, 0f, Space.World);

            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > Reach * Reach) return;
            Action taken = _taken;
            CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up * 0.8f, label.color, 10, 0.8f);
            Withdraw();
            EndlessEvents.RaisePrizeTaken();
            taken();
        }

        public static string NameOf(RewardType reward)
        {
            switch (reward)
            {
                case RewardType.Heal: return "HEAL";
                case RewardType.Experience: return "BONUS XP";
                case RewardType.RareCard: return "RARE CARD";
                case RewardType.School: return "CARDS"; // of a school, which the fork names
                default: return "FULL SUPER";
            }
        }

        public static Color ColourOf(RewardType reward)
        {
            switch (reward)
            {
                case RewardType.Heal: return new Color(0.35f, 0.95f, 0.5f, 1f);
                case RewardType.Experience: return new Color(0.68f, 0.58f, 1f, 1f);
                case RewardType.RareCard: return new Color(1f, 0.8f, 0.3f, 1f);
                default: return new Color(0.35f, 0.95f, 0.9f, 1f);
            }
        }
    }
}
