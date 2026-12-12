using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02DataTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string IntroPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss02.asset";
        private const string ModelPath = "Assets/Art/Characters/MiniBoss_02/Models/SK_MB2_Yeonhui.fbx";
        private const int P01 = 0, P02 = 1, P03 = 2, P04 = 3, P07 = 6;

        private static FEnemyCombatConfig Config => AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config;

        [Test]
        public void Prefab_ReferencesMiniBoss02DataAndController()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);
            Object Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue;
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath), Data);

            AnimatorController Controller = Prefab.GetComponentInChildren<Animator>().runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller);
            HashSet<string> Triggers = new HashSet<string>();
            foreach (AnimatorControllerParameter Param in Controller.parameters)
            {
                Triggers.Add(Param.name);
            }

            HashSet<string> States = new HashSet<string>();
            foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
            {
                States.Add(Child.state.name);
                if (Triggers.Contains(Child.state.name) && Child.state.name.StartsWith("MB2_"))
                {
                    Assert.IsNotNull(Child.state.motion, $"{Child.state.name}: 클립 없음");
                }
            }

            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                if (string.IsNullOrEmpty(Attack.AnimatorTrigger))
                {
                    continue;
                }

                Assert.IsTrue(Triggers.Contains(Attack.AnimatorTrigger), $"{Attack.Name}: 트리거 {Attack.AnimatorTrigger} 없음");
                Assert.IsTrue(States.Contains(Attack.AnimatorTrigger), $"{Attack.Name}: 상태 {Attack.AnimatorTrigger} 없음");
                Assert.IsNotNull(Attack.Clip, $"{Attack.Name}: 클립 없음");
            }
        }

        [Test]
        public void Prefab_StrikeChainsAreRopeThenFeet()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            SerializedProperty Chains = new SerializedObject(Prefab.GetComponent<EnemyAttackPlayback>()).FindProperty("StrikeChains");
            Assert.AreEqual(3, Chains.arraySize);
            Assert.AreEqual("Sangmo_Root", Chains.GetArrayElementAtIndex(0).objectReferenceValue.name);
            Assert.AreEqual("MB2_FootChain_L", Chains.GetArrayElementAtIndex(1).objectReferenceValue.name);
            Assert.AreEqual("MB2_FootChain_R", Chains.GetArrayElementAtIndex(2).objectReferenceValue.name);
        }

        [Test]
        public void Prefab_UsesFormalModelWithSocketsOnHands()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Animator Model = Prefab.GetComponent<EnemyAnimatorDriver>().Animator;
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), PrefabUtility.GetCorrespondingObjectFromOriginalSource(Model.gameObject));
            Assert.IsTrue(Model.avatar != null && Model.avatar.isValid && Model.avatar.isHuman);
            float Authored = 0f;
            foreach (SkinnedMeshRenderer Each in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Authored = Mathf.Max(Authored, Each.bounds.max.y);
            }

            Assert.AreEqual(Config.BodyHeight, Model.transform.lossyScale.y * Authored, 0.01f, "몸 키가 BodyHeight와 다름");
            Assert.IsNotNull(Model.GetComponent<FootWaterEmitter>(), "클립의 Footstep 이벤트를 받을 컴포넌트가 몸에 없음");

            SerializedObject Trace = new SerializedObject(Prefab.GetComponentInChildren<WeaponTrace>());
            Transform HandR = Model.GetBoneTransform(HumanBodyBones.RightHand);
            Transform HandL = Model.GetBoneTransform(HumanBodyBones.LeftHand);
            AssertSocket(Trace, "BladeBase", "Socket_Chae_Base", HandR);
            AssertSocket(Trace, "BladeTip", "Socket_Chae_Tip", HandR);
            AssertSocket(Trace, "OffHandBladeBase", "Socket_Sogo_EdgeA", HandL);
            AssertSocket(Trace, "OffHandBladeTip", "Socket_Sogo_EdgeB", HandL);

            foreach (SkinnedMeshRenderer Body in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Assert.AreEqual(Body.sharedMesh.subMeshCount, Body.sharedMaterials.Length, Body.name);
                foreach (Material Mat in Body.sharedMaterials)
                {
                    Assert.IsNotNull(Mat, Body.name);
                }
            }
        }

        [Test]
        public void GameLevelScene_HasMiniBoss02InCourtyard()
        {
            string Scene = System.IO.File.ReadAllText("Assets/Scenes/LV_Game_Gyeongbokgung.unity");
            string Guid = AssetDatabase.AssetPathToGUID(PrefabPath);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Scene, "m_SourcePrefab: \\{fileID: \\d+, guid: " + Guid).Count, "미니보스 2 배치 수");
            StringAssert.Contains("value: MiniBoss02_Z05", Scene);
            StringAssert.Contains("m_Name: MiniBoss02_Arena", Scene);
            StringAssert.Contains("m_Name: MiniBoss02_Door_G04", Scene);
            StringAssert.Contains("m_Name: MiniBoss02_StageObjects", Scene);
            StringAssert.Contains("m_Name: Checkpoint_2_AfterMiniBoss2", Scene);
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(Scene, "propertyPath: CheckpointIndexOnDeath\\s+value: 2"), "처치하면 체크포인트 2(CP03)로 바뀌어야 함");

            string DevScene = System.IO.File.ReadAllText("Assets/Scenes/LV_DEV_Gyeongbokgung.unity");
            StringAssert.DoesNotContain(Guid, DevScene, "LV_DEV에는 게임플레이 오브젝트를 두지 않는다 (DEC-065)");
        }

        private static void AssertSocket(SerializedObject Trace, string Field, string Expected, Transform Hand)
        {
            Transform Socket = Trace.FindProperty(Field).objectReferenceValue as Transform;
            Assert.IsNotNull(Socket, $"{Field} 비어 있음");
            Assert.AreEqual(Expected, Socket.name);
            Assert.AreEqual(Hand, Socket.parent, $"{Field}는 {Hand.name} 아래여야 함");
        }

        // 기획 6-3 구간 가중치: 각 구간 합 100 (2.5~6m는 페이즈 2의 P04 15 포함)
        [TestCase(1f, 100f)]
        [TestCase(4f, 100f)]
        [TestCase(10f, 100f)]
        public void BandWeights_SumMatchesDesign(float Distance, float Expected)
        {
            float Sum = 0f;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                foreach (FBossBandWeight Band in Attack.BandWeights)
                {
                    if (Distance >= Band.MinRange && Distance < Band.MaxRange)
                    {
                        Sum += Band.Weight;
                    }
                }
            }

            Assert.AreEqual(Expected, Sum, 0.001f);
        }

        [Test]
        public void Rules_MatchDesign()
        {
            FEnemyCombatConfig C = Config;
            Assert.AreEqual(EBossRuleSet.MiniBoss02, C.Boss.RuleSet);
            Assert.AreEqual(1, C.Boss.Phases.Length);
            Assert.AreEqual(P04, C.Boss.Phases[0].FirstAttackIndex);
            Assert.AreEqual(1, C.Attacks[P04].MinPhase);
            CollectionAssert.AreEquivalent(new[] { P04, P07 }, C.Attacks[P04].BlocksNext);
            for (int I = 0; I <= P07; I++)
            {
                CollectionAssert.Contains(C.Attacks[I].BlocksNext, I, $"{C.Attacks[I].Name}: 같은 행동 연속 금지");
            }

            Assert.Greater(C.WeakPoint.Bones.Length, 1, "약점은 전 보스 공통 무작위 본 (목 고정 폐지)");
        }

        [Test]
        public void PhaseTwoCut_CanBeSkipped_LikeTheIntroCutscene()
        {
            FBossPhaseConfig Phase = Config.Boss.Phases[0];
            Assert.IsTrue(BossPhaseStageRules.Validate(Phase, out string Error), Error);
            Assert.IsTrue(BossPhaseStageRules.IsSkippable(Phase), "페이즈 2 컷도 다른 보스 컷씬처럼 건너뛸 수 있다 (DEC-196)");
            Assert.Less(Phase.SkipAllowedAfter, Phase.TransitionDuration);
            BossIntroData Intro = AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroPath);
            Assert.IsNotNull(Intro, IntroPath);
            Assert.AreEqual(Intro.Config.SkipAllowedAfter, Phase.SkipAllowedAfter, 1e-4f, "등장 컷씬과 같은 시각부터 건너뛸 수 있어야 통일된다");
            Assert.Less(Phase.RelocateSeconds, 0f, "전장을 옮기지 않으므로 건너뛰어도 자리 이동이 없다");
        }

        [Test]
        public void Config_NoUnparryableWarning_DesignUsesMotionSizeOnly()
        {
            Assert.IsNull(Config.UnparryableWarningSprite, "기획 3-1: 패링 불가는 별도 예고 UI 없이 동작 크기로 구분 — 미니보스 2는 반격 불가 경고를 쓰지 않는다 (DEC-155).");
        }

        [Test]
        public void JumpSangmo_HitWindowOnLanding_KeepsTotalDuration()
        {
            FEnemyAttackDefinition A = Config.Attacks[P04];
            Assert.AreEqual(2.6f, A.TotalDuration, 0.001f, "전체 길이를 바꾸면 점프 클립 속도와 착지 시각이 바뀐다.");
            Assert.GreaterOrEqual(A.GetHitStart(0), 1.9f, "기획 \"착지 순간 회피\": 판정은 공중이 아니라 착지에 연다 (DEC-155).");
        }

        [Test]
        public void SangmoAttacks_MatchDesign()
        {
            FEnemyCombatConfig C = Config;
            float[][] Damages =
            {
                new[] { 18f },
                new[] { 21f },
                new[] { 16f }, // 기획 0.8배(24)와 다름 — 쿨타임 0.45초로 3번 나눠 맞아 최대 피해 48은 같다 (DEC-156)
                new[] { 36f, 45f, 45f },
            };

            for (int I = P01; I <= P04; I++)
            {
                FEnemyAttackDefinition A = C.Attacks[I];
                Assert.IsTrue(A.bUsesChain, A.Name);
                Assert.IsTrue(A.bGuardBlocksFirstContact, $"{A.Name}: 첫 접촉 가드");
                Assert.IsNotNull(A.ChainMotion, $"{A.Name}: 상모 움직임");
                Assert.AreEqual(Damages[I].Length, A.ChainParts.Length, A.Name);
                for (int Part = 0; Part < A.ChainParts.Length; Part++)
                {
                    Assert.AreEqual(Part, A.ChainParts[Part].Chain, A.Name);
                    Assert.AreEqual(Damages[I][Part], A.ChainParts[Part].Damage, 0.001f, A.Name);
                }
            }

            CollectionAssert.AreEqual(new[] { false, false, true }, C.Attacks[P01].HitParryable);
        }

        [Test]
        public void SpinSangmo_ShortCooldown_KeepsDesignMaxDamage()
        {
            FEnemyCombatConfig C = Config;
            for (int I = P01; I <= P04; I++)
            {
                if (I == P03) continue;
                Assert.AreEqual(1f, C.Attacks[I].ContactCooldown, 0.001f, C.Attacks[I].Name + ": 기획 피해 쿨타임 1초");
            }

            FEnemyAttackDefinition Spin = C.Attacks[P03];
            Assert.AreEqual(0.45f, Spin.ContactCooldown, 0.001f, "끈이 같은 자리를 약 0.5초마다 지나간다 — 1초면 한 번 걸러 안 맞는다 (DEC-156).");
            // 서 있는 플레이어가 받는 최대 피해: 측정상 한 자리에 3번 (DEC-156). 기획(24 × 2번 = 48)과 같아야 한다
            Assert.AreEqual(48f, Spin.ChainParts[0].Damage * 3f, 0.001f);
        }

        [Test]
        public void Feedback_HasCueSlotPerAttack()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.AreEqual(Config.Attacks.Length, Feedback.AttackCues.Length);
        }
    }
}
