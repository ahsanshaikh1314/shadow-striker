using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using ShadowStrike.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Runs the tutorial: one thing to learn at a time down a corridor, each behind a gate that opens once the one
    /// before is done, and at the end a word about the cards of endless mode. It can be left at any time, by the
    /// SKIP button or F9. The player cannot fall here. The scene is laid out by TutorialBuilder.
    /// </summary>
    [DefaultExecutionOrder(100)] // after GameManager, which starts the clock
    public class TutorialDirector : MonoBehaviour
    {
        private enum Step { Intro, Move, Strike, Steam, Chime, Dash, Super, Cards }

        private const float MovedFar = 3.5f;   // metres walked before the first gate opens
        private const float CardsAfter = 1.4f; // seconds to watch the super land

        [Header("The corridor")]
        [Tooltip("Opened in turn, as Move, Strike, Steam, Chime and Dash are done.")]
        [SerializeField] private GameObject[] gates = new GameObject[0];
        [SerializeField] private GuardBase strikeGuard;
        [SerializeField] private GuardBase steamGuard;
        [SerializeField] private GuardBase chimeGuard;
        [SerializeField] private GuardBase[] superGuards = new GuardBase[0];
        [SerializeField] private Transform beam;

        [Header("What is said")]
        [SerializeField] private GameObject prompt;
        [SerializeField] private TMP_Text promptTitle;
        [SerializeField] private TMP_Text promptLine;
        [Tooltip("A ring put round the button to press.")]
        [SerializeField] private RectTransform pointer;
        [SerializeField] private RectTransform chimeButton;
        [SerializeField] private RectTransform dashButton;
        [SerializeField] private RectTransform superButton;

        [Header("Pages")]
        [SerializeField] private GameObject introPage;
        [SerializeField] private GameObject cardsPage;
        [SerializeField] private Button beginButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button skipButton;

        private PlayerController _player;
        private PlayerAbilities _abilities;
        private PlayerDash _dash;
        private Step _step;
        private Vector3 _from;
        private bool _dashed;
        private int _charges;
        private float _wait;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _abilities = _player.GetComponent<PlayerAbilities>();
            _dash = _player.GetComponent<PlayerDash>();
            if (_dash != null) _dash.Ended += HandleDashed;
            beginButton.onClick.AddListener(Begin);
            playButton.onClick.AddListener(Leave);
            skipButton.onClick.AddListener(Leave);

            _step = Step.Intro;
            prompt.SetActive(false);
            pointer.gameObject.SetActive(false);
            cardsPage.SetActive(false);
            introPage.SetActive(true);
            GameManager.Instance?.SetModalSuspended(true);
        }

        private void OnDestroy()
        {
            if (_dash != null) _dash.Ended -= HandleDashed;
        }

        private void HandleDashed(Vector3 from, Vector3 to, System.Collections.Generic.IReadOnlyList<GuardBase> passed) => _dashed = true;

        private void Begin()
        {
            introPage.SetActive(false);
            GameManager.Instance?.SetModalSuspended(false);
            Enter(Step.Move);
        }

        // Out of the tutorial for good, and into the game it was for.
        private void Leave()
        {
            TutorialProgress.MarkDone();
            GameManager.Instance?.SetModalSuspended(false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded("EndlessMode") ? "EndlessMode" : "MainMenu");
        }

        private void Enter(Step step)
        {
            _step = step;
            prompt.SetActive(false);
            prompt.SetActive(step != Step.Cards); // off and on again, so that each new word pops in
            switch (step)
            {
                case Step.Move:
                    _from = _player.transform.position;
                    Say("MOVE", "Drag anywhere low to walk");
                    break;
                case Step.Strike:
                    Say("STRIKE", "Walk up behind him. You strike by yourself");
                    break;
                case Step.Steam:
                    Say("STEAM", "Stand in the steam: no one can see you");
                    break;
                case Step.Chime:
                    _abilities.Restore(2, _abilities.Meter);
                    _charges = _abilities.Charges;
                    Say("CHIME", "Drag the bell to one side of him, let go");
                    break;
                case Step.Dash:
                    _dashed = false;
                    Say("DASH", "Dash through the beam. Nothing touches you");
                    break;
                case Step.Super:
                    _abilities.FillMeter();
                    Say("SUPER", "Unseen kills charge it. Get close and tap");
                    break;
                case Step.Cards:
                    _wait = CardsAfter;
                    break;
            }
            Point(step == Step.Chime ? chimeButton : step == Step.Dash ? dashButton : step == Step.Super ? superButton : null);
        }

        private void Say(string title, string line)
        {
            promptTitle.text = title;
            promptLine.text = line;
        }

        private void Point(RectTransform at)
        {
            pointer.gameObject.SetActive(at != null);
            if (at != null) pointer.position = at.position;
        }

        private void Open(int gate)
        {
            if (gate >= gates.Length || gates[gate] == null) return;
            CharacterVfxHelper.SpawnSmokePuff(gates[gate].transform.position, new Color(0.4f, 0.95f, 0.88f, 1f), 14, 1.2f);
            gates[gate].SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                Leave();
                return;
            }
            if (pointer.gameObject.activeSelf)
            {
                pointer.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            if (_step == Step.Intro || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;

            // Nobody falls while learning.
            if (_player.CurrentHP <= _player.MaxHP / 2) _player.RestoreHealth(_player.MaxHP, _player.MaxHP);

            switch (_step)
            {
                case Step.Move:
                    if ((_player.transform.position - _from).magnitude < MovedFar) return;
                    Open(0);
                    Enter(Step.Strike);
                    break;

                case Step.Strike:
                    if (!Down(strikeGuard)) return;
                    Open(1);
                    Enter(Step.Steam);
                    break;

                case Step.Steam:
                    if (!Down(steamGuard))
                    {
                        Say("STEAM", _player.IsHidden ? "Wait here. Strike as he passes" : "Stand in the steam: no one can see you");
                        return;
                    }
                    Open(2);
                    Enter(Step.Chime);
                    break;

                case Step.Chime:
                    if (!Down(chimeGuard))
                    {
                        if (GuardBase.AnyoneAware) Say("SEEN!", "Break away. The chime needs you unseen");
                        else if (_abilities.Charges < _charges) Say("NOW", "He went to look. Take his back");
                        else Say("CHIME", "Drag the bell to one side of him, let go");
                        if (_abilities.Charges == 0) _abilities.AddCharge(); // there is always another to try with
                        return;
                    }
                    Open(3);
                    Enter(Step.Dash);
                    break;

                case Step.Dash:
                    if (beam != null && _player.transform.position.z < beam.position.z + 0.8f) return;
                    if (!_dashed)
                    {
                        Say("DASH", "Now try the dash button");
                        return;
                    }
                    Open(4);
                    Enter(Step.Super);
                    break;

                case Step.Super:
                    bool used = _abilities.Meter < PlayerAbilities.MeterFull && !_abilities.Casting;
                    if (!used && !System.Array.TrueForAll(superGuards, Down)) return;
                    Enter(Step.Cards);
                    Point(null);
                    break;

                case Step.Cards:
                    _wait -= Time.deltaTime;
                    if (_wait > 0f || _abilities.Casting || cardsPage.activeSelf) return;
                    cardsPage.SetActive(true);
                    skipButton.gameObject.SetActive(false);
                    GameManager.Instance?.SetModalSuspended(true);
                    break;
            }
        }

        private static bool Down(GuardBase guard) => guard == null || guard.CurrentState == GuardState.Dead;
    }
}
