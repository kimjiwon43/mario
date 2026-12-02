using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// PlayerMotor의 상태를 Animator 파라미터로 넘긴다. (Speed, Grounded, VerticalSpeed, Cheer)
    /// 애니메이션은 VARCO 3D의 Rig·Animate로 만든 클립(idle, walk, run, jump, cheer)을 쓴다.
    /// VARCO의 run 클립은 다른 클립보다 몸이 약 90° 돌아간 방향을 보고 있어서, 달리는 동안 모델을 돌려 맞춘다.
    /// 점프 때 늘어나고 착지 때 눌리는 스쿼시&스트레치, 서 있을 때의 숨쉬기 움직임을 코드로 더한다.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        static readonly int CheerHash = Animator.StringToHash("Cheer");
        static readonly int RunHash = Animator.StringToHash("Run");

        [SerializeField] Animator animator;
        [Tooltip("run 클립이 바라보는 방향을 다른 클립에 맞추기 위해 달릴 때 더하는 Y축 각도.")]
        [SerializeField] float runYawOffset = 90f;
        [SerializeField, Min(0f)] float yawTurnSpeed = 540f;
        [SerializeField, Range(0f, 0.4f)] float stretchOnJump = 0.16f;
        [SerializeField, Range(0f, 0.4f)] float squashOnLand = 0.24f;
        [SerializeField, Min(1f)] float springStiffness = 260f;
        [SerializeField, Min(0f)] float springDamping = 17f;
        [SerializeField, Range(0f, 0.05f)] float breathAmount = 0.014f;

        PlayerMotor motor;
        Transform model;
        Quaternion baseRotation;
        Vector3 baseScale = Vector3.one;
        float currentYaw;
        bool wasGrounded = true;
        float lastFallSpeed;
        float squash;
        float squashVelocity;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
                model = animator.transform;
                baseRotation = model.localRotation;
                baseScale = model.localScale;
            }
        }

        void Update()
        {
            if (animator == null)
            {
                return;
            }

            bool grounded = motor.IsGrounded;
            animator.SetFloat(SpeedHash, Mathf.Abs(motor.Velocity.x));
            animator.SetBool(GroundedHash, grounded);
            animator.SetFloat(VerticalSpeedHash, motor.Velocity.y);

            bool running = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == RunHash
                           || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == RunHash);
            float target = running ? runYawOffset : 0f;
            currentYaw = Mathf.MoveTowards(currentYaw, target, yawTurnSpeed * Time.deltaTime);
            model.localRotation = Quaternion.Euler(0f, currentYaw, 0f) * baseRotation;

            UpdateSquashAndStretch(grounded);
        }

        void UpdateSquashAndStretch(bool grounded)
        {
            if (!grounded)
            {
                lastFallSpeed = motor.Velocity.y;
            }

            if (!grounded && wasGrounded && motor.Velocity.y > 3f)
            {
                squashVelocity += stretchOnJump * 14f; // 점프 순간 위로 길어진다
            }

            if (grounded && !wasGrounded && lastFallSpeed < -3f)
            {
                squashVelocity -= Mathf.Clamp01(-lastFallSpeed / 18f) * squashOnLand * 18f; // 착지 순간 납작해진다
            }

            wasGrounded = grounded;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            squashVelocity += (-springStiffness * squash - springDamping * squashVelocity) * dt;
            squash += squashVelocity * dt;
            squash = Mathf.Clamp(squash, -0.35f, 0.3f);

            float breath = 0f;
            if (grounded && Mathf.Abs(motor.Velocity.x) < 0.3f)
            {
                breath = Mathf.Sin(Time.time * 2.2f) * breathAmount;
            }

            float y = 1f + squash + breath;
            float xz = 1f - (squash + breath) * 0.55f;
            model.localScale = new Vector3(baseScale.x * xz, baseScale.y * y, baseScale.z * xz);
        }

        /// <summary>스테이지 클리어 때 환호 동작을 재생한다.</summary>
        public void PlayCheer()
        {
            if (animator != null)
            {
                animator.SetTrigger(CheerHash);
            }
        }
    }
}
