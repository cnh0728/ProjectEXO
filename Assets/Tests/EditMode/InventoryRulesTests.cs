using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-04 추가] 공유 인벤토리 수량 규칙 (DESIGN-GAMEPLAY-INV-001). 순수 함수 검증.</summary>
    public sealed class InventoryRulesTests
    {
        [Test]
        public void TryAdd_Weapon_FirstPickupAccepted()
        {
            Assert.That(InventoryRules.TryAdd(0, 1, 1, out int New), Is.True);
            Assert.That(New, Is.EqualTo(1));
        }

        [Test]
        public void TryAdd_Weapon_DuplicateRejected_CountUnchanged()
        {
            Assert.That(InventoryRules.TryAdd(1, 1, 1, out int New), Is.False, "이미 보유한 무기는 중복 획득 거부");
            Assert.That(New, Is.EqualTo(1), "수량을 늘리지 않는다");
        }

        [Test]
        public void TryAdd_Potion_CapsAtFive_AndRejectsWhenFull()
        {
            Assert.That(InventoryRules.TryAdd(4, 1, 5, out int New), Is.True);
            Assert.That(New, Is.EqualTo(5));
            Assert.That(InventoryRules.TryAdd(5, 1, 5, out New), Is.False, "5개에서 더 줍기 거부 → 월드 아이템이 남는다");
            Assert.That(New, Is.EqualTo(5));
        }

        [Test]
        public void TryAdd_PartialOverflow_ClampsToMax()
        {
            Assert.That(InventoryRules.TryAdd(3, 10, 5, out int New), Is.True);
            Assert.That(New, Is.EqualTo(5));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void TryAdd_NonPositiveAmount_Rejected(int Amount)
        {
            Assert.That(InventoryRules.TryAdd(2, Amount, 5, out int New), Is.False);
            Assert.That(New, Is.EqualTo(2));
        }

        [Test]
        public void TryAdd_Currency_AccumulatesAndNeverOverflowsInt()
        {
            Assert.That(InventoryRules.TryAdd(10, 10, 999999, out int New), Is.True);
            Assert.That(New, Is.EqualTo(20));
            Assert.That(InventoryRules.TryAdd(int.MaxValue - 1, 100, int.MaxValue, out New), Is.True);
            Assert.That(New, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void TryConsume_Sufficient_Decrements()
        {
            Assert.That(InventoryRules.TryConsume(3, 1, out int New), Is.True);
            Assert.That(New, Is.EqualTo(2));
        }

        [Test]
        public void TryConsume_SimultaneousUseWithOnePotion_ExactlyOneSucceeds()
        {
            // 호스트가 RPC를 순서대로 처리하는 모델: 회복약 1개에 두 요청이 연속으로 들어온다
            int Count = 1;
            int Succeeded = 0;
            for (int Request = 0; Request < 2; Request++)
            {
                if (InventoryRules.TryConsume(Count, 1, out int Next))
                {
                    Count = Next;
                    Succeeded++;
                }
            }

            Assert.That(Succeeded, Is.EqualTo(1));
            Assert.That(Count, Is.EqualTo(0), "음수가 되거나 중복 소비되지 않는다");
        }

        [Test]
        public void TryConsume_Empty_RejectedAndStaysZero()
        {
            Assert.That(InventoryRules.TryConsume(0, 1, out int New), Is.False);
            Assert.That(New, Is.EqualTo(0));
            Assert.That(InventoryRules.TryConsume(-2, 1, out New), Is.False);
            Assert.That(New, Is.EqualTo(0), "손상된 음수도 0으로 정리");
        }

        [Test]
        public void ResolveRefill_SetsToMax_NotAdds_SoRepeatedCallsAreIdempotent()
        {
            int Count = InventoryRules.ResolveRefill(1, 5, true);
            Assert.That(Count, Is.EqualTo(5));
            Assert.That(InventoryRules.ResolveRefill(Count, 5, true), Is.EqualTo(5), "두 번 적용해도 같은 값 (중복 리필 방지)");
        }

        [Test]
        public void ResolveRefill_Disabled_KeepsCurrent()
        {
            Assert.That(InventoryRules.ResolveRefill(2, 5, false), Is.EqualTo(2));
        }

        [TestCase(-1, 5, 0)]
        [TestCase(3, 5, 3)]
        [TestCase(9, 5, 5)]
        public void ClampLoaded_KeepsCountWithinRange(int Count, int Max, int Expected)
        {
            Assert.That(InventoryRules.ClampLoaded(Count, Max), Is.EqualTo(Expected));
        }

        [Test]
        public void ApplyHeal_Potion40_HealsExactlyFortyAndClampsToMax()
        {
            Assert.That(InventoryRules.ApplyHeal(30f, 100f, 40f), Is.EqualTo(70f), "회복약은 40 HP");
            Assert.That(InventoryRules.ApplyHeal(80f, 100f, 40f), Is.EqualTo(100f), "최대 HP 클램프");
            Assert.That(InventoryRules.ApplyHeal(100f, 100f, 40f), Is.EqualTo(100f), "가득이어도 값은 그대로 (소비 여부는 IsHealWasted)");
            Assert.That(InventoryRules.ApplyHeal(30f, 100f, -10f), Is.EqualTo(30f), "음수 회복량은 0 취급");
        }

        [Test]
        public void IsHealWasted_OnlyHealingItemAtFullHealth()
        {
            Assert.IsTrue(InventoryRules.IsHealWasted(100f, 100f, 40f), "가득 차 있으면 쓰지 않는다");
            Assert.IsFalse(InventoryRules.IsHealWasted(99f, 100f, 40f), "조금이라도 깎였으면 쓴다");
            Assert.IsFalse(InventoryRules.IsHealWasted(100f, 100f, 0f), "회복이 없는 소모품은 막지 않는다");
        }

        [Test]
        public void IsOwned_ZeroIsNotOwned()
        {
            Assert.That(InventoryRules.IsOwned(0), Is.False);
            Assert.That(InventoryRules.IsOwned(1), Is.True);
        }

        // [2026-11-08 추가] 탭 대신 섹션 정렬: 종류 → 섹션 (물약 → 장비 → 획득 아이템)
        [TestCase(EItemKind.Consumable, EInventorySection.Potion)]
        [TestCase(EItemKind.Equipment, EInventorySection.Equipment)]
        public void TryGetSection_ConsumableAndEquipment_MapToTheirSections(EItemKind Kind, EInventorySection Expected)
        {
            Assert.That(InventoryRules.TryGetSection(Kind, out EInventorySection Section), Is.True);
            Assert.That(Section, Is.EqualTo(Expected));
        }

        [Test]
        public void TryGetSection_Currency_IsHidden()
        {
            Assert.That(InventoryRules.TryGetSection(EItemKind.Currency, out _), Is.False, "엽전은 인벤토리 화면에 보이지 않는다");
        }

        [Test]
        public void TryGetSection_UnknownKind_FallsBackToLootGrid()
        {
            Assert.That(InventoryRules.TryGetSection((EItemKind)200, out EInventorySection Section), Is.True);
            Assert.That(Section, Is.EqualTo(EInventorySection.Loot), "앞으로 추가될 종류는 획득 아이템 격자로");
        }

        [Test]
        public void SectionOrder_IsPotionEquipmentLoot()
        {
            Assert.That((int)EInventorySection.Potion, Is.LessThan((int)EInventorySection.Equipment));
            Assert.That((int)EInventorySection.Equipment, Is.LessThan((int)EInventorySection.Loot));
        }

        // [2026-11-08 변경] DEC-054 장비 점유 = 수량 기준: 다른 플레이어가 장착 중인 수가 보유 수량 이상이면 잠긴다 (내가 장착 중이면 예외)
        [TestCase(2, 1, false, false, TestName = "IsEquipLocked_TwoSwordsPartnerHoldsOne_NotLocked")]
        [TestCase(2, 2, false, true, TestName = "IsEquipLocked_TwoCopiesBothHeldByOthers_Locked")]
        [TestCase(1, 1, false, true, TestName = "IsEquipLocked_OneBowPartnerHolds_Locked")]
        [TestCase(1, 0, false, false, TestName = "IsEquipLocked_OneBowFree_NotLocked")]
        [TestCase(1, 1, true, false, TestName = "IsEquipLocked_AlreadyEquippedByLocal_NotLocked")]
        public void IsEquipLocked_CountIsNumberOfSimultaneousUsers(int Owned, int OtherHolders, bool bLocal, bool bExpected)
        {
            Assert.That(InventoryRules.IsEquipLocked(Owned, OtherHolders, bLocal), Is.EqualTo(bExpected));
        }

        // [2026-11-09 추가] 호스트 검증은 값이 바뀐 뒤라 자신을 포함해 센다: 활 1개를 둘이 들면 초과, 활 2개면 정상, 쌍검 2개를 둘이 들어도 정상
        [TestCase(1, 2, true, TestName = "IsEquipOverOccupied_OneBowTwoHolders_Over")]
        [TestCase(1, 1, false, TestName = "IsEquipOverOccupied_OneBowOneHolder_Ok")]
        [TestCase(2, 2, false, TestName = "IsEquipOverOccupied_TwoSwordsTwoHolders_Ok")]
        [TestCase(2, 3, true, TestName = "IsEquipOverOccupied_TwoCopiesThreeHolders_Over")]
        public void IsEquipOverOccupied_CountsSelf_AfterValueChanged(int Owned, int Holders, bool bExpected)
        {
            Assert.That(InventoryRules.IsEquipOverOccupied(Owned, Holders), Is.EqualTo(bExpected));
        }

        [Test]
        public void HostValidation_UsesOverOccupied_NotLocked_BecauseSelfIsAlreadyEquipped()
        {
            // 2026-11-08 2인 Play 결함 재현: 게스트가 활(보유 1, 호스트가 장착 중)을 우회 기록 → 호스트 검증 시점엔 게스트도 "장착 중"
            // IsEquipLocked(자기 예외)는 false를 줘 되돌리지 못했고, IsEquipOverOccupied(자신 포함 2 > 1)는 되돌린다
            Assert.That(InventoryRules.IsEquipLocked(1, 1, true), Is.False, "소유자용 함수는 자기 장착을 예외로 둔다");
            Assert.That(InventoryRules.IsEquipOverOccupied(1, 2), Is.True, "호스트용 함수는 초과를 잡는다");
        }

        [Test]
        public void IsEquipLocked_SimultaneousRequestsForOneBow_HostOrderDecides()
        {
            // 호스트가 먼저 받은 P1의 장착: 아직 아무도 안 들고 있음 → 통과. 늦게 받은 P2의 장착: P1이 들고 있어 1/1 점유 → 되돌림
            Assert.That(InventoryRules.IsEquipLocked(1, 0, false), Is.False, "먼저 받은 요청은 승인");
            Assert.That(InventoryRules.IsEquipLocked(1, 1, false), Is.True, "늦은 요청은 되돌림");
            // 활을 두 개 주우면 둘 다 든다
            Assert.That(InventoryRules.IsEquipLocked(2, 1, false), Is.False, "두 개면 두 명");
        }

        // [2026-11-08 추가] 획득 아이템 격자 칸 수 = 데이터(PartyInventory.LootSlotCapacity 10)와 UI가 같은 값
        [TestCase(0, 10, true)]
        [TestCase(9, 10, true)]
        [TestCase(10, 10, false)]
        [TestCase(50, 0, true)]
        public void CanAddLootKind_RespectsCapacity_ZeroMeansUnlimited(int Kinds, int Capacity, bool bExpected)
        {
            Assert.That(InventoryRules.CanAddLootKind(Kinds, Capacity), Is.EqualTo(bExpected));
        }

        // ---- [2026-11-09 추가] 아이템 드롭 수량 규칙 (보유 − 장착 중, 장착 해제 없음) ----

        [TestCase(5, 0, false, 1, 1)]   // 물약 5개 → 1개 드롭
        [TestCase(1, 0, false, 1, 1)]   // 마지막 1개 → 슬롯이 비워진다
        [TestCase(0, 0, false, 1, 0)]   // 없는 아이템
        [TestCase(5, 0, false, 99, 5)]  // 요청이 많으면 보유 수량으로 줄인다 (전량 드롭 자리)
        [TestCase(5, 0, false, 0, 0)]   // 요청 0
        [TestCase(2, 1, true, 1, 1)]    // 쌍검 2개 중 1개만 장착 → 미장착 1개 드롭 가능
        [TestCase(2, 2, true, 1, 0)]    // 쌍검 2개 모두 장착 → 드롭 불가
        [TestCase(1, 1, true, 1, 0)]    // 하나뿐인 장착 무기 → 드롭 불가 (무기가 0개가 되지 않는다)
        [TestCase(1, 0, true, 1, 1)]    // 미장착 활 1개 → 드롭 가능
        [TestCase(2, 0, true, 2, 2)]    // 미장착 장비 전량
        [TestCase(2, 1, true, 2, 1)]    // 장착 중 1개는 빼고 1개만
        [TestCase(2, 5, true, 1, 0)]    // 장착자 수가 보유보다 많아도(되돌림 대기 중) 음수 없이 0
        [TestCase(2, -1, true, 1, 1)]   // 음수 장착자 수는 0으로 본다
        public void ResolveDropAmount_ProtectsEquippedCopies(int Owned, int Holders, bool bEquippable, int Requested, int Expected)
        {
            Assert.That(InventoryRules.ResolveDropAmount(Owned, Holders, bEquippable, Requested), Is.EqualTo(Expected));
        }

        [Test]
        public void WellKnownItemIds_AreStable()
        {
            Assert.That(ItemIds.Currency, Is.EqualTo(1));
            Assert.That(ItemIds.Potion, Is.EqualTo(2));
            Assert.That(ItemIds.Sword, Is.EqualTo(10));
            Assert.That(ItemIds.Bow, Is.EqualTo(11));
        }
    }
}
