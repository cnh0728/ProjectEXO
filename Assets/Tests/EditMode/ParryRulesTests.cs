using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ParryRulesTests
    {
        private const float GrabDamage = 35f;

        [Test]
        public void UnparryableAttack_ParryAttempt_IsHit_DamageApplies()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(false, false, true);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Hit), "패링 불가 공격은 패링이 성립하지 않는다");
            Assert.That(ParryRules.ResolveIncomingDamage(Result, GrabDamage), Is.EqualTo(GrabDamage), "피해 무효 없음 (방어력 없음, DEC-003)");
        }

        [Test]
        public void UnparryableAttack_Dodge_IsDodged_NoDamage()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(false, true, false);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Dodged), "회피로 피할 수 없는 공격은 없다");
            Assert.That(ParryRules.ResolveIncomingDamage(Result, GrabDamage), Is.EqualTo(0f));
        }

        [Test]
        public void ParryableAttack_InWindow_IsParried_NoDamage()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(true, false, true);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Parried));
            Assert.That(ParryRules.ResolveIncomingDamage(Result, 20f), Is.EqualTo(0f));
        }

        [Test]
        public void ParryableAttack_OutsideWindow_IsHit()
        {
            Assert.That(ParryRules.Resolve(true, false, false), Is.EqualTo(EIncomingAttackResult.Hit));
        }

        [Test]
        public void DodgeInvulnerability_TakesPriorityOverParryWindow()
        {
            Assert.That(ParryRules.Resolve(true, true, true), Is.EqualTo(EIncomingAttackResult.Dodged));
        }

        private const float ActiveEnd = 0.35f; // 선딜 0.15 + 판정 0.2 (근거리 일반공격 기본값)

        [Test]
        public void ParryCancel_RecoveryOnly_BlockedBeforeActiveEnd_AllowedAfter()
        {
            Assert.That(ParryRules.CanParryCancelAction(0.1f, ActiveEnd, true, false), Is.False, "선딜 구간은 끊을 수 없다");
            Assert.That(ParryRules.CanParryCancelAction(0.3f, ActiveEnd, true, false), Is.False, "판정 구간은 끊을 수 없다");
            Assert.That(ParryRules.CanParryCancelAction(ActiveEnd, ActiveEnd, true, false), Is.True, "판정이 끝난 순간부터 후딜");
            Assert.That(ParryRules.CanParryCancelAction(0.6f, ActiveEnd, true, false), Is.True);
        }

        [Test]
        public void ParryCancel_DuringAttack_AllowedInEveryPhase()
        {
            Assert.That(ParryRules.CanParryCancelAction(0f, ActiveEnd, false, true), Is.True, "전 구간 허용이면 후딜 값과 상관없이 선딜에서도 끊는다");
            Assert.That(ParryRules.CanParryCancelAction(0.3f, ActiveEnd, false, true), Is.True);
            Assert.That(ParryRules.CanParryCancelAction(0.6f, ActiveEnd, false, true), Is.True);
        }

        [Test]
        public void ParryCancel_BothOff_NeverAllowed()
        {
            Assert.That(ParryRules.CanParryCancelAction(0.6f, ActiveEnd, false, false), Is.False);
        }

        [Test]
        public void ParryCancel_RangedRelease_ZeroWindupActive_IsRecoveryFromStart()
        {
            Assert.That(ParryRules.CanParryCancelAction(0f, 0f, true, false), Is.True, "활 발사는 선딜·판정이 0이라 시작부터 후딜");
        }
        [TestCase(0f, 1f, true)]      // 정면
        [TestCase(0.5f, 1f, true)]    // 약 26.6° → 60° 범위(±30°) 안
        [TestCase(1f, 1f, false)]     // 45° → 밖
        [TestCase(1f, 0f, false)]     // 옆
        [TestCase(0f, -1f, false)]    // 뒤
        public void ParryArc_Sixty_OnlyFrontWithinHalfAngle(float ToX, float ToZ, bool bExpected)
        {
            Assert.AreEqual(bExpected, ParryRules.IsInParryArc(0f, 1f, ToX, ToZ, 60f));
        }

        [Test]
        public void ParryArc_Full360_AlwaysInside()
        {
            Assert.IsTrue(ParryRules.IsInParryArc(0f, 1f, 0f, -1f, 360f));
        }

        [Test]
        public void ParryArc_AttackerOverlapping_TreatedAsInside()
        {
            Assert.IsTrue(ParryRules.IsInParryArc(0f, 1f, 0f, 0f, 60f));
        }

        [Test]
        public void Resolve_ParryWindowButOutsideArc_IsHit()
        {
            Assert.AreEqual(EIncomingAttackResult.Hit, ParryRules.Resolve(true, false, true, false));
            Assert.AreEqual(EIncomingAttackResult.Parried, ParryRules.Resolve(true, false, true, true));
            Assert.AreEqual(EIncomingAttackResult.Dodged, ParryRules.Resolve(true, true, false, false), "회피 무적은 방향과 무관");
        }

        [Test]
        public void Resolve_Guarding_BlocksOnlyParryableFrontAttacks()
        {
            Assert.AreEqual(EIncomingAttackResult.Guarded, ParryRules.Resolve(true, false, false, true, true));
            Assert.AreEqual(EIncomingAttackResult.Parried, ParryRules.Resolve(true, false, true, true, true), "완벽한 타이밍이면 패링");
            Assert.AreEqual(EIncomingAttackResult.Hit, ParryRules.Resolve(true, false, false, true, false), "전방 범위 밖은 가드로 못 막는다");
            Assert.AreEqual(EIncomingAttackResult.Hit, ParryRules.Resolve(false, false, false, true, true), "패링 불가 = 가드 불가");
            Assert.AreEqual(EIncomingAttackResult.Dodged, ParryRules.Resolve(true, true, false, true, true));
        }

        [Test]
        public void ResolveGuard_EnoughStamina_AllBlockedStaminaScaled()
        {
            float Hp = ParryRules.ResolveGuard(20f, 100f, 2f, out float Cost);
            Assert.That(Hp, Is.EqualTo(0f));
            Assert.That(Cost, Is.EqualTo(40f));
        }

        [Test]
        public void ResolveGuard_StaminaShort_OverflowGoesToHp()
        {
            // 기력 30, 계수 2 → 15만 막고 나머지 25가 HP
            float Hp = ParryRules.ResolveGuard(40f, 30f, 2f, out float Cost);
            Assert.That(Cost, Is.EqualTo(30f));
            Assert.That(Hp, Is.EqualTo(25f).Within(0.0001f));
            Assert.That(ParryRules.ResolveGuard(40f, 0f, 2f, out _), Is.EqualTo(40f), "기력 0이면 전부 HP");
        }

        [Test]
        public void ComputeGuardBreakStun_ProportionalAndClamped()
        {
            Assert.That(ParryRules.ComputeGuardBreakStun(20f, 0.05f, 0.5f, 3f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(ParryRules.ComputeGuardBreakStun(1f, 0.05f, 0.5f, 3f), Is.EqualTo(0.5f), "최소");
            Assert.That(ParryRules.ComputeGuardBreakStun(1000f, 0.05f, 0.5f, 3f), Is.EqualTo(3f), "최대");
        }

        [Test]
        public void Resolve_ParryableButUnguardable_ParriesInWindow_HitsWhenOnlyGuarding()
        {
            Assert.That(ParryRules.Resolve(true, false, false, true, true, true), Is.EqualTo(EIncomingAttackResult.Parried));
            Assert.That(ParryRules.Resolve(true, false, false, false, true, true), Is.EqualTo(EIncomingAttackResult.Hit));
            Assert.That(ParryRules.Resolve(true, true, false, false, true, true), Is.EqualTo(EIncomingAttackResult.Guarded));
            Assert.That(ParryRules.Resolve(true, false, true, false, true, true), Is.EqualTo(EIncomingAttackResult.Dodged));
        }

        [Test]
        public void ResolveGuard_AttackStaminaDamage_OverridesPerDamageCost()
        {
            Assert.That(ParryRules.ResolveGuard(15f, 10f, 50f, 2f, out float Cost), Is.EqualTo(0f));
            Assert.That(Cost, Is.EqualTo(10f), "기획 A01: 기력 피해 10 (기존 식이면 30)");

            Assert.That(ParryRules.ResolveGuard(15f, 0f, 50f, 2f, out Cost), Is.EqualTo(0f));
            Assert.That(Cost, Is.EqualTo(30f), "기력 피해 0 = 기존 식");

            // 기력 5로 기력 피해 10짜리를 막으면 절반만 막고 절반(7.5)은 HP
            Assert.That(ParryRules.ResolveGuard(15f, 10f, 5f, 2f, out Cost), Is.EqualTo(7.5f).Within(0.0001f));
            Assert.That(Cost, Is.EqualTo(5f));
        }

        [Test]
        public void ResolveParryStaminaRefund_OnlyParried_RefundsPaidCost()
        {
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Parried, 5f), Is.EqualTo(5f), "패링 성공 = 입력 비용 전부 환불");
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Parried, 0f), Is.EqualTo(0f), "누르고 있어 복귀한 가드는 낸 비용이 없다");
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Guarded, 5f), Is.EqualTo(0f), "가드는 환불 없음");
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Hit, 5f), Is.EqualTo(0f));
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Dodged, 5f), Is.EqualTo(0f));
            Assert.That(ParryRules.ResolveParryStaminaRefund(EIncomingAttackResult.Parried, -3f), Is.EqualTo(0f));
        }
    }
}
