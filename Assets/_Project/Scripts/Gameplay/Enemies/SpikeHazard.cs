using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Gameplay.Enemies
{
    /// <summary>회전하는 가시 공. 닿으면 플레이어가 피격된다. 밟을 수 없다. (002 FR-032 계열)</summary>
    public sealed class SpikeHazard : MonoBehaviour
    {
        [SerializeField] float spinSpeed = 240f;
        [SerializeField, Min(0f)] float bobHeight = 0.1f;
        [SerializeField, Min(0f)] float bobSpeed = 2.6f;

        Vector3 origin;

        void Awake()
        {
            origin = transform.position;
        }

        void Update()
        {
            transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime, Space.Self);
            transform.position = origin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + origin.x) * bobHeight);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerMotor>(out _))
            {
                StageEvents.RaisePlayerHurt();
            }
        }
    }
}
