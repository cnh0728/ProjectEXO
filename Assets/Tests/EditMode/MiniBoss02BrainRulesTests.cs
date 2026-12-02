using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02BrainRulesTests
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
            public IReadOnlyList<FBossBandWeight> BandWeights { get; set; }
            public IReadOnlyList<int> BlocksNext { get; set; }
        }

        private const int P04 = 0;
        private const int P07 = 1;
        private const int P03 = 2;

        // 간격이 0이면 공격이 끝난 틱에서 바로 다음 공격을 골라 직전 행동이 덮인다
        private static readonly FBossRuleConfig Cfg = new FBossRuleConfig { AttackIntervalMin = 0.5f, AttackIntervalMax = 0.5f };

        private static Option[] MeleeWithRetreat()
        {
            return new[]
            {
                new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 1f },
                new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 1f, Kind = EBossActionKind.Retreat },
            };
        }

        // 기획 6-3 2.5~6m 구간 (P03 35 · P07 35 · P04 15, 페이즈 2만). P04 → P07 금지, 같은 행동 연속 금지.
        private static Option[] MidBand()
        {
            return new[]
            {
                new Option { MinRange = 2.5f, MaxRange = 6f, Weight = 15f, MinPhase = 1, BlocksNext = new[] { P04, P07 } },
                new Option { MinRange = 2.5f, MaxRange = 6f, Weight = 35f, BlocksNext = new[] { P07 } },
                new Option { MinRange = 2.5f, MaxRange = 6f, Weight = 35f, BlocksNext = new[] { P03 } },
            };
        }

        private static int Pick(MiniBoss02AttackRules Rules, BossRuleState S, IBossAttackOption[] Attacks, float Distance, float Random01, float Now)
        {
            int Index = Rules.TickAttack(S, Cfg, Attacks, Distance, false, Random01, 0f, Now);
            Rules.TickAttack(S, Cfg, Attacks, Distance, true, 0f, 0f, Now);
            Rules.TickAttack(S, Cfg, Attacks, Distance, false, 0f, 0f, Now);
            return Index;
        }

        [Test]
        public void TickAttack_RetreatBlocked_NeverPicksRetreat()
        {
            MiniBoss02AttackRules Rules = new MiniBoss02AttackRules { bRetreatBlocked = true };
            for (float R = 0f; R < 1f; R += 0.05f)
            {
                BossRuleState S = new BossRuleState();
                Assert.AreEqual(0, Rules.TickAttack(S, Cfg, MeleeWithRetreat(), 1f, false, R, 0f, 0f), $"R={R}");
            }
        }

        [Test]
        public void TickAttack_RetreatOpen_CanPickRetreat()
        {
            MiniBoss02AttackRules Rules = new MiniBoss02AttackRules { bRetreatBlocked = false };
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(1, Rules.TickAttack(S, Cfg, MeleeWithRetreat(), 1f, false, 0.99f, 0f, 0f));
        }

        [Test]
        public void TickAttack_Phase1_NeverPicksJumpSangmo()
        {
            MiniBoss02AttackRules Rules = new MiniBoss02AttackRules();
            for (float R = 0f; R < 1f; R += 0.05f)
            {
                BossRuleState S = new BossRuleState();
                Assert.AreNotEqual(P04, Rules.TickAttack(S, Cfg, MidBand(), 4f, false, R, 0f, 0f), $"R={R}");
            }
        }

        [Test]
        public void TickAttack_AfterJumpSangmo_NeverJumpSogoOrRepeat()
        {
            MiniBoss02AttackRules Rules = new MiniBoss02AttackRules();
            Option[] Attacks = MidBand();
            Attacks[P04].MinPhase = 0;
            for (float R = 0f; R < 1f; R += 0.05f)
            {
                BossRuleState S = new BossRuleState();
                Assert.AreEqual(P04, Pick(Rules, S, Attacks, 4f, 0f, 0f), "첫 번째 항목을 고르는 난수");
                Assert.AreEqual(P03, Pick(Rules, S, Attacks, 4f, R, 10f), $"R={R}: P04 다음은 P03만 남는다");
            }
        }

        [Test]
        public void ExistingBossData_MoveCurveOnlyOnMoveActions()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData", new[] { "Assets/Data" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig C = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                if (C.Boss != null && C.Boss.RuleSet == EBossRuleSet.MiniBoss02)
                {
                    continue;
                }

                for (int I = 0; C.Attacks != null && I < C.Attacks.Length; I++)
                {
                    FEnemyAttackDefinition A = C.Attacks[I];
                    if (A != null && A.bHasMoveCurve)
                    {
                        Assert.IsTrue(A.bIsMove, $"{Path} {A.Name}: 판정 공격에 이동 곡선이 생기면 이 보스도 공격 중 이동하게 된다");
                    }
                }
            }
        }
    }
}
