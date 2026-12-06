using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using ProjectEXO.Networking;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01PhaseRunTests
    {
        private const string MiniBoss01DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string Cut1Path = "Assets/Data/Combat/DA_BossPhaseCut_MB1.asset";
        private const string Cut2Path = "Assets/Data/Combat/DA_BossPhaseCut_MB2.asset";
        private const string ControllerPath = "Assets/Animation/Enemy/AC_Enemy_MiniBoss01.controller";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";

        private static FBossPhaseConfig Phase(float RunOut, float Leap, float LeapDuration = 1.6f)
        {
            return new FBossPhaseConfig
            {
                TransitionDuration = 8f,
                RelocateSeconds = 3.6f,
                SkipAllowedAfter = 0.5f,
                RetryTransitionDuration = 0.5f,
                PlayerRunOutSeconds = RunOut,
                BossLeapSeconds = Leap,
                BossLeapDuration = LeapDuration,
            };
        }

        [Test]
        public void RunOutAndLeap_OnlyOnFirstViewing_AndOffByDefault()
        {
            Assert.IsTrue(BossPhaseStageRules.UsesRunOut(Phase(2f, 4.4f), false));
            Assert.IsFalse(BossPhaseStageRules.UsesRunOut(Phase(2f, 4.4f), true), "재도전은 바로 옮긴다");
            Assert.IsTrue(BossPhaseStageRules.UsesBossLeap(Phase(2f, 4.4f), false));
            Assert.IsFalse(BossPhaseStageRules.UsesBossLeap(Phase(2f, 4.4f), true));

            FBossPhaseConfig Default = new FBossPhaseConfig();
            Assert.IsFalse(BossPhaseStageRules.UsesRunOut(Default, false), "기본값은 1단계 동작");
            Assert.IsFalse(BossPhaseStageRules.UsesBossLeap(Default, false));
            Assert.IsFalse(BossPhaseStageRules.UsesRunOut(null, false));
        }

        [Test]
        public void LeapProgress_DuringLeap_ArcPeaksAtMiddle()
        {
            FBossPhaseConfig P = Phase(2f, 4.4f, 1.6f);
            Assert.Less(BossPhaseStageRules.GetLeapProgress(P, 4.3f), 0f, "시작 전");
            Assert.AreEqual(0.5f, BossPhaseStageRules.GetLeapProgress(P, 5.2f), 0.0001f);
            Assert.AreEqual(1f, BossPhaseStageRules.GetLeapProgress(P, 9f));

            Assert.AreEqual(1.5f, BossPhaseStageRules.GetLeapArcHeight(1.5f, 0.5f), 0.0001f, "가운데가 가장 높다");
            Assert.AreEqual(0f, BossPhaseStageRules.GetLeapArcHeight(1.5f, 0f));
            Assert.AreEqual(0f, BossPhaseStageRules.GetLeapArcHeight(1.5f, 1f));
        }

        [Test]
        public void Validate_RejectsRunOutAfterRelocate_AndLeapOutsideWindow()
        {
            Assert.IsTrue(BossPhaseStageRules.Validate(Phase(2f, 4.4f), out _));
            Assert.IsFalse(BossPhaseStageRules.Validate(Phase(3.6f, 4.4f), out _), "달려 나가기는 이동 전에");
            Assert.IsFalse(BossPhaseStageRules.Validate(Phase(2f, 3f), out _), "뛰어들기는 이동 뒤에");
            Assert.IsFalse(BossPhaseStageRules.Validate(Phase(2f, 7f, 1.6f), out _), "전환이 끝나기 전에 착지");
        }

        [Test]
        public void MiniBoss01Data_RunsAndLeaps_AndControllerStateMatchesLeapLength()
        {
            FBossPhaseConfig P = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath).Config.Boss.Phases[0];
            Assert.IsTrue(BossPhaseStageRules.Validate(P, out string Error), Error);
            Assert.IsTrue(BossPhaseStageRules.UsesRunOut(P, false));
            Assert.IsTrue(BossPhaseStageRules.UsesBossLeap(P, false));

            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            bool bHasBool = false;
            foreach (AnimatorControllerParameter Parameter in Controller.parameters)
            {
                if (Parameter.name == P.BossLeapAnimatorBool && Parameter.type == AnimatorControllerParameterType.Bool) bHasBool = true;
            }

            Assert.IsTrue(bHasBool, $"컨트롤러에 {P.BossLeapAnimatorBool} bool이 없습니다.");
            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            AnimatorState Leap = null;
            foreach (AnimatorStateTransition Transition in Machine.anyStateTransitions)
            {
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    if (Condition.parameter == P.BossLeapAnimatorBool && Condition.mode == AnimatorConditionMode.If) Leap = Transition.destinationState;
                }

                if (Transition.destinationState != null && Transition.destinationState.name == "PhaseChange")
                {
                    bool bBlockedWhileLeaping = false;
                    foreach (AnimatorCondition Condition in Transition.conditions)
                    {
                        if (Condition.parameter == P.BossLeapAnimatorBool && Condition.mode == AnimatorConditionMode.IfNot) bBlockedWhileLeaping = true;
                    }

                    Assert.IsTrue(bBlockedWhileLeaping, "뛰어드는 동안 전환 자세로 되돌아가지 않아야 한다");
                }
            }

            Assert.IsNotNull(Leap, "뛰어들기 상태로 가는 전이");
            AnimationClip Clip = Leap.motion as AnimationClip;
            Assert.IsNotNull(Clip);
            Assert.IsFalse(Leap.speedParameterActive);
            Assert.AreEqual(P.BossLeapDuration, Clip.length / Leap.speed, 0.05f, "클립 재생 시간 = 뛰어들기 시간");
        }

        [Test]
        public void OtherBossData_DoNotRunOrLeap()
        {
            foreach (string Path in new[] { "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset", "Assets/Data/Combat/DA_Enemy_FinalBoss.asset" })
            {
                foreach (FBossPhaseConfig P in AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config.Boss.Phases)
                {
                    Assert.Less(P.PlayerRunOutSeconds, 0f, Path);
                    Assert.Less(P.BossLeapSeconds, 0f, Path);
                }
            }
        }

        [Test]
        public void MiniBoss02Cut_AfterFormatChange_PosesUnchanged()
        {
            FBossPhaseCutConfig Cfg = AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(Cut2Path).Config;
            Assert.AreEqual(3, Cfg.Shots.Length);
            foreach (FBossPhaseCutShot Shot in Cfg.Shots)
            {
                Assert.AreEqual(EBossCutFocus.Boss, Shot.Focus);
                Assert.AreEqual(EBossCutPlacement.OrbitFocus, Shot.Placement);
                Assert.IsFalse(Shot.bTrackFocus);
            }

            // 형식 확장 전에 같은 입력으로 잰 값 (2026-12-05)
            Vector3 Anchor = new Vector3(1f, 2f, 3f);
            Quaternion Basis = Quaternion.Euler(0f, 30f, 0f);
            AssertPose(Cfg.Shots[0], Anchor, Basis, 0f, new Vector3(3.0796f, 2.5845f, 6.6019f), 42f);
            AssertPose(Cfg.Shots[0], Anchor, Basis, 0.5f, new Vector3(2.8815f, 2.5289f, 6.2589f), 39f);
            AssertPose(Cfg.Shots[0], Anchor, Basis, 1f, new Vector3(2.6835f, 2.4732f, 5.9158f), 36f);
            AssertPose(Cfg.Shots[1], Anchor, Basis, 0f, new Vector3(4.3884f, 2.8316f, 4.9563f), 40f);
            AssertPose(Cfg.Shots[1], Anchor, Basis, 1f, new Vector3(4.0496f, 2.7485f, 4.7607f), 38f);
            Assert.IsTrue(Cfg.Shots[2].bReturnToPlayer);
        }

        private static void AssertPose(FBossPhaseCutShot Shot, Vector3 Anchor, Quaternion Basis, float Progress, Vector3 Expected, float ExpectedFov)
        {
            FCameraPose Pose = BossPhaseCutSustain.ComputeShotPose(Shot, Anchor, Basis, Progress);
            Assert.AreEqual(0f, Vector3.Distance(Expected, Pose.Position), 0.001f);
            Assert.AreEqual(ExpectedFov, Pose.FieldOfView, 0.001f);
        }

        [Test]
        public void MiniBoss01Cut_ArenaPointShots_BeforeRelocateUseEnteringOrLeavingArena()
        {
            FBossPhaseConfig P = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath).Config.Boss.Phases[0];
            int Before = 0;
            foreach (FBossPhaseCutShot Shot in AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(Cut1Path).Config.Shots)
            {
                if (Shot.Focus != EBossCutFocus.ArenaPoint && Shot.Placement != EBossCutPlacement.ArenaPoint) continue;
                if (Shot.StartSeconds <= P.RelocateSeconds)
                {
                    Before++;
                    // 호스트는 이동 시각에야 현재 구역을 바꾸므로 이동 전 샷은 전환 시작 때 정해지는 구역만 쓴다
                    Assert.AreNotEqual(EBossCutArena.Current, Shot.PointArena, $"'{Shot.Note}'");
                }

                Assert.That(Shot.CameraPointIndex, Is.InRange(0, 2), "연못 구역 CutPoints는 3개");
                Assert.That(Shot.FocusPointIndex, Is.InRange(0, 2));
            }

            Assert.GreaterOrEqual(Before, 1, "붕괴 풀샷은 전장 이동 전 구역 지점 샷");
        }

        [Test]
        public void FixedPose_GivenPoint_StandsThereAndLooksAtAnchor()
        {
            FBossPhaseCutShot Shot = new FBossPhaseCutShot { StartFieldOfView = 45f, EndFieldOfView = 40f };
            FCameraPose Pose = BossPhaseCutSustain.ComputeFixedPose(Shot, Vector3.zero, new Vector3(0f, 0f, 5f), 1f);
            Assert.AreEqual(Vector3.zero, Pose.Position);
            Assert.AreEqual(0f, Vector3.Angle(Pose.Rotation * Vector3.forward, Vector3.forward), 0.01f);
            Assert.AreEqual(40f, Pose.FieldOfView, 0.001f);
        }

        [Test]
        public void GameLevelScene_PondArena_HasRunAndLeapPointsLinked()
        {
            string Scene = System.IO.File.ReadAllText(GameScenePath);
            foreach (string Name in new[] { "RunOut_Player1", "RunOut_Player2", "RunStart_Player1", "RunStart_Player2", "Boss_LeapStart", "Cut_WaterSouth", "Cut_CollapseWide", "Cut_PavilionLook" })
            {
                StringAssert.Contains("m_Name: " + Name, Scene);
            }

            const string Two = ":\\s+- \\{fileID: [1-9]\\d*\\}\\s+- \\{fileID: [1-9]\\d*\\}";
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "PlayerRunOutPoints" + Two), "달려 나갈 지점 2개");
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "PlayerRunStartPoints" + Two), "연못 달리기 시작점 2개");
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "BossLeapStartPoint: \\{fileID: [1-9]\\d*\\}"), "보스 뛰어내릴 지점");
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "CutPoints" + Two + "\\s+- \\{fileID: [1-9]\\d*\\}"), "컷 지점 3개 (물 높이·붕괴 풀샷 카메라·정자 바라볼 점)");
        }

        [Test]
        public void ScriptedRunOrder_Serialized_TeleportAddsOnlyStartPoint()
        {
            int RunBytes = MeasureBytes(new FScriptedRunOrder { Target = Vector3.one, Facing = Quaternion.identity, Seconds = 1.6f, ArriveRadius = 0.5f, TurnDegreesPerSecond = 540f });
            int TeleportBytes = MeasureBytes(new FScriptedRunOrder { bTeleport = true, From = Vector3.one, Target = Vector3.one, Facing = Quaternion.identity, Seconds = 4.4f, ArriveRadius = 0.5f, TurnDegreesPerSecond = 540f });
            TestContext.WriteLine($"달리기 지시 {RunBytes}B, 옮기고 달리기 {TeleportBytes}B");
            Assert.AreEqual(12, TeleportBytes - RunBytes, "옮길 때만 시작 위치(Vector3)를 더 보낸다");
            Assert.LessOrEqual(TeleportBytes, 64);
        }

        private static int MeasureBytes(FScriptedRunOrder Order)
        {
            using (FastBufferWriter Writer = new FastBufferWriter(128, Allocator.Temp))
            {
                Writer.WriteNetworkSerializable(in Order);
                return Writer.Length;
            }
        }
    }
}
