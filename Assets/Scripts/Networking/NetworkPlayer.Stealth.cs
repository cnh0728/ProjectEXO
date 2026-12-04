using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        // 금군 감지는 호스트가 하므로 앉음 상태를 호스트에 알린다. 앉은 자세 애니메이션은 NetworkAnimator가 옮긴다.
        public readonly NetworkVariable<bool> Crouching = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public bool bIsCrouching => Crouching.Value;
        // 근접 감지(서서 움직임) 판정용. 호스트가 위치 변화로 잰다 — 동기화 값을 늘리지 않는다.
        public float ServerPlanarSpeed { get; private set; }
        private Vector3 ServerLastPosition;
        private bool bHasServerLastPosition;

        private void ServerTickStealth(float DeltaTime)
        {
            Vector3 Position = transform.position;
            if (bHasServerLastPosition && DeltaTime > 0f)
            {
                Vector3 Delta = Position - ServerLastPosition;
                Delta.y = 0f;
                ServerPlanarSpeed = Delta.magnitude / DeltaTime;
            }

            ServerLastPosition = Position;
            bHasServerLastPosition = true;
        }

        private void OnLocalCrouchChanged(bool bCrouching)
        {
            Crouching.Value = bCrouching;
        }

        private void OnLocalBellRung()
        {
            BellRungRpc();
        }

        // 소리 위치는 클라이언트 값 대신 호스트가 아는 위치를 쓴다
        [Rpc(SendTo.Server)]
        private void BellRungRpc()
        {
            NetworkEnemy.ServerHearBell(transform.position, Time.time);
        }
    }
}
