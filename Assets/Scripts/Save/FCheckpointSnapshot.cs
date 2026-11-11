using System;

namespace ProjectEXO.Save
{
    /// <summary>
    /// [2026-11-01 추가] 체크포인트 스냅샷의 플레이어 1명분 (Phase F, DEC-019). 슬롯 순서는 배열 인덱스(0 = 호스트, 1 = 게스트).
    /// JsonUtility로 직렬화하므로 public 필드·기본형만 쓴다. 생년월일은 넣지 않는다(DEC-004, 오행 값만).
    /// HP·물약 개수·위치는 넣지 않는다: 체크포인트 재시작 규칙이 되돌린다(Respawn_Checkpoint.md).
    /// </summary>
    [Serializable]
    public struct FPlayerSnapshot
    {
        /// <summary>EFiveElement 값 (0 = None). [2026-11-11 변경] 명식이 있으면 일간 오행을 같이 적을 뿐, 읽을 때는 <see cref="SajuChart"/>가 우선이다.</summary>
        public int Element;
        /// <summary>
        /// [2026-11-11 추가] 확정 명식 8글자 + "본명" 표시 (<c>SajuChartRules.Pack</c> 형식, DEC-059). 0 = 없음.
        /// 이 필드가 없던 파일은 0으로 읽히고, 그때는 플레이어가 이번에 확정한 명식(없으면 새 무작위)을 쓴다. 필드 추가뿐이라 Version은 올리지 않았다.
        /// </summary>
        public long SajuChart;
        /// <summary>플레이어별 장착 슬롯 (공유 인벤토리와 무관하게 플레이어마다 독립).</summary>
        public int EquippedSlot;
        // [2026-11-04 변경] 아래 3개는 Version 1 파일을 읽기 위한 레거시 필드다 (공유 인벤토리 도입, DESIGN-GAMEPLAY-INV-001).
        // 읽을 때 Migrate가 FPartySnapshot으로 옮기고 0으로 비우며, 쓸 때는 항상 0이다. 새 코드는 Party를 쓴다.
        public int UnlockedWeaponMask;
        public int Currency;
        public float ConsumableHealAmount;
    }

    /// <summary>
    /// [2026-11-01 추가] 체크포인트 도달 순간의 진행 상태 (Phase F, DEC-019). 버전 필드를 두어 항목이 늘어도 구버전 파일을 읽는다.
    /// 항목 전체 목록(레벨/스탯·지름길·월드 아이템 등)은 기획 확정 전이라 Version 2 이후로 미룬다 (Design/Save/Checkpoint_Snapshot.md §3.2).
    /// </summary>
    [Serializable]
    public struct FCheckpointSnapshot
    {
        public int Version;
        public int CheckpointIndex;
        /// <summary>저장 시각 (DateTime.UtcNow.Ticks). 표시·디버그용.</summary>
        public long SavedAtUtcTicks;
        // [2026-11-04 추가] Version 2: 두 플레이어가 공유하는 인벤토리 (엽전·검·활 …).
        public FPartySnapshot Party;
        public FPlayerSnapshot[] Players;

        public int PlayerCount => Players != null ? Players.Length : 0;

        public bool TryGetPlayer(int Slot, out FPlayerSnapshot Player)
        {
            if (Players != null && Slot >= 0 && Slot < Players.Length)
            {
                Player = Players[Slot];
                return true;
            }

            Player = default;
            return false;
        }
    }
}
