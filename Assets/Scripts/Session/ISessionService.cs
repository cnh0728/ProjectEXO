using System;
using System.Threading.Tasks;

namespace ProjectEXO.Session
{
    /// <summary>
    /// 세션 계층 추상화 (DEC-001, DEC-005).
    /// 방 생성(→초대코드), 코드로 참가, 나가기만 다룬다. 구현은 UGS(Relay)와 로컬 직접 연결이며,
    /// Steam 전환 시 이 인터페이스의 구현만 바꾼다. 전투·플레이어 코드는 이 인터페이스 밖의 서비스 타입을 쓰지 않는다.
    ///
    /// "2명이 모였는가"는 세션 서비스가 아니라 NGO 연결 수를 기준으로 호스트가 판정한다
    /// (ProjectEXO.Networking.NetworkSessionGate). 세션 참가와 NGO 연결 완료 사이에 시차가 있기 때문이다.
    /// </summary>
    public interface ISessionService : IDisposable
    {
        ESessionState State { get; }

        /// <summary>Hosting 상태에서 상대에게 전달할 초대코드. 그 외 상태에서는 null.</summary>
        string JoinCode { get; }

        /// <summary>마지막 실패 사유. Failed 상태에서 UI에 표시한다.</summary>
        string LastError { get; }

        bool bIsInSession { get; }

        event Action<ISessionService> StateChanged;

        /// <summary>방을 만들고 호스트로 시작한다. 성공하면 State는 Hosting, JoinCode가 채워진다.</summary>
        Task<FSessionResult> CreateAsync();

        /// <summary>초대코드로 참가한다. 성공하면 State는 Joined.</summary>
        Task<FSessionResult> JoinAsync(string InJoinCode);

        /// <summary>세션을 떠나고 네트워크를 종료한다. State는 None.</summary>
        Task LeaveAsync();
    }
}
