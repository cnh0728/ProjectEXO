using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyCueAnchorTests
    {
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";

        [Test]
        public void ResolveOnBone_InRestPose_MatchesRootFrameOffset()
        {
            Quaternion Root = Quaternion.Euler(0f, 35f, 0f);
            Quaternion Rest = Quaternion.Euler(-82f, 0f, 0f);
            Vector3 Bone = new Vector3(1f, 2f, 3f);
            Vector3 Offset = Root * new Vector3(0f, 0.15f, 0.27f);

            EnemyCueAnchorMath.ResolveOnBone(Bone, Root * Rest, Root, Rest, Offset, out Vector3 Position, out Quaternion Rotation);

            Assert.Less(Vector3.Distance(Bone + Offset, Position), 0.0001f, "기본 자세에서는 예전 계산(뼈 위치 + 루트 기준 오프셋)과 같아야 한다.");
            Assert.Less(Quaternion.Angle(Root, Rotation), 0.01f);
        }

        [Test]
        public void ResolveOnBone_AttachedInAnyPose_EndsAtSamePlaceOnBone()
        {
            Quaternion Root = Quaternion.Euler(0f, -60f, 0f);
            Quaternion Rest = Quaternion.Euler(-82f, 3f, 0f);
            Vector3 Offset = Root * new Vector3(0f, 0.15f, 0.27f);
            Vector3 BonePosition = new Vector3(0f, 3.1f, 0f);

            EnemyCueAnchorMath.ResolveOnBone(BonePosition, Root * Rest, Root, Rest, Offset, out Vector3 RestPosition, out Quaternion RestRotation);
            Vector3 LocalAtRest = Quaternion.Inverse(Root * Rest) * (RestPosition - BonePosition);
            Quaternion LocalRotationAtRest = Quaternion.Inverse(Root * Rest) * RestRotation;

            foreach (Quaternion Pose in new[] { Quaternion.Euler(40f, 0f, 0f), Quaternion.Euler(0f, 90f, 25f), Quaternion.Euler(-70f, 120f, -30f) })
            {
                Quaternion BoneRotation = Root * Pose * Rest;
                EnemyCueAnchorMath.ResolveOnBone(BonePosition, BoneRotation, Root, Rest, Offset, out Vector3 Position, out Quaternion Rotation);
                Vector3 Local = Quaternion.Inverse(BoneRotation) * (Position - BonePosition);
                Assert.Less(Vector3.Distance(LocalAtRest, Local), 0.0001f, Pose.eulerAngles + ": 붙이는 순간의 자세에 따라 뼈 위 자리가 달라졌다.");
                Assert.Less(Quaternion.Angle(LocalRotationAtRest, Quaternion.Inverse(BoneRotation) * Rotation), 0.01f, Pose.eulerAngles + ": 붙이는 순간의 자세에 따라 방향이 달라졌다.");
            }
        }

        [Test]
        public void MiniBoss01JointSnap_BloodPlaysAtEverySnappingBone()
        {
            BossIntroData Intro = AssetDatabase.LoadAssetAtPath<BossIntroData>("Assets/Data/Combat/DA_BossIntro_MiniBoss01.asset");
            Animator Body = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath).GetComponent<EnemyAnimatorDriver>().Animator;
            int Snaps = 0;
            foreach (FBossIntroBeat Beat in Intro.Beats)
            {
                if (Beat == null || Beat.Cue != ProjectEXO.Combat.Core.EEnemyCue.IntroJointSnap) continue;
                Snaps++;
                Assert.IsTrue(Beat.bSnap, "관절 꺾임 연출 박자는 꺾임 박자여야 피가 꺾이는 뼈에서 난다.");
                Assert.IsNotNull(Body.GetBoneTransform(Beat.SnapBone), Beat.SnapBone + ": 보스 모델에 없는 뼈");
            }

            Assert.Greater(Snaps, 0, "관절 꺾임 연출 박자가 없다.");

            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            FEnemyCueEntry Entry = null;
            foreach (FEnemyOneShotCue OneShot in Feedback.OneShots)
            {
                if (OneShot != null && OneShot.Cue == ProjectEXO.Combat.Core.EEnemyCue.IntroJointSnap) Entry = OneShot.Entry;
            }

            Assert.IsNotNull(Entry, "관절 꺾임 연출 줄이 없다.");
            Assert.IsNotNull(Entry.VfxPrefab, "관절 꺾임 피 이펙트가 비었다.");
            Assert.IsTrue(Entry.Anchor.bUseBone, "뼈 기준이어야 꺾이는 뼈로 바꿔 낼 수 있다.");
            Assert.IsEmpty(Entry.VfxPrefab.GetComponentsInChildren<Collider>(true), "연출 프리팹에는 충돌체를 두지 않는다.");
            float Longest = 0f;
            foreach (ParticleSystem Particles in Entry.VfxPrefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                Assert.IsFalse(Particles.main.loop, Particles.name + ": 한 번 터지는 연출은 반복하지 않는다.");
                Longest = Mathf.Max(Longest, Particles.main.duration + Particles.main.startLifetime.constantMax);
            }

            Assert.Greater(Longest, 0f, "피 이펙트에 파티클이 없다.");
            Assert.GreaterOrEqual(Entry.VfxLifetime, Longest, "풀로 돌려보내는 시간이 파티클보다 짧으면 피가 중간에 사라진다.");
        }

        [Test]
        public void MiniBoss01Mask_SizeAndPlace_FitFace()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            FEnemySustainCue MaskCue = null;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain != null && Sustain.Prefab != null && Sustain.Prefab.name == "PF_FX_Temp_Mask") MaskCue = Sustain;
            }

            Assert.IsNotNull(MaskCue, "가면 유지 연출(PF_FX_Temp_Mask)이 없습니다.");
            Assert.IsTrue(MaskCue.Anchor.bUseBone && MaskCue.Anchor.Bone == HumanBodyBones.Head && MaskCue.Anchor.bFollow, "가면은 머리 뼈에 붙어 따라가야 한다.");

            GameObject Instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath), new Vector3(0f, -500f, 0f), Quaternion.identity);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            Mesh Baked = new Mesh();
            try
            {
                foreach (MonoBehaviour M in Instance.GetComponentsInChildren<MonoBehaviour>(true)) M.enabled = false;
                Animator Body = Instance.GetComponent<EnemyAnimatorDriver>().Animator;
                Transform Head = Body.GetBoneTransform(HumanBodyBones.Head);
                var Skins = new System.Collections.Generic.List<SkinnedMeshRenderer>();
                foreach (SkinnedMeshRenderer R in Body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (R.name.Contains("LOD1") || R.name.Contains("LOD2")) continue;
                    if (R.name.Contains("Body") || R.name.Contains("Head")) Skins.Add(R);
                }

                Assert.IsNotEmpty(Skins, "몸·머리 메시를 찾지 못했다 (모델이 바뀌면 이 검사를 맞춘다)");
                var Face = new System.Collections.Generic.List<Vector3>(4096);
                float FrontZ = float.MinValue;
                foreach (SkinnedMeshRenderer Skin in Skins)
                {
                    Skin.BakeMesh(Baked, true);
                    Vector3[] Vertices = Baked.vertices;
                    BoneWeight[] Weights = Skin.sharedMesh.boneWeights;
                    Transform[] Bones = Skin.bones;
                    Matrix4x4 ToWorld = Skin.transform.localToWorldMatrix;
                    for (int V = 0; V < Vertices.Length; V++)
                    {
                        Transform Dominant = Bones[Weights[V].boneIndex0];
                        if (Dominant == null || !Dominant.IsChildOf(Head)) continue;
                        Vector3 P = Instance.transform.InverseTransformPoint(ToWorld.MultiplyPoint3x4(Vertices[V]));
                        Face.Add(P);
                        FrontZ = Mathf.Max(FrontZ, P.z);
                    }
                }

                Assert.IsNotEmpty(Face, "머리 뼈에 붙은 정점이 없다");
                float Scale = Body.transform.lossyScale.y;
                float MinX = float.MaxValue, MaxX = float.MinValue, MinY = float.MaxValue, MaxY = float.MinValue;
                foreach (Vector3 P in Face)
                {
                    if (P.z < FrontZ - 0.05f * Scale) continue;
                    MinX = Mathf.Min(MinX, P.x); MaxX = Mathf.Max(MaxX, P.x); MinY = Mathf.Min(MinY, P.y); MaxY = Mathf.Max(MaxY, P.y);
                }

                float FaceWidth = MaxX - MinX;
                float MaskWidth = 0f;
                foreach (Renderer R in MaskCue.Prefab.GetComponentsInChildren<Renderer>(true)) MaskWidth = Mathf.Max(MaskWidth, R.bounds.size.x);
                Assert.AreEqual(FaceWidth, MaskWidth, FaceWidth * 0.1f, "가면 폭이 얼굴 앞면 폭과 10% 넘게 다르다 — 몸 크기(BodyHeight)를 바꿨으면 PF_FX_Temp_Mask 배율도 맞춘다.");

                Vector3 Center = Instance.transform.InverseTransformPoint(Head.position) + MaskCue.Anchor.Offset;
                Assert.That(Center.x, Is.InRange(MinX, MaxX), "가면 중심이 얼굴 폭 밖에 있다.");
                Assert.That(Center.y, Is.InRange(MinY + (MaxY - MinY) * 0.4f, MaxY), "가면은 얼굴 위쪽(이마~코)을 덮고 턱은 보여야 한다.");
                Assert.That(Center.z, Is.InRange(FrontZ - 0.02f * Scale, FrontZ + 0.06f * Scale), "가면 중심이 얼굴 면에서 떨어져 있다.");
            }
            finally
            {
                Object.DestroyImmediate(Baked);
                Object.DestroyImmediate(Instance);
            }
        }
    }
}
