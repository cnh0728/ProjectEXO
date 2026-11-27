using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class PartyInventory
    {
        private readonly List<string> GrantedBossRewards = new List<string>(4);
        private readonly List<EFiveElement> RewardDayElements = new List<EFiveElement>(2);
        private readonly List<FBossRewardPick> RewardPicks = new List<FBossRewardPick>(4);
        private System.Random RewardRandom;

        public bool HasGrantedBossReward(string RewardId) => GrantedBossRewards.Contains(RewardId);

        private void ServerResetBossRewards()
        {
            GrantedBossRewards.Clear();
        }

        private void ServerCollectBossRewards(ref FPartySnapshot Snapshot)
        {
            Snapshot.GrantedBossRewards = GrantedBossRewards.ToArray();
        }

        private void ServerApplyBossRewards(FPartySnapshot Snapshot)
        {
            if (Snapshot.GrantedBossRewards == null)
            {
                return;
            }

            for (int I = 0; I < Snapshot.GrantedBossRewards.Length; I++)
            {
                string Id = Snapshot.GrantedBossRewards[I];
                if (!string.IsNullOrEmpty(Id) && !GrantedBossRewards.Contains(Id))
                {
                    GrantedBossRewards.Add(Id);
                }
            }
        }

        private void ServerGrantBossRewards(NetworkEnemy Enemy, ItemProgressionData Rules)
        {
            for (int I = 0; I < Rules.BossRewardCount; I++)
            {
                FBossRewardRule Reward = Rules.GetBossReward(I);
                if (Reward == null || Reward.BossEnemy == null || Reward.BossEnemy.Config != Enemy.Config
                    || string.IsNullOrEmpty(Reward.RewardId) || GrantedBossRewards.Contains(Reward.RewardId))
                {
                    continue;
                }

                GrantedBossRewards.Add(Reward.RewardId);
                ServerDropBossReward(Reward, Enemy.transform);
            }
        }

        private void ServerDropBossReward(FBossRewardRule Reward, Transform Origin)
        {
            ItemDropRulesData DropRules = Catalog != null ? Catalog.Drop : null;
            if (DropRules == null || NetworkManager == null || NetworkManager.SpawnManager == null)
            {
                return;
            }

            RewardDayElements.Clear();
            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int P = 0; P < Players.Count; P++)
            {
                if (Players[P] != null && Players[P].TryGetComponent(out NetworkPlayer Player) && Player.IsSpawned && Player.InventorySlot != LegacySharedOwner)
                {
                    RewardDayElements.Add(Player.Element);
                }
            }

            RewardRandom ??= new System.Random(System.Guid.NewGuid().GetHashCode());
            BossRewardRules.Pick(RewardDayElements, Reward.PerPlayerCount, Reward.ColorRule == EBossRewardColorRule.DayStemElement, Reward.TypePool, RewardRandom, RewardPicks);
            for (int I = 0; I < RewardPicks.Count; I++)
            {
                ItemData Item = FindRewardItem(Reward.Tier, RewardPicks[I]);
                if (Item == null)
                {
                    Debug.LogError($"[PartyInventory] {Reward.RewardId}: {Reward.Tier} {RewardPicks[I].Element} {RewardPicks[I].Type} 아이템(드랍 프리팹 포함)이 카탈로그에 없습니다.", this);
                    continue;
                }

                Vector3 Position = ItemDropSpawner.ComputeDropPosition(Origin, DropRules.Config);
                ItemDropSpawner.Spawn(Item, 1, Position, DropRules.Config, Time.time);
            }
        }

        private ItemData FindRewardItem(EItemTier Tier, FBossRewardPick Pick)
        {
            IReadOnlyList<ItemData> Items = Catalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && Item.bAccessory && Item.Tier == Tier && Item.Type == Pick.Type && Item.Element == Pick.Element && Item.DropPrefab != null)
                {
                    return Item;
                }
            }

            return null;
        }
    }
}
