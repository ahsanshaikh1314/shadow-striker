using System;
using ShadowStrike.Core;
using ShadowStrike.Level;
using ShadowStrike.Player;
using TMPro;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Two doors, each with its prize written over it. Stepping through one shuts the other for good. The
    /// prize waits at the far end, behind however many guards that side asks for.
    /// </summary>
    public class ForkRoom : MonoBehaviour
    {
        [Serializable]
        public sealed class Side
        {
            public EndlessGate door;
            public EndlessGate exit;
            public Rect floor;      // the lane, in the room's own x and z
            public TextMeshPro sign;
        }

        [SerializeField] private Side[] sides = new Side[0];
        [SerializeField] private RewardPedestal prize;

        private EndlessChunkInstance _room;
        private PlayerController _player;
        private EndlessProgressionController _progression;
        private NavGrid _nav;
        private readonly RewardType[] _rewards = new RewardType[2];
        private readonly CardSchool[] _schools = new CardSchool[2];

        /// <summary>The side taken, or -1 while both are open.</summary>
        public int Chosen { get; private set; } = -1;
        public bool PrizeTaken { get; private set; }

        private void Awake()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _progression = FindAnyObjectByType<EndlessProgressionController>();
            _nav = GetComponentInChildren<NavGrid>(true);
        }

        public void Begin(EndlessChunkInstance room, System.Random rng)
        {
            _room = room;
            Chosen = -1;
            PrizeTaken = false;
            prize.Withdraw();
            for (int i = 0; i < sides.Length; i++)
            {
                RewardType[] choices = room.Definition.lanes[i].rewards;
                _rewards[i] = choices[rng.Next(choices.Length)];
                _schools[i] = CardCatalog.Masters[rng.Next(CardCatalog.Masters.Length)];
                int seal = room.SealOf(i);
                sides[i].door.Shut(0);
                sides[i].door.Open(burst: false);
                sides[i].exit.Shut(seal);
                sides[i].sign.color = ColourOf(i);
                sides[i].sign.text = NameOf(i)
                    + (seal > 0 ? $"\n<size=62%><color=#FF8A7A>{seal} TO KILL</color></size>" : "\n<size=62%><color=#C8D4EA>SNEAK PAST</color></size>");
            }
        }

        private void Update()
        {
            if (_room == null || _player == null || PrizeTaken || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            if (Chosen < 0)
            {
                Vector2 at = _room.ToRoom(_player.transform.position);
                for (int i = 0; i < sides.Length; i++)
                {
                    if (sides[i].floor.Contains(at)) Choose(i);
                }
                return;
            }
            EndlessGate exit = sides[Chosen].exit;
            if (exit.IsOpen) return;
            int owed = _room.Owed(Chosen);
            exit.ShowOwed(owed);
            if (owed > 0) return;
            exit.Open(burst: true);
            EndlessEvents.RaiseGateOpened(_room);
            if (_nav != null) _nav.Rebuild();
        }

        private void Choose(int side)
        {
            Chosen = side;
            sides[1 - side].door.Shut(0);
            if (_nav != null) _nav.Rebuild();
            prize.Offer((int)_rewards[side], NameOf(side), ColourOf(side), () => Take(side));
            _room.ObjectiveChanged();
        }

        private void Take(int side)
        {
            PrizeTaken = true;
            if (_progression == null) return;
            if (_rewards[side] == RewardType.School) _progression.PromiseSchool(_schools[side]);
            else _progression.Give(_rewards[side], prize.transform.position);
        }

        private string NameOf(int side) => _rewards[side] == RewardType.School
            ? $"{CardCatalog.NameOf(_schools[side])} CARDS"
            : RewardPedestal.NameOf(_rewards[side]);

        private Color ColourOf(int side) => _rewards[side] == RewardType.School
            ? CardCatalog.ColourOf(_schools[side])
            : RewardPedestal.ColourOf(_rewards[side]);
    }
}
