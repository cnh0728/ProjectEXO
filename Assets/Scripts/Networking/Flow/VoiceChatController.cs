using System;
using ProjectEXO.Session;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-17 추가] 개발자 요청: 거리별 볼륨 보이스챗. LV_MainMenu의 GameFlow 오브젝트에 붙어 DontDestroyOnLoad로 함께 산다.
    /// - 세션(호스팅·참가) 중이면 초대코드 이름의 Vivox 3D 채널에 들어가고, 세션이 끝나면 나온다. 로비에서도 들린다(위치가 없어 최대 볼륨).
    /// - 게임 중에는 내 플레이어 위치(입 높이)를 말하는 위치로, 카메라 방향을 듣는 방향으로 보낸다 → 멀수록 작게, 좌우로 들린다.
    /// - 말하기: 기본은 항상 켜짐. 설정의 "누르고 말하기"를 켜면 <see cref="PushToTalkAction"/>을 누르는 동안만 보낸다.
    /// </summary>
    public sealed class VoiceChatController : MonoBehaviour
    {
        /// <summary>설정 화면 값 (GameFlowController가 PlayerPrefs에서 읽어 넣는다).</summary>
        public static bool bPushToTalk;

        [SerializeField] private GameFlowController Flow;
        [SerializeField] private VoiceChatData Data;
        [Tooltip("누르고 말하기 키. 바인딩은 인스펙터에서 바꾼다.")]
        [SerializeField] private InputAction PushToTalkAction = new InputAction("PushToTalk", InputActionType.Button, "<Keyboard>/v");

        private readonly VivoxVoiceChat Voice = new VivoxVoiceChat();
        private bool bBusy;
        private string CachedCode;
        private string CachedChannel;
        private string FailedChannel; // 참가 실패한 채널은 세션이 바뀔 때까지 다시 시도하지 않는다 (매 프레임 재시도·로그 폭주 방지)
        private bool bTransmitting = true;
        private float NextPositionAt;

        private void OnEnable()
        {
            PushToTalkAction.Enable();
        }

        private void OnDisable()
        {
            PushToTalkAction.Disable();
        }

        private void OnDestroy()
        {
            _ = Voice.LeaveAsync();
        }

        private void Update()
        {
            if (Data == null || Flow == null || Flow.SessionService == null)
            {
                return;
            }

            string Desired = DesiredChannel();
            if (!bBusy && Desired != Voice.ChannelName && Desired != FailedChannel)
            {
                SwitchChannel(Desired);
            }

            if (bBusy || Voice.ChannelName == null)
            {
                return;
            }

            bool bTransmit = !bPushToTalk || PushToTalkAction.IsPressed();
            if (bTransmit != bTransmitting)
            {
                bTransmitting = bTransmit;
                Voice.SetTransmitting(bTransmit);
            }

            float Now = Time.unscaledTime;
            if (Now >= NextPositionAt)
            {
                NextPositionAt = Now + Data.PositionUpdateInterval;
                SendPosition();
            }
        }

        /// <summary>세션 중이면 초대코드 기반 채널 이름, 아니면 null. 문자열은 코드가 바뀔 때만 만든다.</summary>
        private string DesiredChannel()
        {
            ISessionService Service = Flow.SessionService;
            string Code = Service.bIsInSession ? Service.JoinCode : null;
            if (Code != CachedCode)
            {
                CachedCode = Code;
                // shortcut: Direct 백엔드는 코드가 늘 "LOCAL"이라 같은 UGS 프로젝트로 동시에 Direct 테스트하는 팀원끼리 서로 들린다, 문제가 되면 호스트 주소를 섞는다.
                CachedChannel = string.IsNullOrEmpty(Code) ? null : "EXO_" + Code;
                FailedChannel = null;
            }

            return CachedChannel;
        }

        private async void SwitchChannel(string Desired)
        {
            bBusy = true;
            try
            {
                if (Voice.ChannelName != null)
                {
                    await Voice.LeaveAsync();
                }

                if (Desired != null)
                {
                    if (!Data.bIsValid)
                    {
                        throw new InvalidOperationException("DA_VoiceChat 값이 잘못됐다 (AudibleDistance > ConversationalDistance > 0).");
                    }

                    await Voice.JoinAsync(Desired, Data);
                    bTransmitting = !bPushToTalk; // 들어가자마자 설정을 반영한다
                    Voice.SetTransmitting(bTransmitting);
                }
            }
            catch (Exception Error)
            {
                FailedChannel = Desired;
                Debug.LogError($"[VoiceChat] 채널 전환 실패 ({Desired}): {Error.Message} — UGS 대시보드에서 Vivox가 켜져 있는지 확인");
            }
            finally
            {
                bBusy = false;
            }
        }

        private void SendPosition()
        {
            NetworkManager Manager = NetworkManager.Singleton;
            NetworkObject Player = Manager != null && Manager.LocalClient != null ? Manager.LocalClient.PlayerObject : null;
            if (Player == null)
            {
                return; // 로비·로딩: 위치가 없으면 Vivox 기본값(원점)이라 서로 최대 볼륨으로 들린다
            }

            Vector3 Feet = Player.transform.position;
            Transform View = Camera.main != null ? Camera.main.transform : Player.transform;
            // 듣는 위치는 카메라가 아니라 내 캐릭터 (3인칭 카메라가 멀어져도 거리 기준은 캐릭터끼리), 방향만 카메라를 따른다
            Voice.SetPosition(Feet + Vector3.up * Data.MouthHeight, Feet + Vector3.up * Data.MouthHeight, View.forward, View.up);
        }
    }
}
