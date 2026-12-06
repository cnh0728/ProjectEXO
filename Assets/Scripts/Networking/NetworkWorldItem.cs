using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    [RequireComponent(typeof(WorldItem))]
    public sealed class NetworkWorldItem : NetworkBehaviour
    {
        [SerializeField] private WorldItem Item;
        [SerializeField] private float DistanceTolerance = 1.0f;

        private bool bConsumed;

        private void Reset()
        {
            Item = GetComponent<WorldItem>();
        }

        public override void OnNetworkSpawn()
        {
            if (Item != null)
            {
                Item.RefreshBasePosition();
            }
        }

        private void Update()
        {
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

        [Rpc(SendTo.Server, RequireOwnership = false)]
        public void RequestPickupRpc(RpcParams Params = default)
        {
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
                return;
            }

            ServerGiveTo(Player);
        }

        private void ServerGiveTo(NetworkPlayer Player)
        {
            if (bConsumed)
            {
                return;
            }

            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || Player == null)
            {
                return;
            }

            if (!Inventory.ServerTryAdd(Player.InventorySlot, Item.Item, Item.PickupAmount))
            {
                // Capacity and stack limits are the only refusals a player can cause; catalog misses already log on the host.
                if (!Item.bAutoAbsorb) Player.ServerNotifyInventoryFull();
                return;
            }

            Player.ServerNotifyPickup(Item.Item.Id);

            bConsumed = true;
            NetworkObject.Despawn(true);
        }
    }
}
