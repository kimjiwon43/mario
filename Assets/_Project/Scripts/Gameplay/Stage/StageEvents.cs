using System;
using UnityEngine;

namespace Mario.Gameplay.Stage
{
    /// <summary>
    /// 스테이지 안에서 일어나는 사건. 오브젝트는 이벤트만 알리고, StageController가 규칙을 처리한다.
    /// </summary>
    public static class StageEvents
    {
        public static event Action CoinCollected;
        public static event Action EnemyStomped;
        public static event Action PlayerHurt;
        public static event Action StageCleared;
        public static event Action PlayerRespawned;

        /// <summary>월드 좌표에 떠오르는 점수 표시(+100 등). HUD가 화면에 그린다.</summary>
        public static event Action<Vector3, string> ScorePopup;

        public static void RaiseScorePopup(Vector3 worldPosition, string text) => ScorePopup?.Invoke(worldPosition, text);

        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();

        public static void RaiseCoinCollected() => CoinCollected?.Invoke();

        public static void RaiseEnemyStomped() => EnemyStomped?.Invoke();

        public static void RaisePlayerHurt() => PlayerHurt?.Invoke();

        public static void RaiseStageCleared() => StageCleared?.Invoke();
    }
}
