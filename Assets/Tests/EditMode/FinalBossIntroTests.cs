using System.Linq;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class FinalBossIntroTests
    {
        private const string IntroPath = "Assets/Data/Combat/DA_BossIntro_FinalBoss.asset";
        private const string CameraPath = "Assets/Data/Combat/DA_BossIntroCamera_FinalBoss.asset";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_FinalBoss.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset";
        private const string ControllerPath = "Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller";
        private const string MiniBossIntroPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss01.asset";

        private static BossIntroData Intro => AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroPath);

        [TestCase(0, 1, false)]
        [TestCase(1, 1, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        [TestCase(0, 0, false)]
        public void SkipAgreed_NeedsEveryConnectedPlayer(int Votes, int Connected, bool bExpected)
        {
            Assert.AreEqual(bExpected, BossIntroRules.IsSkipAgreed(Votes, Connected));
        }

        [Test]
        public void CountStartedSteps_CountsStepsWhoseStartPassed()
        {
            var Cfg = new FBossIntroConfig { Steps = new[] { new FBossIntroStep { StartTime = 0f }, new FBossIntroStep { StartTime = 2f }, new FBossIntroStep { StartTime = 5f } } };
            Assert.AreEqual(1, BossIntroRules.CountStartedSteps(Cfg, 0f));
            Assert.AreEqual(1, BossIntroRules.CountStartedSteps(Cfg, 1.99f));
            Assert.AreEqual(2, BossIntroRules.CountStartedSteps(Cfg, 2f));
            Assert.AreEqual(3, BossIntroRules.CountStartedSteps(Cfg, 10f));
            Assert.AreEqual(0, BossIntroRules.CountStartedSteps(null, 10f));
        }

        [Test]
        public void IntroData_IsValid_AndRevealsInsideCutscene()
        {
            BossIntroData Data = Intro;
            Assert.IsNotNull(Data, IntroPath);
            Assert.IsTrue(BossIntroRules.Validate(Data.Config, out string Error), Error);
            Assert.IsTrue(Data.ValidateBeats(out Error), Error);
            float Reveal = Data.GetRevealTime();
            Assert.Greater(Reveal, 0f, "국무는 문·조명 뒤에 나타나야 한다");
            Assert.Less(Reveal, BossIntroRules.GetTotalDuration(Data.Config));
            Assert.AreEqual(0f, Data.Presentation.BossTurnSeconds, "숨어 있는 동안 입구를 보고 있어야 한다");
        }

        [Test]
        public void IntroData_PlaysOnlyOnFirstEncounter()
        {
            BossIntroData Data = Intro;
            Assert.AreEqual(-1, Data.Config.RetryStartStep);
            var State = new BossIntroState();
            Assert.IsTrue(BossIntroRules.TryBegin(State, Data.Config, 0f));
            BossIntroRules.Cancel(State);
            Assert.IsFalse(BossIntroRules.TryBegin(State, Data.Config, 100f), "재도전·두 번째 만남에는 컷씬이 다시 나오지 않는다");
        }

        [Test]
        public void IntroData_DoorThenLightThenReveal()
        {
            BossIntroData Data = Intro;
            float Door = BeatTime(Data, EEnemyCue.IntroDoorClose);
            float Light = BeatTime(Data, EEnemyCue.IntroLightShift);
            float Reveal = BeatTime(Data, EEnemyCue.IntroReveal);
            Assert.That(Door >= 0f && Door < Light && Light < Reveal, $"문 {Door} → 조명 {Light} → 등장 {Reveal}");
            Assert.AreEqual(Data.GetRevealTime(), Reveal, 0.001f, "등장 연출과 모습이 보이는 시각이 같아야 한다");
        }

        [Test]
        public void MiniBoss01_StaysVisibleFromIntroStart()
        {
            Assert.AreEqual(-1f, AssetDatabase.LoadAssetAtPath<BossIntroData>(MiniBossIntroPath).GetRevealTime());
        }

        [Test]
        public void CameraData_EndsWithReturn_AndShotsUseExistingSteps()
        {
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraPath);
            Assert.IsNotNull(Camera, CameraPath);
            FBossIntroShot[] Shots = Camera.Config.Shots;
            Assert.Greater(Shots.Length, 1);
            Assert.IsTrue(Shots[Shots.Length - 1].bReturnToPlayer, "마지막 컷은 플레이어 시점 복귀");
            foreach (FBossIntroShot Shot in Shots)
            {
                Assert.That(Shot.Timing.StepIndex, Is.InRange(0, Intro.Config.Steps.Length - 1), Shot.Note);
            }
        }

        [Test]
        public void Prefab_HasIntroComponents_WithFinalBossData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsTrue(Prefab.TryGetComponent(out BossIntroPlayer Player));
            Assert.AreSame(Intro, Player.IntroData);
            Assert.IsTrue(Prefab.TryGetComponent(out BossIntroCameraDirector Director));
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraPath), Director.CameraData);
            Assert.IsNotNull(Prefab.GetComponent<BossIntroBodyDirector>());
        }

        [Test]
        public void Controller_HasGutStateForEveryBeatPose()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.IsTrue(Controller.parameters.Any(P => P.name == BossIntroBodyDirector.PoseParameter && P.type == AnimatorControllerParameterType.Int));
            foreach (FBossIntroBeat Beat in Intro.Beats.Where(B => B.AnimatorPose > 0))
            {
                AnimatorStateTransition Into = Controller.layers[0].stateMachine.anyStateTransitions.FirstOrDefault(T =>
                    T.conditions.Any(C => C.parameter == BossIntroBodyDirector.PoseParameter && C.mode == AnimatorConditionMode.Equals && Mathf.Approximately(C.threshold, Beat.AnimatorPose)));
                Assert.IsNotNull(Into, $"IntroPose {Beat.AnimatorPose}로 가는 상태가 없다 ({Beat.Note})");
                Assert.IsNotNull(Into.destinationState.motion, "굿 상태에 클립이 없다");
            }
        }

        [Test]
        public void RevealDanceClip_IsBakedHumanoid_AndLastsFromRevealToReturn()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            FBossIntroBeat RevealBeat = Intro.Beats.FirstOrDefault(B => B.Cue == EEnemyCue.IntroReveal);
            Assert.IsNotNull(RevealBeat, "등장 박자가 없다");
            AnimatorStateTransition Into = Controller.layers[0].stateMachine.anyStateTransitions.FirstOrDefault(T =>
                T.conditions.Any(C => C.parameter == BossIntroBodyDirector.PoseParameter && C.mode == AnimatorConditionMode.Equals && Mathf.Approximately(C.threshold, RevealBeat.AnimatorPose)));
            Assert.IsNotNull(Into, $"IntroPose {RevealBeat.AnimatorPose}로 가는 상태가 없다");
            var Clip = Into.destinationState.motion as AnimationClip;
            Assert.IsNotNull(Clip);
            Assert.IsTrue(Clip.isHumanMotion, "춤 클립은 휴머노이드여야 국무 모델에 그대로 입혀진다");

            AnimationClipSettings Settings = AnimationUtility.GetAnimationClipSettings(Clip);
            Assert.IsTrue(Settings.loopBlendOrientation && Settings.loopBlendPositionY, "도는 동작·높이는 자세에 구워 보스 위치·방향이 바뀌지 않아야 한다");

            FBossIntroStep[] Steps = Intro.Config.Steps;
            float Needed = Steps[Steps.Length - 1].StartTime - Intro.GetRevealTime();
            float Remaining = Clip.length * (1f - Into.destinationState.cycleOffset);
            Assert.GreaterOrEqual(Remaining, Needed, "춤이 복귀 단계 전에 끝나 처음(준비 자세)으로 돌아간다");
        }

        [Test]
        public void Opening_IsFrontShot_BossFacesCameraFromReveal()
        {
            // DEC-170: 등장은 정면샷 — 등지고 서 있으면 정면 컷 카메라가 어좌 뒤 벽 너머에 놓인다
            Assert.IsFalse(Intro.Presentation.bOpeningFaceAway, "보스는 처음부터 문(플레이어) 쪽을 봐야 한다");

            FBossIntroShot[] Shots = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraPath).Config.Shots;
            float Reveal = Intro.GetRevealTime();
            float FaceEnd = BossIntroBeatRules.ResolveTime(Intro.Config, 4, 0f);
            for (int I = 0; I < Shots.Length; I++)
            {
                float Start = BossIntroShotRules.GetShotStartTime(Intro.Config, Shots[I].Timing);
                if (Shots[I].bReturnToPlayer || Start < Reveal - 0.5f || Start >= FaceEnd)
                {
                    continue;
                }

                Assert.IsFalse(Shots[I].bPlayerSideBasis, $"정면 컷은 보스 정면 기준이어야 두 플레이어가 같은 화면을 본다 ({Shots[I].Note})");
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(0f, Shots[I].YawDegrees)), 30f, $"등장~얼굴 컷은 보스 앞에서 찍는다 ({Shots[I].Note})");
            }
        }

        [Test]
        public void Feedback_HasIntroCues_AndDarkMoodEndsOnLightShift()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsTrue(Feedback.OneShots.Any(O => O.Cue == EEnemyCue.IntroDoorClose && O.Entry.Clips.Length > 0), "문 닫힘 소리");
            Assert.IsTrue(Feedback.OneShots.Any(O => O.Cue == EEnemyCue.IntroReveal && O.Entry.bHasContent), "등장 연출");
            Assert.IsTrue(Feedback.Sustains.Any(S => S.Sustain == EEnemySustain.PreFight && S.EndOnCue == EEnemyCue.IntroLightShift), "어두운 무대가 조명 전환 때 풀려야 한다");
        }

        private static float BeatTime(BossIntroData Data, EEnemyCue Cue)
        {
            for (int I = 0; I < Data.Beats.Length; I++)
            {
                if (Data.Beats[I].Cue == Cue) return Data.GetBeatTime(I);
            }

            Assert.Fail($"{Cue} 박자가 없다");
            return -1f;
        }
    }
}
