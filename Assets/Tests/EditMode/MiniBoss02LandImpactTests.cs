using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02LandImpactTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string JumpSogoClip = "A_MB2_JumpSogo";
        private const int MaxParticles = 30;

        [Test]
        public void JumpSogo_ActiveCue_HasLandImpactWithinBudget()
        {
            FEnemyCueEntry Entry = FindJumpSogoEntry(out _);
            Assert.IsNotNull(Entry, "점프 소고 판정 칸에 연출이 없다.");
            GameObject Prefab = Entry.VfxPrefab;
            Assert.IsNotNull(Prefab, "착지 충격 프리팹이 비어 있다.");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), "연출 프리팹에는 충돌체를 두지 않는다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Rigidbody>(true));
            Assert.IsEmpty(Prefab.GetComponentsInChildren<AudioSource>(true), "적 소리는 큐 시스템으로만 낸다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Light>(true), "조명 없이 그린다 (비용 상한)");
            Assert.IsNotNull(Prefab.GetComponent<ParticleSystem>(), "루트에 파티클이 있어야 풀로 돌아갈 때 지워진다.");

            int Total = 0;
            foreach (ParticleSystem Particles in Prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule Main = Particles.main;
                Assert.IsFalse(Main.loop, $"{Particles.name}: 한 번만 터진다");
                Assert.IsTrue(Main.playOnAwake, $"{Particles.name}: 풀에서 켜질 때 다시 터져야 한다");
                Assert.IsNotNull(Particles.GetComponent<ParticleSystemRenderer>().sharedMaterial, $"{Particles.name}: 머티리얼");
                Assert.LessOrEqual(Main.startDelay.constantMax + Main.startLifetime.constantMax, Entry.VfxLifetime, $"{Particles.name}: 풀로 돌아가기 전에 다 사라져야 한다");
                Total += Main.maxParticles;
            }

            Assert.LessOrEqual(Total, MaxParticles, "입자 수 상한");
        }

        [Test]
        public void JumpSogo_LandImpact_BurstsInsideActiveWindow_AndStaysOnTheGround()
        {
            FEnemyCueEntry Entry = FindJumpSogoEntry(out FEnemyAttackDefinition Attack);
            Assert.IsNotNull(Entry);
            Assert.IsFalse(Entry.Anchor.bFollow, "터진 자리에 남아야 한다 (보스를 따라다니면 바닥 금이 끌려간다).");
            Assert.IsFalse(Entry.Anchor.bUseBone, "바닥 연출은 루트 기준이다.");
            Assert.That(Entry.Anchor.Offset.y, Is.InRange(0f, 0.1f), "바닥 바로 위");
            foreach (ParticleSystem Particles in Entry.VfxPrefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                Assert.LessOrEqual(Particles.main.startDelay.constantMax, Attack.Active, $"{Particles.name}: 판정이 끝나기 전에 터져야 한다 (판정 시간을 바꾸면 프리팹 지연도 맞춘다).");
            }
        }

        [Test]
        public void JumpSogo_LandImpact_ShakesTheCameraWhenTheDustBursts()
        {
            FEnemyCueEntry Entry = FindJumpSogoEntry(out _);
            EnemyCameraShakeBurst Burst = Entry.VfxPrefab.GetComponent<EnemyCameraShakeBurst>();
            Assert.IsNotNull(Burst, "착지 충격에 카메라 흔들림이 없다.");
            CameraShakeData Shake = Burst.ShakeData;
            Assert.IsNotNull(Shake, "흔들림 데이터가 비어 있다.");
            Assert.AreEqual(Entry.VfxPrefab.GetComponent<ParticleSystem>().main.startDelay.constantMax, Shake.Delay, 0.02f, "흔들림과 이펙트가 같은 순간에 터져야 한다.");
            Assert.Greater(Shake.ZeroDistance, Shake.FullDistance);
            Assert.AreEqual(Shake.Strength, Shake.StrengthAt(0f), 1e-4f);
            Assert.AreEqual(0f, Shake.StrengthAt(Shake.ZeroDistance + 1f), 1e-4f);
            Assert.LessOrEqual(Shake.Delay + Shake.Seconds, Entry.VfxLifetime, "풀로 돌아가기 전에 흔들림이 걸려야 한다.");
        }

        private static FEnemyCueEntry FindJumpSogoEntry(out FEnemyAttackDefinition Attack)
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            Assert.IsNotNull(Feedback, FeedbackPath);
            Assert.IsNotNull(Combat, CombatPath);
            Assert.AreEqual(Combat.Config.Attacks.Length, Feedback.AttackCues.Length, "공격별 연출 칸은 전투 데이터의 공격 순서와 1:1이다.");
            for (int I = 0; I < Combat.Config.Attacks.Length; I++)
            {
                Attack = Combat.Config.Attacks[I];
                if (Attack.Clip != null && Attack.Clip.name == JumpSogoClip)
                {
                    return Feedback.GetAttackOverride(I, EEnemyCue.AttackActive);
                }
            }

            Attack = null;
            Assert.Fail($"{JumpSogoClip}을 쓰는 공격이 없다.");
            return null;
        }
    }
}
