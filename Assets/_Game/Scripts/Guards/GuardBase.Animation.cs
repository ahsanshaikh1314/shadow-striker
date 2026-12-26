using UnityEngine;

namespace ShadowStrike.Guards
{
    // How a guard's legs, chest and head follow what it actually does.
    public abstract partial class GuardBase
    {
        private static readonly int AnimMovingHash = Animator.StringToHash("Moving");
        private static readonly int AnimMoveXHash = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int AnimCadenceHash = Animator.StringToHash("Cadence");
        // Ground the running and sidestepping clips cover at their own pace, in metres a second.
        private const float RunClipSpeed = 3.8f;
        private const float SideClipSpeed = 1.7f;
        private float _stepHeading;
        private float _stepLength;
        private bool _shuffling;
        private bool _bonesFound;
        private Transform _chest;
        private Transform _head;

        // The legs follow how the guard actually moved, whatever moved it.
        protected virtual void LateUpdate()
        {
            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            float turned = Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y);
            _lastYaw = transform.eulerAngles.y;
            moved.y = 0f;
            float distance = moved.magnitude;
            if (Time.deltaTime <= 0f || distance > 1.5f) return; // a jump is not a step
            if (animator != null) animator.speed = CurrentState == GuardState.Dead ? 1f : Tempo;

            bool wasWalking = IsWalking;
            float speed = _reactTimer > 0f ? 0f : distance / Time.deltaTime; // thrown back is not walking
            IsWalking = speed > 0.3f;
            if (animator == null || CurrentState == GuardState.Dead) return;

            // Smoothed, so that a flick of aim does not set the feet going; once going they finish the turn.
            _turnRate = Mathf.Lerp(_turnRate, _reactTimer > 0f ? 0f : turned / Time.deltaTime, 1f - Mathf.Exp(-11f * Time.deltaTime));
            _shuffling = !IsWalking && Mathf.Abs(_turnRate) > (_shuffling ? 9f : 24f);
            animator.SetBool(AnimMovingHash, (IsWalking || _shuffling) && !HoldsPose);
            if (IsWalking) Step(moved / distance, speed, wasWalking);
            else if (_shuffling) Shuffle();
            Lead();
        }

        // Turning on the spot takes small steps to the side it turns to.
        private void Shuffle()
        {
            float side = Mathf.Sign(_turnRate), stride = Mathf.Clamp(Mathf.Abs(_turnRate) / 260f, 0.22f, 0.5f);
            _stepHeading = transform.eulerAngles.y + side * 90f;
            _stepLength = Mathf.MoveTowards(_stepLength, stride, 2.5f * Time.deltaTime);
            animator.SetFloat(AnimCadenceHash, Mathf.Clamp(Mathf.Abs(_turnRate) / 95f, 0.75f, 1.35f));
            animator.SetFloat(AnimMoveXHash, side * _stepLength);
            animator.SetFloat(AnimMoveZHash, 0f);
        }

        // The head goes first, then the chest, and the legs follow: what makes a turn look meant.
        private void Lead()
        {
            if (!_bonesFound)
            {
                _bonesFound = true;
                if (animator.isHuman)
                {
                    _chest = animator.GetBoneTransform(HumanBodyBones.Spine);
                    _head = animator.GetBoneTransform(HumanBodyBones.Head);
                }
            }
            _lead = Mathf.Lerp(_lead, HoldsPose ? 0f : Mathf.Clamp(_turnRate * 0.16f, -24f, 24f), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (_chest == null || _head == null || Mathf.Abs(_lead) < 0.3f) return;
            _chest.rotation = Quaternion.AngleAxis(_lead * 0.6f, Vector3.up) * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(_lead, Vector3.up) * _head.rotation;
        }

        // Going slower takes shorter steps as well as fewer, so the feet neither skate nor float.
        private void Step(Vector3 direction, float speed, bool alreadyWalking)
        {
            speed /= animator.transform.lossyScale.y; // a boss is bigger, and so are its steps
            float sideways = Mathf.Abs(transform.InverseTransformDirection(direction).x);
            float clipSpeed = Mathf.Lerp(RunClipSpeed, SideClipSpeed, Mathf.InverseLerp(0.71f, 1f, sideways));
            float stride = Mathf.Clamp(Mathf.Sqrt(speed / clipSpeed), 0.55f, 1f);
            animator.SetFloat(AnimCadenceHash, Mathf.Clamp(speed / (clipSpeed * stride), 0.6f, 1.5f));

            // Changes of direction ease round the compass; straight across would pass through standing still.
            // The compass is the world's, so a guard that turns while walking keeps its legs in step.
            float heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float turnRate = Mathf.Max(720f, Mathf.Abs(Mathf.DeltaAngle(_stepHeading, heading)) * 15f);
            _stepHeading = alreadyWalking ? Mathf.MoveTowardsAngle(_stepHeading, heading, turnRate * Time.deltaTime) : heading;
            _stepLength = alreadyWalking ? Mathf.MoveTowards(_stepLength, stride, 3f * Time.deltaTime) : stride;
            float radians = (_stepHeading - transform.eulerAngles.y) * Mathf.Deg2Rad;
            animator.SetFloat(AnimMoveXHash, Mathf.Sin(radians) * _stepLength);
            animator.SetFloat(AnimMoveZHash, Mathf.Cos(radians) * _stepLength);
        }

        // The strike that got here usually started the flinch already; a second trigger would wait its turn
        // and replay it over the walk.
        private void Flinch()
        {
            if (animator != null && !animator.GetCurrentAnimatorStateInfo(0).IsName("GetHit")
                && !animator.GetNextAnimatorStateInfo(0).IsName("GetHit"))
            {
                animator.SetTrigger(AnimHitHash);
            }
        }
    }
}
