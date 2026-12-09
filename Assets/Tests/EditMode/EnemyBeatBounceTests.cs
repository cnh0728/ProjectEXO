using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyBeatBounceTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";

        [Test]
        public void MiniBoss02Prefab_BeatBounce_HasAnimatorDataAndAdditiveLayer()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyBeatBounce Bounce = Prefab.GetComponent<EnemyBeatBounce>();
            Assert.IsNotNull(Bounce);
            SerializedObject So = new SerializedObject(Bounce);
            Animator Target = So.FindProperty("TargetAnimator").objectReferenceValue as Animator;
            Assert.IsNotNull(Target, "TargetAnimator");
            Assert.IsNotNull(Bounce.BeatData, "Data");
            Assert.Greater(Bounce.BeatData.EnragedBpm, Bounce.BeatData.Bpm, "격앙 장단이 평소보다 빨라야 한다 (기획: 빨라지는 굿 장단).");

            AnimatorController Controller = Target.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller);
            AnimatorControllerLayer Layer = System.Array.Find(Controller.layers, L => L.name == EnemyBeatBounce.LayerName);
            Assert.IsNotNull(Layer, "덧입힘 층이 없다.");
            Assert.AreEqual(AnimatorLayerBlendingMode.Additive, Layer.blendingMode);
            AnimatorState State = Layer.stateMachine.defaultState;
            Assert.IsNotNull(State != null ? State.motion : null, "들썩임 클립이 비어 있다.");
            Assert.IsTrue(State.speedParameterActive);
            Assert.AreEqual(EnemyBeatBounce.SpeedParameter, State.speedParameter);
            Assert.IsTrue(System.Array.Exists(Controller.parameters, P => P.name == EnemyBeatBounce.SpeedParameter));
            Assert.AreEqual(2f * 60f / Bounce.BeatData.ClipBpm, ((AnimationClip)State.motion).length, 0.02f, "클립 한 바퀴는 ClipBpm 기준 2박이어야 한다.");
        }

        [Test]
        public void Offsets_OnTheBeat_DeepestAndBetweenBeats_Standing()
        {
            EnemyBeatRules.Offsets(0f, out float DipOn, out float SwayOn);
            EnemyBeatRules.Offsets(0.5f, out float DipOff, out float SwayOff);
            EnemyBeatRules.Offsets(1.5f, out _, out float SwayBack);
            Assert.AreEqual(1f, DipOn, 1e-4f);
            Assert.AreEqual(0f, DipOff, 1e-4f);
            Assert.AreEqual(0f, SwayOn, 1e-4f);
            Assert.AreEqual(1f, SwayOff, 1e-4f);
            Assert.AreEqual(-1f, SwayBack, 1e-4f);
        }

        [Test]
        public void SolveKnee_KeepsBoneLengthsAndBendsTowardHint()
        {
            Vector3 Root = new Vector3(0f, 1f, 0f);
            Vector3 Target = new Vector3(0.1f, 0.1f, 0f);
            Vector3 Hint = new Vector3(0f, 0.5f, 0.3f);
            Vector3 Knee = EnemyBeatRules.SolveKnee(Root, Target, Hint, 0.5f, 0.5f);
            Assert.AreEqual(0.5f, Vector3.Distance(Root, Knee), 1e-3f, "허벅지 길이");
            Assert.AreEqual(0.5f, Vector3.Distance(Knee, Target), 1e-3f, "정강이 길이");
            Assert.Greater(Knee.z, 0f, "무릎은 지금 굽은 쪽(앞)으로 굽어야 한다.");
        }

        [Test]
        public void SolveKnee_TargetOutOfReach_StraightensWithoutNaN()
        {
            Vector3 Knee = EnemyBeatRules.SolveKnee(Vector3.up * 2f, Vector3.zero, new Vector3(0f, 1f, 0.2f), 0.5f, 0.5f);
            Assert.IsFalse(float.IsNaN(Knee.x) || float.IsNaN(Knee.y) || float.IsNaN(Knee.z));
            Assert.AreEqual(0.5f, Vector3.Distance(Vector3.up * 2f, Knee), 1e-2f);
        }

        [Test]
        public void MiniBoss02Controller_PreFight_LoopsInStepWithRopeAndBeat()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EnemyBeatBounce Bounce = Prefab.GetComponent<EnemyBeatBounce>();
            Animator Target = new SerializedObject(Bounce).FindProperty("TargetAnimator").objectReferenceValue as Animator;
            AnimatorController Controller = Target.runtimeAnimatorController as AnimatorController;
            Assert.IsTrue(System.Array.Exists(Controller.parameters, P => P.name == EnemyAnimatorDriver.PreFightParameter), "드라이버가 켜는 파라미터가 없다.");
            ChildAnimatorState Found = System.Array.Find(Controller.layers[0].stateMachine.states, S => S.state.name == "PreFight");
            AnimationClip Clip = Found.state != null ? Found.state.motion as AnimationClip : null;
            Assert.IsNotNull(Clip, "전투 전 상태에 클립이 없다.");
            Assert.IsTrue(Clip.isLooping);
            float Bars = Clip.length / (4f * 60f / Bounce.BeatData.Bpm);
            Assert.GreaterOrEqual(Mathf.RoundToInt(Bars), 1);
            Assert.AreEqual(Mathf.Round(Bars), Bars, 0.01f, "4박의 정수 배여야 반복할 때 들썩임과 박이 맞는다.");

            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss02.asset");
            float RopeTurns = Clip.length / Data.Config.ChainMotionPreFight.Duration;
            Assert.AreEqual(Mathf.Round(RopeTurns), RopeTurns, 0.01f, "클립 길이가 끈 한 바퀴의 정수 배가 아니면 반복할 때 끈이 튄다.");
        }

        [Test]
        public void MiniBoss02Controller_GroggyAndDeath_StopTheBeat()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Animator Target = new SerializedObject(Prefab.GetComponent<EnemyBeatBounce>()).FindProperty("TargetAnimator").objectReferenceValue as Animator;
            AnimatorController Controller = Target.runtimeAnimatorController as AnimatorController;
            foreach (string Name in new[] { "Groggy", "Death" })
            {
                ChildAnimatorState Found = System.Array.Find(Controller.layers[0].stateMachine.states, S => S.state.name == Name);
                Assert.IsNotNull(Found.state, Name);
                Assert.AreEqual(EnemyBeatBounce.StopStateTag, Found.state.tag, Name);
            }
        }

        [Test]
        public void MiniBoss02Feedback_PhaseTwo_SpeedsUpTheBeat()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            bool bFound = false;
            foreach (FEnemySustainCue Cue in Feedback.Sustains)
            {
                if (Cue == null || Cue.Prefab == null || Cue.Prefab.GetComponent<EnemyBeatTempoSustain>() == null) continue;
                bFound = true;
                Assert.IsTrue(Cue.Anchor.bFollow, "따라가기가 꺼져 있으면 보스 아래에 붙지 않아 EnemyBeatBounce를 못 찾는다.");
            }

            Assert.IsTrue(bFound, "장단 빠르기 유지 연출 줄이 없다.");
        }
    }
}
