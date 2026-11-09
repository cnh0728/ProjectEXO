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

        /// <summary>
        /// [2026-11-08 추가] 아이템 종류 → 인벤토리 화면 섹션 (탭 대신 한 화면 카테고리 정렬). 재화는 화면에 보이지 않으므로 false.
        /// 소모품 → 물약 섹션, 장비 → 장비 섹션, 그 밖의 종류(앞으로 추가될 재료·열쇠 등) → 획득 아이템 격자.
        /// </summary>
        public static bool TryGetSection(EItemKind Kind, out EInventorySection Section)
        {
            switch (Kind)
            {
                case EItemKind.Currency:
                    Section = EInventorySection.Loot;
                    return false;
                case EItemKind.Consumable:
                    Section = EInventorySection.Potion;
                    return true;
                case EItemKind.Equipment:
                    Section = EInventorySection.Equipment;
                    return true;
                default:
                    Section = EInventorySection.Loot;
                    return true;
            }
        }

        /// <summary>
        /// [2026-11-08 변경] DEC-054 장비 점유 = 수량 기준 (회의 결정 "두 개 줍고 두 명이 쓴다"): 보유 수량이 동시에 장착할 수 있는 인원이다.
        /// 다른 플레이어가 장착 중인 수가 보유 수량 이상이면 나는 장착할 수 없다(자물쇠). 내가 이미 장착 중이면 잠기지 않는다.
        /// 쌍검은 2개로 시작해 둘 다 장착, 활은 주운 수만큼. 소유자 측 장착 검사·호스트 검증·UI 자물쇠가 모두 이 함수를 쓴다.
        /// 점유는 상대가 다른 장비로 바꾸거나(장착 해제) 접속을 끊으면(스폰 해제) 풀린다. 배타 플래그(DEC-053)는 폐기.
        /// </summary>
        public static bool IsEquipLocked(int OwnedCount, int OtherHolders, bool bEquippedByLocal)
        {
            return !bEquippedByLocal && OtherHolders >= OwnedCount;
        }

        /// <summary>
        /// [2026-11-09 추가] 호스트 검증용 (DEC-054): 장착 값이 **이미 바뀐 뒤**에 부르므로 "내가 장착 중" 예외를 두면 안 된다.
        /// 장착 중인 플레이어 전원(자신 포함)이 보유 수량을 넘으면 초과 점유 → 늦게 바뀐 쪽을 되돌린다.
        /// 2026-11-08 2인 Play에서 <see cref="IsEquipLocked"/>를 호스트 검증에 그대로 쓰자 자기 예외에 걸려 되돌림이 안 되던 결함의 수정.
        /// </summary>
        public static bool IsEquipOverOccupied(int OwnedCount, int HoldersIncludingSelf)
        {
            return HoldersIncludingSelf > OwnedCount;
        }

        /// <summary>
        /// [2026-11-08 추가] 획득 아이템 격자 칸 수 규칙: 새 종류를 더할 때 보유 종류 수가 칸 수 미만이어야 한다. 칸 수 0 이하면 제한 없음.
        /// 칸 수의 출처는 PartyInventory.LootSlotCapacity(데이터) 하나이고 UI 격자도 같은 값을 그린다.
        /// </summary>
        public static bool CanAddLootKind(int CurrentKinds, int Capacity)
        {
            return Capacity <= 0 || CurrentKinds < Capacity;
        }

        /// <summary>
        /// [2026-11-09 추가] 드롭 가능 수량 (인벤토리 아이템 드롭). 물약 등 일반 아이템은 보유 수량 전부가 후보이고,
        /// 장비는 누군가 장착 중인 개수를 뺀 나머지만 드롭할 수 있다 (<c>보유 − 장착 중</c>). 장착 해제는 하지 않으므로 장착 중인 무기는 0개가 되지 않는다.
        /// 요청 수량(<paramref name="Requested"/>)이 후보보다 크면 후보로 줄인다 (나중에 "전량 드롭"을 붙이는 자리). 드롭 불가면 0.
        /// </summary>
        public static int ResolveDropAmount(int Owned, int EquippedHolders, bool bEquippable, int Requested)
        {
            if (Owned <= 0 || Requested <= 0)
            {
                return 0;
            }

            int Available = bEquippable ? Owned - (EquippedHolders < 0 ? 0 : EquippedHolders) : Owned;
            if (Available <= 0)
            {
                return 0;
            }

            return Requested < Available ? Requested : Available;
        }

        /// <summary>회복약 적용 후 HP. 최대 HP를 넘지 않고, 음수 회복량은 0으로 본다. (HP가 가득이어도 소비되는 기존 규칙은 호출자가 유지한다.)</summary>
        public static float ApplyHeal(float Health, float MaxHealth, float HealAmount)
        {
            float Healed = Health + (HealAmount < 0f ? 0f : HealAmount);
            return Healed > MaxHealth ? MaxHealth : Healed;
        }
    }
}
