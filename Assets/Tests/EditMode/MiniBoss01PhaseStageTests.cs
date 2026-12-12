using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01PhaseStageTests
    {
        private const string MiniBoss01DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string CutDataPath = "Assets/Data/Combat/DA_BossPhaseCut_MB1.asset";
        private const string CutPrefabPath = "Assets/VFX/Enemy/PF_FX_MB1_PhaseCut.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";

        private static FBossRuleConfig OnePhase(float Transition, float Relocate, float SkipAfter, float Retry)
        {
            return new FBossRuleConfig
            {
                Phases = new[]
                {
                    new FBossPhaseConfig
                    {
                        HealthRatioThreshold = 0.6f,
                        TransitionDuration = Transition,
                        RelocateSeconds = Relocate,
                        SkipAllowedAfter = SkipAfter,
                        RetryTransitionDuration = Retry,
                    },
                },
            };
        }

        private static BossRuleState StartTransition(FBossRuleConfig Cfg, float Now)
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, Cfg, 0.5f, false, false, Now));
            return S;
        }

        [Test]
        public void GetEnteredPhase_AfterTransitionStarts_ReturnsThatPhaseConfig()
        {
            FBossRuleConfig Cfg = OnePhase(8f, 3.6f, 0.5f, 0.5f);
            BossRuleState S = new BossRuleState();
            Assert.IsNull(BossPhaseStageRules.GetEnteredPhase(S, Cfg));
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 10f);
            Assert.AreSame(Cfg.Phases[0], BossPhaseStageRules.GetEnteredPhase(S, Cfg));
        }

        [Test]
        public void SeenMask_MarksOnlyThatPhase()
        {
            int Mask = BossPhaseStageRules.MarkSeen(0, 1);
            Assert.IsTrue(BossPhaseStageRules.IsSeen(Mask, 1));
            Assert.IsFalse(BossPhaseStageRules.IsSeen(Mask, 2));
            Assert.IsFalse(BossPhaseStageRules.IsSeen(Mask, 0));
            Assert.AreEqual(0, BossPhaseStageRules.MarkSeen(0, 0));
        }

        [Test]
        public void GetRelocateSeconds_FirstTime_UsesData_Retry_MovesAtStart()
        {
            FBossPhaseConfig Phase = OnePhase(8f, 3.6f, 0.5f, 0.5f).Phases[0];
            Assert.AreEqual(3.6f, BossPhaseStageRules.GetRelocateSeconds(Phase, false));
            Assert.AreEqual(0f, BossPhaseStageRules.GetRelocateSeconds(Phase, true));
            Assert.AreEqual(-1f, BossPhaseStageRules.GetRelocateSeconds(OnePhase(2f, -1f, -1f, -1f).Phases[0], false), "옮기지 않는 페이즈");
            Assert.AreEqual(-1f, BossPhaseStageRules.GetRelocateSeconds(null, false));
        }

        [Test]
        public void IsRelocateDue_AtTimeOrOnSkip_NotWhenDisabled()
        {
            Assert.IsFalse(BossPhaseStageRules.IsRelocateDue(3.6f, 3.5f, false));
            Assert.IsTrue(BossPhaseStageRules.IsRelocateDue(3.6f, 3.6f, false));
            Assert.IsTrue(BossPhaseStageRules.IsRelocateDue(3.6f, 1f, true), "건너뛰면 바로 옮긴다");
            Assert.IsFalse(BossPhaseStageRules.IsRelocateDue(-1f, 100f, true));
        }

        [Test]
        public void CanSkip_OnlyAfterAllowedTime_AndNeverWhenDisabled()
        {
            FBossPhaseConfig Phase = OnePhase(8f, 3.6f, 0.5f, 0.5f).Phases[0];
            Assert.IsFalse(BossPhaseStageRules.CanSkip(Phase, 0.4f));
            Assert.IsTrue(BossPhaseStageRules.CanSkip(Phase, 0.5f));
            Assert.IsFalse(BossPhaseStageRules.CanSkip(OnePhase(4f, -1f, -1f, -1f).Phases[0], 3f), "최종보스처럼 건너뛰기 없는 전환");
        }

        [Test]
        public void LimitTransition_Shortens_ThenTickPhaseEnds()
        {
            FBossRuleConfig Cfg = OnePhase(8f, 3.6f, 0.5f, 0.5f);
            BossRuleState S = StartTransition(Cfg, 10f);
            Assert.AreEqual(18f, S.PhaseTransitionUntil, 0.0001f);

            BossPhaseStageRules.LimitTransition(S, 10f, 0.5f);
            Assert.AreEqual(10.5f, S.PhaseTransitionUntil, 0.0001f);
            BossPhaseStageRules.LimitTransition(S, 10f, 3f);
            Assert.AreEqual(10.5f, S.PhaseTransitionUntil, 0.0001f, "더 길게 늘리지 않는다");

            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 10.4f));
            Assert.AreEqual(EBossPhaseEvent.TransitionEnded, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 10.5f));
        }

        [Test]
        public void LimitTransition_WhenNotTransitioning_DoesNothing()
        {
            BossRuleState S = new BossRuleState();
            BossPhaseStageRules.LimitTransition(S, 10f, 0f);
            Assert.IsFalse(S.bPhaseTransitioning);
            Assert.AreEqual(0f, S.PhaseTransitionUntil);
        }

        [Test]
        public void Validate_RejectsRelocateOrSkipAfterTransitionEnd()
        {
            Assert.IsTrue(BossPhaseStageRules.Validate(OnePhase(8f, 3.6f, 0.5f, 0.5f).Phases[0], out _));
            Assert.IsTrue(BossPhaseStageRules.Validate(OnePhase(2f, -1f, -1f, -1f).Phases[0], out _));
            Assert.IsFalse(BossPhaseStageRules.Validate(OnePhase(2f, 3f, -1f, -1f).Phases[0], out _));
            Assert.IsFalse(BossPhaseStageRules.Validate(OnePhase(2f, 1f, 2f, -1f).Phases[0], out _));
            Assert.IsFalse(BossPhaseStageRules.Validate(OnePhase(2f, 1f, 0.5f, 3f).Phases[0], out _));
        }

        [Test]
        public void MiniBoss01Data_PhaseTwo_MovesToPondWithSkipAndShortRetry()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath);
            Assert.IsNotNull(Data);
            FBossPhaseConfig Phase = Data.Config.Boss.Phases[0];
            Assert.IsTrue(BossPhaseStageRules.Validate(Phase, out string Error), Error);
            Assert.GreaterOrEqual(Phase.RelocateSeconds, 0f, "전장을 옮긴다");
            Assert.IsTrue(BossPhaseStageRules.IsSkippable(Phase), "첫 회는 건너뛰기 투표 가능");
            Assert.That(Phase.RetryTransitionDuration, Is.InRange(0f, 1f), "재도전은 짧게");
        }

        [Test]
        public void OtherBossData_DoNotMoveArena()
        {
            foreach (string Path in new[] { "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset", "Assets/Data/Combat/DA_Enemy_FinalBoss.asset" })
            {
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                Assert.IsNotNull(Data, Path);
                foreach (FBossPhaseConfig Phase in Data.Config.Boss.Phases)
                {
                    Assert.Less(Phase.RelocateSeconds, 0f, Path);
                    // 미니보스 2는 페이즈 2 컷을 건너뛸 수 있다 (DEC-196, MiniBoss02DataTests가 검사)
                    if (Path.Contains("FinalBoss")) Assert.IsFalse(BossPhaseStageRules.IsSkippable(Phase), Path);
                    // 최종보스는 재도전 전환을 짧게 줄인다 (DEC-184, FinalBossPhaseAwakenTests가 검사)
                    if (!Path.Contains("FinalBoss")) Assert.Less(Phase.RetryTransitionDuration, 0f, Path);
                }
            }
        }

        [Test]
        public void MiniBoss01PhaseCut_IsWiredAndMatchesTransitionLength()
        {
            BossPhaseCutData Cut = AssetDatabase.LoadAssetAtPath<BossPhaseCutData>(CutDataPath);
            Assert.IsNotNull(Cut);
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath);
            Assert.AreEqual(Data.Config.Boss.Phases[0].TransitionDuration, Cut.Config.TotalSeconds, 0.0001f, "컷 길이 = 전환 길이");

            float Previous = -1f;
            foreach (FBossPhaseCutShot Shot in Cut.Config.Shots)
            {
                Assert.Greater(Shot.StartSeconds, Previous, "컷은 시각 순서");
                Previous = Shot.StartSeconds;
            }
            Assert.IsTrue(Cut.Config.Shots[Cut.Config.Shots.Length - 1].bReturnToPlayer, "마지막 컷은 플레이어 시점 복귀");

            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CutPrefabPath);
            Assert.IsNotNull(Prefab);
            BossPhaseCutSustain Sustain = Prefab.GetComponent<BossPhaseCutSustain>();
            Assert.IsNotNull(Sustain);
            Assert.AreSame(Cut, Sustain.CutData);

            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            bool bFound = false;
            foreach (FEnemySustainCue Row in Feedback.Sustains)
            {
                if (Row.Sustain == EEnemySustain.PhaseChange && Row.Prefab == Prefab) bFound = true;
            }
            Assert.IsTrue(bFound, "미니보스 1 연출 데이터에 페이즈 전환 컷 줄이 없습니다.");
        }

        [Test]
        public void GameLevelScene_MiniBoss01PondArena_HasEntriesAndIsLinked()
        {
            string Scene = System.IO.File.ReadAllText(GameScenePath);
            StringAssert.Contains("m_Name: MiniBoss01_Arena_Pond", Scene);
            StringAssert.Contains("m_Name: Entry_Player1", Scene);
            StringAssert.Contains("m_Name: Entry_Player2", Scene);
            StringAssert.Contains("m_Name: Entry_Boss", Scene);

            System.Text.RegularExpressions.Match Link = System.Text.RegularExpressions.Regex.Match(Scene, "propertyPath: '?PhaseArenas\\.Array\\.data\\[0\\]'?\\s+value:\\s+objectReference: \\{fileID: (\\d+)\\}");
            Assert.IsTrue(Link.Success, "미니보스 1의 EnemyBrain.PhaseArenas[0]이 연결돼 있지 않습니다.");
            Assert.AreNotEqual("0", Link.Groups[1].Value);
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "PlayerEntryPoints:\\s+- \\{fileID: [1-9]\\d*\\}\\s+- \\{fileID: [1-9]\\d*\\}"), "플레이어 도착 지점 2개");
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "BossEntryPoint: \\{fileID: [1-9]\\d*\\}"), "보스 도착 지점");
        }

        // 보스는 구역 밖으로 못 나간다 — 플레이어가 다닐 수 있는 정자 앞 연못을 덮지 않으면 경계에서 멈춰 못 따라온다
        [Test]
        public void GameLevelScene_MiniBoss01PondArena_CoversPondInFrontOfPavilion()
        {
            UnityEngine.SceneManagement.Scene Scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneByPath(GameScenePath);
            bool bOpened = !Scene.isLoaded;
            if (bOpened) Scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(GameScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                BossArena Pond = null;
                foreach (GameObject Root in Scene.GetRootGameObjects())
                {
                    foreach (BossArena Each in Root.GetComponentsInChildren<BossArena>(true))
                    {
                        if (Each.name == "MiniBoss01_Arena_Pond") Pond = Each;
                    }
                }

                Assert.IsNotNull(Pond, "MiniBoss01_Arena_Pond");
                Transform Arena = Pond.transform;
                foreach (string Child in new[] { "Entry_Player1", "Entry_Player2", "Entry_Boss", "RunStart_Player1", "RunStart_Player2" })
                {
                    Transform Point = Arena.Find(Child);
                    Assert.IsNotNull(Point, Child);
                    Assert.IsTrue(Pond.Contains(Point.position), Child + " 구역 안");
                }

                float Y = Arena.position.y;
                Assert.IsTrue(Pond.Contains(new Vector3(-160f, Y, 72f)) && Pond.Contains(new Vector3(-80f, Y, 72f)), "연못 서쪽·동쪽 물길(x −160·−80)까지 덮는다");
                Assert.IsTrue(Pond.Contains(new Vector3(-142f, Y, 85f)), "정자 서쪽 앞 물길(보스가 못 따라오던 자리)");
                Transform RunOut = Arena.Find("RunOut_Player1");
                Assert.IsNotNull(RunOut, "RunOut_Player1");
                Assert.IsFalse(Pond.Contains(new Vector3(RunOut.position.x, Y, RunOut.position.z)), "정자 위(남쪽 끝 z 92.8)는 구역 밖 — 정자 앞까지만");
            }
            finally
            {
                if (bOpened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(Scene, true);
            }
        }
    }
}
