using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossIntroTests
    {
        private const string IntroDataPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        private static FBossIntroConfig MakeConfig()
        {
            return new FBossIntroConfig
            {
                SkipAllowedAfter = 0.5f,
                Steps = new[]
                {
                    new FBossIntroStep { StartTime = 0f, Duration = 2f },
                    new FBossIntroStep { StartTime = 2f, Duration = 3f },
                    new FBossIntroStep { StartTime = 4f, Duration = 2f }
                }
            };
        }

        [Test]
        public void TotalDuration_IsLatestStepEnd()
        {
            Assert.AreEqual(6f, BossIntroRules.GetTotalDuration(MakeConfig()), 0.0001f);
            Assert.AreEqual(0f, BossIntroRules.GetTotalDuration(new FBossIntroConfig()));
            Assert.AreEqual(0f, BossIntroRules.GetTotalDuration(null));
        }

        [Test]
        public void Intro_RunsForTotalDuration_ThenFinishesOnce()
        {
            FBossIntroConfig Cfg = MakeConfig();
            BossIntroState S = new BossIntroState();

            Assert.IsTrue(BossIntroRules.TryBegin(S, Cfg, 10f));
            Assert.IsTrue(S.bRunning);
            Assert.IsFalse(BossIntroRules.Tick(S, Cfg, 15.9f, false), "아직 진행 중");
            Assert.IsTrue(BossIntroRules.Tick(S, Cfg, 16f, false), "전체 길이가 지나면 끝");
            Assert.IsFalse(S.bRunning);
            Assert.IsFalse(BossIntroRules.Tick(S, Cfg, 17f, false), "끝은 한 번만 알린다");
        }

        [Test]
        public void Intro_DoesNotBeginTwice_SoRetrySkipsIt()
        {
            FBossIntroConfig Cfg = MakeConfig();
            BossIntroState S = new BossIntroState();

            Assert.IsTrue(BossIntroRules.TryBegin(S, Cfg, 0f));
            Assert.IsFalse(BossIntroRules.TryBegin(S, Cfg, 1f), "진행 중에는 다시 시작하지 않는다 (두 플레이어가 차례로 들어와도 1회)");

            BossIntroRules.Cancel(S);
            Assert.IsFalse(S.bRunning);
            Assert.IsFalse(BossIntroRules.TryBegin(S, Cfg, 30f), "한 번 본 컷씬은 재도전 때 생략한다");
        }

        [Test]
        public void Intro_WithoutSteps_NeverBegins()
        {
            BossIntroState S = new BossIntroState();
            Assert.IsFalse(BossIntroRules.TryBegin(S, new FBossIntroConfig(), 0f));
            Assert.IsFalse(S.bPlayedOnce, "시작하지 못했으면 본 것으로 치지 않는다");
        }

        [Test]
        public void Skip_IsIgnoredBeforeAllowedTime_AndEndsIntroAfter()
        {
            FBossIntroConfig Cfg = MakeConfig();
            BossIntroState S = new BossIntroState();
            BossIntroRules.TryBegin(S, Cfg, 100f);

            Assert.IsFalse(BossIntroRules.CanSkip(S, Cfg, 100.4f));
            Assert.IsFalse(BossIntroRules.Tick(S, Cfg, 100.4f, true), "허용 시각 전의 요청은 무시");
            Assert.IsTrue(S.bRunning);
            Assert.IsTrue(BossIntroRules.CanSkip(S, Cfg, 100.5f));
            Assert.IsTrue(BossIntroRules.Tick(S, Cfg, 100.6f, true));
            Assert.IsFalse(S.bRunning);
        }

        [Test]
        public void StepStart_IsDetectedOnce_IncludingTimeZero()
        {
            FBossIntroConfig Cfg = MakeConfig();
            Assert.IsTrue(BossIntroRules.HasStepStarted(Cfg.Steps[0], -1f, 0f), "첫 틱에 0초 단계");
            Assert.IsFalse(BossIntroRules.HasStepStarted(Cfg.Steps[0], 0f, 0.016f), "다음 틱에는 다시 잡지 않는다");
            Assert.IsFalse(BossIntroRules.HasStepStarted(Cfg.Steps[1], 1.9f, 1.99f));
            Assert.IsTrue(BossIntroRules.HasStepStarted(Cfg.Steps[1], 1.99f, 2.01f));
            Assert.IsTrue(BossIntroRules.HasStepStarted(Cfg.Steps[2], 1.99f, 4.5f), "프레임이 길어 건너뛴 단계도 잡는다");
            Assert.IsFalse(BossIntroRules.HasStepStarted(null, 0f, 10f));
        }

        [Test]
        public void Validate_RejectsUnorderedOrEmptySteps()
        {
            Assert.IsTrue(BossIntroRules.Validate(MakeConfig(), out _));

            FBossIntroConfig Unordered = MakeConfig();
            Unordered.Steps[2].StartTime = 1f;
            Assert.IsFalse(BossIntroRules.Validate(Unordered, out string Error));
            Assert.IsNotNull(Error);

            FBossIntroConfig ZeroLength = MakeConfig();
            ZeroLength.Steps[0].Duration = 0f;
            Assert.IsFalse(BossIntroRules.Validate(ZeroLength, out _));
        }


        [Test]
        public void EngageCondition_UsesRadiusWhenSet_OtherwiseArena()
        {
            FBossRuleConfig Arena = new FBossRuleConfig { EngageRadius = 0f };
            Assert.IsTrue(BossRules.IsEngageConditionMet(Arena, true, 50f), "반경을 쓰지 않으면 구역 진입만 본다");
            Assert.IsFalse(BossRules.IsEngageConditionMet(Arena, false, 1f));

            FBossRuleConfig Radius = new FBossRuleConfig { EngageRadius = 7f };
            Assert.IsFalse(BossRules.IsEngageConditionMet(Radius, true, 7.1f), "구역 안이어도 반경 밖이면 아직 아니다 (자유롭게 접근하는 구간)");
            Assert.IsTrue(BossRules.IsEngageConditionMet(Radius, true, 7f));
            Assert.IsTrue(BossRules.IsEngageConditionMet(Radius, false, 3f), "반경을 쓰면 거리만 본다");
        }

        [Test]
        public void EngageAfterReset_WaitsUntilNobodyMeetsCondition()
        {
            bool bNeedsClear = false;
            Assert.IsTrue(BossRules.ResolveEngageAfterReset(ref bNeedsClear, 1, true), "평소에는 기존 판정 그대로");

            bNeedsClear = true;
            Assert.IsFalse(BossRules.ResolveEngageAfterReset(ref bNeedsClear, 2, true), "리셋 직후 부활 전 위치가 아직 구역 안이어도 시작하지 않는다");
            Assert.IsTrue(bNeedsClear);
            Assert.IsFalse(BossRules.ResolveEngageAfterReset(ref bNeedsClear, 0, false), "모두 조건 밖이 된 프레임에는 표시만 지운다");
            Assert.IsFalse(bNeedsClear);
            Assert.IsTrue(BossRules.ResolveEngageAfterReset(ref bNeedsClear, 1, true), "다시 들어오면 시작한다");
        }

        [Test]
        public void MiniBoss01_UsesProximityRadius()
        {
            Object Data = AssetDatabase.LoadMainAssetAtPath("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            Assert.IsNotNull(Data);
            SerializedProperty Radius = new SerializedObject(Data).FindProperty("Values.Boss.EngageRadius");
            Assert.IsNotNull(Radius, "Values.Boss.EngageRadius");
            Assert.That(Radius.floatValue, Is.InRange(6f, 8f), "개발자 지시: 보스 주변 6~8m에서 발동");
        }


        [Test]
        public void TransitionCue_IntroStartsThenFightStartsWhenIntroEnds()
        {
            Assert.AreEqual(EEnemyCue.IntroStart, EnemyCueRules.GetTransitionCue(EEnemyState.PreFight, EEnemyState.Intro));
            Assert.AreEqual(EEnemyCue.FightStart, EnemyCueRules.GetTransitionCue(EEnemyState.Intro, EEnemyState.Normal), "컷씬이 끝나는 순간이 전투 시작");
            Assert.AreEqual(EEnemyCue.FightStart, EnemyCueRules.GetTransitionCue(EEnemyState.PreFight, EEnemyState.Normal), "컷씬 없음·재도전은 기존대로");
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Intro, EEnemyState.PreFight), "컷씬 중 재도전");
        }

        [Test]
        public void Sustain_PreFightStaysOnDuringIntro_AndEngagedStaysOff()
        {
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PreFight, EEnemyState.Intro, false), "달빛·가면은 컷씬 동안 유지");
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Intro, EEnemyState.Intro, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Intro, EEnemyState.PreFight, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Intro, EEnemyState.Normal, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.Intro, false), "컷씬은 아직 전투 중이 아니다");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Enraged, EEnemyState.Intro, true));
        }

        [Test]
        public void Sustain_PreFightOnly_TurnsOffWhenIntroStarts()
        {
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PreFightOnly, EEnemyState.PreFight, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.PreFightOnly, EEnemyState.Intro, false), "컷씬 동안에는 꽃잎이 날리지 않는다");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.PreFightOnly, EEnemyState.Normal, false));
        }

        [Test]
        public void MiniBoss01Petals_StopDuringIntro_WithoutPopping()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>("Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset");
            Assert.IsNotNull(Feedback);
            int Found = 0;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain.Sustain == EEnemySustain.PreFightOnly)
                {
                    Found++;
                    Assert.IsNotNull(Sustain.Prefab);
                    Assert.IsNotNull(Sustain.Prefab.GetComponent<ParticleSustainStop>(), $"{Sustain.Prefab.name}: 꺼질 때 입자가 한꺼번에 사라진다 (ParticleSustainStop 없음)");
                }
            }

            Assert.AreEqual(1, Found, "컷씬에서 꺼지는 전투 전 연출은 꽃잎(먼지 포함) 하나다");
        }


        [Test]
        public void MiniBoss01IntroData_IsValid()
        {
            BossIntroData Data = AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroDataPath);
            Assert.IsNotNull(Data, IntroDataPath);
            Assert.IsTrue(BossIntroRules.Validate(Data.Config, out string Error), Error);
            Assert.Greater(Data.Config.Steps.Length, 0, "단계가 없으면 컷씬이 재생되지 않는다");
            Assert.Greater(BossIntroRules.GetTotalDuration(Data.Config), Data.Config.SkipAllowedAfter, "건너뛰기 허용 시각이 컷씬보다 길다");
        }

        [Test]
        public void MiniBoss01Prefab_HasIntroPlayer_WithData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.IsNotNull(Prefab, BossPrefabPath);
            Assert.IsTrue(Prefab.TryGetComponent(out BossIntroPlayer Player), "미니보스 1 프리팹에 BossIntroPlayer가 없다");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroDataPath).Config, Player.Config);
        }

        [Test]
        public void SharedEnemyPrefabs_HaveNoIntroPlayer()
        {
            foreach (string Path in new[] { "Assets/Prefabs/PF_Enemy.prefab", "Assets/Prefabs/PF_Enemy_Mob01.prefab" })
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Prefab, Path);
                Assert.IsNull(Prefab.GetComponent<BossIntroPlayer>(), $"{Path}: 공용·금군 프리팹에는 컷씬 재생기를 두지 않는다");
            }
        }
    }
}
