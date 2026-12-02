using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Gameplay.Enemies
{
    /// <summary>
    /// 굼바형 순찰 적. 벽이나 낭떠러지에서 방향을 바꾼다. (002 FR-010, FR-011)
    /// 위에서 밟으면 처치하고 플레이어를 튕긴다 (FR-002, FR-012). 옆에서 닿으면 플레이어 피격.
    /// 정지된 모델이 어색하지 않도록 걸을 때 통통 튀며 좌우로 기우뚱한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class WalkerEnemy : MonoBehaviour
    {
        [SerializeField, Min(0f)] float moveSpeed = 2f;
        [SerializeField, Min(0f)] float patrolRange = 5f;
        [SerializeField, Min(0.1f)] float height = 0.9f;
        [SerializeField] LayerMask groundMask;
        [SerializeField] GameObject deathFx;
        [SerializeField, Min(0f)] float bobHeight = 0.07f;
        [SerializeField, Min(0f)] float bobSpeed = 9f;
        [SerializeField, Min(0f)] float tiltDegrees = 6f;

        Rigidbody body;
        Collider bodyCollider;
        Transform visual;
        Quaternion visualBase;
        Vector3 visualBasePosition;
        Quaternion facingRotation = Quaternion.identity;
        Vector3 origin;
        float direction = -1f;
        float phase;
        bool dead;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            bodyCollider = GetComponent<Collider>();
            origin = transform.position;
            phase = (origin.x * 1.7f) % (Mathf.PI * 2f);
            visual = transform.Find("Visual");
            if (visual != null)
            {
                visualBase = visual.localRotation;
                visualBasePosition = visual.localPosition;
            }

            if (groundMask == 0)
            {
                groundMask = LayerMask.GetMask("Ground");
            }

            FaceDirection();
        }

        /// <summary>모델은 오른쪽(+X)을 보게 만들어져 있다. 왼쪽으로 걸을 때는 뒤집는다.</summary>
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

            float t = Time.time * bobSpeed + phase;
            visual.localPosition = visualBasePosition + Vector3.up * (Mathf.Abs(Mathf.Sin(t)) * bobHeight);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * tiltDegrees) * facingRotation;
        }

        void FixedUpdate()
        {
            if (dead)
            {
                return;
            }

            Vector3 p = body.position;
            float dt = Time.fixedDeltaTime;

            bool wall = Physics.Raycast(p + Vector3.up * 0.35f, Vector3.right * direction, 0.5f, groundMask, QueryTriggerInteraction.Ignore);
            Vector3 ahead = p + new Vector3(direction * 0.6f, 0.5f, 0f);
            bool ledge = !Physics.Raycast(ahead, Vector3.down, 1f, groundMask, QueryTriggerInteraction.Ignore);
            bool outOfRange = Mathf.Abs(p.x - origin.x) > patrolRange && Mathf.Sign(p.x - origin.x) == direction;

            if (wall || ledge || outOfRange)
            {
                direction = -direction;
                FaceDirection();
            }

            Vector3 next = p + Vector3.right * direction * moveSpeed * dt;
            next.z = 0f;
            body.MovePosition(next);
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
                Stomp(player);
            }
            else
            {
                StageEvents.RaisePlayerHurt();
            }
        }

        void Stomp(PlayerMotor player)
        {
            dead = true;
            bodyCollider.enabled = false;
            player.Bounce();
            StageEvents.RaiseEnemyStomped();
            StageEvents.RaiseScorePopup(transform.position + Vector3.up * (height + 0.4f), "+200");
            if (deathFx != null)
            {
                Instantiate(deathFx, transform.position + Vector3.up * 0.2f, Quaternion.identity);
            }

            transform.localScale = new Vector3(1.2f, 0.3f, 1.2f);
            Destroy(gameObject, 0.4f);
        }
    }
}
