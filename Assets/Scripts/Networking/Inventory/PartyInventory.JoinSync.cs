using System.Collections.Generic;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    public sealed partial class PartyInventory
    {
        private readonly HashSet<ulong> SynchronizedClients = new HashSet<ulong>();
        private readonly List<ulong> PendingStartingItemClients = new List<ulong>(2);
        private NetworkSceneManager JoinSyncSceneManager;

        public void ServerGrantStartingItemsWhenSynchronized(NetworkPlayer Player)
        {
            if (!IsServer || !IsSpawned || Player == null)
            {
                return;
            }

            if (ServerIsJoinSyncPending(Player.OwnerClientId))
            {
                if (!PendingStartingItemClients.Contains(Player.OwnerClientId))
                {
                    PendingStartingItemClients.Add(Player.OwnerClientId);
                }

                return;
            }

            ServerEnsureStartingItems(Player.InventorySlot);
        }

        private bool ServerIsJoinSyncPending(ulong ClientId)
        {
            return ClientId != NetworkManager.ServerClientId && JoinSyncSceneManager != null && NetworkManager.NetworkConfig.EnableSceneManagement
                   && NetworkManager.NetworkConfig.PlayerPrefab != null && !SynchronizedClients.Contains(ClientId);
        }

        private void OnJoinSyncSpawn()
        {
            if (IsServer && NetworkManager.SceneManager != null)
            {
                JoinSyncSceneManager = NetworkManager.SceneManager;
                JoinSyncSceneManager.OnSynchronizeComplete += OnClientSynchronized;
            }
        }

        private void OnJoinSyncDespawn()
        {
            if (JoinSyncSceneManager != null)
            {
                JoinSyncSceneManager.OnSynchronizeComplete -= OnClientSynchronized;
                JoinSyncSceneManager = null;
            }

            SynchronizedClients.Clear();
            PendingStartingItemClients.Clear();
        }

        private void OnClientSynchronized(ulong ClientId)
        {
            SynchronizedClients.Add(ClientId);
            if (!PendingStartingItemClients.Remove(ClientId))
            {
                return;
            }

            if (NetworkManager.ConnectedClients.TryGetValue(ClientId, out NetworkClient Client) && Client.PlayerObject != null
                && Client.PlayerObject.TryGetComponent(out NetworkPlayer Player))
            {
                ServerEnsureStartingItems(Player.InventorySlot);
            }
        }
    }
}
