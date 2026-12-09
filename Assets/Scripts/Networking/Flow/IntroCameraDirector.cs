using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    public enum EIntroShot : byte
    {
        Wide,
        MyFace,
        PartnerFace,
        Fixed,
    }

    // 인트로 카메라: 고정 컷(침전 컷, 앞으로 다가가기 포함)·내 얼굴·동료 얼굴 사이를 끊거나 이어서 옮긴다 (인트로 기획안, 명세 6-5). 매 프레임 목표를 다시 계산해 숨쉬기 동작을 따라간다.
    public sealed class IntroCameraDirector
    {
        private readonly IntroUiData Data;
        private ThirdPersonFollowCamera Camera;
        private Transform MyBody;
        private Transform MyHead;
        private Transform PartnerBody;
        private Transform PartnerHead;
        private FCameraPose From;
        private FCameraPose Last;
        private FCameraPose FixedFrom;
        private FCameraPose FixedTo;
        private EIntroShot Shot;
        private float StartedAt;
        private float Seconds;
        private float FixedStartedAt;
        private float FixedSeconds;
        private bool bActive;
        private Transform CachedHeadOwner;
        private Transform CachedHead;
        private Transform CachedHeadOwner2;
        private Transform CachedHead2;

        public IntroCameraDirector(IntroUiData InData)
        {
            Data = InData;
        }

        // Heads may be null: the humanoid head bone (or a fixed height) is used instead.
        public void SetFaces(Transform InMyBody, Transform InMyHead, Transform InPartnerBody, Transform InPartnerHead)
        {
            MyBody = InMyBody;
            MyHead = InMyHead;
            PartnerBody = InPartnerBody;
            PartnerHead = InPartnerHead;
        }

        public bool Begin()
        {
            if (Camera == null) Camera = Object.FindFirstObjectByType<ThirdPersonFollowCamera>();
            if (Camera == null || MyBody == null) return false;
            bActive = true;
            Shot = EIntroShot.Wide;
            Last = ComputePose(EIntroShot.Wide, 0f);
            From = Last;
            StartedAt = 0f;
            Seconds = 0f;
            Camera.SetCinematicPose(Last.Position, Last.Rotation, Last.FieldOfView);
            return true;
        }

        public void MoveTo(EIntroShot Target, float Now, float BlendSeconds)
        {
            From = Last;
            Shot = Target;
            StartedAt = Now;
            Seconds = BlendSeconds;
        }

        // Hard cut to a fixed shot that drifts from Start to End over PushSeconds.
        public void CutTo(FCameraPose Start, FCameraPose End, float PushSeconds, float Now)
        {
            Shot = EIntroShot.Fixed;
            FixedFrom = Start;
            FixedTo = End;
            FixedStartedAt = Now;
            FixedSeconds = PushSeconds;
            From = Start;
            Last = Start;
            StartedAt = Now;
            Seconds = 0f;
            if (bActive && Camera != null) Camera.SetCinematicPose(Last.Position, Last.Rotation, Last.FieldOfView);
        }

        public void MoveToFixed(FCameraPose Target, float Now, float BlendSeconds)
        {
            From = Last;
            Shot = EIntroShot.Fixed;
            FixedFrom = Target;
            FixedTo = Target;
            FixedSeconds = 0f;
            StartedAt = Now;
            Seconds = BlendSeconds;
        }

        public bool bArrived(float Now) => Seconds <= 0f || Now - StartedAt >= Seconds;

        public void Tick(float Now)
        {
            if (!bActive || Camera == null || MyBody == null) return;
            FCameraPose Target = ComputePose(Shot, Now);
            float Ratio = Seconds > 0f ? (Now - StartedAt) / Seconds : 1f;
            Last = Ratio >= 1f ? Target : BossFinisherRules.Blend(From, Target, Ratio);
            Camera.SetCinematicPose(Last.Position, Last.Rotation, Last.FieldOfView);
        }

        public void Release(Transform Owner, float BlendSeconds)
        {
            if (!bActive) return;
            bActive = false;
            if (Camera == null) return;
            if (Owner != null) Camera.SnapYaw(Owner.eulerAngles.y);
            Camera.ReleaseCinematic(BlendSeconds);
        }

        public static FCameraPose StagePose(Transform Stage, Vector3 LocalPosition, Vector3 LocalLookAt, float FieldOfView)
        {
            Vector3 Position = Stage.TransformPoint(LocalPosition);
            Vector3 LookAt = Stage.TransformPoint(LocalLookAt);
            return new FCameraPose { Position = Position, Rotation = Quaternion.LookRotation(LookAt - Position, Vector3.up), FieldOfView = FieldOfView };
        }

        private FCameraPose ComputePose(EIntroShot Target, float Now)
        {
            if (Target == EIntroShot.Fixed)
            {
                float Push = FixedSeconds > 0f ? Mathf.Clamp01((Now - FixedStartedAt) / FixedSeconds) : 1f;
                return BossFinisherRules.Blend(FixedFrom, FixedTo, Push);
            }

            if (Target == EIntroShot.PartnerFace && PartnerBody != null) return CloseUp(PartnerBody, PartnerHead, false);
            if (Target == EIntroShot.MyFace || Target == EIntroShot.PartnerFace) return CloseUp(MyBody, MyHead, true);

            Vector3 Center = PartnerBody != null ? (MyBody.position + PartnerBody.position) * 0.5f : MyBody.position;
            Vector3 Forward = Flat(MyBody.forward);
            FIntroWideShot Wide = Data.DialogueShot;
            Vector3 Position = Center + Forward * Wide.Distance + Vector3.up * Wide.Height;
            Vector3 LookAt = Center + Vector3.up * Wide.LookHeight;
            return new FCameraPose { Position = Position, Rotation = Quaternion.LookRotation(LookAt - Position, Vector3.up), FieldOfView = Wide.FieldOfView };
        }

        private FCameraPose CloseUp(Transform Owner, Transform HeadBone, bool bMine)
        {
            FIntroCloseUp Spec = Data.CloseUp;
            Vector3 Head = (HeadBone != null ? HeadBone.position : FindHead(Owner)) + Vector3.up * Spec.HeightOffset;
            Vector3 Position = Head + Flat(Owner.forward) * Spec.Distance;
            Quaternion Look = Quaternion.LookRotation(Head - Position, Vector3.up);
            // Turning right pushes the face left on screen: my face left, the partner's right (명세 6-8).
            Quaternion Turn = Quaternion.AngleAxis(bMine ? Spec.ScreenYawDegrees : -Spec.ScreenYawDegrees, Vector3.up);
            return new FCameraPose { Position = Position, Rotation = Turn * Look, FieldOfView = Spec.FieldOfView };
        }

        private Vector3 FindHead(Transform Owner)
        {
            Transform Head = null;
            if (Owner == CachedHeadOwner) Head = CachedHead;
            else if (Owner == CachedHeadOwner2) Head = CachedHead2;
            else
            {
                Animator Body = Owner.GetComponentInChildren<Animator>();
                Head = Body != null && Body.isHuman ? Body.GetBoneTransform(HumanBodyBones.Head) : null;
                if (CachedHeadOwner == null) { CachedHeadOwner = Owner; CachedHead = Head; }
                else { CachedHeadOwner2 = Owner; CachedHead2 = Head; }
            }

            return Head != null ? Head.position : Owner.position + Vector3.up * Data.FallbackHeadHeight;
        }

        private static Vector3 Flat(Vector3 Direction)
        {
            Direction.y = 0f;
            return Direction.sqrMagnitude > 0.0001f ? Direction.normalized : Vector3.forward;
        }
    }
}
