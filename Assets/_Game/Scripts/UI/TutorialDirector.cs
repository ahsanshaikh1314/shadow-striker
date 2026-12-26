using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using ShadowStrike.Progress;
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
    ///
    /// No lesson can be skipped over, spent early or lost for good: each ability stays locked until its lesson, each
    /// guard can only be struck the way it is there to teach (from the steam, after the chime, or by the super
    /// alone), every lesson starts with its guard at its post and the alarm quiet, and a player who is seen for
    /// too long is put back at the door to try again.
    /// </summary>
    [DefaultExecutionOrder(100)] // after GameManager, which starts the clock
    public class TutorialDirector : MonoBehaviour
    {
        private enum Step { Intro, Move, Strike, Steam, Chime, Dash, Super, Cards }

        private const float MovedFar = 3.5f;   // metres walked before the first gate opens
        private const float CardsAfter = 1.4f; // seconds to watch the super land
        private const float HeardWithin = 1.5f; // of a throw, after which he plainly did not hear it
        private const float LookFor = 9f;       // a lured guard waits this long at the noise
        private const float LeaveAlone = 3f;    // nearer than this, the player is coming for him: he stays lured
        private const float SeenFor = 2.5f;     // being seen this long starts the lesson over
        private const float ChasedFor = 4f;     // longer where getting to the steam is the way out
        private const float IntoTheRoom = 1.4f; // past its gate, where a lesson is started over from
        private const float Locked = 0.28f;     // how faint a button is before its lesson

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
        private bool _lured;    // the chime has drawn its guard off, which is what lets him be struck
        private bool _wentBack; // and he has since returned to his post
        private float _thrownAt;
        private float _seen;    // how long, without a break, the lesson's guard has been on to the player
        private float _retried; // while this runs, what is said is that the lesson has started over

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _abilities = _player.GetComponent<PlayerAbilities>();
            _dash = _player.GetComponent<PlayerDash>();
            if (_dash != null) _dash.Ended += HandleDashed;
            if (steamGuard != null) steamGuard.StrikeRule = () => _player.IsHidden;
            if (chimeGuard != null) chimeGuard.StrikeRule = () => _lured;
            foreach (GuardBase guard in superGuards) if (guard != null) guard.StrikeRule = () => false;
            // The super of a run takes one guard. The lesson's takes all three, so none is left standing.
            _abilities.Lesson = SuperType.ShadowFlurry;
            RunModifiers.Active.AnySide = true; // strikes as in a normal run, from the front as well
            // Nothing can be spent before it has been taught.
            Allow(chimeButton, false);
            Allow(dashButton, false);
            Allow(superButton, false);
            if (_dash != null) _dash.enabled = false;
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
            RunModifiers.Active.AnySide = false;
        }

        // Only a dash that goes through the beam counts.
        private void HandleDashed(Vector3 from, Vector3 to, System.Collections.Generic.IReadOnlyList<GuardBase> passed)
        {
            if (beam != null && (from.z - beam.position.z) * (to.z - beam.position.z) < 0f) _dashed = true;
        }

        // A locked button shows faintly and takes no finger.
        private static void Allow(RectTransform button, bool allowed)
        {
            if (button == null) return;
            if (!button.TryGetComponent(out CanvasGroup group)) group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = allowed ? 1f : Locked;
            group.interactable = allowed;
            group.blocksRaycasts = allowed;
        }

        // Every guard still standing back at its post with nothing on its mind, and the alarm quiet. All of them,
        // as a shout brings guards from the next room too.
        private static void Settle()
        {
            AlarmNet.Reset();
            foreach (GuardBase guard in GuardBase.All) if (!Down(guard)) guard.ResetState();
        }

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
            _seen = _retried = 0f;
            prompt.SetActive(false);
            prompt.SetActive(step != Step.Cards); // off and on again, so that each new word pops in
            switch (step)
            {
                case Step.Move:
                    _from = _player.transform.position;
                    Say("MOVE", "Drag the bottom of the screen to move");
                    break;
                case Step.Strike:
                    Settle();
                    Say("STRIKE", "Walk up to him. Your strike is automatic");
                    break;
                case Step.Steam:
                    Settle();
                    Say("STEAM", "Stand in the steam. No one can see you there");
                    break;
                case Step.Chime:
                    Settle();
                    Allow(chimeButton, true);
                    _abilities.Restore(2, _abilities.Meter);
                    _charges = _abilities.Charges;
                    _thrownAt = -1f;
                    _lured = _wentBack = false;
                    Say("CHIME", "Throw a chime beside him: drag the bell button");
                    break;
                case Step.Dash:
                    Settle();
                    Allow(dashButton, true);
                    if (_dash != null) _dash.enabled = true;
                    _dashed = false;
                    Say("DASH", "Dash through the beam. You're safe while dashing");
                    break;
                case Step.Super:
                    Settle();
                    Allow(superButton, true);
                    _abilities.FillMeter();
                    Say("SUPER", "Unseen kills charge your super. Get close and tap");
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
                bool paused = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;
                pointer.localScale = paused ? Vector3.zero : Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            if (_step == Step.Intro || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            _retried -= Time.deltaTime;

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
                    if (!Down(strikeGuard))
                    {
                        if (Retry(strikeGuard, 0, SeenFor, "Get to him before he raises the alarm")) return;
                        if (_retried <= 0f) Say("STRIKE", "Walk up to him. Your strike is automatic");
                        return;
                    }
                    Open(1);
                    Enter(Step.Steam);
                    break;

                case Step.Steam:
                    if (!Down(steamGuard))
                    {
                        if (Retry(steamGuard, 1, ChasedFor, "Get into the steam before he sees you") || _retried > 0f) return;
                        if (_player.IsHidden) Say("STEAM", "Wait here and strike as he walks past");
                        else if (GuardBase.AnyoneAware) Say("SEEN!", "Get into the steam and he'll lose you");
                        else Say("STEAM", "Stand in the steam. You can only strike him from there");
                        return;
                    }
                    Open(2);
                    Enter(Step.Chime);
                    break;

                case Step.Chime:
                    if (!Down(chimeGuard))
                    {
                        Chime();
                        return;
                    }
                    Open(3);
                    Enter(Step.Dash);
                    break;

                case Step.Dash:
                    bool past = beam == null || _player.transform.position.z > beam.position.z + 0.8f;
                    if (!_dashed || !past)
                    {
                        if (_dashed) Say("DASH", "Nice! Keep going");
                        else if (past) Say("DASH", "Go back and dash through the beam");
                        else Say("DASH", "Dash through the beam. You're safe while dashing");
                        return;
                    }
                    Open(4);
                    Enter(Step.Super);
                    break;

                case Step.Super:
                    if (_abilities.Casting) return;
                    if (System.Array.TrueForAll(superGuards, Down))
                    {
                        Enter(Step.Cards);
                        return;
                    }
                    // Cast from too far off to reach them all: it is given again.
                    if (_abilities.Meter < PlayerAbilities.MeterFull)
                    {
                        _abilities.FillMeter();
                        Say("SUPER", "Tap again to finish off the others");
                    }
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

        // What is said follows what the guard is doing, so that it is never about something already past.
        private void Chime()
        {
            if (_abilities.Charges < _charges) _thrownAt = Time.time; // a stone has just left the hand
            if (_abilities.Charges == 0) _abilities.AddCharge();       // there is always another to try with
            _charges = _abilities.Charges;

            if (Retry(chimeGuard, 2, SeenFor, "Stay back, and throw a chime beside him"))
            {
                _lured = _wentBack = false;
                _thrownAt = -1f;
                return;
            }
            if (chimeGuard.IsInvestigating)
            {
                if (!_lured) chimeGuard.KeepLooking(LookFor);
                _lured = true;
                _wentBack = false;
            }
            else if (_lured && chimeGuard.IsIdle && (_player.transform.position - chimeGuard.transform.position).magnitude > LeaveAlone)
            {
                // He is at his post again, watching the way: the bell has to be rung afresh.
                _lured = false;
                _wentBack = true;
                _thrownAt = -1f;
            }

            Point(_lured ? null : chimeButton);
            if (_retried > 0f) return;
            if (_lured) Say("NOW!", chimeGuard.IsInvestigating ? "He's checking the noise. Go and strike him" : "Walk up and strike him");
            else if (GuardBase.AnyoneAware) Say("SEEN!", "Get out of sight. You can't throw while seen");
            else if (_thrownAt >= 0f)
            {
                if (Time.time - _thrownAt > HeardWithin) Say("CHIME", "He didn't hear that. Throw it closer");
            }
            else if (_wentBack) Say("CHIME", "He went back. Throw another chime");
            else Say("CHIME", "Throw a chime beside him: drag the bell button");
        }

        // A lesson that has gone wrong starts over: a guard who has been on to the player too long goes home, and the
        // player is set back inside the gate. Without this a chase in a small room has no end.
        private bool Retry(GuardBase guard, int gate, float after, string how)
        {
            bool onto = GuardBase.AnyoneAware && !_player.IsHidden && !guard.IsKilledOrDying;
            _seen = onto ? _seen + Time.deltaTime : 0f;
            if (_seen < after) return false;

            _seen = 0f;
            _retried = 2.5f;
            CharacterVfxHelper.SpawnSmokePuff(_player.transform.position, new Color(0.4f, 0.95f, 0.88f, 1f), 10, 0.6f);
            Settle();
            Vector3 door = gates[gate].transform.position;
            _player.TeleportTo(new Vector3(door.x, _player.transform.position.y, door.z + IntoTheRoom));
            _player.RestoreHealth(_player.MaxHP, _player.MaxHP);
            Say("SEEN!", how);
            prompt.SetActive(false);
            prompt.SetActive(true);
            return true;
        }

        private static bool Down(GuardBase guard) => guard == null || guard.CurrentState == GuardState.Dead;
    }
}
