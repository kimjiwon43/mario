using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Gameplay.Enemies
{
    /// <summary>
    /// 날아다니는 새 적. 좌우로 왕복하며 위아래로 출렁인다. 위에서 밟으면 처치, 옆에서 닿으면 피격.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class FlyingEnemy : MonoBehaviour
    {
        [SerializeField, Min(0f)] float moveSpeed = 2.2f;
        [SerializeField, Min(0f)] float patrolRange = 4f;
        [SerializeField, Min(0f)] float bobAmplitude = 0.8f;
        [SerializeField, Min(0f)] float bobFrequency = 1.6f;
        [SerializeField, Min(0.1f)] float height = 0.8f;
        [SerializeField] GameObject deathFx;
        [SerializeField, Min(0f)] float rollDegrees = 14f;

        Rigidbody body;
        Collider bodyCollider;
        Transform visual;
        Quaternion visualBase;
        Vector3 origin;
        float direction = -1f;
        float phase;
        bool dead;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            bodyCollider = GetComponent<Collider>();
            origin = transform.position;
            phase = Random.value * Mathf.PI * 2f;
            visual = transform.Find("Visual");
            if (visual != null)
            {
                visualBase = visual.localRotation;
            }

            FaceDirection();
        }

        Quaternion facingRotation = Quaternion.identity;

        void FaceDirection()
        {
            facingRotation = Quaternion.Euler(0f, direction > 0f ? 0f : 180f, 0f) * visualBase;
            if (visual != null)
            {
                visual.localRotation = facingRotation;
            }
        }

        void Update()
        {
            if (visual == null || dead)
            {
                return;
            }

            // 위아래로 출렁일 때 몸도 함께 기울여 날갯짓하는 느낌을 준다.
            float roll = Mathf.Cos(Time.time * bobFrequency + phase) * rollDegrees;
            visual.localRotation = Quaternion.Euler(0f, 0f, roll) * facingRotation;
        }

        void FixedUpdate()
        {
            if (dead)
            {
                return;
            }

            Vector3 p = body.position;
            if (Mathf.Abs(p.x - origin.x) > patrolRange && Mathf.Sign(p.x - origin.x) == direction)
            {
                direction = -direction;
                FaceDirection();
            }

            float x = p.x + direction * moveSpeed * Time.fixedDeltaTime;
            float y = origin.y + Mathf.Sin(Time.time * bobFrequency + phase) * bobAmplitude;
            body.MovePosition(new Vector3(x, y, 0f));
        }

        void OnTriggerEnter(Collider other)
        {
            if (dead || !other.TryGetComponent<PlayerMotor>(out var player))
            {
                return;
            }

            float enemyTop = transform.position.y + height;
            bool fromAbove = player.Body.linearVelocity.y < 0f && player.transform.position.y > enemyTop - 0.3f;
            if (fromAbove)
            {
                dead = true;
                bodyCollider.enabled = false;
                player.Bounce();
                StageEvents.RaiseEnemyStomped();
                StageEvents.RaiseScorePopup(transform.position + Vector3.up * (height + 0.4f), "+200");
                if (deathFx != null)
                {
                    Instantiate(deathFx, transform.position + Vector3.up * 0.3f, Quaternion.identity);
                }

                Destroy(gameObject, 0.4f);
            }
            else
            {
                StageEvents.RaisePlayerHurt();
            }
        }
    }
}
