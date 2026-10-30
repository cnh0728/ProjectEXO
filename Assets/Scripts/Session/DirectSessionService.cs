using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace ProjectEXO.Session
{
    /// <summary>
    /// UGS 없이 NetworkManager + UnityTransport로 직접 연결하는 구현.
    /// 용도: Multiplayer Play Mode(한 PC, 가상 플레이어)나 LAN에서 이동·애니메이션 동기화를 검증한다.
    /// 초대코드 개념이 없으므로 JoinCode는 고정 문자열이며, JoinAsync는 코드를 무시하고 설정된 주소로 접속한다.
    /// 출시 경로가 아니다. 출시 경로는 UgsSessionService(Relay)다.
    /// </summary>
    public sealed class DirectSessionService : ISessionService
    {
        public const string LocalJoinCode = "LOCAL";

        private readonly NetworkManager Manager;
        private readonly string Address;
        private readonly ushort Port;

        private ESessionState StateValue = ESessionState.None;
        private TaskCompletionSource<FSessionResult> PendingJoin;

        public ESessionState State => StateValue;
        public string JoinCode { get; private set; }
        public string LastError { get; private set; }
        public bool bIsInSession => StateValue == ESessionState.Hosting || StateValue == ESessionState.Joined;

        public event Action<ISessionService> StateChanged;

        public DirectSessionService(NetworkManager InManager, string InAddress, ushort InPort)
        {
            Manager = InManager != null ? InManager : throw new ArgumentNullException(nameof(InManager));
            Address = string.IsNullOrWhiteSpace(InAddress) ? "127.0.0.1" : InAddress;
            Port = InPort;
            Manager.OnConnectionEvent += HandleConnectionEvent;
        }

        public Task<FSessionResult> CreateAsync()
        {
            if (bIsInSession || StateValue == ESessionState.Creating || StateValue == ESessionState.Joining)
            {
                return Task.FromResult(FSessionResult.Fail("Already in a session."));
            }

            if (!TryConfigureTransport(out string ConfigureError))
            {
                return Task.FromResult(SetFailed(ConfigureError));
            }

            SetState(ESessionState.Creating);
            if (!Manager.StartHost())
            {
                return Task.FromResult(SetFailed("NetworkManager.StartHost() returned false."));
            }

            JoinCode = LocalJoinCode;
            SetState(ESessionState.Hosting);
            return Task.FromResult(FSessionResult.Ok());
        }

        public Task<FSessionResult> JoinAsync(string InJoinCode)
        {
            if (bIsInSession || StateValue == ESessionState.Creating || StateValue == ESessionState.Joining)
            {
                return Task.FromResult(FSessionResult.Fail("Already in a session."));
            }

            if (!TryConfigureTransport(out string ConfigureError))
            {
                return Task.FromResult(SetFailed(ConfigureError));
            }

            SetState(ESessionState.Joining);
            PendingJoin = new TaskCompletionSource<FSessionResult>();
            if (!Manager.StartClient())
            {
                PendingJoin = null;
                return Task.FromResult(SetFailed("NetworkManager.StartClient() returned false."));
            }

            // 연결 완료/실패는 OnConnectionEvent에서 PendingJoin을 완료한다.
            return PendingJoin.Task;
        }

        public Task LeaveAsync()
        {
            if (StateValue == ESessionState.None)
            {
                return Task.CompletedTask;
            }

            SetState(ESessionState.Leaving);
            if (Manager.IsListening)
            {
                Manager.Shutdown();
            }

            JoinCode = null;
            SetState(ESessionState.None);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (Manager != null)
            {
                Manager.OnConnectionEvent -= HandleConnectionEvent;
            }
        }

        private bool TryConfigureTransport(out string OutError)
        {
            UnityTransport Transport = Manager.GetComponent<UnityTransport>();
            if (Transport == null)
            {
                OutError = "NetworkManager has no UnityTransport component.";
                return false;
            }

            // 호스트는 모든 인터페이스에서 듣고, 클라이언트는 Address로 접속한다.
            Transport.SetConnectionData(Address, Port, "0.0.0.0");
            OutError = null;
            return true;
        }

        private void HandleConnectionEvent(NetworkManager InManager, ConnectionEventData Data)
        {
            // 자기 자신의 연결/해제만 세션 상태로 반영한다. 상대 접속 수는 NetworkSessionGate가 다룬다.
            if (Data.ClientId != InManager.LocalClientId)
            {
                return;
            }

            switch (Data.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    if (StateValue == ESessionState.Joining)
                    {
                        JoinCode = LocalJoinCode;
                        SetState(ESessionState.Joined);
                        CompletePendingJoin(FSessionResult.Ok());
                    }
                    break;

                case ConnectionEvent.ClientDisconnected:
                    if (StateValue == ESessionState.Joining)
                    {
                        string Reason = string.IsNullOrEmpty(InManager.DisconnectReason)
                            ? "Connection failed (timeout or refused)."
                            : InManager.DisconnectReason;
                        CompletePendingJoin(SetFailed(Reason));
                    }
                    else if (bIsInSession)
                    {
                        JoinCode = null;
                        SetState(ESessionState.None);
                    }
                    break;
            }
        }

        private void CompletePendingJoin(FSessionResult Result)
        {
            TaskCompletionSource<FSessionResult> Pending = PendingJoin;
            PendingJoin = null;
            Pending?.TrySetResult(Result);
        }

        private FSessionResult SetFailed(string InError)
        {
            LastError = InError;
            JoinCode = null;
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
