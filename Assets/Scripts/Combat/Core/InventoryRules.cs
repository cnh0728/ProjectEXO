namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-04 추가] 공유 인벤토리에서 잘 알려진 아이템 ID (DESIGN-GAMEPLAY-INV-001). 값은 DA_Item_* 에셋의 Id와 같아야 한다 (ItemCatalogTests가 검사).
    /// 에셋 이름·프리팹 이름과 무관한 안정 ID다. 체크포인트 마이그레이션(V1→V2)과 R 단축키 같은 "기본 물약" 경로에만 쓴다.
    /// </summary>
    public static class ItemIds
    {
        public const int Currency = 1;
        public const int Potion = 2;
        public const int Sword = 10;
        public const int Bow = 11;
    }

    /// <summary>
    /// [2026-11-04 추가] 공유 인벤토리 수량 규칙 (DESIGN-GAMEPLAY-INV-001). 순수 함수. 호스트가 NetworkList를 고치기 전에 호출해
    /// "추가 가능한가 / 소비 가능한가 / 얼마가 되는가"를 판정한다. 중복 획득 거부(무기 MaxStack=1)·음수 수량 방지·리필의 단일 출처.
    /// </summary>
    public static class InventoryRules
    {
        /// <summary>더할 수 있는가. 수량이 0 이하이거나, 이미 최대 중첩이면 거부한다 (무기 MaxStack=1이면 보유 중 중복 획득 거부).</summary>
        public static bool CanAdd(int Current, int Amount, int MaxStack)
        {
            return Amount > 0 && MaxStack > 0 && Current < MaxStack;
        }

        /// <summary>
        /// 더한다. 실패하면 false이고 <paramref name="NewCount"/>는 Current(음수면 0) 그대로다. 최대 중첩을 넘는 부분은 버린다
        /// (엽전 9,990 + 100 → 최대치까지만). 하나도 못 넣으면 실패라서 월드 아이템이 남는다.
        /// </summary>
        public static bool TryAdd(int Current, int Amount, int MaxStack, out int NewCount)
        {
            if (Current < 0) Current = 0;
            if (!CanAdd(Current, Amount, MaxStack))
            {
                NewCount = Current;
                return false;
            }

            long Sum = (long)Current + Amount;
            NewCount = Sum > MaxStack ? MaxStack : (int)Sum;
            return true;
        }

        public static bool CanConsume(int Current, int Amount)
        {
            return Amount > 0 && Current >= Amount;
        }

        /// <summary>뺀다. 모자라면 false이고 수량은 그대로 (0 미만으로 내려가지 않는다 — 동시 사용 보호의 마지막 방어선).</summary>
        public static bool TryConsume(int Current, int Amount, out int NewCount)
        {
            if (Current < 0) Current = 0;
            if (!CanConsume(Current, Amount))
            {
                NewCount = Current;
                return false;
            }

            NewCount = Current - Amount;
            return true;
        }

        public static bool IsOwned(int Count)
        {
            return Count > 0;
        }

        /// <summary>부활·재시작 리필: 켜져 있으면 최대 중첩으로 "설정"한다 (더하기가 아니라서 여러 번 불려도 같은 값).</summary>
        public static int ResolveRefill(int Current, int MaxStack, bool bRefill)
        {
            if (!bRefill) return Current < 0 ? 0 : Current;
            return MaxStack < 0 ? 0 : MaxStack;
        }

        /// <summary>저장 파일 등 외부에서 읽은 수량을 0~MaxStack으로 맞춘다.</summary>
        public static int ClampLoaded(int Count, int MaxStack)
        {
            if (Count < 0) return 0;
            if (MaxStack >= 0 && Count > MaxStack) return MaxStack;
            return Count;
        }

        /// <summary>회복약 적용 후 HP. 최대 HP를 넘지 않고, 음수 회복량은 0으로 본다. (HP가 가득이어도 소비되는 기존 규칙은 호출자가 유지한다.)</summary>
        public static float ApplyHeal(float Health, float MaxHealth, float HealAmount)
        {
            float Healed = Health + (HealAmount < 0f ? 0f : HealAmount);
            return Healed > MaxHealth ? MaxHealth : Healed;
        }
    }
}
