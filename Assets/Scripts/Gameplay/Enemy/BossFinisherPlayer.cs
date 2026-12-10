using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class BossFinisherPlayer : MonoBehaviour, IKillFinisherPresenter
    {
        [SerializeField] private BossFinisherData Data;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private EnemyFeedbackPlayer Feedback;

        private readonly FinisherPosePlayer KillerPose = new FinisherPosePlayer();
        private ThirdPersonFollowCamera FollowCamera;
        private IKillFinisherActor Killer;
        private Transform KillerChest;
        private bool bRunning;
        private bool bImpactDone;
        private bool bLocked;
        private bool bScreenHeld;
        private bool bFar;
        private bool bBannerShown;
        private float StartTime;
        private float ImpactSeconds;
        private float EndSeconds;
        private int ActiveShot = -1;
        private FCameraPose FromPose;
        private FCameraPose LastPose;

        public BossFinisherData FinisherData => Data;
        public bool bIsRunning => bRunning;
        public bool bHasImpacted => bImpactDone;
        public float Elapsed => bRunning ? Time.time - StartTime : 0f;
        public float ImpactTime => ImpactSeconds;
        public float EndTime => EndSeconds;
        public bool bKillerPoseActive => KillerPose.bIsPlaying;
        public bool bHasShownBanner => bBannerShown;

        public event Action Finished;

        private void Reset()
        {
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            Feedback = GetComponent<EnemyFeedbackPlayer>();
        }

        private void Awake()
        {
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            if (Feedback == null) Feedback = GetComponent<EnemyFeedbackPlayer>();
        }

        public bool TryPlayFinisher(IKillFinisherActor InKiller)
        {
            if (Data == null)
            {
                Debug.LogError($"[BossFinisherPlayer] {name}: 피니셔 데이터가 비어 있다.", this);
                return false;
            }

            if (bRunning)
            {
                return true;
            }

            Killer = InKiller != null && InKiller.Root != null ? InKiller : null;
            FFinisherAnimation Finisher = Killer != null ? Killer.Finisher : null;
            Animator KillerBody = Killer != null ? Killer.BodyAnimator : null;
            bool bHasMotion = Finisher != null && Finisher.bHasClip && KillerBody != null;
            KillerChest = KillerBody != null && KillerBody.isHuman ? KillerBody.GetBoneTransform(HumanBodyBones.Chest) : null;

            ImpactSeconds = BossFinisherRules.GetImpactSeconds(bHasMotion ? Finisher : null, Data.FallbackImpactSeconds);
            EndSeconds = BossFinisherRules.GetEndSeconds(ImpactSeconds, Data.PostImpactSeconds);
            StartTime = Time.time;
            bRunning = true;
            bImpactDone = false;
            ActiveShot = -1;

            GameplayInputLock.Acquire(Data.LockCoastSeconds);
            GameplayInputLock.SkipPressed += OnSkipPressed;
            bLocked = true;
            CinematicScreen.Begin(Data.Screen);
            CinematicScreen.SetLocalSkip(true);
            bScreenHeld = true;
            LocalUiFocus.SetInventoryOpen(false);

            if (AnimatorDriver != null) AnimatorDriver.SetGroggy(true);

            if (Killer != null && Killer.bIsLocallyControlled)
            {
                BossFinisherRules.GetStandPose(transform.position, Killer.Root.position, transform.forward, Data.MeleeStandDistance,
                    bHasMotion && Finisher.bApproachTarget, out Vector3 StandPosition, out Quaternion StandRotation);
                Killer.PlaceForFinisher(StandPosition, StandRotation);
            }

            if (bHasMotion)
            {
                KillerPose.Play(KillerBody, Finisher.Clip, Finisher.PlaybackSpeed, Finisher.BlendInSeconds, Finisher.BlendOutSeconds);
            }

            if (FollowCamera == null)
            {
                FollowCamera = FindFirstObjectByType<ThirdPersonFollowCamera>();
            }

            bFar = FollowCamera != null && Vector3.Distance(FollowCamera.FollowPosition, transform.position) > Data.FarCutDistance;

            if (ImpactSeconds <= 0f)
            {
                PlayImpact(true);
            }

            return true;
        }

        private void Update()
        {
            KillerPose.Tick(Time.deltaTime);
            if (!bRunning)
            {
                return;
            }

            float Now = Time.time - StartTime;
            if (!bImpactDone && Now >= ImpactSeconds)
            {
                PlayImpact(true);
            }

            if (Now >= EndSeconds)
            {
                Finish(true);
            }
        }

        private void LateUpdate()
        {
            if (!bRunning || FollowCamera == null || Data.Shots == null || Data.Shots.Length == 0)
            {
                return;
            }

            float Now = Time.time - StartTime;
            int Index = BossFinisherRules.FindActiveShot(Data.Shots, ImpactSeconds, Now);
            if (Index < 0)
            {
                return;
            }

            FBossFinisherShot Shot = Data.Shots[Index];
            Quaternion Basis = GetBasis();
            float ShotStart = BossFinisherRules.GetShotStartTime(Shot, ImpactSeconds);
            FCameraPose Target = BossFinisherRules.ComputeShotPose(Shot, GetAnchor(Shot, Basis), Basis, (Now - ShotStart) / Shot.DurationSeconds);

            if (Index != ActiveShot)
            {
                bool bFirst = ActiveShot < 0;
                ActiveShot = Index;
                FromPose = bFirst
                    ? (bFar ? Target : new FCameraPose { Position = FollowCamera.FollowPosition, Rotation = FollowCamera.FollowRotation, FieldOfView = FollowCamera.FollowFieldOfView })
                    : LastPose;
            }

            float BlendRatio = Shot.BlendSeconds > 0f ? (Now - ShotStart) / Shot.BlendSeconds : 1f;
            FCameraPose Pose = BlendRatio >= 1f ? Target : BossFinisherRules.Blend(FromPose, Target, BlendRatio);
            LastPose = Pose;
            FollowCamera.SetCinematicPose(Pose.Position, Pose.Rotation, Pose.FieldOfView);
        }

        private Quaternion GetBasis()
        {
            Vector3 KillerPosition = Killer != null && Killer.Root != null ? Killer.Root.position : transform.position + transform.forward;
            Vector3 Direction = BossFinisherRules.GetFlatDirection(KillerPosition, transform.position, -transform.forward);
            return Quaternion.LookRotation(Direction, Vector3.up);
        }

        private Vector3 GetAnchor(FBossFinisherShot Shot, Quaternion Basis)
        {
            Vector3 BossPoint = GetBossPoint(Shot.BossBone);
            Vector3 KillerPoint = KillerChest != null ? KillerChest.position : Killer != null && Killer.Root != null ? Killer.Root.position : BossPoint;
            Vector3 Point = Shot.Focus == EFinisherShotFocus.Boss ? BossPoint
                : Shot.Focus == EFinisherShotFocus.Killer ? KillerPoint
                : (BossPoint + KillerPoint) * 0.5f;
            return Point + Basis * Shot.LookOffset;
        }

        private Vector3 GetBossPoint(HumanBodyBones Bone)
        {
            Animator Body = AnimatorDriver != null ? AnimatorDriver.Animator : null;
            Transform BoneTransform = Body != null && Body.isHuman ? Body.GetBoneTransform(Bone) : null;
            return BoneTransform != null ? BoneTransform.position : transform.position;
        }

        private void PlayImpact(bool bWithSlowMotion)
        {
            bImpactDone = true;
            if (AnimatorDriver != null)
            {
                AnimatorDriver.SetGroggy(false);
                AnimatorDriver.PlayDeath();
            }
            if (Feedback != null) Feedback.PlayCue(EEnemyCue.FinisherImpact);
            if (bWithSlowMotion) SlowMotion.Begin(Data.SlowMotionScale, Data.SlowMotionSeconds);
        }

        private void OnSkipPressed()
        {
            if (!bRunning)
            {
                return;
            }

            if (!bImpactDone)
            {
                PlayImpact(false);
            }

            SlowMotion.Cancel();
            Finish(true);
        }

        private void Finish(bool bShowBanner)
        {
            if (!bRunning)
            {
                return;
            }

            bRunning = false;
            KillerPose.Stop();

            if (bLocked)
            {
                bLocked = false;
                GameplayInputLock.SkipPressed -= OnSkipPressed;
                GameplayInputLock.Release();
            }

            if (bScreenHeld)
            {
                bScreenHeld = false;
                CinematicScreen.End();
            }

            if (FollowCamera != null)
            {
                FollowCamera.ReleaseCinematic(bFar ? 0f : Data.ReleaseSeconds);
            }

            if (bShowBanner && Data.Banner != null && !bBannerShown)
            {
                bBannerShown = true;
                VictoryBanner.Play(Data.Banner);
            }

            Finished?.Invoke();
        }

        private void OnDisable()
        {
            if (bRunning)
            {
                SlowMotion.Cancel();
                Finish(false);
            }

            KillerPose.Dispose();
        }
    }
}
