using Mario.Gameplay.Player;
using UnityEngine;

namespace Mario.Gameplay.Stage
{
    /// <summary>스테이지 끝 깃대. 플레이어가 닿으면 클리어하고 축하 꽃가루를 터뜨린다. (005 FR-003)</summary>
    public sealed class GoalFlag : MonoBehaviour
    {
        [SerializeField] GameObject clearFx;

        bool reached;

        void OnTriggerEnter(Collider other)
        {
            if (reached || !other.TryGetComponent<PlayerMotor>(out _))
            {
                return;
            }

            reached = true;
            if (clearFx != null)
            {
                Instantiate(clearFx, transform.position + Vector3.up * 8f, Quaternion.identity);
                Instantiate(clearFx, transform.position + new Vector3(2.5f, 5f, 0f), Quaternion.identity);
            }

            StageEvents.RaiseStageCleared();
        }
    }
}
