using System;
using UnityEngine;

namespace ProjectEXO.Save
{
    /// <summary>스냅샷 읽기 실패 이유. 호출자는 로그만 남기고 새로 시작한다.</summary>
    public enum ESnapshotLoadError
    {
        None = 0,
        /// <summary>문자열이 비었다.</summary>
        Empty = 1,
        /// <summary>JSON이 아니다.</summary>
        Malformed = 2,
        /// <summary>Version 필드가 없거나 0 이하.</summary>
        InvalidVersion = 3,
        /// <summary>이 빌드보다 새 버전이 쓴 파일.</summary>
        NewerVersion = 4
    }

    /// <summary>
    /// [2026-11-01 추가] 스냅샷 ↔ JSON (Phase F, DEC-019). 형식은 버전 필드가 있는 JSON(JsonUtility, 설치된 jsonserialize 모듈).
    /// 쓸 때는 항상 <see cref="CurrentVersion"/>을 적고, 읽을 때는 새 버전을 거부하고 구버전은 빠진 필드를 기본값으로 채운다.
    /// 파일 IO는 <see cref="ISnapshotStore"/>가 맡는다. 예외를 밖으로 던지지 않는다.
    /// </summary>
    public static class SnapshotSerializer
    {
        // [2026-11-04 변경] 1 → 2: 공유 인벤토리(Party) 추가, 플레이어별 재화·무기 마스크 폐기 (DESIGN-GAMEPLAY-INV-001 §7)
        public const int CurrentVersion = 2;

        public static string ToJson(FCheckpointSnapshot Snapshot)
        {
            Snapshot.Version = CurrentVersion;
            Snapshot.Party.Items ??= Array.Empty<FItemStackSnapshot>();
            Snapshot.Players ??= Array.Empty<FPlayerSnapshot>();
            // [2026-11-04 추가] 레거시 필드는 항상 0으로 써서 V1 값이 V2 파일에 남아 이중 합산되는 일을 막는다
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

        /// <summary>구버전 파일의 빠진 필드를 기본값으로 채운다. 항목이 늘면 여기에 버전별 변환을 추가한다.</summary>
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
            Snapshot.Version = CurrentVersion;
            return Snapshot;
        }

        /// <summary>
        /// [2026-11-04 추가] V1(플레이어별 인벤토리) → V2(공유). 규칙:
        /// 검은 기본 보유 / 어느 플레이어든 UnlockedWeaponMask bit1(활)이 켜져 있으면 활 보유 /
        /// 플레이어별 엽전은 합산(int 상한) / 회복약은 저장하지 않음(리필 규칙).
        /// 변환 뒤 V1 레거시 필드를 0으로 비우고 Version을 올리므로, 같은 객체를 다시 Migrate해도 합산이 반복되지 않는다
        /// (Version ≥ 2는 이 함수에 들어오지 않는다). 장착 슬롯은 플레이어별 그대로.
        /// </summary>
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
