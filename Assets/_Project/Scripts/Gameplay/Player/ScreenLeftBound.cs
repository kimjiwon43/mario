using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 플레이어가 화면 왼쪽 끝(LeftLimitX)을 넘어가지 못하게 막는다. (FR-013)
    /// 경계값은 카메라(CameraFollow)가 매 프레임 넣어 준다. PlayerMotor 다음에 실행된다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class ScreenLeftBound : MonoBehaviour
    {
        Rigidbody body;
        CapsuleCollider capsule;

        public float LeftLimitX { get; set; } = float.NegativeInfinity;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
        }

        void FixedUpdate()
        {
            if (float.IsNegativeInfinity(LeftLimitX))
            {
                return;
            }

            float minX = LeftLimitX + capsule.radius;
            Vector3 position = body.position;
            Vector3 v = body.linearVelocity;

            if (position.x < minX)
            {
                position.x = minX;
                body.position = position;
                if (v.x < 0f)
                {
                    v.x = 0f;
                }
            }
            else if (position.x + v.x * Time.fixedDeltaTime < minX)
            {
                v.x = (minX - position.x) / Time.fixedDeltaTime;
            }

            body.linearVelocity = v;
        }
    }
}
