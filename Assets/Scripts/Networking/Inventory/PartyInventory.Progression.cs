using System;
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
        public const sbyte NoZone = -1;

        public readonly NetworkVariable<sbyte> ZoneIndex = new NetworkVariable<sbyte>(NoZone, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> ZoneKillCount = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<int> EquipSlotsIncreased;

        private readonly List<ItemData> DropCandidates = new List<ItemData>(32);

        public ItemProgressionData Progression => Catalog != null ? Catalog.Progression : null;
        public int EquipSlotCount => Progression != null ? Progression.GetEquipSlotCount(ZoneIndex.Value) : 0;

        public string CurrentZoneId
        {
            get
            {
                FZoneItemRule Zone = Progression != null ? Progression.GetZone(ZoneIndex.Value) : null;
                return Zone != null ? Zone.ZoneId : string.Empty;
            }
        }

        private void OnProgressionSpawn()
        {
            ZoneIndex.OnValueChanged += OnZoneChanged;
        }

        private void OnProgressionDespawn()
        {
            ZoneIndex.OnValueChanged -= OnZoneChanged;
        }

        private void OnZoneChanged(sbyte Previous, sbyte Current)
        {
            ItemProgressionData Rules = Progression;
            if (Rules != null && Previous != NoZone && Rules.GetEquipSlotCount(Current) > Rules.GetEquipSlotCount(Previous))
            {
                EquipSlotsIncreased?.Invoke(Rules.GetEquipSlotCount(Current));
            }

            Changed?.Invoke();
        }

        private void ServerResetProgression()
        {
            ZoneIndex.Value = NoZone;
            ZoneKillCount.Value = 0;
            ServerResetBossRewards();
            ServerAdvanceZones();
        }

        private void ServerCollectProgression(ref FPartySnapshot Snapshot)
        {
            Snapshot.ZoneIndex = ZoneIndex.Value;
            Snapshot.ZoneKillCount = ZoneKillCount.Value;
            ServerCollectBossRewards(ref Snapshot);
        }

        private void ServerApplyProgression(FPartySnapshot Snapshot)
        {
            ServerApplyBossRewards(Snapshot);
            if (Snapshot.ZoneIndex > ZoneIndex.Value && Progression != null && Snapshot.ZoneIndex < Progression.ZoneCount)
            {
                ZoneIndex.Value = (sbyte)Snapshot.ZoneIndex;
                ZoneKillCount.Value = Mathf.Max(0, Snapshot.ZoneKillCount);
            }

            ServerAdvanceZones();
        }

        private void ServerSetZone(int Index)
        {
            if (Index <= ZoneIndex.Value || Index > sbyte.MaxValue)
            {
                return;
            }

            ZoneIndex.Value = (sbyte)Index;
            ZoneKillCount.Value = 0;
        }

        private void ServerAdvanceZones()
        {
            ItemProgressionData Rules = Progression;
            if (Rules == null)
            {
                return;
            }

            while (ZoneIndex.Value + 1 < Rules.ZoneCount)
            {
                FZoneItemRule Next = Rules.GetZone(ZoneIndex.Value + 1);
                FZoneItemRule Current = Rules.GetZone(ZoneIndex.Value);
                bool bEnter = Next.EnterWhen == EZoneEnterCondition.GameStart
                              || (Next.EnterWhen == EZoneEnterCondition.PreviousZoneGuaranteeDone && Current != null
                                  && Current.GuaranteedKillCount > 0 && ZoneKillCount.Value >= Current.GuaranteedKillCount);
                if (!bEnter)
                {
                    return;
                }

                ServerSetZone(ZoneIndex.Value + 1);
            }
        }

        public void ServerOnEnemyKilled(NetworkEnemy Enemy)
        {
            if (!IsServer || !IsSpawned || Enemy == null || Enemy.Config == null)
            {
                return;
            }

            if (Enemy.Config.bUsesBossRules)
            {
                ServerRefillConsumables();
            }

            ItemProgressionData Rules = Progression;
            if (Rules == null)
            {
                return;
            }

            ServerGrantBossRewards(Enemy, Rules);
            for (int I = ZoneIndex.Value + 1; I < Rules.ZoneCount; I++)
            {
                FZoneItemRule Zone = Rules.GetZone(I);
                if (Zone.EnterWhen == EZoneEnterCondition.BossKilled && Zone.EnterBoss != null && Zone.EnterBoss.Config == Enemy.Config)
                {
                    ServerSetZone(I);
                    ServerAdvanceZones();
                    return;
                }
            }

            if (Enemy.Config.bUsesMobRules)
            {
                ServerDropForMobKill(Enemy.transform, Enemy.ServerForcedDropCount);
            }
        }

        private void ServerDropForMobKill(Transform Origin, int ForcedCount)
        {
            FZoneItemRule Zone = Progression.GetZone(ZoneIndex.Value);
            if (Zone == null)
            {
                return;
            }

            int Count = ForcedCount >= 0 ? ForcedCount : ItemDropRules.ResolveMobDropCount(ZoneKillCount.Value, Zone.GuaranteedKillCount, Zone.ItemsPerGuaranteedKill, Zone.PostGuaranteeChance, Zone.PostGuaranteeItems, UnityEngine.Random.value);
            ZoneKillCount.Value = ZoneKillCount.Value + 1;
            for (int I = 0; I < Count; I++)
            {
                ServerSpawnRandomDrop(Origin);
            }

            ServerAdvanceZones();
        }

        private void ServerSpawnRandomDrop(Transform Origin)
        {
            ItemDropRulesData DropRules = Catalog != null ? Catalog.Drop : null;
            if (DropRules == null)
            {
                return;
            }

            DropCandidates.Clear();
            float TotalWeight = 0f;
            IReadOnlyList<ItemData> Items = Catalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && Item.Tier == EItemTier.Normal && Item.DropWeight > 0f && Item.DropPrefab != null)
                {
                    DropCandidates.Add(Item);
                    TotalWeight += Item.DropWeight;
                }
            }

            int Picked = ItemDropRules.PickWeighted(DropCandidates, D => D.DropWeight, TotalWeight, UnityEngine.Random.value);
            if (Picked < 0)
            {
                return;
            }

            Vector3 Position = ItemDropSpawner.ComputeDropPosition(Origin, DropRules.Config);
            ItemDropSpawner.Spawn(DropCandidates[Picked], 1, Position, DropRules.Config, Time.time);
        }
    }
}
