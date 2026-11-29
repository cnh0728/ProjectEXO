using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyWeakPointDataTests
    {
        [Test]
        public void EnemyCombatData_CoopMarkEnemies_HaveWeakPointBones()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                if (Config.bUsesMobRules || !Config.bUsesPosture)
                {
                    continue;
                }

                Assert.That(Config.WeakPoint.bEnabled, Is.True, $"{Path}: 표식을 쓰는 적인데 약점 본이 비어 있어 원거리로 표식을 새길 수 없습니다.");
                Assert.That(Config.WeakPoint.GlowRadius, Is.GreaterThan(0f), Path);
                Assert.That(Config.WeakPoint.HitRadius, Is.GreaterThan(0f), Path);
                Assert.That(Config.WeakPoint.ActiveSeconds, Is.GreaterThan(0f).And.LessThan(Config.WeakPoint.CycleSeconds), $"{Path}: 약점이 주기적으로 켜지고 꺼져야 한다");
                Assert.That(Config.WeakPoint.DamageMultiplier, Is.GreaterThanOrEqualTo(1f), Path);
            }
        }

        [Test]
        public void EnemyPrefabs_WithWeakPointData_HaveConfiguredPresenter()
        {
            int Checked = 0;
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                if (Prefab == null || !Prefab.TryGetComponent(out EnemyBrain Brain))
                {
                    continue;
                }

                EnemyCombatData Data = new SerializedObject(Brain).FindProperty("Data").objectReferenceValue as EnemyCombatData;
                if (Data == null || !Data.Config.WeakPoint.bEnabled)
                {
                    continue;
                }

                Assert.That(Prefab.TryGetComponent(out EnemyWeakPoint WeakPoint), Is.True, $"{Path}: 약점 데이터가 있는데 EnemyWeakPoint가 없습니다.");
                SerializedObject So = new SerializedObject(WeakPoint);
                Animator Body = So.FindProperty("BodyAnimator").objectReferenceValue as Animator;
                Assert.That(Body, Is.Not.Null, $"{Path}: BodyAnimator 비어 있음");
                Assert.That(Body.avatar != null && Body.avatar.isHuman, Is.True, $"{Path}: 휴머노이드 Animator가 아님");
                Assert.That(So.FindProperty("GlowMaterial").objectReferenceValue, Is.Not.Null, $"{Path}: GlowMaterial 비어 있음");
                SerializedProperty Targets = So.FindProperty("GlowTargets");
                Assert.That(Targets.arraySize, Is.GreaterThan(0), $"{Path}: GlowTargets 비어 있음");
                for (int I = 0; I < Targets.arraySize; I++)
                {
                    SkinnedMeshRenderer Target = Targets.GetArrayElementAtIndex(I).objectReferenceValue as SkinnedMeshRenderer;
                    Assert.That(Target, Is.Not.Null, $"{Path}: GlowTargets[{I}] 비어 있음");
                    Assert.That(Target.GetComponent<Cloth>(), Is.Null, $"{Path}: GlowTargets[{I}]는 천 메시");
                    Assert.That(Target.transform.IsChildOf(Body.transform), Is.True, $"{Path}: GlowTargets[{I}]가 BodyAnimator 아래에 없음");
                }

                Checked++;
            }

            Assert.That(Checked, Is.GreaterThan(0), "약점 데이터를 쓰는 적 프리팹이 하나도 없습니다.");
        }

        [Test]
        public void MiniBoss01_CloseRangeAttacks_BreakGuardWithFixedStunNoDamage()
        {
            FEnemyCombatConfig Boss = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            FPlayerCombatConfig Player = AssetDatabase.LoadAssetAtPath<PlayerCombatData>("Assets/Data/Combat/DA_PlayerCombat.asset").Config;
            foreach (FEnemyAttackDefinition Attack in Boss.Attacks)
            {
                bool bClose = Attack.Name == "MB1_P05" || Attack.Name == "MB1_P06" || Attack.Name == "MB1_P08";
                Assert.AreEqual(bClose ? 0.8f : 0f, Attack.GuardBreakStun, 0.0001f, $"{Attack.Name}: 근거리 공격만 가드를 뚫고 경직 0.8초");
                if (!bClose) continue;
                Assert.That(Attack.bParryable && Attack.bGuardable, Is.True, $"{Attack.Name}: 패링·가드 가능해야 한다");
                Assert.AreEqual(0f, Attack.StaminaDamage, $"{Attack.Name}: 기력 피해 없음");
                float Hp = ProjectEXO.Combat.Core.GuardReleaseRules.ResolveGuardedDamage(Attack.GuardBreakStun, Attack.Damage, Attack.StaminaDamage, Player.MaxStamina, Player.GuardStaminaPerDamage, out float Cost);
                Assert.AreEqual(0f, Hp, $"{Attack.Name}: 가드로 받으면 피해 0");
                Assert.AreEqual(0f, Cost, $"{Attack.Name}: 가드로 받으면 기력 소모 0");
            }
        }
    }
}
