using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace ProjectEXO.Session
{
    /// <summary>
    /// Unity Multiplayer Services(세션 + Relay) 구현 (DEC-001: 릴레이, 초대코드 방, 최대 2인).
    /// NGO가 설치되어 있으면 Multiplayer Services 패키지가 세션 생성·참가 시 NetworkManager를 자동으로
    /// 호스트/클라이언트로 시작한다 (패키지 내부 GameObjectsNetcodeNetworkHandler). 따라서 여기서는 StartHost/StartClient를 호출하지 않는다.
    ///
    /// 전제: Project Settings → Services에서 UGS 프로젝트가 연결되어 있어야 한다 (개발자 계정 작업).
    /// 연결되지 않았으면 InitializeAsync가 예외를 던지고 State는 Failed가 된다.
    /// </summary>
    public sealed class UgsSessionService : ISessionService
    {
        /// <summary>DEC-001: 2인 협동. 세션 정원도 2로 고정해 세 번째 참가를 서비스 단계에서 막는다.</summary>
        public const int MaxPlayers = 2;

        private ISession Session;
        private ESessionState StateValue = ESessionState.None;

        public ESessionState State => StateValue;
        public string JoinCode { get; private set; }
        public string LastError { get; private set; }
        public bool bIsInSession => StateValue == ESessionState.Hosting || StateValue == ESessionState.Joined;

        public event Action<ISessionService> StateChanged;

        public async Task<FSessionResult> CreateAsync()
        {
            if (bIsInSession || StateValue == ESessionState.Creating || StateValue == ESessionState.Joining)
            {
                return FSessionResult.Fail("Already in a session.");
            }

            SetState(ESessionState.Creating);
            try
            {
                await EnsureServicesReadyAsync();

                // IsPrivate: 공개 목록에 노출하지 않고 초대코드로만 참가하게 한다.
                SessionOptions Options = new SessionOptions
                {
                    MaxPlayers = MaxPlayers,
                    IsPrivate = true
                }.WithRelayNetwork();

                Session = await MultiplayerService.Instance.CreateSessionAsync(Options);
                HookSessionEvents(Session);
                JoinCode = Session.Code;
                SetState(ESessionState.Hosting);
                return FSessionResult.Ok();
            }
            catch (Exception Error)
            {
                return SetFailed(Error.Message);
            }
        }

        public async Task<FSessionResult> JoinAsync(string InJoinCode)
        {
            if (bIsInSession || StateValue == ESessionState.Creating || StateValue == ESessionState.Joining)
            {
                return FSessionResult.Fail("Already in a session.");
            }

            string Code = InJoinCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(Code))
            {
                return FSessionResult.Fail("Join code is empty.");
            }

            SetState(ESessionState.Joining);
            try
            {
                await EnsureServicesReadyAsync();
                Session = await MultiplayerService.Instance.JoinSessionByCodeAsync(Code);
                HookSessionEvents(Session);
                JoinCode = Session.Code;
                SetState(ESessionState.Joined);
                return FSessionResult.Ok();
            }
            catch (Exception Error)
            {
                return SetFailed(Error.Message);
            }
        }

        public async Task LeaveAsync()
        {
            if (Session == null)
            {
                JoinCode = null;
                SetState(ESessionState.None);
                return;
            }

            SetState(ESessionState.Leaving);
            ISession Leaving = Session;
            UnhookSessionEvents(Leaving);
            Session = null;
            try
            {
                await Leaving.LeaveAsync();
            }
            catch (Exception Error)
            {
                // 이미 끊긴 세션을 떠날 때도 로컬 상태는 정리한다.
                LastError = Error.Message;
            }

            JoinCode = null;
            SetState(ESessionState.None);
        }

        public void Dispose()
        {
            if (Session != null)
            {
                UnhookSessionEvents(Session);
                Session = null;
            }
        }

        private static async Task EnsureServicesReadyAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                // 스파이크 단계: 익명 로그인. Steam 전환 시 이 부분이 Steam 인증으로 바뀐다.
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private void HookSessionEvents(ISession InSession)
        {
            InSession.PlayerJoined += HandlePlayerChanged;
            InSession.PlayerHasLeft += HandlePlayerChanged;
            InSession.RemovedFromSession += HandleSessionEnded;
            InSession.Deleted += HandleSessionEnded;
        }

        private void UnhookSessionEvents(ISession InSession)
        {
            InSession.PlayerJoined -= HandlePlayerChanged;
            InSession.PlayerHasLeft -= HandlePlayerChanged;
            InSession.RemovedFromSession -= HandleSessionEnded;
            InSession.Deleted -= HandleSessionEnded;
        }

        private void HandlePlayerChanged(string PlayerId)
        {
            StateChanged?.Invoke(this);
        }

        private void HandleSessionEnded()
        {
            if (Session != null)
            {
                UnhookSessionEvents(Session);
                Session = null;
            }

            JoinCode = null;
            SetState(ESessionState.None);
        }

        private FSessionResult SetFailed(string InError)
        {
            LastError = InError;
            JoinCode = null;
            Session = null;
            SetState(ESessionState.Failed);
            return FSessionResult.Fail(InError);
        }

        private void SetState(ESessionState InState)
        {
            if (StateValue == InState)
            {
                return;
            }

            StateValue = InState;
            if (InState != ESessionState.Failed)
            {
                LastError = null;
            }

            StateChanged?.Invoke(this);
        }
    }
}
