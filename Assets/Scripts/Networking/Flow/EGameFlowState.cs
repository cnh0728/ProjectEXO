namespace ProjectEXO.Networking.Flow
{
    /// <summary>[2026-11-08 추가] 게임 전체 흐름 상태. UI 패널 전환과 커서 정책은 이 값 하나로 정한다 (DEC-057).</summary>
    public enum EGameFlowState : byte
    {
        MainMenu = 0,
        Lobby = 1,
        Loading = 2,
        InGame = 3,
        Ending = 4
    }
}
