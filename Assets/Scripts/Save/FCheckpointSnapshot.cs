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
        /// <summary>EFiveElement 값 (0 = None).</summary>
        public int Element;
        public int EquippedSlot;
        public int UnlockedWeaponMask;
        public int Currency;
        /// <summary>마지막에 주운 물약의 회복량. 개수는 저장하지 않는다(재시작 때 최대로 리필).</summary>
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
