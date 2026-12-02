using UnityEngine;

namespace Mario.Data
{
    /// <summary>
    /// 001 플레이어 이동 조정값. 기본값은 docs/specs/001-player-movement/spec.md §5와 같다.
    /// 값을 바꾸면 spec.md도 함께 고친다 (헌장 D-2).
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "Mario/Player Movement Settings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("수평 이동 (m/s, m/s²)")]
        [Min(0f)] public float walkMaxSpeed = 6f;
        [Min(0f)] public float runMaxSpeed = 10f;
        [Min(0f)] public float groundAcceleration = 40f;
        [Min(0f)] public float groundDeceleration = 50f;
        [Range(0f, 1f)] public float airAccelerationRatio = 0.6f;

        [Header("점프 (m, s)")]
        [Min(0.01f)] public float maxJumpHeight = 4f;
        [Min(0f)] public float minJumpHeight = 1.5f;
        [Min(0.01f)] public float timeToApex = 0.4f;
        [Min(0f)] public float maxFallSpeed = 20f;
        [Min(0f)] public float coyoteTime = 0.1f;
        [Min(0f)] public float jumpBufferTime = 0.1f;

        [Header("밟기 튕김 (m)")]
        [Min(0f)] public float stompBounceHeight = 1.5f;
        [Min(0f)] public float stompBounceHeldHeight = 3.5f;

        [Header("카메라")]
        [Tooltip("진행 방향으로 더 보여주는 거리. 화면 절반 너비에 대한 비율.")]
        [Range(0f, 1f)] public float cameraLookAheadRatio = 0.3f;
        [Min(0f)] public float cameraFollowSpeed = 8f;
    }
}
