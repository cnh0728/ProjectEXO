using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace ProjectEXO.Session
{
    // Vivox·UGS 타입은 이 계층 밖으로 내보내지 않는다 (DEC-005). 전제: UGS 대시보드에서 Vivox가 켜져 있어야 한다.
    public sealed class VivoxVoiceChat
    {
        private static bool bVivoxInitialized;

        public string ChannelName { get; private set; }

        public async Task JoinAsync(string InChannelName, VoiceChatData Data)
        {
            await EnsureLoggedInAsync();
            Channel3DProperties Props = new Channel3DProperties(Data.AudibleDistance, Data.ConversationalDistance, Data.FadeIntensity, Data.FadeModel);
            await VivoxService.Instance.JoinPositionalChannelAsync(InChannelName, ChatCapability.AudioOnly, Props);
            VivoxService.Instance.SetOutputDeviceVolume(Data.OutputVolume);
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

        public void SetPosition(Vector3 Speaker, Vector3 Listener, Vector3 ListenerForward, Vector3 ListenerUp)
        {
            if (ChannelName != null)
            {
                VivoxService.Instance.Set3DPosition(Speaker, Listener, ListenerForward, ListenerUp, ChannelName, true);
            }
        }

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
