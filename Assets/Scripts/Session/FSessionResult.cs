namespace ProjectEXO.Session
{
    /// <summary>세션 생성·참가 결과. 예외 대신 값으로 돌려 호출자가 UI에 바로 표시할 수 있게 한다.</summary>
    public readonly struct FSessionResult
    {
        public readonly bool bSuccess;
        public readonly string ErrorMessage;

        private FSessionResult(bool bInSuccess, string InErrorMessage)
        {
            bSuccess = bInSuccess;
            ErrorMessage = InErrorMessage;
        }

        public static FSessionResult Ok() => new FSessionResult(true, null);
        public static FSessionResult Fail(string InErrorMessage) => new FSessionResult(false, InErrorMessage ?? "Unknown error");
    }
}
