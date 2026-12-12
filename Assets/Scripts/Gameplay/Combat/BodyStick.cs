using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [Serializable]
    public struct FBodyStickConfig
    {
        [Tooltip("켜면 몸에 맞았을 때 사라지지 않고 가장 가까운 뼈에 꽂혀 함께 움직인다. 화살처럼 꽂히는 투사체만 켠다.")]
        public bool bEnabled;
        [Tooltip("촉이 표면 안으로 들어가는 깊이(m). 몸과 벽에 같이 쓴다.")]
        public float HeadDepth;
        [Tooltip("몸통·머리 뼈에서 살 표면까지 두께(m, 사람 크기 기준). 적 크기에 맞춰 자동으로 커진다.")]
        public float TorsoRadius;
        [Tooltip("팔다리 뼈에서 살 표면까지 두께(m, 사람 크기 기준).")]
        public float LimbRadius;
    }

    // 피격 캡슐은 실제 몸보다 커서 닿은 지점에 그대로 두면 화살이 허공에 뜬다. 날아온 선에서 가장 가까운 뼈를 찾아 그 표면에 촉을 맞춘다.
    // shortcut: 몸 표면을 뼈 둘레 두께로 어림한다, 큰 치마·갑옷에서 어색하면 스킨 메시에 광선을 쏴 정확한 표면을 쓴다
    public static class BodyStick
    {
        private static readonly (HumanBodyBones From, HumanBodyBones To, bool bTorso)[] Segments =
        {
            (HumanBodyBones.Hips, HumanBodyBones.Spine, true),
            (HumanBodyBones.Spine, HumanBodyBones.Neck, true),
            (HumanBodyBones.Head, HumanBodyBones.Head, true),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, false),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, false),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, false),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, false),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, false),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, false),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, false),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, false),
        };

        public static bool TryResolve(Transform Body, Vector3 Origin, Vector3 Direction, in FBodyStickConfig Config, out Transform Bone, out Vector3 Tip)
        {
            Bone = null;
            Tip = Origin;
            Animator Model = Body != null ? Body.GetComponentInChildren<Animator>() : null;
            if (Model == null || !Model.isHuman)
            {
                return false;
            }

            float Scale = Model.humanScale * Model.transform.lossyScale.y;
            float BestGap = float.MaxValue;
            for (int I = 0; I < Segments.Length; I++)
            {
                Transform From = Model.GetBoneTransform(Segments[I].From);
                Transform To = Model.GetBoneTransform(Segments[I].To);
                if (From == null)
                {
                    continue;
                }

                float Radius = (Segments[I].bTorso ? Config.TorsoRadius : Config.LimbRadius) * Scale;
                Vector3 OnBone = ClosestOnSegmentToLine(From.position, To != null ? To.position : From.position, Origin, Direction);
                float Gap = Vector3.Cross(OnBone - Origin, Direction).magnitude - Radius;
                if (Gap < BestGap)
                {
                    BestGap = Gap;
                    Bone = From;
                    Tip = TipOnSurface(OnBone, Radius, Origin, Direction, Config.HeadDepth);
                }
            }

            return Bone != null;
        }

        // 선이 몸을 비껴가면 몸 쪽으로 당겨 꽂고, 어디에 꽂혀도 촉은 표면에서 HeadDepth만큼만 들어간다
        public static Vector3 TipOnSurface(Vector3 Center, float Radius, Vector3 Origin, Vector3 Direction, float HeadDepth)
        {
            Vector3 Side = Origin + Direction * Vector3.Dot(Center - Origin, Direction) - Center;
            Side = Vector3.ClampMagnitude(Side, Radius * 0.6f);
            float HalfChord = Mathf.Sqrt(Mathf.Max(0f, Radius * Radius - Side.sqrMagnitude));
            return Center + Side - Direction * (HalfChord - HeadDepth);
        }

        private static Vector3 ClosestOnSegmentToLine(Vector3 A, Vector3 B, Vector3 Origin, Vector3 Direction)
        {
            Vector3 Segment = Vector3.ProjectOnPlane(B - A, Direction);
            float LengthSqr = Segment.sqrMagnitude;
            float T = LengthSqr > 0.000001f ? Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(Origin - A, Direction), Segment) / LengthSqr) : 0f;
            return Vector3.Lerp(A, B, T);
        }
    }
}
