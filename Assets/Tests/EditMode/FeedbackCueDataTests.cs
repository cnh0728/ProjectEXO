using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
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
        public void HasSound_OnlyTierClips_ReturnsTrue()
        {
            Assert.IsTrue(Entry(new AudioClip[0]).bHasSound);
            Assert.IsFalse(new FFeedbackCueEntry().bHasSound);
        }
    }
}
