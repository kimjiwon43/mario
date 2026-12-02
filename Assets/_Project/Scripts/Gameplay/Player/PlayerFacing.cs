using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 이동 방향에 따라 Visual 자식을 돌린다. 모델은 오른쪽(+X)을 바라보게 만든다. (FR-010)
    /// </summary>
    public sealed class PlayerFacing : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] Transform visual;
        [SerializeField, Min(0f)] float turnDegreesPerSecond = 1080f;

        void Awake()
        {
            if (motor == null)
            {
                motor = GetComponent<PlayerMotor>();
            }
        }

        void Update()
        {
            if (motor == null || visual == null)
            {
                return;
            }

            var target = Quaternion.Euler(0f, motor.Facing > 0 ? 0f : 180f, 0f);
            visual.localRotation = Quaternion.RotateTowards(visual.localRotation, target, turnDegreesPerSecond * Time.deltaTime);
        }
    }
}
