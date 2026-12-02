using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>구름처럼 천천히 흔들리며 떠다니는 장식. 시작 위치를 기준으로 사인파로 움직인다.</summary>
    public sealed class Sway : MonoBehaviour
    {
        [SerializeField] Vector3 amplitude = new Vector3(1.2f, 0.25f, 0f);
        [SerializeField, Min(0.1f)] float period = 9f;

        Vector3 origin;
        float phase;

        void Awake()
        {
            origin = transform.position;
            phase = (origin.x * 0.37f + origin.y * 0.91f) % (Mathf.PI * 2f);
        }

        void Update()
        {
            float t = Time.time * Mathf.PI * 2f / period + phase;
            transform.position = origin + new Vector3(Mathf.Sin(t) * amplitude.x, Mathf.Sin(t * 1.3f) * amplitude.y, Mathf.Sin(t * 0.7f) * amplitude.z);
        }
    }
}
