using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace ProjectEXO.Session
{
    /// <summary>
    /// [2026-11-17 추가] 개발자 요청: 거리별 볼륨 보이스챗 (Vivox 3D 위치 채널). 볼륨 감쇠·좌우 패닝은 Vivox가 각 참가자의 위치로 계산한다.
    /// Vivox·UGS 타입은 이 계층 밖으로 내보내지 않는다 (DEC-005). 호출은 Networking의 VoiceChatController가 한다.
    /// 전제: UGS 대시보드에서 Vivox가 켜져 있어야 한다 (개발자 계정 작업). Direct 백엔드도 UGS 익명 로그인을 쓴다(인터넷 필요).
    /// </summary>
    public sealed class VivoxVoiceChat
    {
        private static bool bVivoxInitialized;

        /// <summary>참가가 끝난 채널 이름. 없으면 null.</summary>
        public string ChannelName { get; private set; }

        public async Task JoinAsync(string InChannelName, VoiceChatData Data)
        {
            await EnsureLoggedInAsync();
            Channel3DProperties Props = new Channel3DProperties(Data.AudibleDistance, Data.ConversationalDistance, Data.FadeIntensity, Data.FadeModel);
            await VivoxService.Instance.JoinPositionalChannelAsync(InChannelName, ChatCapability.AudioOnly, Props);
            ChannelName = InChannelName;
        }

        public async Task LeaveAsync()
        {
            ChannelName = null; // 나가는 동안 위치 갱신을 멈춘다
            if (bVivoxInitialized && VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LeaveAllChannelsAsync();
            }
        }

        /// <summary>말하는 위치와 듣는 위치·방향. 참가 전에는 무시한다.</summary>
        public void SetPosition(Vector3 Speaker, Vector3 Listener, Vector3 ListenerForward, Vector3 ListenerUp)
        {
            if (ChannelName != null)
            {
                VivoxService.Instance.Set3DPosition(Speaker, Listener, ListenerForward, ListenerUp, ChannelName, true);
            }
        }

        /// <summary>false면 마이크를 막는다 (누르고 말하기에서 키를 안 누른 동안).</summary>
        public void SetTransmitting(bool bTransmit)
        {
            if (!bVivoxInitialized)
            {
                return;
            }

            if (bTransmit) VivoxService.Instance.UnmuteInputDevice();
            else VivoxService.Instance.MuteInputDevice();
        }

        private static async Task EnsureLoggedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                InitializationOptions Options = new InitializationOptions();
#if UNITY_EDITOR
                // Multiplayer Play Mode 가상 플레이어는 익명 토큰을 공유해 같은 플레이어 ID로 로그인된다 → Vivox에서 서로를 못 듣는다. 에디터에서만 프로세스마다 다른 프로필.
                // shortcut: 에디터 실행마다 새 익명 계정이 생긴다, UGS 대시보드 플레이어 목록이 지저분해지면 MPPM 플레이어 태그로 프로필을 고정한다.
                Options.SetProfile($"Editor{System.Diagnostics.Process.GetCurrentProcess().Id}");
#endif
                await UnityServices.InitializeAsync(Options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            if (!bVivoxInitialized)
            {
                await VivoxService.Instance.InitializeAsync();
                bVivoxInitialized = true;
            }

            if (!VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LoginAsync();
            }
        }
    }
}
