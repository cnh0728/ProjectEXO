using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-10-30 추가] 호스트 소유 월드 아이템 (DEC-011). 줍기·흡수는 호스트가 거리로 검증한 뒤 플레이어 인벤토리(호스트 소유)에 넣고 디스폰한다.
    /// 재화는 호스트가 매 틱 플레이어와의 거리를 보고 자동 흡수, 소모품·장비는 플레이어가 E로 요청한다.
    /// </summary>
    [RequireComponent(typeof(WorldItem))]
    public sealed class NetworkWorldItem : NetworkBehaviour
    {
        [SerializeField] private WorldItem Item;
        /// <summary>클라이언트 화면과 호스트 위치 차이를 감안한 거리 허용치 [임시].</summary>
        [SerializeField] private float DistanceTolerance = 1.0f;

        private bool bConsumed;

        private void Reset()
        {
            Item = GetComponent<WorldItem>();
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || bConsumed || Item == null || !Item.bAutoAbsorb)
            {
                return;
            }

            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject == null || !PlayerObject.TryGetComponent(out NetworkPlayer Player) || Player.bIsDead)
                {
                    continue;
                }

                if (Item.IsWithinInteractRadius(PlayerObject.transform.position))
                {
                    ServerGiveTo(Player);
                    return;
                }
            }
        }

        /// <summary>E 줍기 요청. 어느 클라이언트든 보낼 수 있고 호스트가 요청자와의 거리를 검증한다.</summary>
        [Rpc(SendTo.Server, RequireOwnership = false)]
        public void RequestPickupRpc(RpcParams Params = default)
        {
            if (bConsumed || Item == null)
            {
                return;
            }

            ulong Requester = Params.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(Requester, out NetworkClient Client) || Client.PlayerObject == null
                || !Client.PlayerObject.TryGetComponent(out NetworkPlayer Player) || Player.bIsDead)
            {
                return;
            }

            Vector3 Delta = transform.position - Client.PlayerObject.transform.position;
            Delta.y = 0f;
            float Allowed = Item.InteractRadius + DistanceTolerance;
            if (Delta.sqrMagnitude > Allowed * Allowed)
            {
                return; // 너무 멀다 (늦은 요청 또는 부정 요청)
            }

            ServerGiveTo(Player);
        }

        private void ServerGiveTo(NetworkPlayer Player)
        {
            if (bConsumed)
            {
                return;
            }

            bConsumed = true;
            Player.ServerReceiveItem(Item.Item);
            NetworkObject.Despawn(true);
        }
    }
}
