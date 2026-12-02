using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 발 아래 땅과 머리 위 천장을 BoxCast로 감지한다. (FR-011)
    /// 원점(피벗)은 발바닥 중앙이고, 캡슐 콜라이더 크기를 기준으로 감지 상자를 만든다.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider), typeof(Rigidbody))]
    public sealed class GroundSensor : MonoBehaviour
    {
        const float Skin = 0.1f;
        const float BoxHalfHeight = 0.02f;
        const float GroundReach = 0.05f;
        const float CeilingReach = 0.03f;

        [SerializeField] LayerMask groundMask;

        CapsuleCollider capsule;
        Rigidbody body;

        public bool IsGrounded { get; private set; }

        /// <summary>발바닥과 땅 사이의 남은 거리 (0 이상).</summary>
        public float GroundGap { get; private set; }

        public bool HitCeiling { get; private set; }

        public LayerMask GroundMask
        {
            get => groundMask;
            set => groundMask = value;
        }

        void Awake()
        {
            capsule = GetComponent<CapsuleCollider>();
            body = GetComponent<Rigidbody>();
            if (groundMask == 0)
            {
                groundMask = LayerMask.GetMask("Ground");
            }
        }

        /// <summary>물리 위치 기준으로 땅·천장을 다시 감지한다. PlayerMotor가 FixedUpdate마다 호출한다.</summary>
        public void Probe()
        {
            Vector3 position = body.position;
            float feetY = position.y + capsule.center.y - capsule.height * 0.5f;
            float headY = feetY + capsule.height;
            var halfExtents = new Vector3(capsule.radius * 0.9f, BoxHalfHeight, capsule.radius * 0.5f);
            float startOffset = Skin - BoxHalfHeight;

            var groundOrigin = new Vector3(position.x, feetY + Skin, position.z);
            IsGrounded = Physics.BoxCast(groundOrigin, halfExtents, Vector3.down, out RaycastHit groundHit,
                Quaternion.identity, startOffset + GroundReach, groundMask, QueryTriggerInteraction.Ignore);
            GroundGap = IsGrounded ? Mathf.Max(0f, groundHit.distance - startOffset) : 0f;

            var ceilingOrigin = new Vector3(position.x, headY - Skin, position.z);
            HitCeiling = Physics.BoxCast(ceilingOrigin, halfExtents, Vector3.up, out _,
                Quaternion.identity, startOffset + CeilingReach, groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}
