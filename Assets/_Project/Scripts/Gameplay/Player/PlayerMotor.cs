using Mario.Data;
using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 걷기·달리기·점프·가변 점프·코요테 타임·점프 버퍼·낙하 속도 제한. (001 FR-001~011, FR-014)
    /// Rigidbody에 속도를 직접 설정하고, Unity 기본 중력 대신 점프 수치로 계산한 중력을 쓴다.
    /// 수직 이동은 한 스텝의 처음·끝 속도 평균으로 적용해 고정 시간 간격에서도 점프 높이가 수치와 일치한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(GroundSensor))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] PlayerMovementSettings settings;

        Rigidbody body;
        GroundSensor sensor;
        IPlayerInput input;

        Vector2 velocity;
        float coyoteTimer;
        float jumpBufferTimer;
        float jumpStartY;
        bool isJumping;

        /// <summary>논리 속도 (x: 수평, y: 수직). 테스트와 다른 컴포넌트가 읽는다.</summary>
        public Vector2 Velocity => velocity;

        public bool IsGrounded { get; private set; }

        /// <summary>바라보는 방향: 오른쪽 +1, 왼쪽 -1.</summary>
        public int Facing { get; private set; } = 1;

        /// <summary>지금까지 실행된 점프 횟수.</summary>
        public int JumpCount { get; private set; }

        public Rigidbody Body => body;

        public PlayerMovementSettings Settings => settings;

        /// <summary>코드에서 생성할 때(테스트 등) 설정과 입력을 지정한다.</summary>
        public void Configure(PlayerMovementSettings movementSettings, IPlayerInput playerInput)
        {
            settings = movementSettings;
            input = playerInput;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            sensor = GetComponent<GroundSensor>();
            input ??= GetComponent<IPlayerInput>();

            // FR-014: 플레이 평면(Z = 0) 고정. 프리팹 설정이 빠져도 보장한다.
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void FixedUpdate()
        {
            if (settings == null || input == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            float gravity = JumpMath.Gravity(settings.maxJumpHeight, settings.timeToApex);

            // 벽 충돌 등 물리 결과를 수평 속도에 반영한다.
            velocity.x = body.linearVelocity.x;

            if (input.ConsumeJumpPressed())
            {
                jumpBufferTimer = settings.jumpBufferTime;
            }

            sensor.Probe();
            IsGrounded = sensor.IsGrounded && velocity.y <= 0.001f;

            if (IsGrounded)
            {
                coyoteTimer = settings.coyoteTime;
                isJumping = false;
            }
            else
            {
                coyoteTimer -= dt;
            }

            UpdateHorizontal(dt);
            UpdateJump(gravity, dt);

            if (velocity.y > 0f && sensor.HitCeiling)
            {
                velocity.y = 0f;
                isJumping = false;
            }

            float appliedVerticalSpeed;
            if (IsGrounded)
            {
                velocity.y = 0f;
                appliedVerticalSpeed = -sensor.GroundGap / dt;
            }
            else
            {
                float next = Mathf.Max(velocity.y - gravity * dt, -settings.maxFallSpeed);
                appliedVerticalSpeed = 0.5f * (velocity.y + next);
                velocity.y = next;
            }

            body.linearVelocity = new Vector3(velocity.x, appliedVerticalSpeed, 0f);
        }

        /// <summary>적을 밟았을 때 튕겨 오른다. 점프 키를 누르고 있으면 더 높이 튕긴다. (001 FR-003, 002 FR-003)</summary>
        public void Bounce()
        {
            float height = input != null && input.JumpHeld ? settings.stompBounceHeldHeight : settings.stompBounceHeight;
            float gravity = JumpMath.Gravity(settings.maxJumpHeight, settings.timeToApex);
            velocity.y = Mathf.Sqrt(2f * gravity * height);
            isJumping = false;
        }

        /// <summary>위치와 속도를 초기화한다 (재시작용).</summary>
        public void Teleport(Vector3 position)
        {
            // 물리 몸체와 트랜스폼을 함께 옮긴다. 트랜스폼이 늦게 따라오면 카메라가 옛 위치를 보고 따라간다.
            transform.position = position;
            body.position = position;
            Physics.SyncTransforms();
            body.linearVelocity = Vector3.zero;
            velocity = Vector2.zero;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            isJumping = false;
        }

        /// <summary>스테이지 클리어 등으로 조작을 멈춘다.</summary>
        public void Halt()
        {
            enabled = false;
            velocity = Vector2.zero;
            body.linearVelocity = Vector3.zero;
        }

        void UpdateHorizontal(float dt)
        {
            float move = Mathf.Clamp(input.MoveX, -1f, 1f);
            bool hasInput = Mathf.Abs(move) > 0.01f;
            if (hasInput)
            {
                Facing = move > 0f ? 1 : -1;
            }

            float maxSpeed = input.RunHeld ? settings.runMaxSpeed : settings.walkMaxSpeed;
            float target = move * maxSpeed;
            float rate = hasInput ? settings.groundAcceleration : settings.groundDeceleration;
            if (!IsGrounded)
            {
                rate *= settings.airAccelerationRatio;
            }

            velocity.x = Mathf.MoveTowards(velocity.x, target, rate * dt);
        }

        void UpdateJump(float gravity, float dt)
        {
            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                velocity.y = JumpMath.InitialVelocity(settings.maxJumpHeight, settings.timeToApex);
                jumpStartY = body.position.y;
                isJumping = true;
                IsGrounded = false;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                JumpCount++;
                return;
            }

            jumpBufferTimer -= dt;

            if (isJumping && velocity.y > 0f && !input.JumpHeld)
            {
                float risen = body.position.y - jumpStartY;
                velocity.y = JumpMath.CutVelocity(velocity.y, risen, settings.minJumpHeight, gravity);
            }
        }
    }
}
