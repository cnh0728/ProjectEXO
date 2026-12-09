using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 동기화된 사망·부활 진행도(DEC-176)를 두 화면의 부활 범위 연출로 넘긴다. 새로 보내는 네트워크 값은 없다.
    [RequireComponent(typeof(NetworkPlayer), typeof(ReviveZoneVisual))]
    public sealed class ReviveZoneDriver : MonoBehaviour
    {
        private NetworkPlayer Player;
        private ReviveZoneVisual Visual;
        private bool bWasDead;

        private void Awake()
        {
            Player = GetComponent<NetworkPlayer>();
            Visual = GetComponent<ReviveZoneVisual>();
        }

        private void LateUpdate()
        {
            bool bDead = Player.bIsDead;
            if (bWasDead && !bDead) Visual.NotifyRevived();
            bWasDead = bDead;

            PartyRespawnManager Party = PartyRespawnManager.Instance;
            bool bShow = bDead && Party != null && !Party.bWipeDeclared;
            float Radius = Party != null ? Party.Config.ReviveRadius : 0f;
            Visual.Present(bShow, Radius, Player.RevivePercent.Value / 100f, Time.time);
        }
    }
}
