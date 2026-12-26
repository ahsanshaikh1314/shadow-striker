using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A false Puppeteer. It walks and throws like the real one but leaves no footprints. Strike it and it falls apart,
    /// leaving a bomb: no kill, no experience, no streak.
    /// </summary>
    public class PuppetCopy : GuardBase
    {
        private const float WalkSpeed = 2.2f;
        private const float BombRadius = 1.6f;
        private const float Fuse = 1f;
        private const int BombDamage = 18;

        [SerializeField] private Material bombMaterial;

        // Planned on the next step: a copy just brought out still has its first reset to come.
        private Vector3? _goal;
        private float _facing;

        public override bool IgnoresBlasts => true;
        public bool IsUp => gameObject.activeSelf;
        protected override bool IsBusy => true;
        protected override bool HoldsPosition => true;
        protected override bool CanBeAutoKilled() => true;

        protected override void Awake()
        {
            base.Awake();
            if (visionConeVisual != null) visionConeVisual.Mute();
        }

        public void Deploy(Vector3 at)
        {
            gameObject.SetActive(true);
            RebindSpawnPose(new Vector3(at.x, transform.position.y, at.z), Quaternion.Euler(0f, 180f, 0f));
            SetHealth(1);
            ResetState();
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.7f, 0.4f, 0.9f, 1f), 8, 0.6f);
        }

        public void WalkTo(Vector3 goal) => _goal = goal;

        /// <summary>Goes through a motion with nothing behind it.</summary>
        public void Pretend(string trigger)
        {
            if (CharacterAnimator != null) CharacterAnimator.SetTrigger(trigger);
        }

        /// <summary>Squares up to the player for a while, as if about to throw the hook.</summary>
        public void Face(float seconds) => _facing = seconds;

        public void MoveTo(Vector3 at) => transform.position = new Vector3(at.x, transform.position.y, at.z);

        /// <summary>Held still along with the real one; a stun of its own would give the game away.</summary>
        public void Freeze(float seconds) => Hold(seconds);
        public override void Daze(float seconds) { }

        public void Collapse()
        {
            if (!IsUp) return;
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.7f, 0.4f, 0.9f, 1f), 10, 0.6f);
            gameObject.SetActive(false);
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            CurrentState = GuardState.Attack;
            if (_goal != null)
            {
                PlanPathTo(_goal.Value);
                _goal = null;
            }
            // Like the real one it loses sight of a hidden player, and does not turn to follow them.
            bool sees = Player != null && !Player.IsHidden;
            if (_facing > 0f && Player != null)
            {
                _facing -= deltaTime;
                if (sees) RotateTowardPosition(Player.transform.position, 360f, deltaTime);
                return;
            }
            if (!FollowPath(WalkSpeed, true, deltaTime) && sees) RotateTowardPosition(Player.transform.position, 90f, deltaTime);
        }

        public override void TakeHit(int damage)
        {
            if (!IsUp) return;
            ResetDyingState();
            Bomb.Throw(this, transform.position, BombRadius, Fuse, BombDamage, telegraphMaterial, bombMaterial);
            Collapse();
        }

        public override void Jolt(int damage, Vector3 from, float seconds) => TakeHit(damage);
        public override void Sap(int damage, Vector3 from) { }
        public override void Stun(float seconds) { }
    }
}
