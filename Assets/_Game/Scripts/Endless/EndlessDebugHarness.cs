#if UNITY_EDITOR
using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowStrike.Endless
{
    public class EndlessDebugHarness : MonoBehaviour
    {
        [SerializeField] private EndlessProgressionController progression;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private PlayerController player;

        private void Awake()
        {
            if (progression == null) progression = FindAnyObjectByType<EndlessProgressionController>();
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.f1Key.wasPressedThisFrame && progression != null)
            {
                progression.GrantXP(progression.XPToNextLevel);
            }
            else if (kb.f2Key.wasPressedThisFrame && streamer != null)
            {
                streamer.WarpToNextBossArena();
            }
            else if (kb.f3Key.wasPressedThisFrame && player != null)
            {
                player.TakeDamage(25);
            }
            else if (kb.f4Key.wasPressedThisFrame)
            {
                ShadowStrike.Guards.AlarmNet.Raise(player.transform.position, player.transform.position);
            }
            else if (kb.f5Key.wasPressedThisFrame && streamer != null)
            {
                streamer.TryPerformOriginShift(force: true);
            }
            else if (kb.f6Key.wasPressedThisFrame)
            {
                FindAnyObjectByType<ShadowStormController>()?.SkipToNextStage();
            }
            else if (kb.f7Key.wasPressedThisFrame && streamer != null && streamer.CurrentRoom != null)
            {
                streamer.CurrentRoom.OpenGate();
            }
            else if (kb.f8Key.wasPressedThisFrame && streamer != null)
            {
                streamer.WarpToNextZone();
            }
        }
    }
}
#endif

