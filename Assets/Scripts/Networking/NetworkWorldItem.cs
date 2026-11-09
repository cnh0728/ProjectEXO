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

        public override void OnNetworkSpawn()
        {
            // [2026-11-09 추가] 드롭으로 동적 스폰된 아이템은 스폰 위치를 받은 뒤 흔들림 기준을 다시 잡는다 (씬 배치 아이템은 같은 값)
            if (Item != null)
            {
                Item.RefreshBasePosition();
            }
        }

        private void Update()
        {
            // [2026-11-09 변경] 드롭 직후 쿨다운 동안은 자동 흡수하지 않는다
            if (!IsServer || !IsSpawned || bConsumed || Item == null || !Item.bAutoAbsorb || !Item.CanBePickedUp(Time.time))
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
            // [2026-11-09 변경] 드롭 직후 쿨다운 동안은 E 줍기도 받지 않는다
            if (bConsumed || Item == null || !Item.CanBePickedUp(Time.time))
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

        /// <summary>
        /// [2026-11-04 변경] 요청자 플레이어가 아니라 공유 인벤토리에 넣는다. 거부되면(이미 보유한 무기·최대 수량·카탈로그 없음)
        /// 월드 아이템을 소비/디스폰하지 않고 그대로 둔다. 요청자의 거리·생존 검증은 호출 전에 끝나 있다.
        /// </summary>
        private void ServerGiveTo(NetworkPlayer Player)
        {
            if (bConsumed)
            {
                return;
            }

            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.ServerTryAdd(Item.Item, Item.PickupAmount))
            {
                return;
            }

            bConsumed = true;
            NetworkObject.Despawn(true);
        }
    }
}
