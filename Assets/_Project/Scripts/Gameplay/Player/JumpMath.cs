using UnityEngine;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 점프 높이·시간에서 중력과 속도를 계산한다. (001 plan §3.2)
    /// </summary>
    public static class JumpMath
    {
        /// <summary>정점 도달 시간 t에 높이 h에 닿는 중력 g = 2h / t².</summary>
        public static float Gravity(float height, float timeToApex)
        {
            return 2f * height / (timeToApex * timeToApex);
        }

        /// <summary>높이 h에 닿는 초기 속도 v0 = 2h / t.</summary>
        public static float InitialVelocity(float height, float timeToApex)
        {
            return 2f * height / timeToApex;
        }

        /// <summary>
        /// 점프 키를 뗐을 때의 상승 속도.
        /// 이미 오른 높이(risen)가 최소 높이보다 낮으면 최고 높이가 정확히 minHeight가 되도록 자르고,
        /// 이미 넘었으면 그 자리를 정점으로 만든다. 하강 중이면 그대로 둔다.
        /// </summary>
        public static float CutVelocity(float verticalVelocity, float risen, float minHeight, float gravity)
        {
            if (verticalVelocity <= 0f)
            {
                return verticalVelocity;
            }

            float remaining = minHeight - risen;
            if (remaining <= 0f)
            {
                return 0f;
            }

            return Mathf.Min(verticalVelocity, Mathf.Sqrt(2f * gravity * remaining));
        }
    }
}
