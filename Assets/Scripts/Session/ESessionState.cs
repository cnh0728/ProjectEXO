namespace ProjectEXO.Session
{
    /// <summary>세션 서비스의 상태. UI는 이 값만 보고 버튼을 결정한다.</summary>
    public enum ESessionState : byte
    {
        None = 0,
        Creating = 1,
        Joining = 2,
        Hosting = 3,
        Joined = 4,
        Leaving = 5,
        Failed = 6
    }
}
