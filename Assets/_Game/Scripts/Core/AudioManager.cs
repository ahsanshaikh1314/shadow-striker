using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Lightweight audio hook listening to GameEvents for gameplay SFX and looping BGM.
    /// Safe when clips are left unassigned during early greybox milestones.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;

        [Header("Clips")]
        [SerializeField] private AudioClip musicLoop;
        [SerializeField] private AudioClip killClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip failClip;
        [SerializeField] private AudioClip spottedClip;
        [SerializeField] private AudioClip healClip;

        private void Awake()
        {
            if (musicSource != null && musicLoop != null && !musicSource.isPlaying)
            {
                musicSource.clip = musicLoop;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
            GameEvents.OnPlayerSpotted += HandlePlayerSpotted;
            GameEvents.OnPlayerHealed += HandlePlayerHealed;
            GameEvents.OnPlayerHit += HandlePlayerHit;
            GameEvents.OnLevelCleared += HandleLevelCleared;
            GameEvents.OnLevelFailed += HandleLevelFailed;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
            GameEvents.OnPlayerSpotted -= HandlePlayerSpotted;
            GameEvents.OnPlayerHealed -= HandlePlayerHealed;
            GameEvents.OnPlayerHit -= HandlePlayerHit;
            GameEvents.OnLevelCleared -= HandleLevelCleared;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
        }

        private void HandleGuardKilled(bool isBoss) => PlaySfx(killClip);
        private void HandlePlayerSpotted() => PlaySfx(spottedClip);
        private void HandlePlayerHealed() => PlaySfx(healClip);
        private void HandlePlayerHit(int damage) => PlaySfx(hitClip);
        private void HandleLevelCleared(int levelNumber) => PlaySfx(winClip);
        private void HandleLevelFailed(FailReason reason) => PlaySfx(failClip);

        public void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
