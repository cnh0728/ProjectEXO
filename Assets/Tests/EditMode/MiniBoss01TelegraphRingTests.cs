using NUnit.Framework;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01TelegraphRingTests
    {
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string RingPath = "Assets/Art/VFX/Combat/FX_MB1_Telegraph_GroundRing_01.prefab";
        private const string AshRingPath = "Assets/Art/VFX/Combat/FX_MB1_Telegraph_GroundRing_Ash_01.prefab";
        private static readonly string[] ComboNames = { "MB1_P01", "MB1_P02" };
        private static readonly string[] LingerLayers = { "Smoke", "Mist", "DarkRim", "Sparks" };
        private const int RingParticleLimit = 50;

        private static FEnemyAttackDefinition[] LoadAttacks()
        {
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            Assert.IsNotNull(Combat, CombatPath);
            return Combat.Config.Attacks;
        }

        private static EnemyFeedbackData LoadFeedback()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);
            return Feedback;
        }

        private static bool IsLunge(FEnemyAttackDefinition Attack)
        {
            return Attack.bDealsDamage && !Attack.IsHitParryable(0);
        }

        [Test]
        public void MiniBoss01Feedback_UnparryableAttacks_WindupPlaysGroundRing()
        {
            FEnemyAttackDefinition[] Attacks = LoadAttacks();
            EnemyFeedbackData Feedback = LoadFeedback();
            GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);
            Assert.IsNotNull(Ring, RingPath);

            int LungeCount = 0;
            for (int I = 0; I < Attacks.Length; I++)
            {
                if (!IsLunge(Attacks[I])) continue;
                LungeCount++;
                Assert.Less(I, Feedback.AttackCues.Length, Attacks[I].Name);
                Assert.AreSame(Ring, Feedback.AttackCues[I].Windup.VfxPrefab, Attacks[I].Name);
                Assert.IsFalse(Feedback.AttackCues[I].Windup.Anchor.bFollow, Attacks[I].Name);
            }

            Assert.AreEqual(3, LungeCount);
        }

        [Test]
        public void MiniBoss01Feedback_ParryableAttacks_DoNotUseGroundRing()
        {
            FEnemyAttackDefinition[] Attacks = LoadAttacks();
            EnemyFeedbackData Feedback = LoadFeedback();
            GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);

            for (int I = 0; I < Attacks.Length && I < Feedback.AttackCues.Length; I++)
            {
                if (IsLunge(Attacks[I])) continue;
                Assert.AreNotSame(Ring, Feedback.AttackCues[I].Windup.VfxPrefab, Attacks[I].Name);
            }
        }

        [Test]
        public void MiniBoss01Feedback_ComboAttacks_WindupPlaysAshRingBeforeFirstHit()
        {
            FEnemyAttackDefinition[] Attacks = LoadAttacks();
            EnemyFeedbackData Feedback = LoadFeedback();
            GameObject Ash = AssetDatabase.LoadAssetAtPath<GameObject>(AshRingPath);
            Assert.IsNotNull(Ash, AshRingPath);
            float SignalEnd = LongestEnd(Ash, false);

            foreach (string Name in ComboNames)
            {
                int Index = System.Array.FindIndex(Attacks, A => A.Name == Name);
                Assert.GreaterOrEqual(Index, 0, Name);
                Assert.AreSame(Ash, Feedback.AttackCues[Index].Windup.VfxPrefab, Name);
                Assert.IsFalse(Feedback.AttackCues[Index].Windup.Anchor.bFollow, Name);
                Assert.LessOrEqual(SignalEnd, Attacks[Index].GetHitStart(0) + 0.0001f, Name);
            }
        }

        [Test]
        public void GroundRing_SignalLayers_EndBeforeShortestLungeWindup()
        {
            float ShortestWindup = float.MaxValue;
            foreach (FEnemyAttackDefinition Attack in LoadAttacks())
            {
                if (IsLunge(Attack)) ShortestWindup = Mathf.Min(ShortestWindup, Attack.Windup);
            }

            GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);
            Assert.IsNotNull(Ring, RingPath);
            Assert.LessOrEqual(LongestEnd(Ring, false), ShortestWindup + 0.0001f);
        }

        [Test]
        public void GroundRing_AllLayers_BurstOnceAndEndWithinCueLifetime()
        {
            EnemyFeedbackData Feedback = LoadFeedback();
            foreach (string Path in new[] { RingPath, AshRingPath })
            {
                GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Ring, Path);
                float End = Mathf.Max(LongestEnd(Ring, false), LongestEnd(Ring, true));

                int TotalMax = 0;
                foreach (ParticleSystem Particles in Ring.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.IsFalse(Particles.main.loop, Particles.name);
                    Assert.AreEqual(0f, Particles.emission.rateOverTime.constantMax, Particles.name);
                    Assert.IsNotNull(Particles.GetComponent<ParticleSystemRenderer>().sharedMaterial, Particles.name);
                    TotalMax += Particles.main.maxParticles;
                }

                Assert.LessOrEqual(TotalMax, RingParticleLimit, Path);

                foreach (FEnemyAttackCueSet Set in Feedback.AttackCues)
                {
                    if (Set.Windup.VfxPrefab != Ring) continue;
                    Assert.LessOrEqual(End, Set.Windup.VfxLifetime + 0.0001f, Set.Note);
                }
            }
        }

        private static bool IsLingerLayer(ParticleSystem Particles)
        {
            return System.Array.IndexOf(LingerLayers, Particles.name) >= 0;
        }

        private static float LongestEnd(GameObject Prefab, bool bLinger)
        {
            float Longest = 0f;
            foreach (ParticleSystem Particles in Prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (IsLingerLayer(Particles) != bLinger) continue;
                float LastBurst = 0f;
                for (int B = 0; B < Particles.emission.burstCount; B++) LastBurst = Mathf.Max(LastBurst, Particles.emission.GetBurst(B).time);
                Longest = Mathf.Max(Longest, Particles.main.startDelay.constantMax + LastBurst + Particles.main.startLifetime.constantMax);
            }

            return Longest;
        }

        [Test]
        public void GroundRing_FlatQuads_FaceUpWhenMaterialCullsBack()
        {
            foreach (string Path in new[] { RingPath, AshRingPath })
            {
                GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Ring, Path);
                AssertFaceUp(Ring);
            }
        }

        [Test]
        public void GroundRing_VelocityOverLifetime_AxesShareCurveMode()
        {
            foreach (string Path in new[] { RingPath, AshRingPath })
            {
                GameObject Ring = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Ring, Path);
                foreach (ParticleSystem Particles in Ring.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.VelocityOverLifetimeModule Velocity = Particles.velocityOverLifetime;
                    if (!Velocity.enabled) continue;

                    // Mixed modes log "Particle Velocity curves must all be in the same mode" every time it plays.
                    Assert.AreEqual(Velocity.x.mode, Velocity.y.mode, Particles.name);
                    Assert.AreEqual(Velocity.x.mode, Velocity.z.mode, Particles.name);
                }
            }
        }

        [Test]
        public void AttackOverride_MutedEntry_StillReplacesCommonCue()
        {
            EnemyFeedbackData Data = ScriptableObject.CreateInstance<EnemyFeedbackData>();
            GameObject Prefab = new GameObject("MutedCueProbe");
            try
            {
                FEnemyAttackCueSet Set = new FEnemyAttackCueSet();
                Set.Windup.VfxPrefab = Prefab;
                Set.Windup.bMuted = true;
                Data.AttackCues = new[] { Set };

                // If a muted slot fell through to the common cue, muting one attack would swap its effect instead of silencing it.
                Assert.AreSame(Set.Windup, Data.GetAttackOverride(0, ProjectEXO.Combat.Core.EEnemyCue.AttackWindup));
                Assert.IsFalse(new FEnemyCueEntry().bMuted, "기본값이 켜져 있으면 다른 적의 연출이 전부 꺼진다");
                Assert.IsFalse(new FEnemySustainCue().bMuted, "기본값이 켜져 있으면 다른 적의 유지 연출이 전부 꺼진다");
            }
            finally
            {
                Object.DestroyImmediate(Prefab);
                Object.DestroyImmediate(Data);
            }
        }

        private static void AssertFaceUp(GameObject Ring)
        {
            foreach (ParticleSystem Particles in Ring.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystemRenderer Renderer = Particles.GetComponent<ParticleSystemRenderer>();
                Material Mat = Renderer.sharedMaterial;
                bool bCullsBack = Mat.HasProperty("_Cull") && Mathf.RoundToInt(Mat.GetFloat("_Cull")) == 2;
                if (Renderer.alignment != ParticleSystemRenderSpace.World || !Particles.main.startRotation3D || !bCullsBack) continue;

                // +90° on X lays the quad face-down, and Cull Back hides it from a camera above.
                Assert.AreEqual(-90f, Particles.main.startRotationX.constant * Mathf.Rad2Deg, 0.5f, Particles.name);
            }
        }
    }
}
