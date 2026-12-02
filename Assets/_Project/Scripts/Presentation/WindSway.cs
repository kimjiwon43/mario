using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>나무와 덤불이 바람에 살짝 흔들리게 한다. 바닥(피벗)을 기준으로 아주 작은 각도로 기우뚱한다.</summary>
    public sealed class WindSway : MonoBehaviour
    {
        [SerializeField, Min(0f)] float degrees = 1.6f;
        [SerializeField, Min(0.1f)] float period = 4.2f;

        Quaternion baseRotation;
        float phase;

        void Awake()
        {
            baseRotation = transform.localRotation;
            phase = (transform.position.x * 0.53f + transform.position.z * 0.31f) % (Mathf.PI * 2f);
        }

        void Update()
        {
            float t = Time.time * Mathf.PI * 2f / period + phase;
            float angle = Mathf.Sin(t) * degrees + Mathf.Sin(t * 2.3f) * degrees * 0.3f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle) * baseRotation;
        }
    }
}
