namespace ProjectEXO.Combat.Core
{
    /// <summary>[2026-10-30 추가] 월드 아이템 종류 (DEC-011). 재화는 근처에서 자동 흡수, 소모품·장비는 E로 줍는다.</summary>
    public enum EItemKind : byte
    {
        /// <summary>재화. 자동 흡수.</summary>
        Currency = 0,
        /// <summary>소모품. 슬롯에 들어가고 R로 사용.</summary>
        Consumable = 1,
        /// <summary>장비. 무기 슬롯을 해금한다.</summary>
        Equipment = 2
    }
}
