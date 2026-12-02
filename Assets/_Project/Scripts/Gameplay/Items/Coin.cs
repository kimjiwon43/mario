using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Gameplay.Items
{
    /// <summary>회전하며 살짝 떠오르는 코인. 플레이어가 닿으면 획득하고 반짝이는 이펙트를 낸다. (003 FR-010)</summary>
    public sealed class Coin : MonoBehaviour
    {
        [SerializeField] float spinSpeed = 180f;
        [SerializeField] float bobHeight = 0.08f;
        [SerializeField] float bobSpeed = 2.4f;
        [SerializeField] GameObject pickupFx;

        bool taken;
        Vector3 origin;
        float phase;

        void Awake()
        {
            origin = transform.position;
            phase = (origin.x * 0.7f) % (Mathf.PI * 2f);
        }

        void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = origin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
        }

        void OnTriggerEnter(Collider other)
        {
            if (taken || !other.TryGetComponent<PlayerMotor>(out _))
            {
                return;
            }

            taken = true;
            if (pickupFx != null)
            {
                Instantiate(pickupFx, origin + Vector3.up * 0.45f, Quaternion.identity);
            }

            StageEvents.RaiseCoinCollected();
            StageEvents.RaiseScorePopup(origin + Vector3.up * 1.1f, "+100");
            Destroy(gameObject);
        }
    }
}
