using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossDetourRulesTests
    {
        private static FBossRuleConfig Cfg()
        {
            return new FBossRuleConfig { DetourBlockedSpeedRatio = 0.3f, DetourBlockedSeconds = 0.3f, DetourDuration = 0.6f, DetourForwardWeight = 0.35f };
        }

        [Test]
        public void MovingFreely_NeverDetours()
        {
            BossDetourState S = new BossDetourState();
            for (int I = 0; I < 20; I++)
            {
                BossDetourRules.ReportMotion(S, Cfg(), true, true, 2f, 1.9f, 0f, I * 0.1f);
            }

            Assert.IsFalse(S.IsDetouring(2f));
        }

        [Test]
        public void BlockedWithoutCharacterHit_NeverDetours()
        {
            BossDetourState S = new BossDetourState();
            for (int I = 0; I < 20; I++)
            {
                BossDetourRules.ReportMotion(S, Cfg(), true, false, 2f, 0f, 0f, I * 0.1f);
            }

            Assert.IsFalse(S.IsDetouring(2f), "벽·구역 경계는 경로 탐색이 맡는다 — 다른 캐릭터에 막힐 때만 우회");
        }

        [Test]
        public void BlockedByCharacter_DetoursAfterBlockedSeconds_ThenEnds()
        {
            FBossRuleConfig C = Cfg();
            BossDetourState S = new BossDetourState();
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 1.0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 1.2f);
            Assert.IsFalse(S.IsDetouring(1.2f));

            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 1.31f);
            Assert.IsTrue(S.IsDetouring(1.31f));
            Assert.IsTrue(S.IsDetouring(1.9f));
            Assert.IsFalse(S.IsDetouring(1.92f));
        }

        [Test]
        public void BlockerOnRight_TurnsLeft_BlockerOnLeft_TurnsRight()
        {
            FBossRuleConfig C = Cfg();
            BossDetourState S = new BossDetourState();
            float RightHint = BossDetourRules.SideHint(0f, 1f, 0.3f, 0.6f);
            Assert.Greater(RightHint, 0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, RightHint, 0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, RightHint, 0.3f);
            BossDetourRules.Steer(S, C, 0.4f, 0f, 1f, out float X, out float Z);
            Assert.Less(X, 0f, "막은 몸이 오른쪽이면 왼쪽(-x)으로 돈다");
            Assert.Greater(Z, 0f, "앞으로도 조금 나아간다");
            Assert.AreEqual(1f, X * X + Z * Z, 0.0001f);

            S.Reset();
            float LeftHint = BossDetourRules.SideHint(0f, 1f, -0.3f, 0.6f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, LeftHint, 0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, LeftHint, 0.3f);
            BossDetourRules.Steer(S, C, 0.4f, 0f, 1f, out X, out Z);
            Assert.Greater(X, 0f);
        }

        [Test]
        public void HeadOn_KeepsPreviousSide()
        {
            FBossRuleConfig C = Cfg();
            BossDetourState S = new BossDetourState();
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 0.3f);
            int First = S.DetourSide;
            Assert.AreNotEqual(0, First);

            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 1.0f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 1.3f);
            Assert.AreEqual(First, S.DetourSide, "정면으로 다시 막혀도 좌우를 바꾸지 않는다");
        }

        [Test]
        public void Disabled_WhenValuesZero_SteerUnchanged()
        {
            FBossRuleConfig C = new FBossRuleConfig();
            Assert.IsFalse(BossDetourRules.IsEnabled(C));
            BossDetourState S = new BossDetourState();
            for (int I = 0; I < 20; I++)
            {
                BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 1f, I * 0.1f);
            }

            BossDetourRules.Steer(S, C, 2f, 0f, 1f, out float X, out float Z);
            Assert.AreEqual(0f, X);
            Assert.AreEqual(1f, Z);
        }

        [Test]
        public void NotApproaching_ResetsBlockedTimer()
        {
            FBossRuleConfig C = Cfg();
            BossDetourState S = new BossDetourState();
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 0f);
            BossDetourRules.ReportMotion(S, C, false, true, 0f, 0f, 0f, 0.2f);
            BossDetourRules.ReportMotion(S, C, true, true, 2f, 0f, 0f, 0.35f);
            Assert.IsFalse(S.IsDetouring(0.35f), "공격·정지로 접근이 끊기면 막힌 시간을 처음부터 센다");
        }

        [Test]
        public void MiniBoss01Data_DetourEnabled()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            FBossRuleConfig C = Data.Config.Boss;
            Assert.IsTrue(BossDetourRules.IsEnabled(C));
            Assert.AreEqual(0.3f, C.DetourBlockedSpeedRatio);
            Assert.AreEqual(0.3f, C.DetourBlockedSeconds);
            Assert.AreEqual(0.6f, C.DetourDuration);
        }
    }
}
