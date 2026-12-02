namespace Mario.Gameplay.Player
{
    /// <summary>
    /// 플레이어 입력. 실제 입력(PlayerInputReader)과 테스트용 가짜 입력이 같은 형태로 들어온다.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>좌우 입력 (-1 ~ 1).</summary>
        float MoveX { get; }

        bool RunHeld { get; }

        bool JumpHeld { get; }

        bool DownHeld { get; }

        /// <summary>마지막 호출 이후 점프 버튼이 눌린 적이 있으면 true를 반환하고 기록을 지운다.</summary>
        bool ConsumeJumpPressed();
    }
}
