using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossMoveRulesTests
    {
        private sealed class Option : IBossAttackOption
        {
            public float MinRange { get; set; }
            public float MaxRange { get; set; }
            public float Weight { get; set; } = 1f;
            public bool bExcludedFromFirstAttack { get; set; }
            public int MinPhase { get; set; }
            public float Cooldown { get; set; }
            public float Chance { get; set; } = 1f;
            public EBossActionKind Kind { get; set; }
            public bool bChainsToNext { get; set; }
            public float ApproachRange { get; set; }
            public float ApproachTimeout { get; set; }
            public System.Collections.Generic.IReadOnlyList<FBossBandWeight> BandWeights { get; set; }
            public System.Collections.Generic.IReadOnlyList<int> BlocksNext { get; set; }
        }

        private static readonly FBossRuleConfig Cfg = new FBossRuleConfig { AttackIntervalMin = 0f, AttackIntervalMax = 0f };

        private static void FinishAttack(BossRuleState S, IBossAttackOption[] Attacks, float Now)
        {
            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, Now);
            BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0f, 0f, Now);
        }

        [Test]
        public void TickAttack_CooldownOption_NotReselectedUntilCooldownEnds()
        {
            Option[] Attacks = { new Option { MinRange = 0f, MaxRange = 2f, Cooldown = 8f } };
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            FinishAttack(S, Attacks, 1f);

            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 7.9f), "쿨다운 8초 중에는 다시 고르지 않는다");
            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 8.1f));
        }

        [Test]
        public void TickAttack_ChanceRollFails_LocksOptionForCooldown()
        {
            Option[] Attacks =
            {
                new Option { MinRange = 0f, MaxRange = 2f },
                new Option { MinRange = 5f, MaxRange = 1000f, Cooldown = 10f, Chance = 0.4f, bExcludedFromFirstAttack = true },
            };
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            FinishAttack(S, Attacks, 1f);

            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 8f, false, 0f, 0f, 2f, 0.9f), "40% 실패 → 추격");
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 8f, false, 0f, 0f, 2.1f, 0.1f), "실패 뒤 쿨다운 동안 매 프레임 다시 굴리지 않는다");
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 8f, false, 0f, 0f, 12.1f, 0.1f));
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 8f, false, 0f, 0f, 12.2f, 0.1f), "도약을 쓰면 다시 쿨다운");
        }

        [Test]
        public void TickAttack_LeapOption_NotUsedAsFirstAttack()
        {
            Option[] Attacks = { new Option { MinRange = 5f, MaxRange = 1000f, Cooldown = 10f, Chance = 0.4f, bExcludedFromFirstAttack = true } };
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 8f, false, 0f, 0f, 0f, 0f));
            Assert.IsFalse(S.bFirstAttackDone);
        }

        [Test]
        public void TickAttack_ResetState_ClearsCooldowns()
        {
            Option[] Attacks = { new Option { MinRange = 0f, MaxRange = 2f, Cooldown = 8f } };
            BossRuleState S = new BossRuleState();
            BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f);
            S.Reset();
            Assert.AreEqual(0f, S.GetReadyTime(0));
        }

        [Test]
        public void ResolveMoveDistance_RetreatAndLeap_UseDesignDistances()
        {
            FEnemyAttackDefinition Retreat = new FEnemyAttackDefinition { bIsMove = true, MoveDistance = 2f, bMoveAway = true };
            Assert.AreEqual(2f, Retreat.ResolveMoveDistance(0.5f), 0.0001f);

            FEnemyAttackDefinition Leap = new FEnemyAttackDefinition { bIsMove = true, bMoveToTarget = true, MoveTargetGap = 1f };
            Assert.AreEqual(7f, Leap.ResolveMoveDistance(8f), 0.0001f, "대상 1m 앞에 착지");
            Assert.AreEqual(0f, Leap.ResolveMoveDistance(0.5f), 0.0001f);
            Leap.MoveDistance = 4f;
            Assert.AreEqual(4f, Leap.ResolveMoveDistance(8f), 0.0001f, "상한이 있으면 상한까지만");
        }

        [Test]
        public void MiniBoss01Data_RetreatAndLeap_MatchDesign()
        {
            FEnemyCombatConfig C = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            FEnemyAttackDefinition M01 = System.Array.Find(C.Attacks, A => A.Name == "MB1_M01");
            FEnemyAttackDefinition M02 = System.Array.Find(C.Attacks, A => A.Name == "MB1_M02");
            Assert.IsNotNull(M01, "MB1_M01");
            Assert.IsNotNull(M02, "MB1_M02");

            foreach (FEnemyAttackDefinition M in new[] { M01, M02 })
            {
                Assert.IsTrue(M.bIsMove, M.Name);
                Assert.AreEqual(0f, M.Damage, M.Name + ": 피격 판정 없음");
                Assert.AreEqual(0f, M.Knockback, M.Name);
                Assert.AreEqual(0, M.MinPhase, M.Name + ": 1·2페이즈 모두");
                Assert.IsNotNull(M.Clip, M.Name);
                Assert.AreEqual(1f, M.GetMoveProgress(M.TotalDuration), 0.0001f, M.Name + ": 동작이 끝나면 이동이 끝나 있어야 한다");
                Assert.AreEqual(0f, M.GetMoveProgress(0f), 0.0001f, M.Name);
            }

            Assert.AreEqual(0f, M01.Weight, "물러나기는 무작위 후보가 아니라 반응 R06으로만 (12/02)");
            Assert.AreEqual(1f, M02.Weight);
            Assert.AreEqual(0f, M01.MinRange);
            Assert.AreEqual(1f, M01.Range);
            Assert.AreEqual(8f, M01.Cooldown);
            Assert.AreEqual(1f, M01.Chance);
            Assert.IsTrue(M01.bMoveAway);
            Assert.AreEqual(2f, M01.ResolveMoveDistance(0.8f), 0.0001f);
            Assert.AreEqual(0.6f, M01.MoveCurve.keys[M01.MoveCurve.length - 1].time - M01.MoveCurve.keys[0].time, 0.001f, "0.6초 동안 이동");
            Assert.IsFalse(M01.bExcludedFromFirstAttack);

            Assert.AreEqual(3f, M02.MinRange, "3m 초과 도약 판정 (12/02)");
            Assert.Greater(M02.Range, 100f);
            Assert.AreEqual(10f, M02.Cooldown);
            Assert.AreEqual(0.4f, M02.Chance, 0.0001f);
            Assert.IsTrue(M02.bExcludedFromFirstAttack);
            Assert.IsTrue(M02.bMoveToTarget);
            Assert.IsFalse(M02.bMoveAway);
            Assert.AreEqual(1f, M02.MoveTargetGap);
        }

        [Test]
        public void MiniBoss01LeapClip_HasHorizontalTravel_AndCurveFollowsIt()
        {
            FEnemyCombatConfig C = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            FEnemyAttackDefinition M02 = System.Array.Find(C.Attacks, A => A.Name == "MB1_M02");
            Assert.IsNotNull(M02);
            StringAssert.StartsWith("Assets/Art/Animation/", AssetDatabase.GetAssetPath(M02.Clip), "외부 팩 클립은 고치지 않고 프로젝트 복제본을 쓴다 (DEC-074)");
            Assert.IsFalse(AnimationUtility.GetAnimationClipSettings(M02.Clip).loopBlendPositionXZ, "수평 이동을 포즈에 굽지 않아야 코드 이동과 발이 맞는다");
            Assert.AreEqual(M02.Clip.length, M02.TotalDuration, 0.01f, "동작 속도 1배");

            UnityEngine.AnimationCurve RootZ = null;
            foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(M02.Clip))
            {
                if (Binding.propertyName == "RootT.z") RootZ = AnimationUtility.GetEditorCurve(M02.Clip, Binding);
            }

            Assert.IsNotNull(RootZ, "RootT.z");
            float Start = RootZ.Evaluate(0f);
            float Max = Start;
            for (float T = 0f; T <= M02.Clip.length; T += 0.05f) Max = UnityEngine.Mathf.Max(Max, RootZ.Evaluate(T));
            Assert.Greater(Max - Start, 3f, "도약 클립에 앞으로 나가는 이동이 있어야 한다");

            float Previous = 0f;
            for (float T = 0f; T <= M02.TotalDuration; T += 0.05f)
            {
                float Expected = UnityEngine.Mathf.Clamp01((RootZ.Evaluate(T) - Start) / (Max - Start));
                float Progress = M02.GetMoveProgress(T);
                Assert.AreEqual(Expected, Progress, 0.05f, "t=" + T);
                Assert.GreaterOrEqual(Progress + 0.0001f, Previous, "뒤로 가지 않음 t=" + T);
                Previous = Progress;
            }
        }
    }
}
