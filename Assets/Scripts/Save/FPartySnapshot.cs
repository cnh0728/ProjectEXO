using System;

namespace ProjectEXO.Save
{
    /// <summary>[2026-11-04 추가] 공유 인벤토리 항목 하나 (아이템 ID + 수량). JsonUtility용 public 필드.</summary>
    [Serializable]
    public struct FItemStackSnapshot
    {
        public int ItemId;
        public int Count;
    }

    /// <summary>
    /// [2026-11-04 추가] 체크포인트 스냅샷 Version 2의 파티 공유 상태 (DESIGN-GAMEPLAY-INV-001 §7).
    /// 엽전·검·활 등 "보유" 항목만 담는다. 회복약은 담지 않는다: 부활·재시작 때 최대로 리필하는 기존 규칙(DEC-018 ③)을 유지한다.
    /// 아이템이 늘어도 필드가 늘지 않고 ID 항목만 늘어난다.
    /// </summary>
    [Serializable]
    public struct FPartySnapshot
    {
        public FItemStackSnapshot[] Items;

        public int ItemCount => Items != null ? Items.Length : 0;

        /// <summary>해당 아이템 ID의 저장 수량 (없으면 0).</summary>
        public int GetCount(int ItemId)
        {
            if (Items == null)
            {
                return 0;
            }

            int Total = 0;
            for (int I = 0; I < Items.Length; I++)
            {
                if (Items[I].ItemId == ItemId && Items[I].Count > 0)
                {
                    Total += Items[I].Count;
                }
            }

            return Total;
        }
    }
}
