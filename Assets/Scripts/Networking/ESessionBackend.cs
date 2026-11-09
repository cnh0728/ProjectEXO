namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-08 변경] NetworkSpikeBootstrap 안의 중첩 enum을 밖으로 꺼냈다 — 정식 게임 흐름(GameFlowController)도 같은 선택지를 쓴다.
    /// 직렬화 값(0/1)은 그대로라 기존 씬의 Backend 필드는 바뀌지 않는다.
    /// </summary>
    public enum ESessionBackend : byte
    {
        /// <summary>UnityTransport 직접 연결. Multiplayer Play Mode / LAN 검증용.</summary>
        Direct = 0,
        /// <summary>Unity Multiplayer Services + Relay. 출시 경로. UGS 프로젝트 연결 필요.</summary>
        UnityGamingServices = 1
    }
}
