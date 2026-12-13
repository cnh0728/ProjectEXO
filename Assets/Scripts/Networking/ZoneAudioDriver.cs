using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Flow;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 구역 소리를 언제 트는지만 정한다: 인트로·엔딩이 아닌 게임 중이고, 체크포인트로 되돌아가는 중이 아닐 때.
    [RequireComponent(typeof(ZoneAudioPlayer))]
    public sealed class ZoneAudioDriver : MonoBehaviour
    {
        private ZoneAudioPlayer Audio;

        private void Awake()
        {
            Audio = GetComponent<ZoneAudioPlayer>();
        }

        private void LateUpdate()
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            GameFlowController Flow = GameFlowController.Instance;
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            bool bActive = Local != null && (Flow == null || Flow.CurrentState == EGameFlowState.InGame) && (Party == null || !Party.bRestarting);
            Audio.Tick(Local != null ? Local.transform.position : Vector3.zero, bActive, Time.unscaledDeltaTime);
        }
    }
}
