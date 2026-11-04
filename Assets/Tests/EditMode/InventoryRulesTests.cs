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
            Assert.That(InventoryRules.ApplyHeal(100f, 100f, 40f), Is.EqualTo(100f), "가득이어도 값은 그대로 (소비 여부는 호출자 규칙)");
            Assert.That(InventoryRules.ApplyHeal(30f, 100f, -10f), Is.EqualTo(30f), "음수 회복량은 0 취급");
        }

        [Test]
        public void IsOwned_ZeroIsNotOwned()
        {
            Assert.That(InventoryRules.IsOwned(0), Is.False);
            Assert.That(InventoryRules.IsOwned(1), Is.True);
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
