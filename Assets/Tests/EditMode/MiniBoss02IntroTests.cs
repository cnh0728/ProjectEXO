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
    public sealed class MiniBoss02IntroTests
    {
        private const string IntroPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss02.asset";
        private const string CameraPath = "Assets/Data/Combat/DA_BossIntroCamera_MiniBoss02.asset";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string RopePath = "Assets/Art/Environment/Gyeongbokgung/Prefabs/Props/PF_Tightrope.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string ScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string ControllerPath = "Assets/Art/Animation/MiniBoss_02/Controllers/AC_Enemy_MiniBoss02.controller";

        private static BossIntroData Intro => AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroPath);
        private static BossIntroCameraData Camera => AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraPath);

        [Test]
        public void IntroData_IsValid_AndPlaysOnlyOnFirstEncounter()
        {
            BossIntroData Data = Intro;
            Assert.IsNotNull(Data, IntroPath);
            Assert.IsTrue(BossIntroRules.Validate(Data.Config, out string Error), Error);
            Assert.IsTrue(Data.ValidateBeats(out Error), Error);
            Assert.AreEqual(-1, Data.Config.RetryStartStep, "재도전에는 컷씬이 다시 나오지 않는다");
            Assert.AreEqual(0f, Data.Presentation.BossTurnSeconds, "보스가 돌면 줄 위 자세가 줄에서 벗어난다");
        }

        [Test]
        public void IntroData_WalksThenDrops_AndLandsInsideCutscene()
        {
            BossIntroData Data = Intro;
            float Walk = PoseTime(Data, 1);
            float Drop = PoseTime(Data, 2);
            float Land = CueTime(Data, EEnemyCue.IntroReveal);
            Assert.AreEqual(0f, Walk, 0.001f, "첫 컷부터 줄 위에 있어야 한다");
            Assert.That(Drop > Walk && Land > Drop && Land < BossIntroRules.GetTotalDuration(Data.Config), $"걷기 {Walk} → 낙하 {Drop} → 착지 {Land}");
        }

        [Test]
        public void Clips_CoverTheirPoseTime()
        {
            BossIntroData Data = Intro;
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            float Walk = PoseTime(Data, 1);
            float Drop = PoseTime(Data, 2);
            float Total = BossIntroRules.GetTotalDuration(Data.Config);
            Assert.GreaterOrEqual(PoseClip(Controller, 1).length + 0.02f, Drop - Walk, "걷기 클립이 낙하 전에 끝나면 줄 위에서 멈춰 선다");
            Assert.GreaterOrEqual(PoseClip(Controller, 2).length + 0.02f, Total - Drop, "낙하 클립이 컷씬보다 짧으면 끝 자세로 굳는다");
        }

        [Test]
        public void Controller_HasIntroPoseStates()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.IsTrue(Controller.parameters.Any(P => P.name == "IntroPose" && P.type == AnimatorControllerParameterType.Int));
            foreach (FBossIntroBeat Beat in Intro.Beats.Where(B => B.AnimatorPose > 0))
            {
                Assert.IsNotNull(PoseClip(Controller, Beat.AnimatorPose), $"IntroPose {Beat.AnimatorPose} 상태·클립이 없다");
            }
        }

        [Test]
        public void ChainMotion_FollowsLastPassedBeat()
        {
            BossIntroData Data = Intro;
            float Drop = PoseTime(Data, 2);
            BoneChainMotionData Before = Data.GetChainMotion(Drop - 0.1f, out float BeforeTime);
            BoneChainMotionData After = Data.GetChainMotion(Drop + 0.5f, out float AfterTime);
            Assert.IsNotNull(Before);
            Assert.IsNotNull(After);
            Assert.AreNotSame(Before, After, "낙하부터는 내려치기 곡선이어야 한다");
            Assert.AreEqual(0f, BeforeTime, 0.001f);
            Assert.AreEqual(Drop, AfterTime, 0.001f);
            Assert.GreaterOrEqual(After.Duration + 0.02f, BossIntroRules.GetTotalDuration(Data.Config) - Drop);
        }

        [Test]
        public void Camera_IsValid_CutsIn_AndReturnsToPlayer()
        {
            BossIntroCameraData Data = Camera;
            Assert.IsNotNull(Data, CameraPath);
            FBossIntroShot[] Shots = Data.Config.Shots;
            Assert.IsTrue(BossIntroShotRules.Validate(Intro.Config, Shots.Select(S => S.Timing).ToArray(), out string Error), Error);
            Assert.AreEqual(0f, Shots[0].Timing.BlendSeconds, "땅에서 줄 위로 바뀌는 순간은 즉시 컷으로 가린다");
            Assert.IsTrue(Shots[Shots.Length - 1].bReturnToPlayer);
        }

        [Test]
        public void Prefab_IsWired_AndCameraAnchorsExistOnPrefab()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BossIntroPlayer Player = Prefab.GetComponent<BossIntroPlayer>();
            BossIntroCameraDirector Director = Prefab.GetComponent<BossIntroCameraDirector>();
            Assert.IsNotNull(Player);
            Assert.IsNotNull(Prefab.GetComponent<BossIntroBodyDirector>());
            Assert.IsNotNull(Director);
            Assert.AreSame(Intro, Player.IntroData);
            Assert.AreSame(Camera, Director.CameraData);
            // 0번(보스 루트)은 프리팹에, 소품 기준점은 씬 인스턴스에서 채운다
            Assert.AreSame(Prefab.transform, Director.GetShotAnchor(0));
        }

        [Test]
        public void Scene_HasEveryAnchorTheCameraUses()
        {
            // 테스트 실행 중에는 열린 씬 오브젝트를 찾을 수 없어 씬 파일의 인스턴스 오버라이드를 읽는다
            string Scene = System.IO.File.ReadAllText(ScenePath);
            var Size = System.Text.RegularExpressions.Regex.Match(Scene, @"propertyPath: ShotAnchors\.Array\.size\s+value: (\d+)");
            Assert.IsTrue(Size.Success, "보스 인스턴스에 씬 기준점 목록이 없다");
            int Needed = Camera.Config.Shots.Max(S => S.AnchorIndex) + 1;
            Assert.GreaterOrEqual(int.Parse(Size.Groups[1].Value), Needed);
            for (int I = 1; I < Needed; I++)
            {
                StringAssert.IsMatch(@"propertyPath: 'ShotAnchors\.Array\.data\[" + I + @"\]'\s+value: \s*objectReference: \{fileID: [1-9]", Scene, $"씬 기준점 {I}번이 비었다");
            }
        }

        [Test]
        public void Scene_MovesBossToStagePointOnlyForTheCutscene()
        {
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<BossIntroPlayer>().IntroStagePoint, "컷씬 자리는 씬 인스턴스에서만 채운다");
            string Scene = System.IO.File.ReadAllText(ScenePath);
            StringAssert.IsMatch(@"propertyPath: StagePoint\s+value: \s*objectReference: \{fileID: [1-9]", Scene, "보스 인스턴스에 컷씬 시작 자리가 비었다 — 줄에서 떨어진 제자리에서 줄 타는 자세가 나온다");
        }

        [Test]
        public void Camera_ShowsPropsInAnchorOrder()
        {
            int[] Order = Camera.Config.Shots.Where(S => S.AnchorIndex > 0).Select(S => S.AnchorIndex).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, Order, "제사상 → 장구 → 오방기 → 처형대 (씬 기준점 번호 순)");
        }

        [Test]
        public void Camera_PropShotsHaveKeyLight_AndPrefabLightStaysOffUntilUsed()
        {
            foreach (var Shot in Camera.Config.Shots.Where(S => S.AnchorIndex > 0))
            {
                Assert.Greater(Shot.KeyLight.Intensity, 0f, Shot.Note + ": 구역 후처리로 프롭이 어두워 보조 조명 없이는 보이지 않는다");
                Assert.Greater(Shot.KeyLight.Range, Shot.KeyLight.Offset.magnitude, Shot.Note + ": 빛이 기준점에 닿지 않는다");
            }

            foreach (var Shot in Camera.Config.Shots.Where(S => S.AnchorIndex < 0 && S.Bone == HumanBodyBones.Chest))
            {
                Assert.Greater(Shot.KeyLight.Intensity, 0f, Shot.Note + ": 옷의 얼굴 컷도 보조 조명 없이는 얼굴이 보이지 않는다");
            }

            BossIntroShotLight ShotLight = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<BossIntroShotLight>();
            Assert.IsNotNull(ShotLight, "프리팹에 컷 보조 조명 컴포넌트가 없다");
            Assert.IsNotNull(ShotLight.Light, "보조 조명이 연결되지 않았다");
            Assert.IsFalse(ShotLight.Light.enabled, "보조 조명은 컷이 켤 때까지 꺼져 있어야 한다");
            Assert.AreEqual(LightShadows.None, ShotLight.Light.shadows, "컷 보조 조명은 그림자를 끈다 (비용)");
        }

        [Test]
        public void Feedback_HasEveryIntroCue()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            foreach (EEnemyCue Cue in Intro.Beats.Select(B => B.Cue).Where(C => C != EEnemyCue.None).Distinct())
            {
                Assert.IsTrue(Data.OneShots.Any(O => O.Cue == Cue), $"연출 데이터에 {Cue} 칸이 없다");
            }
        }

        [Test]
        public void Tightrope_HasSagComponentWithData()
        {
            RopeSagUnderFeet Sag = AssetDatabase.LoadAssetAtPath<GameObject>(RopePath).GetComponent<RopeSagUnderFeet>();
            Assert.IsNotNull(Sag);
            Assert.IsNotNull(Sag.SagData);
            Assert.GreaterOrEqual(Sag.BoneCount, 2);
        }

        [Test]
        public void RopeSag_FootDepth_OnlyWhenBelowRopeAndOverIt()
        {
            Assert.AreEqual(0.2f, RopeSagRules.FootDepth(5f, 4.8f, 0.1f, 0.6f, 0.6f), 0.0001f);
            Assert.AreEqual(0f, RopeSagRules.FootDepth(5f, 5.3f, 0f, 0.6f, 0.6f), "줄 위에 떠 있는 발");
            Assert.AreEqual(0f, RopeSagRules.FootDepth(5f, 4.8f, 0.9f, 0.6f, 0.6f), "줄 옆으로 벗어난 발");
            Assert.AreEqual(0.6f, RopeSagRules.FootDepth(5f, 0f, 0f, 0.6f, 0.6f), 0.0001f, "착지한 뒤 줄이 땅까지 끌려오지 않는다");
        }

        [TestCase(0f)]
        [TestCase(0.3f)]
        [TestCase(0.5f)]
        public void RopeSag_SplitDepth_ReachesDepthAtFoot(float Fraction)
        {
            RopeSagRules.SplitDepth(0.2f, Fraction, out float Near, out float Far);
            Assert.AreEqual(0.2f, Near * (1f - Fraction) + Far * Fraction, 0.0001f);
            Assert.GreaterOrEqual(Near, Far);
        }

        [Test]
        public void RopeSag_Step_FollowsFootThenSettles()
        {
            float Offset = 0f;
            float Velocity = 0f;
            RopeSagRules.Step(ref Offset, ref Velocity, 0.2f, 160f, 5f, 0.016f);
            Assert.AreEqual(0.2f, Offset, 0.0001f, "밟힌 순간 발을 뚫지 않게 바로 내려간다");

            bool bRoseAbove = false;
            for (int I = 0; I < 600; I++)
            {
                RopeSagRules.Step(ref Offset, ref Velocity, 0f, 160f, 5f, 0.016f);
                bRoseAbove |= Offset < -0.01f;
            }

            Assert.IsTrue(bRoseAbove, "발이 떠나면 출렁여야 한다");
            Assert.IsTrue(RopeSagRules.IsAtRest(Offset, Velocity, 0.002f), $"잦아들지 않았다: {Offset}, {Velocity}");
        }

        private static float PoseTime(BossIntroData Data, int Pose)
        {
            for (int I = 0; I < Data.Beats.Length; I++)
            {
                if (Data.Beats[I].AnimatorPose == Pose)
                {
                    return Data.GetBeatTime(I);
                }
            }

            return -1f;
        }

        private static float CueTime(BossIntroData Data, EEnemyCue Cue)
        {
            for (int I = 0; I < Data.Beats.Length; I++)
            {
                if (Data.Beats[I].Cue == Cue)
                {
                    return Data.GetBeatTime(I);
                }
            }

            return -1f;
        }

        private static AnimationClip PoseClip(AnimatorController Controller, int Pose)
        {
            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            foreach (AnimatorStateTransition Transition in Machine.anyStateTransitions)
            {
                if (Transition.conditions.Any(C => C.parameter == "IntroPose" && C.mode == AnimatorConditionMode.Equals && Mathf.Approximately(C.threshold, Pose)))
                {
                    return Transition.destinationState.motion as AnimationClip;
                }
            }

            return null;
        }
    }
}
