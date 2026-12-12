using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class FeedbackCueDataTests
    {
        private AudioClip[] Base;
        private AudioClip[] Light;
        private AudioClip[] Heavy;

        [SetUp]
        public void SetUp()
        {
            Base = new[] { AudioClip.Create("Base", 1, 1, 8000, false) };
            Light = new[] { AudioClip.Create("Light", 1, 1, 8000, false) };
            Heavy = new[] { AudioClip.Create("Heavy", 1, 1, 8000, false) };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(Base[0]);
            Object.DestroyImmediate(Light[0]);
            Object.DestroyImmediate(Heavy[0]);
        }

        private FFeedbackCueEntry Entry(AudioClip[] BaseClips) => new FFeedbackCueEntry
        {
            Clips = BaseClips,
            DamageTiers = new[]
            {
                new FFeedbackClipTier { MinDamage = 30f, Clips = Heavy },
                new FFeedbackClipTier { MinDamage = 0f, Clips = Light }
            }
        };

        [Test]
        public void SoundFor_DamageAtOrAboveTiers_ReturnsHighestTier()
        {
            FFeedbackCueEntry E = Entry(Base);
            Assert.AreSame(Light, E.SoundFor(0f).Clips);
            Assert.AreSame(Light, E.SoundFor(29.9f).Clips);
            Assert.AreSame(Heavy, E.SoundFor(30f).Clips);
            Assert.AreSame(Heavy, E.SoundFor(500f).Clips);
        }

        [Test]
        public void SoundFor_UnknownDamage_ReturnsBaseClips()
        {
            Assert.AreSame(Base, Entry(Base).SoundFor(-1f).Clips);
        }

        [Test]
        public void SoundFor_NoTiers_ReturnsBaseClips()
        {
            FFeedbackCueEntry E = new FFeedbackCueEntry { Clips = Base };
            Assert.AreSame(Base, E.SoundFor(100f).Clips);
        }

        [Test]
        public void SoundFor_TierWithoutClips_UsesBaseClipsWithTierTone()
        {
            FFeedbackCueEntry E = new FFeedbackCueEntry
            {
                Clips = Base,
                PitchMin = 0.95f,
                PitchMax = 1.05f,
                Filter = new FFeedbackFilter { HighPassMin = 100f, HighPassMax = 120f },
                DamageTiers = new[]
                {
                    new FFeedbackClipTier
                    {
                        MinDamage = 25f,
                        PitchMin = 0.85f,
                        PitchMax = 0.9f,
                        Filter = new FFeedbackFilter { LowPassMin = 3000f, LowPassMax = 4000f, LowPassQ = 1.6f }
                    }
                }
            };

            FFeedbackSound Heavy = E.SoundFor(30f);
            Assert.AreSame(Base, Heavy.Clips);
            Assert.AreEqual(0.85f, Heavy.PitchMin);
            Assert.AreEqual(0.9f, Heavy.PitchMax);
            Assert.AreEqual(3000f, Heavy.Filter.LowPassMin);
            Assert.AreEqual(1.6f, Heavy.Filter.LowPassQ);
            Assert.AreEqual(100f, Heavy.Filter.HighPassMin, "단계가 비운 필터 값은 기본 항목 값을 쓴다");

            FFeedbackSound Light = E.SoundFor(10f);
            Assert.AreEqual(0.95f, Light.PitchMin);
            Assert.IsFalse(Light.Filter.bUsesLowPass);
        }

        [Test]
        public void PlayerFeedbackCuesAsset_EveryCue_HasEntry()
        {
            FeedbackCueData Cues = AssetDatabase.LoadAssetAtPath<FeedbackCueData>("Assets/Data/Feedback/DA_PlayerFeedbackCues.asset");
            Assert.IsNotNull(Cues);
            foreach (EFeedbackCue Cue in (EFeedbackCue[])System.Enum.GetValues(typeof(EFeedbackCue)))
            {
                if (Cue == EFeedbackCue.None) continue;
                Assert.IsTrue(Cues.TryGetEntry(Cue, out _), $"DA_PlayerFeedbackCues에 {Cue} 항목이 없다");
            }
        }

        [Test]
        public void WeaponFeedbackCues_HeavyNone_FallsBackToNormal()
        {
            FWeaponFeedbackCues Cues = new FWeaponFeedbackCues { Swing = EFeedbackCue.SwordSwing, Hit = EFeedbackCue.AttackHit };
            Assert.AreEqual(EFeedbackCue.SwordSwing, Cues.SwingFor(true));
            Assert.AreEqual(EFeedbackCue.AttackHit, Cues.HitFor(true));

            Cues.HeavySwing = EFeedbackCue.SwordSwingHeavy;
            Cues.HeavyHit = EFeedbackCue.HeavyHit;
            Assert.AreEqual(EFeedbackCue.SwordSwingHeavy, Cues.SwingFor(true));
            Assert.AreEqual(EFeedbackCue.SwordSwing, Cues.SwingFor(false));
            Assert.AreEqual(EFeedbackCue.HeavyHit, Cues.HitFor(true));
            Assert.AreEqual(EFeedbackCue.AttackHit, Cues.HitFor(false));
        }

        [Test]
        public void ResolveHitCue_EachSituation_PicksItsCue()
        {
            FWeaponFeedbackCues Cues = new FWeaponFeedbackCues
            {
                Hit = EFeedbackCue.AttackHit, HeavyHit = EFeedbackCue.HeavyHit, EmpoweredHit = EFeedbackCue.EmpoweredHit,
                DodgeAttackHit = EFeedbackCue.DodgeAttackHit, ComboFinisherHit = EFeedbackCue.ComboFinisherHit, WeakPointHit = EFeedbackCue.WeakPointHit
            };

            Assert.AreEqual(EFeedbackCue.AttackHit, Resolve(Cues, EPlayerSkill.LightAttack));
            Assert.AreEqual(EFeedbackCue.ComboFinisherHit, Resolve(Cues, EPlayerSkill.LightAttack, bFinisher: true));
            Assert.AreEqual(EFeedbackCue.HeavyHit, Resolve(Cues, EPlayerSkill.HeavyAttack));
            Assert.AreEqual(EFeedbackCue.AttackHit, Resolve(Cues, EPlayerSkill.DodgeAttack), "정밀 회피가 아니면 일반 타격");
            Assert.AreEqual(EFeedbackCue.DodgeAttackHit, Resolve(Cues, EPlayerSkill.DodgeAttack, bMark: true));
            Assert.AreEqual(EFeedbackCue.WeakPointHit, Resolve(Cues, EPlayerSkill.Ranged, bWeakPoint: true));
            Assert.AreEqual(EFeedbackCue.EmpoweredHit, Resolve(Cues, EPlayerSkill.HeavyAttack, bEmpowered: true));
            Assert.AreEqual(EFeedbackCue.EmpoweredHit, Resolve(Cues, EPlayerSkill.Ranged, bEmpowered: true, bWeakPoint: true));

            Cues.EmpoweredHit = EFeedbackCue.None;
            Assert.AreEqual(EFeedbackCue.HeavyHit, Resolve(Cues, EPlayerSkill.LightAttack, bEmpowered: true));
        }

        private static EFeedbackCue Resolve(FWeaponFeedbackCues Cues, EPlayerSkill Skill, bool bMark = false, bool bEmpowered = false, bool bFinisher = false, bool bWeakPoint = false)
        {
            FAttackHitEvent Hit = new FAttackHitEvent(1, Skill, 0, bMark, 0, null, Vector3.zero, bEmpowered, bFinisher);
            return PlayerFeedbackPlayer.ResolveHitCue(in Cues, in Hit, bWeakPoint);
        }

        [Test]
        public void PlayerFeedbackCuesAsset_TintedVfx_IsWhiteInPrefab()
        {
            FeedbackCueData Cues = AssetDatabase.LoadAssetAtPath<FeedbackCueData>("Assets/Data/Feedback/DA_PlayerFeedbackCues.asset");
            EFeedbackCue[] Tinted = { EFeedbackCue.PerfectDodge };
            foreach (EFeedbackCue Cue in Tinted)
            {
                Assert.IsTrue(Cues.TryGetEntry(Cue, out FFeedbackCueEntry Entry), Cue.ToString());
                Assert.IsTrue(Entry.bTintByElement && Entry.bHasVfx && Entry.bHasSound, Cue.ToString());
                foreach (ParticleSystem Particles in Entry.VfxPrefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.IsNotNull(Particles.GetComponent<ParticleSystemRenderer>().sharedMaterial, $"{Cue}/{Particles.name} 머티리얼");
                    if (!Particles.colorOverLifetime.enabled) continue;
                    foreach (GradientColorKey Key in Particles.colorOverLifetime.color.gradient.colorKeys)
                    {
                        Assert.AreEqual(Color.white, Key.color, $"{Cue}/{Particles.name}: 색이 남아 있으면 오행 색이 섞인다");
                    }
                }
            }
        }

        [Test]
        public void HasSound_OnlyTierClips_ReturnsTrue()
        {
            Assert.IsTrue(Entry(new AudioClip[0]).bHasSound);
            Assert.IsFalse(new FFeedbackCueEntry().bHasSound);
        }
    }
}
