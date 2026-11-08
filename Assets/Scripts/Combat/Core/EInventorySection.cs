namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-08 추가] 인벤토리 화면의 카테고리 섹션 (탭을 대체, 한 화면에 위에서부터 이 순서로 놓인다).
    /// 아이템 종류(<see cref="EItemKind"/>) → 섹션 변환은 <see cref="InventoryRules.GetSection"/>가 한다.
    /// 값은 표시 순서이며 네트워크·저장에는 쓰지 않는다.
    /// </summary>
    public enum EInventorySection : byte
    {
        /// <summary>물약 · 둘이 함께 사용 (공유 수량 소모품).</summary>
        Potion = 0,
        /// <summary>장비 · 두 플레이어가 나눠 쓰는 무기.</summary>
        Equipment = 1,
        /// <summary>획득 아이템 · 필드에서 주운 그 밖의 아이템 (격자).</summary>
        Loot = 2
    }
}
