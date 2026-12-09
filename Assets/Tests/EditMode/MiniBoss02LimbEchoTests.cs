using System.Linq;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02LimbEchoTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";

        [Test]
        public void Prefab_EveryExtraArmHasBonesAndAChainRow()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            LimbEcho Echo = Prefab.GetComponent<LimbEcho>();
            Assert.IsNotNull(Echo, "추가 팔은 클립에 동작이 없어 이 컴포넌트가 없으면 굳은 채 몸통만 따라간다");
            Assert.IsNotNull(Echo.EchoData);
            Assert.AreEqual(Echo.EchoData.Chains.Length, Echo.LimbCount, "데이터 줄 수와 팔 수가 다르다");

            Animator Body = Prefab.GetComponentsInChildren<Animator>(false).First(A => A.isHuman);
            Transform[] Human = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(I => Body.GetBoneTransform((HumanBodyBones)I)).Where(T => T != null).ToArray();
            SkinnedMeshRenderer Arms = Prefab.GetComponentsInChildren<SkinnedMeshRenderer>(false).First(M => M.name.EndsWith("XArms"));
            for (int I = 0; I < Echo.LimbCount; I++)
            {
                FLimbEchoBones Limb = Echo.GetLimb(I);
                FLimbEchoChain Chain = Echo.EchoData.Chains[I];
                Assert.IsNotNull(Limb.Upper, Chain.Note);
                Assert.IsNotNull(Limb.Lower, Chain.Note);
                Assert.AreSame(Limb.Upper, Limb.Lower.parent, Chain.Note + ": 아래팔이 위팔의 자식이 아니다");
                CollectionAssert.DoesNotContain(Human, Limb.Upper, Chain.Note + ": Humanoid 뼈를 넣으면 클립과 싸운다");
                CollectionAssert.Contains(Arms.bones, Limb.Upper, Chain.Note + ": 추가 팔 메시가 쓰지 않는 본");
                Assert.IsNotNull(Body.GetBoneTransform(Chain.SourceUpper), Chain.Note);
                Assert.IsNotNull(Body.GetBoneTransform(Chain.SourceLower), Chain.Note);
                Assert.Greater(Chain.SwayPeriod, 0f, Chain.Note);
            }
        }

        [Test]
        public void Prefab_ExtraArmsStayClearOfBodyInEveryClip()
        {
            const float BodyRadius = 0.22f;
            const float AllowedRatio = 0.02f;
            HumanBodyBones[] From = { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
            HumanBodyBones[] To = { HumanBodyBones.Chest, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
            AnimationClip[] Clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Art/Animation/MiniBoss_02/Clips" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>().Where(C => !C.name.StartsWith("__")).ToArray();
            Assert.IsNotEmpty(Clips);

            GameObject Boss = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            try
            {
                Animator Body = Boss.GetComponentsInChildren<Animator>(false).First(A => A.isHuman);
                LimbEcho Echo = Boss.GetComponent<LimbEcho>();
                for (int I = 0; I < Echo.LimbCount; I++)
                {
                    FLimbEchoBones Limb = Echo.GetLimb(I);
                    FLimbEchoChain Chain = Echo.EchoData.Chains[I];
                    Transform Hand = Limb.Lower.GetChild(0);
                    Transform SourceUpper = Body.GetBoneTransform(Chain.SourceUpper);
                    Transform SourceLower = Body.GetBoneTransform(Chain.SourceLower);
                    Quaternion ToAnchor = Quaternion.Inverse(Limb.Upper.parent.rotation);
                    Quaternion SourceUpperRest = ToAnchor * SourceUpper.rotation;
                    Quaternion SourceLowerRest = ToAnchor * SourceLower.rotation;
                    Quaternion UpperRest = ToAnchor * Limb.Upper.rotation;
                    Quaternion LowerRest = ToAnchor * Limb.Lower.rotation;
                    Quaternion Lift = Quaternion.AngleAxis(Chain.LiftDegrees, Chain.SwayAxis.normalized);
                    int Frames = 0;
                    int Inside = 0;
                    foreach (AnimationClip Clip in Clips)
                    {
                        for (float T = 0f; T <= Clip.length; T += 0.1f)
                        {
                            Clip.SampleAnimation(Body.gameObject, Mathf.Max(0f, T - Chain.DelaySeconds));
                            ToAnchor = Quaternion.Inverse(Limb.Upper.parent.rotation);
                            Quaternion UpperDelta = LimbEcho.Delta(ToAnchor * SourceUpper.rotation, SourceUpperRest);
                            Quaternion LowerDelta = LimbEcho.Delta(ToAnchor * SourceLower.rotation, SourceLowerRest);
                            Clip.SampleAnimation(Body.gameObject, T);
                            Quaternion Anchor = Limb.Upper.parent.rotation;
                            Limb.Upper.rotation = Anchor * LimbEcho.Echo(UpperDelta, UpperRest, Chain.Weight, Lift);
                            Limb.Lower.rotation = Anchor * LimbEcho.Echo(LowerDelta, LowerRest, Chain.Weight, Lift);
                            float Nearest = float.MaxValue;
                            for (int S = 0; S < From.Length; S++)
                            {
                                Vector3 A = Body.GetBoneTransform(From[S]).position;
                                Vector3 AB = Body.GetBoneTransform(To[S]).position - A;
                                foreach (Vector3 P in new[] { Limb.Lower.position, Hand.position })
                                {
                                    float U = Mathf.Clamp01(Vector3.Dot(P - A, AB) / AB.sqrMagnitude);
                                    Nearest = Mathf.Min(Nearest, (P - (A + AB * U)).magnitude);
                                }
                            }

                            Frames++;
                            if (Nearest < BodyRadius) Inside++;
                        }
                    }

                    Assert.LessOrEqual((float)Inside / Frames, AllowedRatio, Chain.Note + ": 팔꿈치·손이 몸통·다리 축에서 " + BodyRadius + "m 안으로 들어간 프레임 " + Inside + "/" + Frames);
                }
            }
            finally
            {
                Object.DestroyImmediate(Boss);
            }
        }

        [Test]
        public void Echo_WithNoWeightAndNoSway_KeepsRestPose()
        {
            Quaternion Rest = Quaternion.Euler(10f, 40f, -25f);
            Quaternion Delta = LimbEcho.Delta(Quaternion.Euler(80f, 0f, 30f), Quaternion.Euler(0f, 0f, 10f));
            Assert.Less(Quaternion.Angle(Rest, LimbEcho.Echo(Delta, Rest, 0f, Quaternion.identity)), 0.01f);
        }

        [Test]
        public void Echo_FullWeight_TurnsAsFarAsTheSource()
        {
            Quaternion SourceRest = Quaternion.Euler(0f, 0f, 10f);
            Quaternion SourceNow = Quaternion.Euler(0f, 0f, 70f);
            Quaternion Rest = Quaternion.Euler(0f, 0f, -20f);
            Quaternion Result = LimbEcho.Echo(LimbEcho.Delta(SourceNow, SourceRest), Rest, 1f, Quaternion.identity);
            Assert.AreEqual(60f, Quaternion.Angle(Rest, Result), 0.01f);
        }

        [Test]
        public void Sway_StaysWithinConfiguredDegrees()
        {
            FLimbEchoChain Chain = new FLimbEchoChain { SwayDegrees = 5f, SwayPeriod = 2f };
            for (float T = 0f; T < 4f; T += 0.13f)
            {
                Assert.LessOrEqual(Quaternion.Angle(Quaternion.identity, LimbEcho.ComputeSway(Chain, T)), 5.01f);
            }
        }
    }
}
