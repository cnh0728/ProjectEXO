using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class HitSlowMotionTests
    {
        private const float ShortestEnemyActive = 0.1f;

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        public void TryStep_FullRun_GameTimeReturnsToRealTime(float Frame)
        {
            FHitSlowState State = HitSlowMotion.NewState(0.1f);
            float Scale = 0.1f;
            float Real = 0f;
            float Game = 0f;
            float LongestStep = 0f;
            bool bRunning = true;
            for (int I = 0; I < 100 && bRunning; I++)
            {
                float Delta = Frame * Scale;
                Real += Frame;
                Game += Delta;
                LongestStep = Mathf.Max(LongestStep, Delta);
                bRunning = HitSlowMotion.TryStep(ref State, 0.1f, Frame, Delta, out Scale);
            }

            Assert.IsFalse(bRunning);
            Assert.AreEqual(1f, Scale);
            Assert.AreEqual(Real, Game, 1e-4f, "끝나면 밀린 시간이 남지 않는다");
            Assert.Less(LongestStep, ShortestEnemyActive, "건너뛰는 프레임이 적 공격 판정보다 짧아야 한다");
        }

        [Test]
        public void PlayerFeedbackCuesAsset_SlowCues_AreOnlyThreeSituations()
        {
            FeedbackCueData Cues = AssetDatabase.LoadAssetAtPath<FeedbackCueData>("Assets/Data/Feedback/DA_PlayerFeedbackCues.asset");
            foreach (EFeedbackCue Cue in (EFeedbackCue[])System.Enum.GetValues(typeof(EFeedbackCue)))
            {
                if (!Cues.TryGetEntry(Cue, out FFeedbackCueEntry Entry)) continue;
                bool bExpected = Cue == EFeedbackCue.EmpoweredHit || Cue == EFeedbackCue.DodgeAttackHit || Cue == EFeedbackCue.WeakPointHit;
                if (!bExpected)
                {
                    Assert.AreEqual(0f, Entry.SlowSeconds, Cue.ToString());
                    continue;
                }

                foreach (ParticleSystem Particles in Entry.VfxPrefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.IsTrue(Particles.main.useUnscaledTime, $"{Cue}/{Particles.name}: 슬로우 동안에도 이펙트는 정상 속도로 터진다");
                }
            }
        }
    }
}
