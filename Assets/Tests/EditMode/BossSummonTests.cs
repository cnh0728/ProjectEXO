using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    // 최종보스 3단계: 넋 소환 대상·종류 선택과 소환 데이터 검증.
    public sealed class BossSummonTests
    {
        [Test]
        public void PickVictimIndex_TwoPlayers_PicksNonTarget()
        {
            Assert.AreEqual(1, BossSummonRules.PickVictimIndex(new ulong[] { 7, 9 }, true, 7));
            Assert.AreEqual(0, BossSummonRules.PickVictimIndex(new ulong[] { 7, 9 }, true, 9));
        }

        [Test]
        public void PickVictimIndex_Alone_PicksRemainingPlayer()
        {
            Assert.AreEqual(0, BossSummonRules.PickVictimIndex(new ulong[] { 7 }, true, 7));
        }

        [Test]
        public void PickVictimIndex_NoBossTarget_PicksFirst()
        {
            Assert.AreEqual(0, BossSummonRules.PickVictimIndex(new ulong[] { 7, 9 }, false, 0));
        }

        [Test]
        public void PickVictimIndex_NoPlayers_ReturnsNone()
        {
            Assert.AreEqual(-1, BossSummonRules.PickVictimIndex(new ulong[0], false, 0));
        }

        [Test]
        public void PickUniform_SplitsEvenlyAndClamps()
        {
            Assert.AreEqual(0, BossSummonRules.PickUniform(3, 0f));
            Assert.AreEqual(1, BossSummonRules.PickUniform(3, 0.5f));
            Assert.AreEqual(2, BossSummonRules.PickUniform(3, 0.99f));
            Assert.AreEqual(2, BossSummonRules.PickUniform(3, 1f));
            Assert.AreEqual(-1, BossSummonRules.PickUniform(0, 0.5f));
        }

        [Test]
        public void IsSpiritAttack_OnlyListedIndices()
        {
            FEnemyCombatConfig Config = new FEnemyCombatConfig();
            Config.Spirit.Kinds = new[] { new FEnemySpiritDefinition { AttackIndices = new[] { 1, 3 } } };
            Assert.IsTrue(Config.IsSpiritAttack(1));
            Assert.IsTrue(Config.IsSpiritAttack(3));
            Assert.IsFalse(Config.IsSpiritAttack(0));
        }

        [Test]
        public void EnemyData_SpiritKindsAreValid()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData", new[] { "Assets/Data" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                if (Config.Spirit == null || !Config.Spirit.bEnabled)
                {
                    continue;
                }

                FBossSummonConfig Summon = Config.Boss.Summon;
                Assert.IsTrue(Config.bUsesBossRules && Summon != null && (Summon.Chance > 0f || Summon.bForceOnPhaseEntry), $"{Path}: 넋이 있는데 소환 규칙이 꺼져 있다");
                foreach (FEnemySpiritDefinition Kind in Config.Spirit.Kinds)
                {
                    string Label = $"{Path} / {Kind.Name}";
                    Assert.IsNotNull(Kind.Prefab, Label);
                    Assert.IsNotNull(Kind.Prefab.GetComponent<BossSpirit>(), $"{Label}: BossSpirit 없음");
                    Assert.IsNotNull(Kind.Prefab.GetComponent<EnemyAttackPlayback>(), $"{Label}: EnemyAttackPlayback 없음");
                    Assert.IsNull(Kind.Prefab.GetComponent<NetworkObject>(), $"{Label}: 넋은 로컬 오브젝트 (NetworkObject 금지)");
                    Assert.IsNull(Kind.Prefab.GetComponentInChildren<Hurtbox>(true), $"{Label}: 넋은 맞지 않는다 (Hurtbox 금지)");
                    Assert.IsNotEmpty(Kind.AttackIndices, Label);
                    foreach (int Index in Kind.AttackIndices)
                    {
                        Assert.That(Index, Is.InRange(0, Config.Attacks.Length - 1), Label);
                        FEnemyAttackDefinition Attack = Config.Attacks[Index];
                        Assert.AreEqual(0f, Attack.Weight, $"{Label} / {Attack.Name}: 보스가 직접 고르지 않게 Weight 0");
                        Assert.IsTrue(Attack.BandWeights == null || Attack.BandWeights.Length == 0, $"{Label} / {Attack.Name}: 구간 가중치 금지");
                        Assert.AreEqual(EBossActionKind.Attack, Attack.Kind, $"{Label} / {Attack.Name}");
                    }
                }
            }
        }
    }
}
