namespace ProjectEXO.Networking.Flow
{
    // UI 패널 전환과 커서 정책은 이 값 하나로 정한다 (DEC-057).
    public enum EGameFlowState : byte
    {
        MainMenu = 0,
        Lobby = 1,
        Loading = 2,
        InGame = 3,
        Ending = 4,
        // DEC-064 ②: 게임 중 호스트를 잃은 참가자의 알림 화면.
        Disconnected = 5,
        // DEC-166: 로딩 뒤 다이얼로그·사주 확인.
        Intro = 6
    }
}
