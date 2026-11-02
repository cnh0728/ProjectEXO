namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-02 추가] 이 클라이언트가 세션 참가 시 호스트에 전달할 로컬 프로필 (DEC-022 ③, 로비 확장 지점).
    /// 지금은 로비 UI가 없어 <see cref="RequestedNickname"/>이 비어 있고, 비어 있으면 호스트가 자동 이름을 준다.
    /// 향후 로비 닉네임 입력 UI는 세션 참가 전에 이 값만 채우면 된다. 네트워크 전송·검증·확정은 <c>NetworkPlayer</c>와 <see cref="PlayerIdentityRules"/>가 맡는다.
    /// </summary>
    public static class LocalPlayerProfile
    {
        /// <summary>로비에서 입력한 닉네임 요청. 비어 있으면 자동 이름.</summary>
        public static string RequestedNickname = string.Empty;
    }
}
