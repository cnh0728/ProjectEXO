using System;
using UnityEngine;

namespace ProjectEXO.Save
{
    public enum ESnapshotLoadError
    {
        None = 0,
        Empty = 1,
        Malformed = 2,
        InvalidVersion = 3,
        NewerVersion = 4
    }

    public static class SnapshotSerializer
    {
        public const int CurrentVersion = 4;

        public static string ToJson(FCheckpointSnapshot Snapshot)
        {
            Snapshot.Version = CurrentVersion;
            Snapshot.Party.Items ??= Array.Empty<FItemStackSnapshot>();
            Snapshot.Party.GrantedBossRewards ??= Array.Empty<string>();
            Snapshot.Players ??= Array.Empty<FPlayerSnapshot>();
            FPlayerSnapshot[] Cleaned = new FPlayerSnapshot[Snapshot.Players.Length];
            for (int I = 0; I < Cleaned.Length; I++)
            {
                FPlayerSnapshot Player = Snapshot.Players[I];
                Player.UnlockedWeaponMask = 0;
                Player.Currency = 0;
                Player.ConsumableHealAmount = 0f;
                Cleaned[I] = Player;
            }

            Snapshot.Players = Cleaned;
            return JsonUtility.ToJson(Snapshot, true);
        }

        public static bool TryFromJson(string Json, out FCheckpointSnapshot Snapshot, out ESnapshotLoadError Error)
        {
            Snapshot = default;
            Error = ESnapshotLoadError.None;

            if (string.IsNullOrWhiteSpace(Json))
            {
                Error = ESnapshotLoadError.Empty;
                return false;
            }

            try
            {
                Snapshot = JsonUtility.FromJson<FCheckpointSnapshot>(Json);
            }
            catch (ArgumentException)
            {
                Error = ESnapshotLoadError.Malformed;
                return false;
            }

            if (Snapshot.Version <= 0)
            {
                Error = ESnapshotLoadError.InvalidVersion;
                return false;
            }

            if (Snapshot.Version > CurrentVersion)
            {
                Error = ESnapshotLoadError.NewerVersion;
                return false;
            }

            Snapshot = Migrate(Snapshot);
            return true;
        }

        private static FCheckpointSnapshot Migrate(FCheckpointSnapshot Snapshot)
        {
            Snapshot.Players ??= Array.Empty<FPlayerSnapshot>();
            if (Snapshot.CheckpointIndex < 0)
            {
                Snapshot.CheckpointIndex = 0;
            }

            if (Snapshot.Version < 2)
            {
                Snapshot = MigrateV1ToV2(Snapshot);
            }

            Snapshot.Party.Items ??= Array.Empty<FItemStackSnapshot>();
            Snapshot.Party.GrantedBossRewards ??= Array.Empty<string>();
            Snapshot.Version = CurrentVersion;
            return Snapshot;
        }

        private static FCheckpointSnapshot MigrateV1ToV2(FCheckpointSnapshot Snapshot)
        {
            long CurrencyTotal = 0;
            bool bHasBow = false;
            FPlayerSnapshot[] Players = Snapshot.Players;
            for (int I = 0; I < Players.Length; I++)
            {
                if (Players[I].Currency > 0)
                {
                    CurrencyTotal += Players[I].Currency;
                }

                if ((Players[I].UnlockedWeaponMask & 2) != 0)
                {
                    bHasBow = true;
                }

                Players[I].Currency = 0;
                Players[I].UnlockedWeaponMask = 0;
                Players[I].ConsumableHealAmount = 0f;
            }

            System.Collections.Generic.List<FItemStackSnapshot> Items = new System.Collections.Generic.List<FItemStackSnapshot>(3);
            if (CurrencyTotal > 0)
            {
                Items.Add(new FItemStackSnapshot { ItemId = Combat.Core.ItemIds.Currency, Count = CurrencyTotal > int.MaxValue ? int.MaxValue : (int)CurrencyTotal });
            }

            Items.Add(new FItemStackSnapshot { ItemId = Combat.Core.ItemIds.Sword, Count = 1 });
            if (bHasBow)
            {
                Items.Add(new FItemStackSnapshot { ItemId = Combat.Core.ItemIds.Bow, Count = 1 });
            }

            Snapshot.Party = new FPartySnapshot { Items = Items.ToArray() };
            Snapshot.Players = Players;
            Snapshot.Version = 2;
            return Snapshot;
        }
    }
}
