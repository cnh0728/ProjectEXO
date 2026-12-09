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
    public sealed class EnemyFeedbackTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string ZoneDataPath = "Assets/Data/Feedback/DA_ColorZone_MiniBoss01.asset";
        private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string ZonePrefabPath = "Assets/VFX/Enemy/PF_FX_Temp_ColorZone.prefab";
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

        // 보스 자식으로 붙는 연출에 충돌체·리지드바디가 있으면 피격 영역·이동을 건드린다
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
        public void SharedEnemyPrefab_HasNoFeedbackPlayer()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Enemy.prefab");
            Assert.IsNotNull(Prefab);
            Assert.IsNull(Prefab.GetComponent<EnemyFeedbackPlayer>(), "공용 PF_Enemy에는 연출을 두지 않는다 (적별 베리언트에 둔다)");
        }

        [Test]
        public void EveryEnemy_HasHitBlood_AndBossesHaveMarkSpark()
        {
            foreach (string Name in new[] { "Mob01", "MiniBoss01", "MiniBoss02", "FinalBoss" })
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/PF_Enemy_{Name}.prefab");
                Assert.IsTrue(Prefab.TryGetComponent(out EnemyFeedbackPlayer Player), $"{Name}: EnemyFeedbackPlayer");
                Assert.IsNotNull(Player.FeedbackData, $"{Name}: 연출 데이터");
                Assert.IsNotNull(FindVfx(Player.FeedbackData, EEnemyCue.PlayerHit), $"{Name}: 타격 지점 피(PlayerHit)");
                // 일반몹은 표식 규칙을 쓰지 않는다
                if (Name != "Mob01") Assert.IsNotNull(FindVfx(Player.FeedbackData, EEnemyCue.MarkHit), $"{Name}: 표식 스파크(MarkHit)");
            }
        }

        private static GameObject FindVfx(EnemyFeedbackData Data, EEnemyCue Cue)
        {
            foreach (FEnemyOneShotCue OneShot in Data.OneShots)
            {
                if (OneShot != null && OneShot.Cue == Cue && OneShot.Entry != null && !OneShot.Entry.bMuted && OneShot.Entry.VfxPrefab != null)
                {
                    AssertVisualOnly(OneShot.Entry.VfxPrefab, Cue.ToString());
                    return OneShot.Entry.VfxPrefab;
                }
            }

            return null;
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
            // 꽃잎(SH_FX_UnlitColorZoneExempt)이 남긴 스텐실을 읽어 그 픽셀을 건너뛴다 — 꺼지면 꽃잎이 흑백이 된다
            Assert.IsTrue(Pass.bindDepthStencilAttachment, "깊이·스텐실 연결이 꺼져 있다 — 흑백 구역의 꽃잎이 컬러로 남지 않는다");
            Assert.IsTrue(Pass.passMaterial.shader.isSupported);

            // 미니보스 1은 흑백을 쓰지 않지만(DEC-127) 남겨 둔 프리팹이 같은 패스·수치 에셋을 가리켜야 다시 붙일 때 바로 쓴다
            ScreenColorZone Zone = AssetDatabase.LoadAssetAtPath<GameObject>(ZonePrefabPath).GetComponent<ScreenColorZone>();
            Assert.IsNotNull(Zone, ZonePrefabPath);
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

        // 전투 전 대기 연출은 레벨 시작부터 켜져 있다 → 입자 연출은 멀리서 꺼지고 비용이 정해져 있어야 하며,
        // 되도록 불투명으로 만든다 (반투명은 장수 상한 32) — 흑백 화면 효과가 그 자리의 색을 깊이로 정한다 (Enemy_MiniBoss01.md §5.12).
        // "생성 반지름 ≤ 컬러 구역 반지름" 조건을 뺐다 — 개발자 결정으로 꽃잎 범위를 컬러 구역(4.3m)보다 넓은 7m로 넓혔다.
        [Test]
        public void MiniBoss01Feedback_PreFightParticles_AreCulledCappedAndOpaque()
        {
            const int MaxParticlesPerSystem = 100;
            const int MaxTransparentParticlesPerSystem = 32;

            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            int Checked = 0;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                // DEC-072: 컷씬에서 꺼지는 전투 전 연출(PreFightOnly — 꽃잎)도 같은 조건을 지킨다
                if (Sustain == null || (Sustain.Sustain != EEnemySustain.PreFight && Sustain.Sustain != EEnemySustain.PreFightOnly) || Sustain.Prefab == null)
                {
                    continue;
                }

                ParticleSystem[] Systems = Sustain.Prefab.GetComponentsInChildren<ParticleSystem>(true);
                if (Systems.Length == 0)
                {
                    continue;
                }

                string Label = Sustain.Prefab.name;
                Assert.IsNotNull(Sustain.Prefab.GetComponent<LODGroup>(), $"{Label}: 거리 컬링(LODGroup)이 없다 — 레벨 어디서나 그려진다");
                foreach (ParticleSystem Particles in Systems)
                {
                    Assert.LessOrEqual(Particles.main.maxParticles, MaxParticlesPerSystem, $"{Label}: 입자 상한이 너무 크다");
                    Assert.AreNotEqual(ParticleSystemCullingMode.AlwaysSimulate, Particles.main.cullingMode, $"{Label}: 화면 밖에서도 계산한다");
                    Assert.IsTrue(Particles.proceduralSimulationSupported, $"{Label}: 화면 밖 일시정지가 되지 않는 모듈 구성이다");
                    Assert.IsFalse(Particles.collision.enabled, $"{Label}: 입자 충돌이 켜져 있다");
                    Assert.IsFalse(Particles.lights.enabled, $"{Label}: 입자 조명이 켜져 있다");
                    ParticleSystemRenderer Renderer = Particles.GetComponent<ParticleSystemRenderer>();
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Renderer.shadowCastingMode, $"{Label}: 그림자를 드리운다");
                    Assert.IsNotNull(Renderer.sharedMaterial, $"{Label}: 머티리얼이 비어 있다");
                    // 반투명은 안개처럼 꼭 필요한 것만, 장수를 적게 (겹쳐 그리는 비용 — 큰 판이 화면을 여러 번 덮는다)
                    if (Renderer.sharedMaterial.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent)
                    {
                        Assert.LessOrEqual(Particles.main.maxParticles, MaxTransparentParticlesPerSystem, $"{Label}: 반투명 입자가 너무 많다 — 불투명으로 만들거나 장수를 줄인다");
                    }
                }

                Checked++;
            }

            Assert.Greater(Checked, 0, "전투 전 대기 입자 연출(연꽃)이 없다");
        }

        [Test]
        public void MiniBoss01Dust_ShowsAndHidesWithLotusPetals_AndIsSoftRound()
        {
            // 개발자 지적 "조명 같은 네모난 파티클" — 먼지가 텍스처 없는 불투명 사각형이었고 컷씬 내내 떠다녔다.
            // 개발자 지시 "연꽃 날릴 때 같이 나오고 사라질 때 같이 사라지게": 연꽃과 같은 유지 조건, 수명은 연꽃 이하, 둥근 텍스처
            // 개발자 지적 "왜 중간에 갑자기 나오고 금방 사라지냐, 연꽃이랑 주기가 같으면 그만" — 따로 뺀 먼지 프리팹의
            // 거리 컬링 크기가 1m로 잡혀 카메라 2.1m 안에서만 그려졌다. 먼지를 꽃잎 프리팹 안에 넣어 같은 켜짐·꺼짐·같은 거리 컬링을 쓴다
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            GameObject Petals = null;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain == null || Sustain.Prefab == null) continue;
                if (Sustain.Prefab.name == "PF_FX_Temp_LotusPetals") Petals = Sustain.Prefab;
                if (Sustain.Prefab.name == "PF_FX_Temp_LotusPetals") continue;
                foreach (ParticleSystemRenderer Renderer in Sustain.Prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    Assert.AreNotEqual("M_FX_Temp_MoonDust", Renderer.sharedMaterial != null ? Renderer.sharedMaterial.name : "", $"{Sustain.Prefab.name}: 먼지가 꽃잎 밖에 있다 (주기가 달라진다)");
                }
            }

            Assert.IsNotNull(Petals, "연꽃 유지 줄이 없다");
            ParticleSystemRenderer DustRenderer = null;
            foreach (ParticleSystemRenderer Renderer in Petals.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (Renderer.sharedMaterial != null && Renderer.sharedMaterial.name == "M_FX_Temp_MoonDust") DustRenderer = Renderer;
            }

            Assert.IsNotNull(DustRenderer, "먼지가 꽃잎 프리팹 안에 없다");
            Assert.IsNotNull(DustRenderer.sharedMaterial.GetTexture("_BaseMap"), "텍스처가 없으면 입자가 사각형으로 보인다");
            Assert.IsNotNull(Petals.GetComponent<ParticleSustainStop>(), "꺼질 때 남은 입자가 수명대로 사라져야 한다");

            LODGroup Lod = Petals.GetComponent<LODGroup>();
            bool bInSameLod = false;
            foreach (Renderer Item in Lod.GetLODs()[0].renderers) if (Item == DustRenderer) bInSameLod = true;
            Assert.IsTrue(bInSameLod, "먼지가 꽃잎과 같은 거리 컬링을 쓰지 않는다");

            float PetalLife = Petals.GetComponent<ParticleSystem>().main.startLifetime.constantMax;
            Assert.LessOrEqual(DustRenderer.GetComponent<ParticleSystem>().main.startLifetime.constantMax, PetalLife + 0.001f, "먼지가 연꽃보다 오래 남는다");

            // 개발자 지시 "아주 살짝 더 반짝반짝, 멀리서 거의 안 보임, 너무 키우면 못생김" — 크기·개수 대신 반짝임과 화면 최소 크기
            Assert.Greater(DustRenderer.minParticleSize, 0f, "멀리서 1픽셀 아래로 작아져 사라진다");
            ParticleSystem.ColorOverLifetimeModule Twinkle = DustRenderer.GetComponent<ParticleSystem>().colorOverLifetime;
            Assert.IsTrue(Twinkle.enabled, "반짝임(밝기 변화)이 꺼져 있다");
            Gradient Pattern = Twinkle.color.mode == ParticleSystemGradientMode.TwoGradients ? Twinkle.color.gradientMin : Twinkle.color.gradient;
            float Low = 1f, High = 0f;
            for (float T = 0.2f; T <= 0.8f; T += 0.01f) { float V = Pattern.Evaluate(T).r; Low = Mathf.Min(Low, V); High = Mathf.Max(High, V); }
            Assert.Greater(High - Low, 0.2f, "보이는 동안 밝기가 거의 변하지 않는다 (반짝이지 않음)");
        }

        // DEC-072: 무대 분위기 덮어쓰기 (아트 씬 조명·앰비언트·후처리를 실행 중에만 덮어쓴다)
        [Test]
        public void StageMood_LightFactor_BlendsFromOneToScale()
        {
            Assert.AreEqual(1f, StageMoodOverride.ComputeLightFactor(0f, 0.35f), 0.0001f, "꺼져 있으면 원래 밝기");
            Assert.AreEqual(0.35f, StageMoodOverride.ComputeLightFactor(1f, 0.35f), 0.0001f);
            Assert.AreEqual(0.675f, StageMoodOverride.ComputeLightFactor(0.5f, 0.35f), 0.0001f);
            Assert.AreEqual(1f, StageMoodOverride.ComputeLightFactor(1f, 2f), 0.0001f, "밝게 하지는 않는다");
        }

        [Test]
        public void MiniBoss01Feedback_HasStageMood_WithDataAndPostVolumeOffByDefault()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            StageMoodOverride Mood = null;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                // 전환·페이즈 2 분위기 줄은 CharacterReadLightTests가 따로 검사한다
                if (Sustain.Sustain == EEnemySustain.PhaseTwoLook) continue;
                if (Sustain.Prefab != null && Sustain.Prefab.TryGetComponent(out StageMoodOverride Found))
                {
                    Mood = Found;
                    Assert.AreEqual(EEnemySustain.PreFight, Sustain.Sustain, "무대 분위기는 전투 전(컷씬 포함) 연출이다");
                    Assert.IsFalse(Sustain.Anchor.bFollow, "보스를 따라다니지 않는다");
                }
            }

            Assert.IsNotNull(Mood, "미니보스 1 연출 데이터에 StageMoodOverride 프리팹이 없다");
            Assert.IsNotNull(Mood.MoodData);
            Assert.Greater(Mood.MoodData.LightRadius, 0f);
            Assert.That(Mood.MoodData.LightIntensityScale, Is.InRange(0f, 1f));
            Assert.That(Mood.MoodData.AmbientScale, Is.InRange(0f, 1f));
            Assert.GreaterOrEqual(Mood.MoodData.FadeStartDistance, Mood.MoodData.FadeFullDistance);
            Assert.IsNotNull(Mood.PostVolume, "후처리 볼륨이 연결되지 않았다");
            Assert.IsNotNull(Mood.PostVolume.sharedProfile);
            Assert.IsTrue(Mood.PostVolume.isGlobal);
            Assert.AreEqual(0f, Mood.PostVolume.weight, "평소 가중치 0 — 켜질 때만 컴포넌트가 올린다 (레벨 전체에 걸리는 값)");
        }

        // 개발자 지시 "연못을 포함한 구역 전체에 안개, 플레이할 때는 걷는다": 거리 안개 덮어쓰기 + 연못 물안개
        [Test]
        public void MiniBoss01StageMood_PullsDistanceFogCloser()
        {
            StageMoodData Mood = AssetDatabase.LoadAssetAtPath<StageMoodData>("Assets/Data/Feedback/DA_StageMood_MiniBoss01.asset");
            Assert.IsNotNull(Mood);
            Assert.IsTrue(Mood.bOverrideFog, "구역 전체 안개가 꺼져 있다");
            Assert.GreaterOrEqual(Mood.FogStartDistance, 0f); // 0m 시작을 허용한다 (카메라 앞부터 걸리게)
            Assert.Greater(Mood.FogEndDistance, Mood.FogStartDistance + 10f, "시작과 끝이 너무 붙으면 안개가 벽처럼 보인다");
            // 시작 거리는 0m에 가깝게 둔다 — 시작 거리 안쪽(카메라 앞 바닥)에 안개가 전혀 없으면 바닥과 연못 구역의 경계가 칼같이 보인다 (개발자 지적).
            Assert.LessOrEqual(Mood.FogStartDistance, 1f, "카메라 바로 앞부터 조금씩 걸려야 한다");
            float AtEngageRadius = (7f - Mood.FogStartDistance) / (Mood.FogEndDistance - Mood.FogStartDistance);
            Assert.Less(AtEngageRadius, 0.15f, "발동 반경(7m)에서 보는 보스가 안개에 15% 넘게 가려진다");
        }

        // 개발자 지시 "옅은 Exponential 안개, 밀도 0.005~0.01, 색은 석재 바닥의 어두운 부분에 맞춘다"
        [Test]
        public void StageMood_EquivalentFogDensity_MatchesLinearFogAtItsHalfPoint()
        {
            // 선형 8 ~ 105m는 56.5m에서 절반을 가린다 → 지수 안개도 그 거리에서 절반 (1 - e^(-d·x) = 0.5)
            float Density = StageMoodOverride.ComputeEquivalentFogDensity(8f, 105f);
            Assert.AreEqual(0.5f, 1f - Mathf.Exp(-Density * 56.5f), 0.001f);
            Assert.AreEqual(0f, StageMoodOverride.ComputeEquivalentFogDensity(0f, 0f), "거리가 없으면 안개 없음");
            Assert.Greater(StageMoodOverride.ComputeEquivalentFogDensity(8f, 70f), Density, "끝 거리가 가까울수록 짙다");
        }

        [Test]
        public void MiniBoss01StageMood_KeepsSceneFogMode_InDarkFloorTone()
        {
            StageMoodData Mood = AssetDatabase.LoadAssetAtPath<StageMoodData>("Assets/Data/Feedback/DA_StageMood_MiniBoss01.asset");
            // 개발자 결정 "선형으로 통일": 아트 씬이 선형인데 실행 중에 지수로 바꾸면 모든 머티리얼이 다른 셰이더 변형으로 갈아타
            // 에디터에서는 컴파일되는 동안 화면이 청록색이 되고(개발자 Play에서 발생) 빌드에서는 끊김이 날 수 있다.
            Assert.IsFalse(Mood.bUseExponentialFog, "안개 방식을 실행 중에 바꾸지 않는다 (아트 씬과 같은 선형)");
            float Brightness = (Mood.FogColor.r + Mood.FogColor.g + Mood.FogColor.b) / 3f;
            Assert.That(Brightness, Is.InRange(0.05f, 0.3f), "안개 색은 어두운 바닥 톤에 맞춘다 — 밝으면 연못 쪽만 떠서 경계가 생긴다");
        }

        [Test]
        public void MiniBoss01PondMist_OffInPavilionFight_Capped_AndClearsQuicklyWhenFightStarts()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            GameObject Mist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/Enemy/PF_FX_Temp_PondMist.prefab");
            Assert.IsNotNull(Mist, "연못 물안개 프리팹이 없다");

            bool bFound = false;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain.Prefab == Mist)
                {
                    bFound = true;
                    // 2026-12-06 개발자 승인: 페이즈 2 연못 전투에서도 전투 전과 같은 연못 분위기를 유지한다
                    Assert.That(Sustain.Sustain, Is.EqualTo(EEnemySustain.PreFight).Or.EqualTo(EEnemySustain.PhaseTwoLook));
                    Assert.IsFalse(EnemyCueRules.IsSustainActive(Sustain.Sustain, EEnemyState.Normal, false), "페이즈 1(정자) 전투 중에는 그리지 않는다");
                    Assert.IsFalse(Sustain.Anchor.bFollow, "연못에 고정이다 (보스를 따라다니지 않는다)");
                }
            }

            Assert.IsTrue(bFound, "미니보스 1 연출 데이터에 연못 물안개 줄이 없다");
            ParticleSystem System = Mist.GetComponent<ParticleSystem>();
            Assert.IsNotNull(System);
            Assert.LessOrEqual(System.main.maxParticles, 32, "넓은 반투명 판은 겹쳐 그리는 비용이 크다 — 개수 상한 (전투 전 반투명 입자 공통 상한과 같다)");
            Assert.IsNotNull(Mist.GetComponent<LODGroup>(), "멀리서는 그리지 않는다 (거리 컬링)");
            Assert.IsTrue(Mist.TryGetComponent(out ParticleSustainStop Stop), "꺼질 때 한꺼번에 사라진다 (ParticleSustainStop 없음)");
            Assert.That(Stop.FadeOutDuration, Is.InRange(0.5f, 5f), "수명(최대 22초)을 기다리지 않고 몇 초 안에 걷혀야 한다");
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
            // 개발자 "보스 쪽이 더 따뜻하게" — 구역 안 색은 따뜻한 쪽(빨강 > 파랑), 새 에셋 기본값은 흰색(기존 동작 그대로)
            Assert.Greater(Data.ZoneTint.r, Data.ZoneTint.b, "구역 안 색이 따뜻하지 않다");
            Assert.AreEqual(Color.white, ScriptableObject.CreateInstance<ColorZoneData>().ZoneTint, "기본값이 흰색이 아니면 다른 구역의 색이 바뀐다");
        }
    }
}
