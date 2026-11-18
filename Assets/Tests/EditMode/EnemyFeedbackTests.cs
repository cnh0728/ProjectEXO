using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 연출 큐 — 규칙(상태 → 연출 시점)과 데이터 ↔ 에셋 연결 검증 (DEC-027).
    /// 재생기(MonoBehaviour)의 실제 재생·모습은 Play 체크리스트 (Enemy_MiniBoss01.md §5.10).
    /// </summary>
    public sealed class EnemyFeedbackTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string ZoneDataPath = "Assets/Data/Feedback/DA_ColorZone_MiniBoss01.asset";
        private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string ZoneShaderName = "ProjectEXO/FX/ScreenColorZone";

        // ---- 규칙 ----

        [Test]
        public void TransitionCue_MapsStateChangesToCues()
        {
            Assert.AreEqual(EEnemyCue.FightStart, EnemyCueRules.GetTransitionCue(EEnemyState.PreFight, EEnemyState.Normal));
            Assert.AreEqual(EEnemyCue.GroggyEnter, EnemyCueRules.GetTransitionCue(EEnemyState.Normal, EEnemyState.Groggy));
            Assert.AreEqual(EEnemyCue.GroggyExit, EnemyCueRules.GetTransitionCue(EEnemyState.Groggy, EEnemyState.Normal));
            Assert.AreEqual(EEnemyCue.PhaseChangeStart, EnemyCueRules.GetTransitionCue(EEnemyState.Normal, EEnemyState.PhaseChange));
            Assert.AreEqual(EEnemyCue.PhaseChangeEnd, EnemyCueRules.GetTransitionCue(EEnemyState.PhaseChange, EEnemyState.Normal));
            Assert.AreEqual(EEnemyCue.Death, EnemyCueRules.GetTransitionCue(EEnemyState.Normal, EEnemyState.Dead));
            Assert.AreEqual(EEnemyCue.Death, EnemyCueRules.GetTransitionCue(EEnemyState.Groggy, EEnemyState.Dead), "그로기 중 사망은 사망 연출만");
        }

        [Test]
        public void TransitionCue_IsNone_ForSameStateAndRetry()
        {
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Normal, EEnemyState.Normal));
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Normal, EEnemyState.PreFight), "재도전으로 대기에 돌아감");
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Dead, EEnemyState.PreFight));
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Dead, EEnemyState.Normal), "디버그 리셋");
            Assert.AreEqual(EEnemyCue.None, EnemyCueRules.GetTransitionCue(EEnemyState.Patrol, EEnemyState.Alert), "일반몹 상태는 연출 시점이 아니다");
        }

        [Test]
        public void Enraged_TurnsOnAfterPhaseChange_AndOffOnRetry()
        {
            bool bEnraged = false;
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, EEnemyState.PreFight, EEnemyState.Normal);
            Assert.IsFalse(bEnraged);
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, EEnemyState.Normal, EEnemyState.PhaseChange);
            Assert.IsFalse(bEnraged, "전환 연출 중에는 아직 아니다");
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, EEnemyState.PhaseChange, EEnemyState.Normal);
            Assert.IsTrue(bEnraged);
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, EEnemyState.Normal, EEnemyState.Groggy);
            Assert.IsTrue(bEnraged, "그로기를 거쳐도 유지");
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, EEnemyState.Groggy, EEnemyState.PreFight);
            Assert.IsFalse(bEnraged, "재도전은 페이즈 1부터");
        }

        [Test]
        public void Sustain_ActiveOnlyInMatchingState()
        {
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PreFight, EEnemyState.PreFight, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.PreFight, EEnemyState.Normal, false));

            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.PreFight, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.Dead, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.Patrol, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.Normal, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.Groggy, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Engaged, EEnemyState.PhaseChange, false));

            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Groggy, EEnemyState.Groggy, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseChange, EEnemyState.PhaseChange, false));

            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Enraged, EEnemyState.Normal, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.Enraged, EEnemyState.Normal, true));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.Enraged, EEnemyState.Dead, true), "사망하면 꺼진다");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.None, EEnemyState.Normal, true));
        }

        [Test]
        public void ColorZoneStrength_FadesWithCameraDistanceAndBlend()
        {
            Assert.AreEqual(0f, ScreenColorZone.ComputeStrength(1f, 60f, 60f, 30f, 1f), 1e-4f, "멀면 효과 없음");
            Assert.AreEqual(0f, ScreenColorZone.ComputeStrength(1f, 100f, 60f, 30f, 1f), 1e-4f);
            Assert.AreEqual(1f, ScreenColorZone.ComputeStrength(1f, 30f, 60f, 30f, 1f), 1e-4f, "가까우면 최대");
            Assert.AreEqual(1f, ScreenColorZone.ComputeStrength(1f, 5f, 60f, 30f, 1f), 1e-4f);
            Assert.AreEqual(0.5f, ScreenColorZone.ComputeStrength(1f, 45f, 60f, 30f, 1f), 1e-4f, "사이는 선형");
            Assert.AreEqual(0.25f, ScreenColorZone.ComputeStrength(0.5f, 45f, 60f, 30f, 1f), 1e-4f, "켜짐 정도를 곱한다");
            Assert.AreEqual(0.4f, ScreenColorZone.ComputeStrength(1f, 5f, 60f, 30f, 0.4f), 1e-4f, "데이터의 흑백 세기를 곱한다");
            Assert.AreEqual(0f, ScreenColorZone.ComputeStrength(0f, 5f, 60f, 30f, 1f), 1e-4f);
            Assert.AreEqual(1f, ScreenColorZone.ComputeStrength(1f, 10f, 20f, 20f, 1f), 1e-4f, "거리 구간이 0이면 경계 안은 최대");
            Assert.AreEqual(0f, ScreenColorZone.ComputeStrength(1f, 25f, 20f, 20f, 1f), 1e-4f);
        }

        // ---- 데이터 ↔ 에셋 ----

        [Test]
        public void MiniBoss01Feedback_AttackCueCount_MatchesCombatData()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            Assert.IsNotNull(Feedback, FeedbackPath);
            Assert.IsNotNull(Combat, CombatPath);
            Assert.AreEqual(Combat.Config.Attacks.Length, Feedback.AttackCues.Length,
                "공격별 연출 칸은 전투 데이터의 공격 순서와 1:1이다. 공격을 추가·삭제·재배열했으면 DA_EnemyFeedback_MiniBoss01의 AttackCues도 맞춘다.");
            for (int I = 0; I < Feedback.AttackCues.Length; I++)
            {
                Assert.IsNotNull(Feedback.AttackCues[I], $"AttackCues[{I}]");
            }
        }

        [Test]
        public void MiniBoss01Feedback_Entries_AreValid_AndVisualOnly()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            foreach (FEnemyOneShotCue OneShot in Feedback.OneShots)
            {
                Assert.IsNotNull(OneShot);
                Assert.AreNotEqual(EEnemyCue.None, OneShot.Cue, "시점이 None인 줄은 재생되지 않는다");
                Assert.IsNotNull(OneShot.Entry);
                AssertVisualOnly(OneShot.Entry.VfxPrefab, $"OneShot {OneShot.Cue}");
            }

            bool bHasPreFight = false;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                Assert.IsNotNull(Sustain);
                Assert.AreNotEqual(EEnemySustain.None, Sustain.Sustain);
                Assert.IsNotNull(Sustain.Prefab, $"Sustain {Sustain.Sustain}: 프리팹이 비어 있다");
                AssertVisualOnly(Sustain.Prefab, $"Sustain {Sustain.Sustain}");
                bHasPreFight |= Sustain.Sustain == EEnemySustain.PreFight;
            }

            Assert.IsTrue(bHasPreFight, "전투 전 대기 연출(가면·달빛)이 있어야 한다");
        }

        /// <summary>연출 프리팹이 판정에 끼어들지 않게: 충돌체·리지드바디가 없어야 한다 (보스 자식으로 붙으면 피격 영역·이동을 건드린다).</summary>
        private static void AssertVisualOnly(GameObject Prefab, string Label)
        {
            if (Prefab == null)
            {
                return;
            }

            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), $"{Label} ({Prefab.name}): 충돌체가 있다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Rigidbody>(true), $"{Label} ({Prefab.name}): Rigidbody가 있다");
        }

        [Test]
        public void MiniBoss01Prefab_HasFeedbackPlayer_WithData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.IsNotNull(Prefab, BossPrefabPath);
            Assert.IsTrue(Prefab.TryGetComponent(out EnemyFeedbackPlayer Player), "PF_Enemy_MiniBoss01에 EnemyFeedbackPlayer가 없다");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath), Player.FeedbackData);
        }

        [Test]
        public void ExistingEnemyPrefabs_HaveNoFeedbackPlayer()
        {
            // 공용 PF_Enemy와 금군(팀원 담당)은 이번 변경으로 동작·구성이 바뀌지 않는다
            foreach (string Path in new[] { "Assets/Prefabs/PF_Enemy.prefab", "Assets/Prefabs/PF_Enemy_Mob01.prefab" })
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Prefab, Path);
                Assert.IsNull(Prefab.GetComponent<EnemyFeedbackPlayer>(), Path);
            }
        }

        [Test]
        public void MiniBoss01Controller_HasLoopingPreFightState()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            AnimatorController Controller = Prefab.GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller, "미니보스 1 프리팹의 Animator 컨트롤러");

            bool bHasParameter = false;
            foreach (AnimatorControllerParameter Parameter in Controller.parameters)
            {
                bHasParameter |= Parameter.name == EnemyAnimatorDriver.PreFightParameter && Parameter.type == AnimatorControllerParameterType.Bool;
            }

            Assert.IsTrue(bHasParameter, $"컨트롤러에 Bool 파라미터 {EnemyAnimatorDriver.PreFightParameter}가 없다");

            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            AnimatorState PreFight = null;
            foreach (AnimatorStateTransition Transition in Machine.anyStateTransitions)
            {
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    if (Condition.parameter == EnemyAnimatorDriver.PreFightParameter && Condition.mode == AnimatorConditionMode.If)
                    {
                        PreFight = Transition.destinationState;
                        Assert.IsFalse(Transition.canTransitionToSelf, "자기 자신으로 다시 들어가면 춤이 매 프레임 처음부터 재생된다");
                    }
                }
            }

            Assert.IsNotNull(PreFight, "Any State → 전투 전 대기 전이가 없다");
            AnimationClip Clip = PreFight.motion as AnimationClip;
            Assert.IsNotNull(Clip, "전투 전 대기 상태에 클립이 없다");
            Assert.IsTrue(Clip.isLooping, $"{Clip.name}: 대기 동작은 반복 재생이어야 한다 (Loop Time)");

            bool bHasExit = false;
            foreach (AnimatorStateTransition Transition in PreFight.transitions)
            {
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    bHasExit |= Condition.parameter == EnemyAnimatorDriver.PreFightParameter && Condition.mode == AnimatorConditionMode.IfNot;
                }
            }

            Assert.IsTrue(bHasExit, "전투가 시작되면 대기 상태에서 빠져나오는 전이가 있어야 한다");
        }

        [Test]
        public void SharedEnemyController_HasNoPreFightParameter()
        {
            // 공용 AC_Enemy(금군·훈련 보스)는 건드리지 않았다 — EnemyAnimatorDriver.SetPreFight는 이 컨트롤러에서 건너뛴다
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Enemy.prefab");
            AnimatorController Controller = Prefab.GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller);
            foreach (AnimatorControllerParameter Parameter in Controller.parameters)
            {
                Assert.AreNotEqual(EnemyAnimatorDriver.PreFightParameter, Parameter.name);
            }
        }

        [Test]
        public void ColorZone_RendererPass_IsOffByDefault_AndUsesZoneShader()
        {
            ScriptableRendererData Renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            Assert.IsNotNull(Renderer, RendererPath);

            FullScreenPassRendererFeature Pass = null;
            foreach (ScriptableRendererFeature Feature in Renderer.rendererFeatures)
            {
                if (Feature is FullScreenPassRendererFeature FullScreen && FullScreen.passMaterial != null && FullScreen.passMaterial.shader.name == ZoneShaderName)
                {
                    Pass = FullScreen;
                }
            }

            Assert.IsNotNull(Pass, "PC_Renderer에 색 구역 전체 화면 패스가 없다");
            Assert.IsFalse(Pass.isActive, "평소에는 꺼져 있어야 한다 (ScreenColorZone이 필요할 때만 켠다). 켜진 채 저장됐으면 끄고 다시 저장한다");
            Assert.IsTrue((Pass.requirements & ScriptableRenderPassInput.Depth) != 0, "깊이로 월드 위치를 구한다");
            Assert.IsTrue(Pass.fetchColorBuffer, "화면 색을 읽어야 한다");
            Assert.IsTrue(Pass.passMaterial.shader.isSupported);

            // 프리팹의 화면 효과가 같은 패스·수치 에셋을 가리키는지
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            ScreenColorZone Zone = null;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain.Prefab != null && Sustain.Prefab.TryGetComponent(out ScreenColorZone Found))
                {
                    Zone = Found;
                    Assert.AreEqual(EEnemySustain.PreFight, Sustain.Sustain, "색 구역은 전투 전 대기 연출이다");
                }
            }

            Assert.IsNotNull(Zone, "미니보스 1 연출 데이터에 ScreenColorZone 프리팹이 없다");
            Assert.AreSame(Pass, Zone.RendererFeature);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<ColorZoneData>(ZoneDataPath), Zone.ZoneData);
        }

        // ---- 꽃자리 표시 (연출 2) ----

        private const string StageVisualDataPath = "Assets/Data/Feedback/DA_StageVisual_MiniBoss01.asset";

        [Test]
        public void StageVisualData_HasMaterials()
        {
            BossStageVisualData Data = AssetDatabase.LoadAssetAtPath<BossStageVisualData>(StageVisualDataPath);
            Assert.IsNotNull(Data, StageVisualDataPath);
            Assert.IsNotNull(Data.MatMaterial, "돗자리 판 머티리얼");
            Assert.IsNotNull(Data.BorderMaterial, "테두리 머티리얼");
            Assert.Greater(Data.MatThickness, 0f);
            Assert.GreaterOrEqual(Data.BorderWidth, 0f);
        }

        [Test]
        public void StageVisual_Rebuild_MatchesStageArea_AndIsVisualOnly()
        {
            GameObject Host = new GameObject("StageVisualTest");
            try
            {
                BossArena Arena = Host.AddComponent<BossArena>();
                SerializedObject ArenaObject = new SerializedObject(Arena);
                ArenaObject.FindProperty("Size").vector3Value = new Vector3(20f, 5f, 30f);
                ArenaObject.FindProperty("StageCenter").vector2Value = new Vector2(1.5f, -2f);
                ArenaObject.FindProperty("StageSize").vector2Value = new Vector2(6f, 4f);
                ArenaObject.ApplyModifiedPropertiesWithoutUndo();

                BossStageVisualData Data = AssetDatabase.LoadAssetAtPath<BossStageVisualData>(StageVisualDataPath);
                BossStageVisual Visual = Host.AddComponent<BossStageVisual>();
                SerializedObject VisualObject = new SerializedObject(Visual);
                VisualObject.FindProperty("Data").objectReferenceValue = Data;
                VisualObject.FindProperty("FloorLocalY").floatValue = -1.5f;
                VisualObject.ApplyModifiedPropertiesWithoutUndo();

                Transform Root = Visual.Rebuild();
                Assert.IsNotNull(Root, "우선 영역이 있으면 표시가 만들어져야 한다");
                Assert.AreEqual(new Vector3(1.5f, -1.5f, -2f), Root.localPosition, "표시 중심 = 판정 영역 중심, 높이 = 바닥");

                Transform Mat = Root.Find("Mat");
                Assert.IsNotNull(Mat);
                Assert.AreEqual(6f, Mat.localScale.x, 1e-4f, "판 크기 x = 판정 영역");
                Assert.AreEqual(4f, Mat.localScale.z, 1e-4f, "판 크기 z = 판정 영역");
                Assert.AreEqual(0f, Mat.localPosition.y - Mat.localScale.y * 0.5f, 1e-4f, "판 밑면이 바닥 높이");

                // 테두리는 판 밖으로 나가지 않는다 (표시가 판정 영역보다 커 보이면 안 된다)
                int Borders = 0;
                foreach (Transform Part in Root)
                {
                    Assert.IsNotNull(Part.GetComponent<MeshRenderer>().sharedMaterial, Part.name);
                    if (!Part.name.StartsWith("Border")) continue;
                    Borders++;
                    Assert.LessOrEqual(Mathf.Abs(Part.localPosition.x) + Part.localScale.x * 0.5f, 3f + 1e-4f, Part.name + " x");
                    Assert.LessOrEqual(Mathf.Abs(Part.localPosition.z) + Part.localScale.z * 0.5f, 2f + 1e-4f, Part.name + " z");
                }

                Assert.AreEqual(Data.BorderWidth > 0f ? 4 : 0, Borders, "테두리 네 변");
                Assert.IsEmpty(Host.GetComponentsInChildren<Collider>(true), "표시 전용 — 충돌체가 있으면 플레이어·보스 이동을 막는다");

                // 다시 만들어도 하나만 남는다
                Visual.Rebuild();
                int Roots = 0;
                foreach (Transform Child in Host.transform) if (Child.name == BossStageVisual.RootName) Roots++;
                Assert.AreEqual(1, Roots);

                // 우선 영역이 없으면 만들지 않는다
                ArenaObject.FindProperty("StageSize").vector2Value = Vector2.zero;
                ArenaObject.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsNull(Visual.Rebuild());
            }
            finally
            {
                Object.DestroyImmediate(Host);
            }
        }

        [Test]
        public void ColorZoneData_RangesAreSane()
        {
            ColorZoneData Data = AssetDatabase.LoadAssetAtPath<ColorZoneData>(ZoneDataPath);
            Assert.IsNotNull(Data, ZoneDataPath);
            Assert.Greater(Data.ColorRadius, 0f);
            Assert.Greater(Data.EdgeSoftness, 0f);
            Assert.That(Data.Desaturation, Is.InRange(0f, 1f));
            Assert.GreaterOrEqual(Data.FadeStartDistance, Data.FadeFullDistance, "멀리서 시작해 가까이서 최대");
            Assert.GreaterOrEqual(Data.FadeInSeconds, 0f);
            Assert.GreaterOrEqual(Data.FadeOutSeconds, 0f);
        }
    }
}
