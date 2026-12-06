using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossFinisherTests
    {
        private const string FinisherPath = "Assets/Data/Combat/DA_BossFinisher_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string BossControllerPath = "Assets/Animation/Enemy/AC_Enemy_MiniBoss01.controller";
        private const string DeathClipPath = "Assets/Art/Animation/MiniBoss_01/A_MiniBoss01_Death01.anim";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";

        private static BossFinisherData Finisher => AssetDatabase.LoadAssetAtPath<BossFinisherData>(FinisherPath);

        [Test]
        public void StandPose_Melee_StandsInFrontFacingBoss_Ranged_StaysInPlace()
        {
            Vector3 Boss = new Vector3(10f, 0f, 0f);
            Vector3 Killer = new Vector3(4f, 0.5f, 0f);
            BossFinisherRules.GetStandPose(Boss, Killer, Vector3.forward, 1.8f, true, out Vector3 Position, out Quaternion Rotation);
            Assert.AreEqual(8.2f, Position.x, 1e-4f, "보스 중심에서 1.8m");
            Assert.AreEqual(0.5f, Position.y, 1e-4f, "높이는 처치자 그대로");
            Assert.AreEqual(1f, Vector3.Dot(Rotation * Vector3.forward, Vector3.right), 1e-4f, "보스를 본다");

            BossFinisherRules.GetStandPose(Boss, Killer, Vector3.forward, 1.8f, false, out Vector3 Stay, out Quaternion StayRotation);
            Assert.AreEqual(Killer, Stay, "활은 제자리");
            Assert.AreEqual(1f, Vector3.Dot(StayRotation * Vector3.forward, Vector3.right), 1e-4f);

            BossFinisherRules.GetStandPose(Boss, Boss, Vector3.forward, 1.8f, true, out Vector3 Overlap, out _);
            Assert.AreEqual(1.8f, Vector3.Distance(new Vector3(Overlap.x, 0f, Overlap.z), Boss), 1e-4f, "겹쳐 있으면 보스 정면에 세운다");
            Assert.Greater(Overlap.z, 0f);
        }

        [Test]
        public void Timing_ImpactFromClip_OrFallback()
        {
            Assert.AreEqual(0.4f, BossFinisherRules.GetImpactSeconds(null, 0.4f), 1e-4f);
            Assert.AreEqual(0.4f, BossFinisherRules.GetImpactSeconds(new FFinisherAnimation(), 0.4f), 1e-4f, "클립이 없으면 대체 시간");
            Assert.AreEqual(2.8f, BossFinisherRules.GetEndSeconds(0.8f, 2f), 1e-4f);
        }

        [Test]
        public void Shots_PickLatestStarted_ImpactRelative()
        {
            FBossFinisherShot[] Shots =
            {
                new FBossFinisherShot { StartFrom = EFinisherShotStart.FromStart, StartSeconds = 0f },
                new FBossFinisherShot { StartFrom = EFinisherShotStart.FromImpact, StartSeconds = 0f },
            };
            Assert.AreEqual(0, BossFinisherRules.FindActiveShot(Shots, 0.8f, 0.1f));
            Assert.AreEqual(1, BossFinisherRules.FindActiveShot(Shots, 0.8f, 0.8f));
            Assert.AreEqual(-1, BossFinisherRules.FindActiveShot(Shots, 0.8f, -1f));

            FBossFinisherShot Behind = new FBossFinisherShot { YawDegrees = 0f, PitchDegrees = 0f, StartDistance = 5f, EndDistance = 5f };
            FCameraPose Pose = BossFinisherRules.ComputeShotPose(Behind, Vector3.zero, Quaternion.identity, 0f);
            Assert.AreEqual(-5f, Pose.Position.z, 1e-4f, "방위각 0 = 처치자 뒤");
            FBossFinisherShot High = new FBossFinisherShot { PitchDegrees = 30f, StartDistance = 5f, EndDistance = 5f };
            Assert.Greater(BossFinisherRules.ComputeShotPose(High, Vector3.zero, Quaternion.identity, 0f).Position.y, 0f, "양의 피치 = 위에서 내려다봄");
        }

        [Test]
        public void PoseWeight_BlendsInAndOut()
        {
            Assert.AreEqual(0f, FinisherPosePlayer.Evaluate(0f, 2f, 0.1f, 0.3f, -1f), 1e-4f);
            Assert.AreEqual(1f, FinisherPosePlayer.Evaluate(1f, 2f, 0.1f, 0.3f, -1f), 1e-4f);
            Assert.AreEqual(0.5f, FinisherPosePlayer.Evaluate(1.85f, 2f, 0.1f, 0.3f, -1f), 1e-4f, "클립 끝에서 섞여 빠진다");
            Assert.AreEqual(0.5f, FinisherPosePlayer.Evaluate(1.15f, 2f, 0.1f, 0.3f, 1f), 1e-4f, "멈추면 그때부터 빠진다");
        }

        [Test]
        public void MiniBoss01_FinisherData_PrefabWired_NoOldBanner()
        {
            BossFinisherData Data = Finisher;
            Assert.IsNotNull(Data, FinisherPath);
            Assert.IsNull(Data.Banner, "컷씬 뒤에는 옛 배너 대신 퇴마 성공 화면이 뜬다 (UI 명세서 14장, DEC-161)");
            Assert.IsNotNull(Data.Screen);
            Assert.Greater(Data.Shots.Length, 0);
            Assert.That(Data.SlowMotionScale, Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(Data.SlowMotionSeconds, Is.EqualTo(0.8f).Within(1e-4f), "사망 순간 슬로모션 0.8초 후 원속도 복귀");

            GameObject Boss = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            BossFinisherPlayer Player = Boss.GetComponent<BossFinisherPlayer>();
            Assert.IsNotNull(Player, "보스 프리팹에 BossFinisherPlayer");
            Assert.AreSame(Data, Player.FinisherData);
            SerializedObject So = new SerializedObject(Player);
            Assert.IsNotNull(So.FindProperty("AnimatorDriver").objectReferenceValue);
            Assert.IsNotNull(So.FindProperty("Feedback").objectReferenceValue);
            Assert.IsNotNull(Boss.GetComponent<NetworkEnemy>(), "NetworkEnemy가 같은 루트에서 찾는다");
        }

        [Test]
        public void MiniBoss01_DeathState_UsesDeath01Copy_NotLooping()
        {
            AnimationClip Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DeathClipPath);
            Assert.IsNotNull(Clip, DeathClipPath);
            Assert.IsFalse(AnimationUtility.GetAnimationClipSettings(Clip).loopTime, "사망 동작은 한 번만");
            Assert.IsTrue(Clip.isHumanMotion);

            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
            AnimatorState Death = null;
            foreach (ChildAnimatorState State in Controller.layers[0].stateMachine.states)
            {
                if (State.state.name == EnemyAnimatorDriver.DeathTrigger) Death = State.state;
            }

            Assert.IsNotNull(Death);
            Assert.AreSame(Clip, Death.motion);
            Assert.AreEqual(Finisher.PostImpactSeconds, Clip.length, 0.05f, "임팩트 뒤 컷씬 길이 = 사망 클립 길이");
        }

        [Test]
        public void MiniBoss01Controller_GroggyHoldThenClearAndDeath_StaysInDeath()
        {
            UnityEngine.SceneManagement.Scene Preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            GameObject Boss = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath), Preview);
            UnityEngine.Playables.PlayableGraph Graph = UnityEngine.Playables.PlayableGraph.Create("FinisherDeathSim");
            try
            {
                Animator Body = null;
                foreach (Animator Candidate in Boss.GetComponentsInChildren<Animator>(true))
                {
                    if (Candidate.isHuman) Body = Candidate;
                }

                Assert.IsNotNull(Body);
                Graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                UnityEngine.Animations.AnimatorControllerPlayable Controller = UnityEngine.Animations.AnimatorControllerPlayable.Create(Graph,
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BossControllerPath));
                UnityEngine.Animations.AnimationPlayableOutput Output = UnityEngine.Animations.AnimationPlayableOutput.Create(Graph, "Sim", Body);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(Output, Controller);
                Graph.Play();

                Controller.SetBool(EnemyAnimatorDriver.PreFightParameter, false);
                Controller.SetBool(EnemyAnimatorDriver.GroggyParameter, true);
                for (int I = 0; I < 30; I++) Graph.Evaluate(1f / 30f);
                Assert.IsTrue(Controller.GetCurrentAnimatorStateInfo(0).IsName("Groggy"), "피니셔 동안 보스는 휘청 자세로 기다린다");

                Controller.SetBool(EnemyAnimatorDriver.GroggyParameter, false);
                Controller.SetTrigger(EnemyAnimatorDriver.DeathTrigger);
                for (int I = 0; I < 75; I++)
                {
                    Graph.Evaluate(1f / 30f);
                    if (I >= 10)
                    {
                        Assert.IsTrue(Controller.GetCurrentAnimatorStateInfo(0).IsName(EnemyAnimatorDriver.DeathTrigger),
                            $"{(I + 1) / 30f:F2}초: 사망 동작이 끝까지 유지돼야 한다 (bGroggy가 켜져 있으면 AnyState→Groggy가 다시 끊는다)");
                    }
                }
            }
            finally
            {
                Graph.Destroy();
                Object.DestroyImmediate(Boss);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        [Test]
        public void MiniBoss01_DeathEffect_MovedToFinisherImpact()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            bool bHasImpact = false;
            foreach (FEnemyOneShotCue OneShot in Feedback.OneShots)
            {
                if (OneShot == null) continue;
                Assert.AreNotEqual(EEnemyCue.Death, OneShot.Cue, "사망 입자는 막타 임팩트에서 낸다 (Dead 순간이면 피니셔 시작 때 터진다)");
                bHasImpact |= OneShot.Cue == EEnemyCue.FinisherImpact && OneShot.Entry != null && OneShot.Entry.bHasContent;
            }

            Assert.IsTrue(bHasImpact, "FinisherImpact 큐에 연출이 있어야 한다");
        }

        [Test]
        public void PlayerAnimSets_HaveFinisherClip_WithImpactInside()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:PlayerAnimationSetData", new[] { "Assets/Data" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                PlayerAnimationSetData Set = AssetDatabase.LoadAssetAtPath<PlayerAnimationSetData>(Path);
                Assert.IsNotNull(Set.Finisher, Path);
                Assert.IsTrue(Set.Finisher.bHasClip, $"{Path}: 피니셔 클립");
                Assert.IsFalse(Set.Finisher.Clip.isLooping, $"{Path}: 피니셔 클립은 반복하지 않는다");
                Assert.That(Set.Finisher.ImpactNormalizedTime, Is.InRange(0.05f, 0.95f), Path);
            }
        }
    }
}
