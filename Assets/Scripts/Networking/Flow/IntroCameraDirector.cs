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
    }

    // 도입 카메라: 다이얼로그 넓은 구도 → 내 얼굴 → 동료 얼굴 (명세 6-5). 매 프레임 목표를 다시 계산해 숨쉬기 동작을 따라간다.
    public sealed class IntroCameraDirector
    {
        private readonly IntroUiData Data;
        private ThirdPersonFollowCamera Camera;
        private FCameraPose From;
        private FCameraPose Last;
        private EIntroShot Shot;
        private float StartedAt;
        private float Seconds;
        private bool bActive;
        private Transform CachedHeadOwner;
        private Transform CachedHead;
        private Transform CachedHeadOwner2;
        private Transform CachedHead2;

        public IntroCameraDirector(IntroUiData InData)
        {
            Data = InData;
        }

        public EIntroShot CurrentShot => Shot;

        public bool Begin(NetworkPlayer Local, NetworkPlayer Partner)
        {
            if (Camera == null) Camera = Object.FindFirstObjectByType<ThirdPersonFollowCamera>();
            if (Camera == null || Local == null) return false;
            bActive = true;
            Shot = EIntroShot.Wide;
            Last = ComputePose(EIntroShot.Wide, Local, Partner);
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

        public bool bArrived(float Now) => Seconds <= 0f || Now - StartedAt >= Seconds;

        public void Tick(float Now, NetworkPlayer Local, NetworkPlayer Partner)
        {
            if (!bActive || Camera == null || Local == null) return;
            FCameraPose Target = ComputePose(Shot, Local, Partner);
            float Ratio = Seconds > 0f ? (Now - StartedAt) / Seconds : 1f;
            Last = Ratio >= 1f ? Target : BossFinisherRules.Blend(From, Target, Ratio);
            Camera.SetCinematicPose(Last.Position, Last.Rotation, Last.FieldOfView);
        }

        public void Release(NetworkPlayer Local)
        {
            if (!bActive) return;
            bActive = false;
            if (Camera == null) return;
            if (Local != null) Camera.SnapYaw(Local.transform.eulerAngles.y);
            Camera.ReleaseCinematic(Data.ReleaseSeconds);
        }

        private FCameraPose ComputePose(EIntroShot Target, NetworkPlayer Local, NetworkPlayer Partner)
        {
            if (Target == EIntroShot.PartnerFace && Partner != null) return CloseUp(Partner.transform, false);
            if (Target == EIntroShot.MyFace || Target == EIntroShot.PartnerFace) return CloseUp(Local.transform, true);

            Transform Me = Local.transform;
            Vector3 Center = Partner != null ? (Me.position + Partner.transform.position) * 0.5f : Me.position;
            Vector3 Forward = Flat(Me.forward);
            FIntroWideShot Wide = Data.DialogueShot;
            Vector3 Position = Center + Forward * Wide.Distance + Vector3.up * Wide.Height;
            Vector3 LookAt = Center + Vector3.up * Wide.LookHeight;
            return new FCameraPose { Position = Position, Rotation = Quaternion.LookRotation(LookAt - Position, Vector3.up), FieldOfView = Wide.FieldOfView };
        }

        private FCameraPose CloseUp(Transform Owner, bool bMine)
        {
            FIntroCloseUp Shot = Data.CloseUp;
            Vector3 Head = FindHead(Owner) + Vector3.up * Shot.HeightOffset;
            Vector3 Position = Head + Flat(Owner.forward) * Shot.Distance;
            Quaternion Look = Quaternion.LookRotation(Head - Position, Vector3.up);
            // Turning right pushes the face left on screen: my face left, the partner's right (명세 6-8).
            Quaternion Turn = Quaternion.AngleAxis(bMine ? Shot.ScreenYawDegrees : -Shot.ScreenYawDegrees, Vector3.up);
            return new FCameraPose { Position = Position, Rotation = Turn * Look, FieldOfView = Shot.FieldOfView };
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
