using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>달릴 때 먼지, 착지할 때 먼지 퍼짐 연출. 이펙트 프리팹은 빌더가 연결한다.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerFx : MonoBehaviour
    {
        [SerializeField] GameObject dustFx;
        [SerializeField] GameObject landFx;
        [SerializeField, Min(0f)] float dustSpeed = 6.5f;
        [SerializeField, Min(0.02f)] float dustInterval = 0.12f;
        [SerializeField, Min(0f)] float landSpeed = 4f;

        PlayerMotor motor;
        bool wasGrounded = true;
        float lastFallSpeed;
        float timer;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
        }

        void Update()
        {
            bool grounded = motor.IsGrounded;
            if (!grounded)
            {
                lastFallSpeed = motor.Velocity.y;
            }

            if (grounded && !wasGrounded && lastFallSpeed < -landSpeed)
            {
                Spawn(landFx, Vector3.zero);
            }

            if (grounded && Mathf.Abs(motor.Velocity.x) > dustSpeed)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    Spawn(dustFx, new Vector3(-motor.Facing * 0.25f, 0f, 0f));
                    timer = dustInterval;
                }
            }

            wasGrounded = grounded;
        }

        void Spawn(GameObject prefab, Vector3 offset)
        {
            if (prefab != null)
            {
                Instantiate(prefab, transform.position + offset + Vector3.up * 0.06f, Quaternion.identity);
            }
        }
    }
}
