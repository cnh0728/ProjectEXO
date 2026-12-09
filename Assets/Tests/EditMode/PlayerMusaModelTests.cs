using NUnit.Framework;
using ProjectEXO.Combat.Core;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class PlayerMusaModelTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/PF_Player.prefab";

        private static FFiveElementValues Values(float Wood, float Fire, float Earth, float Metal, float Water)
        {
            return new FFiveElementValues { Wood = Wood, Fire = Fire, Earth = Earth, Metal = Metal, Water = Water };
        }

        [Test]
        public void ElementTintWeights_HighestDominates_LowestAddsNothing_SumIsOne()
        {
            FFiveElementValues W = ElementTintRules.ComputeWeights(Values(1.4f, 0.9f, 1.1f, 1.2f, 0.95f), 0.35f, 1.5f);

            Assert.Greater(W.Wood, W.Metal);
            Assert.Greater(W.Metal, W.Earth);
            Assert.Greater(W.Earth, W.Water);
            Assert.AreEqual(0f, W.Fire, 1e-6f);
            Assert.AreEqual(1f, W.Wood + W.Fire + W.Earth + W.Metal + W.Water, 1e-5f);
        }

        [Test]
        public void ElementTintWeights_TiedHighest_ShareEqually_AllEqualIsEvenMix()
        {
            FFiveElementValues Tied = ElementTintRules.ComputeWeights(Values(1.2f, 1.2f, 1f, 1f, 1f), 0.35f, 1.5f);
            Assert.AreEqual(0.5f, Tied.Wood, 1e-5f);
            Assert.AreEqual(0.5f, Tied.Fire, 1e-5f);

            FFiveElementValues Even = ElementTintRules.ComputeWeights(Values(1f, 1f, 1f, 1f, 1f), 0.35f, 1.5f);
            Assert.AreEqual(0.2f, Even.Water, 1e-5f);
        }

        [Test]
        public void PlayerPrefab_UsesHumanoidMusa_WithSocketsOnItsBones_AndTintedClothes()
        {
            GameObject Player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(Player);
            Assert.IsNull(Player.transform.Find("TeamMarker"), "머리 위 표시 구는 없어야 한다");

            Animator Model = Player.GetComponentInChildren<Animator>();
            Assert.IsNotNull(Model);
            Assert.AreEqual("SK_Hero_Musa", Model.name);
            Assert.IsTrue(Model.avatar != null && Model.avatar.isHuman);

            Component Equipment = Player.GetComponent("PlayerEquipment");
            var EquipmentSo = new SerializedObject(Equipment);
            Assert.AreSame(Model.GetBoneTransform(HumanBodyBones.RightHand), EquipmentSo.FindProperty("HandSocket").objectReferenceValue);
            Assert.AreSame(Model.GetBoneTransform(HumanBodyBones.LeftHand), EquipmentSo.FindProperty("OffHandSocket").objectReferenceValue);

            var PlayerSo = new SerializedObject(Player.GetComponent("NetworkPlayer"));
            Assert.IsNotNull(PlayerSo.FindProperty("ElementTint").objectReferenceValue);
            SerializedProperty Tints = PlayerSo.FindProperty("TintRenderers");
            Assert.Greater(Tints.arraySize, 0);
            for (int I = 0; I < Tints.arraySize; I++)
            {
                var Target = Tints.GetArrayElementAtIndex(I).objectReferenceValue as Renderer;
                Assert.IsNotNull(Target);
                Assert.IsTrue(Target.transform.IsChildOf(Model.transform));
                Assert.IsTrue(Target.sharedMaterial.HasProperty("_TintColor"), Target.name + " 재질이 Tint Mask 셰이더가 아니다");
            }
        }

        [Test]
        public void CrouchBlendClips_TorsoLeansAbout20DegreesWithHandsInFront()
        {
            var Controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animation/Player/AC_Player.controller");
            UnityEditor.Animations.BlendTree Crouch = null;
            foreach (UnityEditor.Animations.ChildAnimatorState State in Controller.layers[0].stateMachine.states)
            {
                if (State.state.name == "Crouch")
                {
                    Crouch = State.state.motion as UnityEditor.Animations.BlendTree;
                }
            }

            Assert.IsNotNull(Crouch);
            Animator ModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponentInChildren<Animator>();
            UnityEngine.SceneManagement.Scene Preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            GameObject Model = Object.Instantiate(ModelPrefab.gameObject);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(Model, Preview);
            Animator Body = Model.GetComponent<Animator>();
            var Handler = new HumanPoseHandler(Body.avatar, Model.transform);
            try
            {
                foreach (UnityEditor.Animations.ChildMotion Child in Crouch.children)
                {
                    float Lean = AverageTorsoLean((AnimationClip)Child.motion, Handler, Body, out float HandsForward);
                    Assert.AreEqual(20f, Lean, 5f, Child.motion.name + " 상체 기울기");
                    Assert.Greater(HandsForward, 0f, Child.motion.name + " 손이 골반보다 앞");
                }
            }
            finally
            {
                Handler.Dispose();
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        private static float AverageTorsoLean(AnimationClip Clip, HumanPoseHandler Handler, Animator Body, out float HandsForward)
        {
            var Curves = new System.Collections.Generic.Dictionary<string, AnimationCurve>();
            foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(Clip))
            {
                Curves[Binding.propertyName] = AnimationUtility.GetEditorCurve(Clip, Binding);
            }

            float Sum = 0f;
            float HandSum = 0f;
            int Count = 0;
            for (float T = 0f; T <= Clip.length; T += 0.1f)
            {
                var Pose = new HumanPose { muscles = new float[HumanTrait.MuscleCount] };
                Pose.bodyPosition = new Vector3(Curves["RootT.x"].Evaluate(T), Curves["RootT.y"].Evaluate(T), Curves["RootT.z"].Evaluate(T));
                Pose.bodyRotation = new Quaternion(Curves["RootQ.x"].Evaluate(T), Curves["RootQ.y"].Evaluate(T), Curves["RootQ.z"].Evaluate(T), Curves["RootQ.w"].Evaluate(T)).normalized;
                for (int I = 0; I < HumanTrait.MuscleCount; I++)
                {
                    if (Curves.TryGetValue(HumanTrait.MuscleName[I], out AnimationCurve Muscle))
                    {
                        Pose.muscles[I] = Muscle.Evaluate(T);
                    }
                }

                Handler.SetHumanPose(ref Pose);
                Vector3 Torso = Body.GetBoneTransform(HumanBodyBones.Neck).position - Body.GetBoneTransform(HumanBodyBones.Hips).position;
                Sum += Vector3.Angle(Vector3.up, Torso) * Mathf.Sign(Vector3.Dot(Torso, Vector3.forward));
                Vector3 Hips = Body.GetBoneTransform(HumanBodyBones.Hips).position;
                HandSum += (Body.GetBoneTransform(HumanBodyBones.LeftHand).position.z + Body.GetBoneTransform(HumanBodyBones.RightHand).position.z) * 0.5f - Hips.z;
                Count++;
            }

            HandsForward = HandSum / Count;
            return Sum / Count;
        }
    }
}
