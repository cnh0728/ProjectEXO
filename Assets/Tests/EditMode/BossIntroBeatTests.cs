using System.Diagnostics;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-18 추가] DEC-074: 진입 컷씬 묶음 3 (가면 벗기·관절 뒤틀림·구간별 조명) — 박자 규칙과 데이터 ↔ 컨트롤러·클립·프리팹·카메라 컷 연결 검증.
    /// 실제 화면(자세·꺾임 모습·조명 변화)은 Play 체크리스트 (Enemy_MiniBoss01.md §5.17).
    /// </summary>
    public sealed class BossIntroBeatTests
    {
        private const string IntroDataPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss01.asset";
        private const string CameraDataPath = "Assets/Data/Combat/DA_BossIntroCamera_MiniBoss01.asset";
        private const string FeedbackDataPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string BossControllerPath = "Assets/Animation/Enemy/AC_Enemy_MiniBoss01.controller";
        private const string SharedControllerPath = "Assets/Animation/Enemy/AC_Enemy.controller";
        private const string TwistClipPath = "Assets/Art/Animation/MiniBoss_01/A_MiniBoss01_IntroTwist.anim";
        private const string OriginalIdleFbxPath = "Assets/KillerDollAnimations/Art/Animations/KillerDoll_Idle01.FBX";
        private const string MoonlightPrefabPath = "Assets/VFX/Enemy/PF_FX_Temp_Moonlight.prefab";
        private const int TwistPose = 2;

        // ---- 규칙 ----

        [Test]
        public void ResolveTime_StepStartPlusDelay_InvalidStepIsNegative()
        {
            FBossIntroConfig Cfg = new FBossIntroConfig { Steps = new[] { new FBossIntroStep { StartTime = 0f, Duration = 2f }, new FBossIntroStep { StartTime = 2f, Duration = 3f } } };
            Assert.AreEqual(3.5f, BossIntroBeatRules.ResolveTime(Cfg, 1, 1.5f), 0.0001f);
            Assert.AreEqual(2f, BossIntroBeatRules.ResolveTime(Cfg, 1, -1f), 0.0001f, "음수 지연은 0");
            Assert.Less(BossIntroBeatRules.ResolveTime(Cfg, 2, 0f), 0f);
            Assert.Less(BossIntroBeatRules.ResolveTime(null, 0, 0f), 0f);
            Assert.IsTrue(BossIntroBeatRules.HasCrossed(1f, -1f, 1f));
            Assert.IsFalse(BossIntroBeatRules.HasCrossed(1f, 1f, 2f), "같은 박자를 두 번 내지 않는다");
            Assert.IsFalse(BossIntroBeatRules.HasCrossed(-1f, -2f, 5f), "잘못된 박자(-1)는 내지 않는다");
        }

        [Test]
        public void EvaluateLight_ChainsKeys_WithoutJumps()
        {
            FBossIntroLightKey[] Keys =
            {
                new FBossIntroLightKey { Time = 2f, MoonScale = 0.7f, CoolBlend = 1f, BlendSeconds = 2f },
                new FBossIntroLightKey { Time = 3f, MoonScale = 0.5f, CoolBlend = 1f, BlendSeconds = 0f },
                new FBossIntroLightKey { Time = 10f, MoonScale = 1f, CoolBlend = 0f, BlendSeconds = 1f }
            };

            BossIntroBeatRules.EvaluateLight(Keys, 3, 1f, out float S, out float C);
            Assert.AreEqual(1f, S, 0.0001f, "첫 키 전에는 원래 밝기");
            Assert.AreEqual(0f, C, 0.0001f);

            BossIntroBeatRules.EvaluateLight(Keys, 3, 2.999f, out float SBefore, out _);
            Assert.Greater(SBefore, 0.7f, "첫 키 전환(2초)이 아직 진행 중");
            Assert.Less(SBefore, 1f);

            BossIntroBeatRules.EvaluateLight(Keys, 3, 3f, out S, out _);
            Assert.AreEqual(0.5f, S, 0.0001f, "즉시 키");

            BossIntroBeatRules.EvaluateLight(Keys, 3, 10f, out S, out C);
            Assert.AreEqual(0.5f, S, 0.0001f, "복귀 키 시작 순간은 앞 값 그대로 (튀지 않음)");
            BossIntroBeatRules.EvaluateLight(Keys, 3, 11f, out S, out C);
            Assert.AreEqual(1f, S, 0.0001f);
            Assert.AreEqual(0f, C, 0.0001f);
        }

        [Test]
        public void FlickerFactor_DipsPulsesTimes_ThenReturnsToOne()
        {
            Assert.AreEqual(1f, BossIntroBeatRules.FlickerFactor(-0.1f, 0.25f, 0.85f, 2));
            Assert.AreEqual(1f, BossIntroBeatRules.FlickerFactor(0f, 0.25f, 0.85f, 2), 0.0001f);
            Assert.AreEqual(0.15f, BossIntroBeatRules.FlickerFactor(0.0625f, 0.25f, 0.85f, 2), 0.0001f, "첫 번째 가장 어두운 순간");
            Assert.AreEqual(1f, BossIntroBeatRules.FlickerFactor(0.125f, 0.25f, 0.85f, 2), 0.0001f, "두 번 사이에 밝아짐");
            Assert.AreEqual(0.15f, BossIntroBeatRules.FlickerFactor(0.1875f, 0.25f, 0.85f, 2), 0.0001f, "두 번째");
            Assert.AreEqual(1f, BossIntroBeatRules.FlickerFactor(0.3f, 0.25f, 0.85f, 2));
        }

        [Test]
        public void SnapWeight_SnapsOvershootsThenHoldsAtOne()
        {
            Assert.AreEqual(0f, BossIntroBeatRules.SnapWeight(-0.01f, 0.12f, 0.15f));
            Assert.AreEqual(1.15f, BossIntroBeatRules.SnapWeight(0.12f, 0.12f, 0.15f), 0.0001f, "꼭대기 = 1 + 넘침");
            Assert.Greater(BossIntroBeatRules.SnapWeight(0.03f, 0.12f, 0.15f), 0.4f, "빠르게 출발");
            Assert.AreEqual(1f, BossIntroBeatRules.SnapWeight(0.24f, 0.12f, 0.15f), 0.0001f);
            Assert.AreEqual(1f, BossIntroBeatRules.SnapWeight(5f, 0.12f, 0.15f), 0.0001f, "꺾인 채 유지");
            Assert.AreEqual(1f, BossIntroBeatRules.SnapWeight(0f, 0f, 0.15f), "시간 0이면 즉시");
        }

        [Test]
        public void ReleaseWeight_HoldsUntilReleaseThenFades()
        {
            Assert.AreEqual(1f, BossIntroBeatRules.ReleaseWeight(10f, 11f, 0.5f));
            Assert.AreEqual(0.5f, BossIntroBeatRules.ReleaseWeight(11.25f, 11f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, BossIntroBeatRules.ReleaseWeight(11.5f, 11f, 0.5f), 0.0001f);
            Assert.AreEqual(1f, BossIntroBeatRules.ReleaseWeight(100f, -1f, 0.5f), "풀지 않음(-1)");
        }

        [Test]
        public void EndedSustains_ClearOnlyWhenBackToPreFight()
        {
            Assert.IsTrue(EnemyCueRules.ClearsEndedSustains(EEnemyState.PreFight), "재도전·컷씬 중 리셋 — 가면을 다시 쓴다");
            Assert.IsFalse(EnemyCueRules.ClearsEndedSustains(EEnemyState.Intro));
            Assert.IsFalse(EnemyCueRules.ClearsEndedSustains(EEnemyState.Normal), "컷씬이 끝나 전투로 넘어갈 때 벗은 가면이 다시 씌워지면 안 된다");
        }

        // ---- 데이터 ----

        private static BossIntroData LoadIntro()
        {
            BossIntroData Data = AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroDataPath);
            Assert.IsNotNull(Data, IntroDataPath);
            return Data;
        }

        [Test]
        public void MiniBoss01Beats_AreValid_AndSnapJointsFollowInstructedOrder()
        {
            BossIntroData Data = LoadIntro();
            Assert.IsTrue(Data.ValidateBeats(out string Error), Error);

            // [2026-11-18 변경] 개발자 결정 "작은 꺾임은 필요 없다, 크게 꺾는 게 좋음": 목 → 어깨 → 척추 3개 (이전: DEC-072 지시 순서 목 → 어깨 → 팔꿈치 → 손목 → 척추)
            // [2026-11-18 변경] 세 번째는 허리(Spine) — 기획 "고개 → 어깨 → 허리", 정면을 본 채 옆으로 꺾음 (개발자 레퍼런스)
            // [2026-11-18 변경] 두 번째는 왼 팔꿈치 (개발자 "반대쪽 팔" → "어깨보다는 팔꿈치 쪽이 꺾였으면")
            HumanBodyBones[] Expected = { HumanBodyBones.Neck, HumanBodyBones.LeftLowerArm, HumanBodyBones.Spine };
            int Found = 0;
            for (int I = 0; I < Data.Beats.Length; I++)
            {
                FBossIntroBeat Beat = Data.Beats[I];
                if (!Beat.bSnap) continue;
                // [2026-11-18 추가] 보정 꺾임(소리 없음 — 예: 허리가 돌아가도 얼굴은 이쪽에 남기는 머리 반대 회전)은 주 꺾임과 같은 순간이어야 한다
                if (Beat.Cue != EEnemyCue.IntroJointSnap)
                {
                    float T = Data.GetBeatTime(I);
                    bool bPaired = false;
                    for (int J = 0; J < Data.Beats.Length; J++)
                        if (J != I && Data.Beats[J].bSnap && Data.Beats[J].Cue == EEnemyCue.IntroJointSnap && Mathf.Abs(Data.GetBeatTime(J) - T) < 0.001f) bPaired = true;
                    Assert.IsTrue(bPaired, $"박자 {I}: 보정 꺾임이 주 꺾임과 같은 순간이 아니다");
                    continue;
                }

                Assert.Less(Found, Expected.Length, "꺾임 박자가 지시보다 많다");
                Assert.AreEqual(Expected[Found], Beat.SnapBone, $"박자 {I}: 꺾임 순서");
                Assert.AreEqual(EEnemyCue.IntroJointSnap, Beat.Cue, $"박자 {I}: 꺾이는 순간 뼈 소리 자리가 있어야 한다");
                Assert.IsTrue(Beat.bFlicker, $"박자 {I}: 꺾이는 순간 키라이트가 깜빡인다");
                Assert.IsTrue(Beat.bLightKey, $"박자 {I}: 꺾일 때마다 한 단계씩 어두워진다");
                // [2026-11-18 변경] 같은 순간의 보정 꺾임(예: 허리 = 척추 + 가슴)까지 합한 각도로 본다
                float Total = 0f;
                for (int J = 0; J < Data.Beats.Length; J++)
                    if (Data.Beats[J].bSnap && Mathf.Abs(Data.GetBeatTime(J) - Data.GetBeatTime(I)) < 0.001f) Total += Data.Beats[J].SnapEuler.magnitude;
                Assert.GreaterOrEqual(Total, 40f, $"박자 {I}: 멀리서도 읽히게 크게 꺾는다 (개발자 결정)");
                Found++;
            }

            Assert.AreEqual(Expected.Length, Found, "꺾임 박자 수");
            Assert.GreaterOrEqual(Data.GetSnapReleaseTime(), 0f, "꺾임이 풀리는 시각이 있어야 전투 전에 자세가 돌아온다");
        }

        [Test]
        public void MiniBoss01Unmask_HappensOnce_AndMaskDropsOnlyFromMaskLine()
        {
            BossIntroData Intro = LoadIntro();
            int UnmaskBeats = 0;
            foreach (FBossIntroBeat Beat in Intro.Beats) if (Beat.Cue == EEnemyCue.IntroUnmask) UnmaskBeats++;
            Assert.AreEqual(1, UnmaskBeats, "가면 벗기 박자는 하나");

            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackDataPath);
            Assert.IsNotNull(Feedback, FeedbackDataPath);
            FEnemySustainCue MaskLine = null;
            foreach (FEnemySustainCue Line in Feedback.Sustains) if (Line.EndOnCue == EEnemyCue.IntroUnmask) { Assert.IsNull(MaskLine, "가면 벗기로 끝나는 줄은 하나"); MaskLine = Line; }
            Assert.IsNotNull(MaskLine, "가면 유지 줄이 가면 벗기 큐로 끝나야 한다");
            Assert.AreEqual(EEnemySustain.PreFight, MaskLine.Sustain, "가면은 컷씬 시작까지 유지된다");
            Assert.IsNotNull(MaskLine.EndEntry.VfxPrefab, "벗겨질 때 떨어지는 가면이 있어야 한다");

            // 떨어지는 가면은 유지 줄의 끝 연출에서만 — 전투 시작 줄에도 있으면 이미 벗은 뒤 한 번 더 떨어진다
            foreach (FEnemyOneShotCue OneShot in Feedback.OneShots)
            {
                Assert.AreNotSame(MaskLine.EndEntry.VfxPrefab, OneShot.Entry.VfxPrefab, $"한 번 터지는 연출({OneShot.Cue})에 떨어지는 가면이 남아 있다");
            }
        }

        [Test]
        public void MiniBoss01JointCameraShots_StartJustBeforeEachSnap()
        {
            BossIntroData Intro = LoadIntro();
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            Assert.IsNotNull(Camera, CameraDataPath);

            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                if (!Intro.Beats[I].bSnap) continue;
                float SnapTime = Intro.GetBeatTime(I);
                bool bCovered = false;
                float[] Starts = new float[Camera.Config.Shots.Length];
                for (int S = 0; S < Starts.Length; S++)
                {
                    FBossIntroShot Shot = Camera.Config.Shots[S];
                    Starts[S] = BossIntroShotRules.GetShotStartTime(Intro.Config, Shot.Timing);
                    if (Starts[S] >= SnapTime - 0.6f && Starts[S] <= SnapTime) bCovered = true;
                }

                // [2026-11-18 변경] DEC-074 숄더뷰: 그 순간 숄더 컷(보스 전신이 보임)이 걸려 있어도 보인다
                int Active = BossIntroShotRules.FindActiveShot(Starts, Starts.Length, SnapTime);
                if (Active >= 0 && Camera.Config.Shots[Active].bPlayerShoulder) bCovered = true;

                Assert.IsTrue(bCovered, $"박자 {I}({SnapTime:0.00}초): 꺾이는 순간 숄더 컷이 걸려 있지 않고, 0.6초 안쪽 앞에서 시작하는 부위 컷도 없다 — 단계·지연을 바꾸면 카메라 컷도 함께 맞춘다");
            }
        }

        [Test]
        public void MiniBoss01Controller_HasIntroPoses_AndTwistLengthMatchesBeats()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
            Assert.IsNotNull(Controller, BossControllerPath);
            bool bHasParam = false;
            foreach (AnimatorControllerParameter P in Controller.parameters)
                if (P.name == BossIntroBodyDirector.PoseParameter && P.type == AnimatorControllerParameterType.Int) bHasParam = true;
            Assert.IsTrue(bHasParam, $"Int 파라미터 {BossIntroBodyDirector.PoseParameter}가 없다");

            BossIntroData Intro = LoadIntro();
            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                int Pose = Intro.Beats[I].AnimatorPose;
                if (Pose <= 0) continue;
                AnimatorState State = FindPoseState(Machine, Pose);
                Assert.IsNotNull(State, $"박자 {I}: 자세 {Pose}로 가는 Any State 전이가 없다");
                Assert.IsNotNull(State.motion, $"자세 {Pose} 상태({State.name})에 클립이 없다");
                Assert.IsTrue(HasReturnToIdle(State), $"자세 {Pose} 상태({State.name})에서 자세 0일 때 대기로 돌아가는 전이가 없다");

                if (Pose != TwistPose) continue;
                // 뒤틀림 클립 길이 ÷ 재생 속도(0.4배속 6초)가 다음 자세 박자 전에 끝나야 한다 — 반복하지 않는 클립이라 끝나면 마지막 자세로 멈춰 있다
                // [2026-11-18 변경] 스캔 컷(3초) 동안 마지막 자세로 멈춰 있게 꺾임 단계를 늘렸다 — "같다"에서 "넘지 않는다"로
                float Next = -1f;
                for (int J = I + 1; J < Intro.Beats.Length && Next < 0f; J++) if (Intro.Beats[J].AnimatorPose >= 0) Next = Intro.GetBeatTime(J);
                Assert.Greater(Next, 0f, "뒤틀림 뒤에 자세를 되돌리는 박자가 없다");
                AnimationClip Clip = (AnimationClip)State.motion;
                Assert.LessOrEqual(Clip.length / State.speed, Next - Intro.GetBeatTime(I) + 0.05f, $"{Clip.name} {Clip.length:0.00}초 ÷ {State.speed}배속이 뒤틀림 구간보다 길다 — 자세가 바뀔 때 클립이 잘린다");
                float LastSnap = 0f;
                for (int J = 0; J < Intro.Beats.Length; J++) if (Intro.Beats[J].bSnap) LastSnap = Mathf.Max(LastSnap, Intro.GetBeatTime(J));
                Assert.LessOrEqual(LastSnap, Intro.GetBeatTime(I) + Clip.length / State.speed, "꺾임은 클립이 재생되는 동안 일어난다 (클립 경련에 맞춤)");
            }
        }

        private static AnimatorState FindPoseState(AnimatorStateMachine Machine, int Pose)
        {
            foreach (AnimatorStateTransition T in Machine.anyStateTransitions)
                foreach (AnimatorCondition C in T.conditions)
                    if (C.parameter == BossIntroBodyDirector.PoseParameter && C.mode == AnimatorConditionMode.Equals && Mathf.RoundToInt(C.threshold) == Pose)
                        return T.destinationState;
            return null;
        }

        private static bool HasReturnToIdle(AnimatorState State)
        {
            foreach (AnimatorStateTransition T in State.transitions)
                foreach (AnimatorCondition C in T.conditions)
                    if (C.parameter == BossIntroBodyDirector.PoseParameter && T.destinationState != null) return true;
            return false;
        }

        [Test]
        public void IntroTwistClip_IsProjectCopy_NotLooping_OriginalUntouched()
        {
            AnimationClip Twist = AssetDatabase.LoadAssetAtPath<AnimationClip>(TwistClipPath);
            Assert.IsNotNull(Twist, TwistClipPath);
            Assert.IsTrue(Twist.humanMotion, "Humanoid 클립이어야 보스 모델에 붙는다");
            Assert.IsFalse(AnimationUtility.GetAnimationClipSettings(Twist).loopTime, "뒤틀림은 한 번만 재생한다");

            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
            AnimatorState State = FindPoseState(Controller.layers[0].stateMachine, TwistPose);
            Assert.AreSame(Twist, State.motion, "뒤틀림 상태는 원본 FBX가 아니라 복제한 프로젝트 클립을 쓴다");

            // 원본 에셋(외부 팩)은 수정하지 않는다 — 반복 켜짐·이벤트 없음 그대로
            AnimationClip Original = null;
            foreach (Object O in AssetDatabase.LoadAllAssetsAtPath(OriginalIdleFbxPath))
                if (O is AnimationClip C && !C.name.StartsWith("__preview")) Original = C;
            Assert.IsNotNull(Original, OriginalIdleFbxPath);
            Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(Original).loopTime);
            Assert.AreEqual(0, AnimationUtility.GetAnimationEvents(Original).Length);
        }

        [Test]
        public void SharedEnemyController_HasNoIntroPoseParameter()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(SharedControllerPath);
            Assert.IsNotNull(Controller, SharedControllerPath);
            foreach (AnimatorControllerParameter P in Controller.parameters)
                Assert.AreNotEqual(BossIntroBodyDirector.PoseParameter, P.name, "금군·훈련 보스 공용 컨트롤러는 바꾸지 않는다");
        }

        [Test]
        public void MiniBoss01Prefab_HasBodyAndLightDirectors_Wired()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.IsNotNull(Prefab, BossPrefabPath);
            BossIntroPlayer Player = Prefab.GetComponent<BossIntroPlayer>();
            Assert.IsNotNull(Player);

            BossIntroBodyDirector Body = Prefab.GetComponent<BossIntroBodyDirector>();
            Assert.IsNotNull(Body, "BossIntroBodyDirector가 없다");
            Assert.AreSame(Player, new SerializedObject(Body).FindProperty("Intro").objectReferenceValue);
            Animator BodyAnimator = (Animator)new SerializedObject(Body).FindProperty("BodyAnimator").objectReferenceValue;
            Assert.IsNotNull(BodyAnimator, "자세를 넣을 Animator가 비어 있다");
            Assert.IsTrue(BodyAnimator.avatar != null && BodyAnimator.avatar.isHuman, "부위를 Humanoid로 찾는다");

            BossIntroLightDirector Light = Prefab.GetComponent<BossIntroLightDirector>();
            Assert.IsNotNull(Light, "BossIntroLightDirector가 없다");
            Assert.AreSame(Player, new SerializedObject(Light).FindProperty("Intro").objectReferenceValue);
        }

        [Test]
        public void MoonlightPrefab_KeyLightFlickers_AndFillFollowsLevel()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MoonlightPrefabPath);
            Assert.IsNotNull(Prefab, MoonlightPrefabPath);
            int Flickering = 0, Following = 0;
            foreach (Light L in Prefab.GetComponentsInChildren<Light>(true))
            {
                BossIntroLightResponder R = L.GetComponent<BossIntroLightResponder>();
                if (R == null) continue;
                Following++;
                if (R.bFollowsFlicker)
                {
                    Flickering++;
                    Assert.IsNotNull(L.GetComponent<LightIntensityDrift>(), "키라이트(달빛)는 밝기 흔들림 위에 곱해야 한다");
                }
            }

            Assert.AreEqual(1, Flickering, "깜빡이는 것은 키라이트(달빛) 하나");
            Assert.GreaterOrEqual(Following, 2, "달빛 + 보조 스포트가 구간별 조명을 따른다");
        }

        // ---- 기획 맞춤 (DEC-075) ----

        [Test]
        public void Retry_StartsFromRetryStep_SkipCountsFromActualStart()
        {
            FBossIntroConfig Cfg = new FBossIntroConfig
            {
                SkipAllowedAfter = 0.5f,
                RetryStartStep = 1,
                Steps = new[] { new FBossIntroStep { StartTime = 0f, Duration = 2f }, new FBossIntroStep { StartTime = 2f, Duration = 6f } }
            };
            BossIntroState S = new BossIntroState();
            Assert.IsTrue(BossIntroRules.TryBegin(S, Cfg, 100f));
            Assert.AreEqual(0f, S.StartOffset);
            BossIntroRules.Cancel(S);

            Assert.IsTrue(BossIntroRules.TryBegin(S, Cfg, 200f), "재도전도 재시작 단계부터 다시 재생한다 (기획)");
            Assert.AreEqual(2f, S.StartOffset, 0.0001f);
            Assert.AreEqual(198f, S.StartTime, 0.0001f, "경과 시간이 재시작 단계의 시작 시각(2초)부터 흐른다");
            Assert.IsFalse(BossIntroRules.CanSkip(S, Cfg, 200.2f), "시작하고 0.5초 전에는 건너뛸 수 없다 (중간부터 시작해도)");
            Assert.IsTrue(BossIntroRules.CanSkip(S, Cfg, 200.6f));
            Assert.IsFalse(BossIntroRules.Tick(S, Cfg, 205.9f, false));
            Assert.IsTrue(BossIntroRules.Tick(S, Cfg, 206.0f, false), "재도전 길이 = 전체 8초 - 시작 2초");

            Cfg.RetryStartStep = -1;
            BossIntroState S2 = new BossIntroState { bPlayedOnce = true };
            Assert.IsFalse(BossIntroRules.TryBegin(S2, Cfg, 0f), "-1이면 재도전은 바로 전투 (DEC-071 방식)");
        }

        [Test]
        public void EvaluateLight_RevealBlendFollowsKeys()
        {
            FBossIntroLightKey[] Keys =
            {
                new FBossIntroLightKey { Time = 2f, MoonScale = 0.7f, CoolBlend = 1f, BlendSeconds = 0f },
                new FBossIntroLightKey { Time = 8f, MoonScale = 1.2f, CoolBlend = 0f, RevealBlend = 1f, BlendSeconds = 0f }
            };
            BossIntroBeatRules.EvaluateLight(Keys, 2, 5f, out _, out float Cool, out float Reveal);
            Assert.AreEqual(1f, Cool, 0.0001f);
            Assert.AreEqual(0f, Reveal, 0.0001f);
            BossIntroBeatRules.EvaluateLight(Keys, 2, 8f, out float Scale, out Cool, out Reveal);
            Assert.AreEqual(1.2f, Scale, 0.0001f);
            Assert.AreEqual(1f, Reveal, 0.0001f, "얼굴 공개 순간 붉은 달빛");
        }

        [Test]
        public void MiniBoss01Intro_FollowsPlanOrder_TwistThenRevealWithRedLight_RetryFromTwist()
        {
            BossIntroData Intro = LoadIntro();
            float LastSnap = -1f, FirstSnap = float.MaxValue, Reveal = -1f;
            FBossIntroBeat RevealBeat = null;
            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                float T = Intro.GetBeatTime(I);
                if (Intro.Beats[I].bSnap) { LastSnap = Mathf.Max(LastSnap, T); FirstSnap = Mathf.Min(FirstSnap, T); }
                if (Intro.Beats[I].Cue == EEnemyCue.IntroUnmask) { Reveal = T; RevealBeat = Intro.Beats[I]; }
            }

            Assert.IsNotNull(RevealBeat);
            Assert.Greater(Reveal, LastSnap, "기획 반전 연출: 꺾임 → (직후) 가면이 떨어지며 얼굴 공개");
            Assert.IsTrue(RevealBeat.bLightKey && RevealBeat.RevealBlend >= 0.99f, "얼굴 공개 순간 달빛이 붉은 조명으로 (기획)");
            Assert.Greater(Intro.Presentation.RevealHoldSeconds, 0f, "붉은 달빛이 전투로 이어진다");

            float RetryOffset = BossIntroRules.GetRetryOffset(Intro.Config);
            Assert.GreaterOrEqual(RetryOffset, 0f, "재도전은 꺾임부터 다시 재생 (기획)");
            Assert.LessOrEqual(RetryOffset, FirstSnap, "재시작 지점이 첫 꺾임보다 늦으면 꺾임이 빠진다");
            Assert.Less(RetryOffset, Reveal);
        }

        // ---- 스캔 컷·크기 (2026-11-18 추가) ----

        [Test]
        public void ScanAnchor_RisesFromStartToEnd_SlowInSlowOut()
        {
            Vector3 Foot = new Vector3(0f, 0f, 0f), Head = new Vector3(0f, 2f, 0f);
            Assert.AreEqual(0f, BossIntroCameraDirector.ComputeScanAnchor(Foot, Head, 0f).y, 0.0001f);
            Assert.AreEqual(1f, BossIntroCameraDirector.ComputeScanAnchor(Foot, Head, 0.5f).y, 0.0001f);
            Assert.AreEqual(2f, BossIntroCameraDirector.ComputeScanAnchor(Foot, Head, 1f).y, 0.0001f);
            Assert.Less(BossIntroCameraDirector.ComputeScanAnchor(Foot, Head, 0.1f).y, 0.2f, "느리게 출발");
        }

        [Test]
        public void MiniBoss01ScanShot_EndsOnHeadExactlyWhenMaskFalls()
        {
            BossIntroData Intro = LoadIntro();
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            float Unmask = -1f;
            for (int I = 0; I < Intro.Beats.Length; I++) if (Intro.Beats[I].Cue == EEnemyCue.IntroUnmask) Unmask = Intro.GetBeatTime(I);

            int Scan = -1;
            for (int S = 0; S < Camera.Config.Shots.Length; S++) if (Camera.Config.Shots[S].bScan) Scan = S;
            Assert.GreaterOrEqual(Scan, 0, "발끝 → 머리 스캔 컷이 없다 (개발자 지시)");
            FBossIntroShot Shot = Camera.Config.Shots[Scan];
            Assert.AreEqual(HumanBodyBones.Head, Shot.Bone, "스캔은 머리에서 끝난다");
            Assert.IsTrue(Shot.ScanFromBone == HumanBodyBones.LeftFoot || Shot.ScanFromBone == HumanBodyBones.RightFoot || Shot.ScanFromBone == HumanBodyBones.LeftToes || Shot.ScanFromBone == HumanBodyBones.RightToes, "스캔은 발끝에서 시작한다");
            Assert.Less(Scan + 1, Camera.Config.Shots.Length);
            float ScanEnd = BossIntroShotRules.GetShotStartTime(Intro.Config, Camera.Config.Shots[Scan + 1].Timing);
            Assert.AreEqual(Unmask, ScanEnd, 0.05f, "스캔이 머리에 닿는 순간 가면이 떨어진다 — 단계·지연을 바꾸면 함께 맞춘다");
            Assert.Less(BossIntroShotRules.GetShotStartTime(Intro.Config, Shot.Timing), Unmask);
        }

        [Test]
        public void MiniBoss01Scan_HoldsTheLastSnappedPose()
        {
            // [2026-11-18 추가] 개발자 지적 "스캔할 때 마지막 꺾인 그 자세가 맞아?" — 클립이 계속 움직여 스캔 중 머리가 42cm 움직였다.
            // 마지막 꺾임이 자리 잡은 뒤, 스캔이 시작되기 전에 자세를 멈추고, 그 다음 자세 박자는 얼굴 공개(가면 낙하)여야 한다
            BossIntroData Intro = LoadIntro();
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            float LastSnap = -1f, Freeze = -1f, Unmask = -1f, NextPoseAfterFreeze = -1f, ScanStart = -1f;
            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                FBossIntroBeat B = Intro.Beats[I];
                float T = Intro.GetBeatTime(I);
                if (B.bSnap) LastSnap = Mathf.Max(LastSnap, T);
                if (B.bFreezePose) Freeze = T;
                if (B.Cue == EEnemyCue.IntroUnmask) Unmask = T;
                if (Freeze >= 0f && T > Freeze && B.AnimatorPose >= 0 && NextPoseAfterFreeze < 0f) NextPoseAfterFreeze = T;
            }

            foreach (FBossIntroShot Shot in Camera.Config.Shots) if (Shot.bScan) ScanStart = BossIntroShotRules.GetShotStartTime(Intro.Config, Shot.Timing);
            Assert.GreaterOrEqual(Freeze, 0f, "자세 멈춤 박자가 없다");
            Assert.GreaterOrEqual(Freeze, LastSnap + Intro.Presentation.SnapSeconds * 2f - 0.001f, "마지막 꺾임이 자리 잡기 전에 멈춘다");
            Assert.LessOrEqual(Freeze, ScanStart, "스캔이 시작되기 전에 멈춰야 꺾인 자세 그대로 훑는다");
            Assert.AreEqual(Unmask, NextPoseAfterFreeze, 0.001f, "멈춘 자세는 얼굴 공개 때 풀린다");
        }

        [Test]
        public void MiniBoss01RevealIdle_StartsExactlyWhenHeadFinishesRising()
        {
            // [2026-11-19 추가] 개발자 "체크인한 상태에서 고개 올려 카메라 응시하고 고개 올라올 때 딱 그때부터 새 애니(KillerDoll_Idle02)"
            // — 고개를 다 든 순간(고개 들기 시작 + LookAtCameraSeconds)에만 IntroPose 3이 오고, 그 전 흐름(cs:58)은 그대로여야 한다
            BossIntroData Intro = LoadIntro();
            float LookStart = -1f, IdleTime = -1f, Unmask = -1f;
            int IdleCount = 0;
            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                FBossIntroBeat B = Intro.Beats[I];
                if (B.bLookAtCamera) LookStart = Intro.GetBeatTime(I);
                if (B.Cue == EEnemyCue.IntroUnmask) Unmask = Intro.GetBeatTime(I);
                if (B.AnimatorPose == 3) { IdleTime = Intro.GetBeatTime(I); IdleCount++; }
            }

            Assert.AreEqual(1, IdleCount, "Idle02 박자는 하나");
            Assert.GreaterOrEqual(LookStart, Unmask, "고개 들기는 얼굴 공개 뒤");
            Assert.AreEqual(LookStart + Intro.Presentation.LookAtCameraSeconds, IdleTime, 0.001f, "Idle02는 고개를 다 든 순간에 시작한다");
            Assert.Less(IdleTime, Intro.GetSnapReleaseTime(), "Idle02는 꺾임이 풀리기 전(응시 중)에 시작한다");

            var Controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(BossControllerPath);
            bool bFound = false;
            foreach (var Transition in Controller.layers[0].stateMachine.anyStateTransitions)
            {
                if (Transition.destinationState == null || Transition.destinationState.motion == null) continue;
                foreach (var Condition in Transition.conditions)
                {
                    if (Condition.parameter == "IntroPose" && Condition.mode == UnityEditor.Animations.AnimatorConditionMode.Equals
                        && Mathf.Approximately(Condition.threshold, 3f) && Transition.destinationState.motion.name == "KillerDoll_Idle02") bFound = true;
                }
            }
            Assert.IsTrue(bFound, "IntroPose 3 → KillerDoll_Idle02 상태 전이가 없다");
        }

        [Test]
        public void LookAtCamera_FullWeight_EyesFaceTheCamera_FromBowedHead()
        {
            // [2026-11-18 추가] 개발자 "가면을 튕기면서 숙여진 고개를 스르륵 들어 카메라를 딱 보게" — 꺾인 자세(숙여진 고개)에서 가중치 1이면 눈이 카메라를 향한다
            BossIntroData Intro = LoadIntro();
            GameObject Instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath), new Vector3(0f, -500f, 0f), Quaternion.identity);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                foreach (MonoBehaviour M in Instance.GetComponentsInChildren<MonoBehaviour>(true)) M.enabled = false;
                Animator Body = Instance.GetComponentInChildren<Animator>(true);
                Transform Head = Body.GetBoneTransform(HumanBodyBones.Head), Neck = Body.GetBoneTransform(HumanBodyBones.Neck);
                // 기본 자세에서 머리 뼈 기준 얼굴·위 축 (BossIntroBodyDirector.CaptureFaceAxes와 같은 방법)
                Vector3 FaceLocal = Quaternion.Inverse(Head.rotation) * Instance.transform.forward;
                Vector3 UpLocal = Quaternion.Inverse(Head.rotation) * Instance.transform.up;

                AnimationClip Idle = (AnimationClip)((BlendTree)((AnimatorController)Body.runtimeAnimatorController).layers[0].stateMachine.defaultState.motion).children[0].motion;
                Idle.SampleAnimation(Body.gameObject, 0f);
                foreach (FBossIntroBeat B in Intro.Beats)
                {
                    if (!B.bSnap) continue;
                    Transform Bone = Body.GetBoneTransform(B.SnapBone);
                    Bone.rotation = Quaternion.Euler(B.SnapEuler) * Bone.rotation;
                }

                Vector3 Camera = Head.position + new Vector3(0.1f, 0.05f, 1.2f); // 얼굴 컷 카메라 자리 근처
                float Before = Vector3.Angle(Head.rotation * FaceLocal, Camera - Head.position);
                BossIntroBodyDirector.ApplyLookAt(Neck, Head, FaceLocal, UpLocal, Camera, 1f, Intro.Presentation.LookAtNeckShare);
                float After = Vector3.Angle(Head.rotation * FaceLocal, Camera - Head.position);
                Assert.Greater(Before, 20f, "시험 자세가 이미 카메라를 보고 있다 — 시험이 의미 없음");
                Assert.Less(After, 2f, $"고개를 다 들었을 때 얼굴이 카메라에서 {After:0.0}° 벗어나 있다");
                float Tilt = Vector3.Angle(Head.rotation * UpLocal, Vector3.up);
                Assert.Less(Tilt, 25f, "고개가 바로 서지 않았다 (옆으로 기운 채)");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void MiniBoss01LookAtCamera_AfterUnmask_FinishesOnFaceShotBeforeRelease()
        {
            BossIntroData Intro = LoadIntro();
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            float Unmask = -1f, Look = -1f;
            for (int I = 0; I < Intro.Beats.Length; I++)
            {
                if (Intro.Beats[I].Cue == EEnemyCue.IntroUnmask) Unmask = Intro.GetBeatTime(I);
                if (Intro.Beats[I].bLookAtCamera) Look = Intro.GetBeatTime(I);
            }

            Assert.GreaterOrEqual(Look, Unmask, "고개는 가면이 튕겨 나간 뒤에 든다");
            float Done = Look + Intro.Presentation.LookAtCameraSeconds;
            // [2026-11-19 변경] 응시는 꺾임과 따로 풀린다 (꺾임은 고개를 들 때, 응시는 포효 때)
            Assert.LessOrEqual(Done, Intro.GetLookReleaseTime() + 0.001f, "고개를 다 들기 전에 응시가 풀린다");
            float[] Starts = new float[Camera.Config.Shots.Length];
            for (int S = 0; S < Starts.Length; S++) Starts[S] = BossIntroShotRules.GetShotStartTime(Intro.Config, Camera.Config.Shots[S].Timing);
            foreach (float T in new[] { Look, Done - 0.01f })
            {
                FBossIntroShot Active = Camera.Config.Shots[BossIntroShotRules.FindActiveShot(Starts, Starts.Length, T)];
                Assert.IsTrue(!Active.bPlayerShoulder && !Active.bScan && Active.Bone == HumanBodyBones.Head, $"{T:0.00}초: 고개를 드는 동안 얼굴 컷이어야 한다 ({Active.Note})");
            }
        }

        [Test]
        public void MiniBoss01Model_HeadAndFeetScaledPerPlan_MaskMatchesHead()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Animator Body = (Animator)new SerializedObject(Prefab.GetComponent<BossIntroBodyDirector>()).FindProperty("BodyAnimator").objectReferenceValue;
            Assert.IsNotNull(Body);
            // 기획: 머리 크기 일반 비율의 1.2배(머리 본 스케일), 발 1.5배
            Assert.AreEqual(1.2f, Body.GetBoneTransform(HumanBodyBones.Head).localScale.x, 0.001f);
            Assert.AreEqual(1.5f, Body.GetBoneTransform(HumanBodyBones.LeftFoot).localScale.x, 0.001f);
            Assert.AreEqual(1.5f, Body.GetBoneTransform(HumanBodyBones.RightFoot).localScale.x, 0.001f);
            // 가면은 머리에 붙을 때 월드 크기를 유지하므로(SetParent worldPositionStays) 가면 프리팹 자체가 머리 배율만큼 커야 한다
            GameObject Mask = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/Enemy/PF_FX_Temp_Mask.prefab");
            Assert.AreEqual(Body.GetBoneTransform(HumanBodyBones.Head).localScale.x, Mask.transform.localScale.x, 0.001f, "가면 크기 = 머리 배율");
        }

        [Test]
        public void MiniBoss01Snaps_HeadDoesNotSinkIntoArms()
        {
            // [2026-11-18 추가] 개발자 지적 "고개가 너무 젖혀져서 팔 아래로 뚫고 간다" — 꺾임마다(클립 자세 + 그때까지의 꺾임) 머리 메시와 팔 메시가 3cm 넘게 떨어져 있어야 한다
            BossIntroData Intro = LoadIntro();
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            AnimationClip Twist = AssetDatabase.LoadAssetAtPath<AnimationClip>(TwistClipPath);
            GameObject Instance = Object.Instantiate(Prefab, new Vector3(0f, -500f, 0f), Quaternion.identity);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                foreach (MonoBehaviour M in Instance.GetComponentsInChildren<MonoBehaviour>(true)) M.enabled = false;
                Animator Body = Instance.GetComponentInChildren<Animator>(true);
                SkinnedMeshRenderer HeadMesh = null, BodyMesh = null;
                foreach (SkinnedMeshRenderer R in Body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (R.name.Contains("Head")) HeadMesh = R;
                    else if (R.name.Contains("Body")) BodyMesh = R;
                }

                Assert.IsNotNull(HeadMesh, "머리 메시를 찾지 못했다 (모델이 바뀌면 이 검사를 맞춘다)");
                Assert.IsNotNull(BodyMesh);
                float TwistStart = -1f;
                for (int I = 0; I < Intro.Beats.Length; I++) if (Intro.Beats[I].AnimatorPose == TwistPose) TwistStart = Intro.GetBeatTime(I);

                for (int I = 0; I < Intro.Beats.Length; I++)
                {
                    if (!Intro.Beats[I].bSnap || Intro.Beats[I].Cue != EEnemyCue.IntroJointSnap) continue;
                    float T = Intro.GetBeatTime(I) + 0.2f;
                    Twist.SampleAnimation(Body.gameObject, Mathf.Clamp((T - TwistStart) * 0.4f, 0f, Twist.length));
                    for (int J = 0; J < Intro.Beats.Length; J++)
                    {
                        FBossIntroBeat B = Intro.Beats[J];
                        if (!B.bSnap || Intro.GetBeatTime(J) > T) continue;
                        Transform Bone = Body.GetBoneTransform(B.SnapBone);
                        Bone.rotation = Quaternion.Euler(B.SnapEuler) * Bone.rotation;
                    }

                    float Gap = HeadToArmGap(Body, HeadMesh, BodyMesh);
                    Assert.Greater(Gap, 0.03f, $"{T:0.00}초: 머리가 팔에 {Gap * 100f:0.0}cm까지 붙는다 — 꺾임 각도를 줄인다");
                }
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        private static float HeadToArmGap(Animator Body, SkinnedMeshRenderer HeadMesh, SkinnedMeshRenderer BodyMesh)
        {
            Mesh HeadBaked = new Mesh(), BodyBaked = new Mesh();
            HeadMesh.BakeMesh(HeadBaked, true);
            BodyMesh.BakeMesh(BodyBaked, true);
            Transform[] Chain =
            {
                Body.GetBoneTransform(HumanBodyBones.RightUpperArm), Body.GetBoneTransform(HumanBodyBones.RightLowerArm), Body.GetBoneTransform(HumanBodyBones.RightHand),
                Body.GetBoneTransform(HumanBodyBones.LeftUpperArm), Body.GetBoneTransform(HumanBodyBones.LeftLowerArm), Body.GetBoneTransform(HumanBodyBones.LeftHand)
            };
            var Arms = new System.Collections.Generic.List<Vector3>(512);
            Vector3[] BodyVerts = BodyBaked.vertices;
            Matrix4x4 BodyToWorld = BodyMesh.transform.localToWorldMatrix;
            for (int V = 0; V < BodyVerts.Length; V += 3)
            {
                Vector3 W = BodyToWorld.MultiplyPoint3x4(BodyVerts[V]);
                bool bOnArm = false;
                for (int S = 0; S < 6 && !bOnArm; S += 3)
                {
                    for (int K = 0; K < 2 && !bOnArm; K++)
                    {
                        Vector3 A = Chain[S + K].position, Ab = Chain[S + K + 1].position - A;
                        float T = Mathf.Clamp01(Vector3.Dot(W - A, Ab) / Ab.sqrMagnitude);
                        bOnArm = T > 0.15f && (A + Ab * T - W).magnitude < 0.07f;
                    }
                }

                if (bOnArm) Arms.Add(W);
            }

            float Best = float.MaxValue;
            Vector3[] HeadVerts = HeadBaked.vertices;
            Matrix4x4 HeadToWorld = HeadMesh.transform.localToWorldMatrix;
            for (int V = 0; V < HeadVerts.Length; V += 4)
            {
                Vector3 W = HeadToWorld.MultiplyPoint3x4(HeadVerts[V]);
                for (int A = 0; A < Arms.Count; A++) Best = Mathf.Min(Best, (Arms[A] - W).sqrMagnitude);
            }

            Object.DestroyImmediate(HeadBaked);
            Object.DestroyImmediate(BodyBaked);
            return Mathf.Sqrt(Best);
        }

        // ---- 숄더뷰 (DEC-074) ----

        [Test]
        public void ShoulderPose_PutsPlayerOnLeft_BehindPlayer_LookingAtBoss()
        {
            FBossIntroShot Shot = new FBossIntroShot { bPlayerShoulder = true, ShoulderSide = 0.55f, ShoulderHeight = 1.5f, StartDistance = 2.4f, EndDistance = 1.6f, StartFieldOfView = 45f, EndFieldOfView = 40f };
            Vector3 Player = new Vector3(0f, 0f, 0f);
            Vector3 Boss = new Vector3(0f, 1.8f, 7f); // 플레이어 정면(+z) 7m

            FCameraPose Start = BossIntroCameraDirector.ComputeShoulderPose(Shot, Player, Boss, 0f);
            Assert.AreEqual(-2.4f, Start.Position.z, 0.001f, "보스 반대쪽(뒤)으로 시작 거리만큼");
            Assert.AreEqual(0.55f, Start.Position.x, 0.001f, "플레이어 오른쪽에 카메라 → 플레이어가 화면 왼쪽");
            Assert.AreEqual(1.5f, Start.Position.y, 0.001f);
            Assert.Greater(Vector3.Dot(Start.Rotation * Vector3.forward, (Boss - Start.Position).normalized), 0.999f, "보스를 본다");
            Assert.AreEqual(45f, Start.FieldOfView, 0.001f);

            Vector3 PlayerOnScreen = Quaternion.Inverse(Start.Rotation) * (Player + Vector3.up * 1.2f - Start.Position);
            Assert.Less(PlayerOnScreen.x, 0f, "플레이어 몸이 화면 왼쪽");

            FCameraPose End = BossIntroCameraDirector.ComputeShoulderPose(Shot, Player, Boss, 1f);
            Assert.AreEqual(-1.6f, End.Position.z, 0.001f, "천천히 다가간다");
            Assert.AreEqual(40f, End.FieldOfView, 0.001f);
        }

        [Test]
        public void InputLockCoast_StartsAtFullThenZeroWithoutCoast()
        {
            Assert.IsFalse(GameplayInputLock.bLocked, "다른 테스트가 잠금을 남겼다");
            try
            {
                GameplayInputLock.Acquire(0.8f);
                Assert.AreEqual(1f, GameplayInputLock.CoastScale, 0.0001f, "잠긴 순간에는 걷던 입력 그대로");
            }
            finally
            {
                GameplayInputLock.Release();
            }

            Assert.AreEqual(0f, GameplayInputLock.CoastScale, "풀리면 0");
            try
            {
                GameplayInputLock.Acquire();
                Assert.AreEqual(0f, GameplayInputLock.CoastScale, "시간 없이 잠그면 기존처럼 즉시 멈춤");
            }
            finally
            {
                GameplayInputLock.Release();
            }
        }

        [Test]
        public void MiniBoss01StopAndTurn_FinishBeforeFacePushIn()
        {
            BossIntroData Intro = LoadIntro();
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            Assert.IsTrue(Camera.Config.Shots[0].bPlayerShoulder, "첫 컷은 걸음이 멈추는 숄더 컷");
            float FirstCloseUp = float.MaxValue;
            foreach (FBossIntroShot Shot in Camera.Config.Shots)
                if (!Shot.bPlayerShoulder && !Shot.bReturnToPlayer) FirstCloseUp = Mathf.Min(FirstCloseUp, BossIntroShotRules.GetShotStartTime(Intro.Config, Shot.Timing));

            Assert.Greater(Intro.Presentation.BossTurnSeconds, 0f, "보스가 발동시킨 플레이어 쪽으로 돈다 (숄더뷰에 얼굴이 보이게)");
            Assert.LessOrEqual(Intro.Presentation.BossTurnSeconds, FirstCloseUp, "얼굴 클로즈업 전에 돌기를 마친다");
            Assert.Greater(Intro.Presentation.PlayerStopSeconds, 0f, "걸음이 느려지며 멈춘다");
            Assert.LessOrEqual(Intro.Presentation.PlayerStopSeconds, Intro.Config.Steps[0].Duration, "멈춤 단계 안에 멈춘다");
        }

        // ---- 성능 ----

        [Test]
        [Category("Benchmark")]
        public void Benchmark_IntroBeatEvaluation_PerFrameCost()
        {
            // 한 프레임분: 조명 키 7개 이어 붙이기 + 깜빡임 5개 + 꺾임 가중치 5개 + 풀림 1회
            FBossIntroLightKey[] Keys = new FBossIntroLightKey[7];
            for (int I = 0; I < Keys.Length; I++) Keys[I] = new FBossIntroLightKey { Time = 2f + I, MoonScale = 1f - I * 0.1f, CoolBlend = 1f, BlendSeconds = 0.5f };
            float[] Beats = { 5.25f, 6.5f, 8f, 9.25f, 10.25f };
            const int Iterations = 200000;
            float Sink = 0f;
            long Before = System.GC.GetAllocatedBytesForCurrentThread();
            Stopwatch Watch = Stopwatch.StartNew();
            for (int N = 0; N < Iterations; N++)
            {
                float Elapsed = (N % 1400) * 0.01f;
                BossIntroBeatRules.EvaluateLight(Keys, Keys.Length, Elapsed, out float S, out float C);
                float F = 1f, W = 0f;
                for (int I = 0; I < Beats.Length; I++)
                {
                    F *= BossIntroBeatRules.FlickerFactor(Elapsed - Beats[I], 0.25f, 0.85f, 2);
                    W += BossIntroBeatRules.SnapWeight(Elapsed - Beats[I], 0.12f, 0.15f);
                }

                Sink += S + C + F + W * BossIntroBeatRules.ReleaseWeight(Elapsed, 11f, 0.5f);
            }

            Watch.Stop();
            long Allocated = System.GC.GetAllocatedBytesForCurrentThread() - Before;
            double MicroSeconds = Watch.Elapsed.TotalMilliseconds * 1000.0 / Iterations;
            UnityEngine.Debug.Log($"[Benchmark] 진입 컷씬 박자 계산 1프레임분: {MicroSeconds:0.000} µs, 할당 {Allocated} B ({Iterations}회, sink {Sink:0})");
            Assert.AreEqual(0, Allocated, "프레임마다 할당이 없어야 한다");
        }
    }
}
