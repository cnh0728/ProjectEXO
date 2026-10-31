using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-10-31 추가] 협동 표식·태세·그로기 규칙 (Combat_Player.md §2·§4·§7.2, §11 제안 테스트 항목). 순수 C#.
    /// 임시 수치: 표식 6s, 쿨타임 8s, 기본 태세 감소 25, 주스킬 보너스 +0.25, 그로기 8s.
    /// </summary>
    public sealed class CoopMarkRulesTests
    {
        private const ulong P1 = 1;
        private const ulong P2 = 2;

        private FCoopRuleConfig Config;
        private EnemyRuleState Boss;
        private MarkCooldownTracker Cooldowns;

        [SetUp]
        public void SetUp()
        {
            Config = new FCoopRuleConfig();
            Boss = new EnemyRuleState(100f, true);
            Cooldowns = new MarkCooldownTracker();
        }

        private static FQualifiedHit Qualified(ulong Player, bool bPrimary = false)
        {
            return new FQualifiedHit(Player, EPlayerSkill.LightAttack, true, bPrimary);
        }

        private FMarkResult Hit(ulong Player, float Time, bool bPrimary = false)
        {
            FQualifiedHit Q = Qualified(Player, bPrimary);
            return CoopMarkRules.ProcessHit(Boss, Cooldowns, in Q, Config, Time);
        }

        // §7.2 / §5.3: 주스킬 0명 / 1명 / 2명
        [TestCase(false, false, 25f)]
        [TestCase(true, false, 31.25f)]
        [TestCase(false, true, 31.25f)]
        [TestCase(true, true, 37.5f)]
        public void PostureFormula_PrimarySkillCombinations(bool bInitiator, bool bCompleter, float Expected)
        {
            Assert.That(PostureFormula.ComputePostureDamage(25f, bInitiator, bCompleter, 0.25f), Is.EqualTo(Expected).Within(0.0001f));
        }

        [Test]
        public void NoMark_QualifiedHit_PlacesMark_PostureUnchanged()
        {
            FMarkResult Result = Hit(P1, 0f);

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));
            Assert.That(Boss.bHasMark, Is.True);
            Assert.That(Boss.MarkOwnerId, Is.EqualTo(P1));
            Assert.That(Boss.Posture, Is.EqualTo(100f));
            Assert.That(Cooldowns.IsOnCooldown(P1, 0.1f), Is.True, "표식을 새기는 순간 쿨타임 시작");
        }

        [Test]
        public void NotQualifiedHit_DoesNothing()
        {
            FQualifiedHit Q = new FQualifiedHit(P1, EPlayerSkill.LightAttack, false, false);
            FMarkResult Result = CoopMarkRules.ProcessHit(Boss, Cooldowns, in Q, Config, 0f);

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.IgnoredNotQualified));
            Assert.That(Boss.bHasMark, Is.False);
            Assert.That(Cooldowns.IsOnCooldown(P1, 0f), Is.False);
        }

        [Test]
        public void OtherPlayer_WithMark_CompletesCoop_RemovesMark_NoNewMark()
        {
            Hit(P1, 0f);
            FMarkResult Result = Hit(P2, 1f);

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));
            Assert.That(Result.InitiatorId, Is.EqualTo(P1));
            Assert.That(Result.CompleterId, Is.EqualTo(P2));
            Assert.That(Result.PostureDamage, Is.EqualTo(25f));
            Assert.That(Boss.Posture, Is.EqualTo(75f));
            Assert.That(Boss.bHasMark, Is.False, "완성자의 표식은 새기지 않는다");
            Assert.That(Cooldowns.IsOnCooldown(P2, 1f), Is.False, "완성은 완성자 쿨타임을 쓰지 않는다");
        }

        [Test]
        public void Coop_WithPrimarySkills_AddsBonusPerPlayer()
        {
            Hit(P1, 0f, true);
            FMarkResult Result = Hit(P2, 1f, true);

            Assert.That(Result.PostureDamage, Is.EqualTo(37.5f).Within(0.0001f));
            Assert.That(Boss.Posture, Is.EqualTo(62.5f).Within(0.0001f));
        }

        [Test]
        public void SamePlayer_WithOwnMark_RefreshesOnlyAfterCooldown()
        {
            Config.MarkDuration = 20f; // 임시값(6s < 8s)에서는 발생하지 않는 경우라 유지 시간을 늘려 검증
            Hit(P1, 0f);

            FMarkResult Early = Hit(P1, 4f);
            Assert.That(Early.Outcome, Is.EqualTo(EMarkOutcome.IgnoredCooldown));
            Assert.That(Boss.MarkPlacedTime, Is.EqualTo(0f));

            FMarkResult Late = Hit(P1, 9f);
            Assert.That(Late.Outcome, Is.EqualTo(EMarkOutcome.MarkRefreshed));
            Assert.That(Boss.MarkPlacedTime, Is.EqualTo(9f), "유지 시간이 다시 시작");
            Assert.That(Boss.Posture, Is.EqualTo(100f), "자신의 표식은 자신이 완성할 수 없다");
        }

        [Test]
        public void ExpiredMark_OtherPlayerHit_PlacesNewMark_NotCoop()
        {
            Hit(P1, 0f);
            FMarkResult Result = Hit(P2, 7f); // 6s 만료 후

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));
            Assert.That(Boss.MarkOwnerId, Is.EqualTo(P2));
            Assert.That(Boss.Posture, Is.EqualTo(100f));
        }

        [Test]
        public void Tick_ExpiresMark()
        {
            Hit(P1, 0f);
            FRuleTickEvents Before = CoopMarkRules.Tick(Boss, Config, 5.9f);
            Assert.That(Before.bMarkExpired, Is.False);
            FRuleTickEvents After = CoopMarkRules.Tick(Boss, Config, 6.0f);
            Assert.That(After.bMarkExpired, Is.True);
            Assert.That(Boss.bHasMark, Is.False);
        }

        [Test]
        public void Cooldown_BlocksPlacing_UntilItEnds()
        {
            Hit(P1, 0f);
            Hit(P2, 1f); // 협동으로 표식 제거

            Assert.That(Hit(P1, 2f).Outcome, Is.EqualTo(EMarkOutcome.IgnoredCooldown));
            Assert.That(Boss.bHasMark, Is.False);
            Assert.That(Hit(P1, 8f).Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));
        }

        [Test]
        public void CompleterOnOwnCooldown_CanStillCompleteOthersMark()
        {
            EnemyRuleState OtherEnemy = new EnemyRuleState(100f, true);
            FQualifiedHit Q2 = Qualified(P2);
            CoopMarkRules.ProcessHit(OtherEnemy, Cooldowns, in Q2, Config, 0f); // P2 쿨타임 시작
            Assert.That(Cooldowns.IsOnCooldown(P2, 1f), Is.True);

            Hit(P1, 0.5f);
            FMarkResult Result = Hit(P2, 1f);

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));
            Assert.That(Boss.Posture, Is.EqualTo(75f));
        }

        [Test]
        public void Reset_KeepsCooldown_OthersCompletionAndResetDoNotAffectIt()
        {
            Hit(P1, 0f);
            Hit(P2, 1f); // 완성
            Assert.That(Cooldowns.GetRemaining(P1, 1f), Is.EqualTo(7f).Within(0.0001f));

            Hit(P2, 2f); // P2가 새로 새김
            CoopMarkRules.EnterGroggy(Boss, Config, 3f); // 리셋
            Assert.That(Boss.bHasMark, Is.False);
            Assert.That(Cooldowns.GetRemaining(P1, 3f), Is.EqualTo(5f).Within(0.0001f));
            Assert.That(Cooldowns.GetRemaining(P2, 3f), Is.EqualTo(7f).Within(0.0001f));

            CoopMarkRules.ApplyDeath(Boss);
            Assert.That(Cooldowns.IsOnCooldown(P1, 4f), Is.True);
        }

        [Test]
        public void MarkReset_OnGroggyEnter_GroggyExit_AndDeath()
        {
            Hit(P1, 0f);
            CoopMarkRules.EnterGroggy(Boss, Config, 1f);
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Groggy));
            Assert.That(Boss.bHasMark, Is.False, "그로기 진입 리셋");

            FRuleTickEvents Ended = CoopMarkRules.Tick(Boss, Config, 1f + Config.GroggyDuration);
            Assert.That(Ended.bGroggyEnded, Is.True);
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Normal));
            Assert.That(Boss.bHasMark, Is.False, "그로기 종료 리셋");

            Hit(P2, 10f);
            Assert.That(Boss.bHasMark, Is.True);
            CoopMarkRules.ApplyDeath(Boss);
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Dead));
            Assert.That(Boss.bHasMark, Is.False, "사망 리셋");
            Assert.That(Hit(P1, 11f).Outcome, Is.EqualTo(EMarkOutcome.IgnoredDead));
        }

        [Test]
        public void PostureReachesZero_EntersGroggy_IgnoresPostureDuringGroggy_RestoresOnExit()
        {
            // 4번의 협동 (25씩). 완성자는 쿨타임과 무관, 시작자는 8s 쿨타임을 지켜 가며 번갈아 새긴다.
            Assert.That(Hit(P1, 0f).Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));
            Assert.That(Hit(P2, 1f).Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));   // 75
            Assert.That(Hit(P2, 2f).Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));
            Assert.That(Hit(P1, 3f).Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));   // 50 (P1 쿨타임 중이어도 완성 가능)
            Assert.That(Hit(P1, 9f).Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));      // P1 쿨타임 0~8 종료
            Assert.That(Hit(P2, 10f).Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));  // 25
            Assert.That(Hit(P2, 11f).Outcome, Is.EqualTo(EMarkOutcome.MarkPlaced));     // P2 쿨타임 2~10 종료
            FMarkResult Last = Hit(P1, 12f);

            Assert.That(Last.Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));
            Assert.That(Last.bEnteredGroggy, Is.True);
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Groggy));
            Assert.That(Boss.Posture, Is.EqualTo(0f));
            Assert.That(CoopMarkRules.GetStateMultiplier(Boss, Config), Is.EqualTo(1.5f));

            // 그로기 중: 표식·태세 모두 무시, 쿨타임도 쓰지 않음
            Assert.That(Hit(P2, 13f).Outcome, Is.EqualTo(EMarkOutcome.IgnoredGroggy));
            Assert.That(Boss.Posture, Is.EqualTo(0f));
            Assert.That(Boss.bHasMark, Is.False);

            // 종료: 태세 완전 복구
            FRuleTickEvents Ended = CoopMarkRules.Tick(Boss, Config, 12f + Config.GroggyDuration);
            Assert.That(Ended.bGroggyEnded, Is.True);
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Normal));
            Assert.That(Boss.Posture, Is.EqualTo(100f));
            Assert.That(CoopMarkRules.GetStateMultiplier(Boss, Config), Is.EqualTo(1f));
        }

        [Test]
        public void Mob_WithoutPostureGauge_CoopRemovesMarkButNoPostureNoGroggy()
        {
            EnemyRuleState Mob = new EnemyRuleState(0f, false);
            FQualifiedHit Q1 = Qualified(P1);
            FQualifiedHit Q2 = Qualified(P2);
            CoopMarkRules.ProcessHit(Mob, Cooldowns, in Q1, Config, 0f);
            FMarkResult Result = CoopMarkRules.ProcessHit(Mob, Cooldowns, in Q2, Config, 1f);

            Assert.That(Result.Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));
            Assert.That(Result.PostureDamage, Is.EqualTo(0f));
            Assert.That(Result.bEnteredGroggy, Is.False);
            Assert.That(Mob.State, Is.EqualTo(EEnemyState.Normal));
            Assert.That(Mob.bHasMark, Is.False);
        }
    }
}
