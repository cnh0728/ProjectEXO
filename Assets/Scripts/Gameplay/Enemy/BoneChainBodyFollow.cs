using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 끈이 머리 본의 자식이라 끈 방향을 정하기 전에 몸을 먼저 움직여야 한다 — BoneChainMotion.Apply가 끈보다 앞서 부른다
    public sealed class BoneChainBodyFollow : MonoBehaviour
    {
        [Tooltip("아래 → 위 순서의 척추 본. 상체 기울기를 본 수로 나눠 준다.")]
        [SerializeField] private Transform[] SpineBones = new Transform[0];
        [Tooltip("목 → 머리 순서. 고개 기울기·돌림을 본 수로 나눠 준다.")]
        [SerializeField] private Transform[] HeadBones = new Transform[0];

        private FChainBodyPose From;
        private FChainBodyPose Last;

        public int SpineCount => SpineBones != null ? SpineBones.Length : 0;
        public int HeadCount => HeadBones != null ? HeadBones.Length : 0;

        public void BeginSwitch()
        {
            From = Last;
        }

        public void Apply(BoneChainMotionData Motion, float MotionTime, float Alpha, Transform Reference)
        {
            FChainBodyPose Target = default;
            if (Motion != null)
            {
                Motion.Evaluate(MotionTime, 0, out float X, out float Y, out float Z);
                Target = ChainBodyFollowRules.Compute(X, Y, Z, Motion.BodyFollow);
            }

            Last = Alpha >= 1f ? Target : FChainBodyPose.Lerp(From, Target, Alpha);
            ApplyPose(Last, Reference);
        }

        public void ApplyPose(FChainBodyPose Pose, Transform Reference)
        {
            Quaternion Basis = Reference.rotation;
            Vector3 Up = Reference.up;
            Tilt(SpineBones, Basis * new Vector3(Pose.SpineX, 0f, Pose.SpineZ), Up, 0f);
            Tilt(HeadBones, Basis * new Vector3(Pose.HeadX, 0f, Pose.HeadZ), Up, Pose.HeadTurn);
        }

        private static void Tilt(Transform[] Bones, Vector3 Toward, Vector3 Up, float Turn)
        {
            if (Bones == null || Bones.Length == 0)
            {
                return;
            }

            float Degrees = Toward.magnitude;
            Quaternion Step = Quaternion.identity;
            if (Degrees > 1e-4f)
            {
                Step = Quaternion.AngleAxis(Degrees / Bones.Length, Vector3.Cross(Up, Toward / Degrees));
            }

            if (Mathf.Abs(Turn) > 1e-4f)
            {
                Step = Step * Quaternion.AngleAxis(Turn / Bones.Length, Up);
            }

            for (int I = 0; I < Bones.Length; I++)
            {
                if (Bones[I] != null)
                {
                    Bones[I].rotation = Step * Bones[I].rotation;
                }
            }
        }
    }
}
