using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>
    /// 캐릭터 발밑의 부드러운 그림자. 바닥을 찾아 그 위에 붙어 있고, 높이 뜰수록 작고 옅어진다.
    /// 실시간 그림자만으로는 약한 접지감을 보완한다.
    /// </summary>
    public sealed class BlobShadow : MonoBehaviour
    {
        [SerializeField] Transform owner;
        [SerializeField] float baseSize = 1f;
        [SerializeField, Range(0f, 1f)] float baseAlpha = 0.5f;
        [SerializeField] float shrinkPerMeter = 0.12f;
        [SerializeField] LayerMask groundMask;

        SpriteRenderer sprite;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (owner == null)
            {
                owner = transform.parent;
            }

            if (groundMask == 0)
            {
                groundMask = LayerMask.GetMask("Ground");
            }
        }

        void LateUpdate()
        {
            if (owner == null)
            {
                return;
            }

            Vector3 origin = owner.position + Vector3.up * 0.6f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 30f, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (sprite != null)
                {
                    sprite.enabled = false;
                }

                return;
            }

            float height = Mathf.Max(0f, owner.position.y - hit.point.y);
            float k = Mathf.Clamp(1f - height * shrinkPerMeter, 0.3f, 1f);
            transform.position = new Vector3(owner.position.x, hit.point.y + 0.03f, owner.position.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            transform.localScale = new Vector3(baseSize * k, baseSize * k, 1f);
            if (sprite != null)
            {
                sprite.enabled = true;
                var c = sprite.color;
                c.a = baseAlpha * k;
                sprite.color = c;
            }
        }
    }
}
