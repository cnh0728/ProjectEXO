using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 페이즈 전환 유지 연출(EEnemySustain.PhaseChange)로 켜지는 짧은 컷. 동기화되는 상태 값으로만 켜지므로 네트워크 메시지가 없다.
    // 연출 프리팹 루트에 붙이고, 피드백 데이터의 앵커는 뼈 없이 따라가기(bFollow)로 둬야 적 아래에 붙어 몸을 찾는다.
    [DefaultExecutionOrder(-50)]
    public sealed class BossPhaseCutSustain : MonoBehaviour, ISustainedCueVisual
    {
        [SerializeField] private BossPhaseCutData Data;

        private ThirdPersonFollowCamera FollowCamera;
        private Animator Body;
        private Transform BossRoot;
        private float[] StartTimes = System.Array.Empty<float>();
        private Transform[] ShotBones = System.Array.Empty<Transform>();
        private float BeganAt;
        private bool bRunning;
        private bool bLocked;
        private bool bScreenHeld;
        private bool bFar;
        private int ActiveShot = -1;
        private Vector3 Anchor;
        private FCameraPose FromPose;
        private FCameraPose LastPose;

        public BossPhaseCutData CutData => Data;
        public bool bIsRunning => bRunning;
        public int ActiveShotIndex => ActiveShot;

        public void BeginSustain()
        {
            FBossPhaseCutConfig Cfg = Data != null ? Data.Config : null;
            EnemyAnimatorDriver Driver = GetComponentInParent<EnemyAnimatorDriver>();
            if (Cfg == null || Driver == null)
            {
                Debug.LogError($"[{nameof(BossPhaseCutSustain)}] {name}: 컷 데이터가 비었거나 적 아래에 붙지 않았습니다.", this);
                return;
            }

            if (bRunning) return;
            BossRoot = Driver.transform;
            Body = Driver.Animator;
            PrepareShots(Cfg);

            if (FollowCamera == null) FollowCamera = FindFirstObjectByType<ThirdPersonFollowCamera>();
            bFar = FollowCamera != null && Vector3.Distance(FollowCamera.FollowPosition, BossRoot.position) > Cfg.FarCutDistance;

            BeganAt = Time.time;
            ActiveShot = -1;
            bRunning = true;
            GameplayInputLock.Acquire(Cfg.PlayerStopSeconds);
            bLocked = true;
            CinematicScreen.Begin(Cfg.Screen);
            bScreenHeld = true;
            LocalUiFocus.SetInventoryOpen(false);
        }

        public void EndSustain()
        {
            Stop();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            Stop(); // 적이 디스폰돼도 조작 잠금·레터박스·카메라가 남지 않게
        }

        private void Stop()
        {
            if (!bRunning) return;
            bRunning = false;
            if (bLocked)
            {
                bLocked = false;
                GameplayInputLock.Release();
            }

            if (bScreenHeld)
            {
                bScreenHeld = false;
                CinematicScreen.End();
            }

            if (FollowCamera != null)
            {
                FBossPhaseCutConfig Cfg = Data != null ? Data.Config : null;
                FollowCamera.ReleaseCinematic(bFar || Cfg == null ? 0f : Cfg.ReleaseSeconds);
            }
        }

        private void PrepareShots(FBossPhaseCutConfig Cfg)
        {
            int Count = Cfg.Shots.Length;
            if (StartTimes.Length != Count)
            {
                StartTimes = new float[Count];
                ShotBones = new Transform[Count];
            }

            for (int I = 0; I < Count; I++)
            {
                FBossPhaseCutShot Shot = Cfg.Shots[I];
                StartTimes[I] = Shot != null ? Shot.StartSeconds : -1f;
                Transform Bone = Shot != null && Body != null && Body.isHuman ? Body.GetBoneTransform(Shot.Bone) : null;
                ShotBones[I] = Bone != null ? Bone : BossRoot;
            }
        }

        private void Update()
        {
            if (bRunning && Data != null && Time.time - BeganAt >= Data.Config.TotalSeconds)
            {
                Stop(); // 상태가 늦게 풀려도 컷은 정한 길이에서 끝난다
            }
        }

        private void LateUpdate()
        {
            if (!bRunning || FollowCamera == null || BossRoot == null)
            {
                return;
            }

            FBossPhaseCutConfig Cfg = Data.Config;
            float Elapsed = Time.time - BeganAt;
            int Index = BossIntroShotRules.FindActiveShot(StartTimes, Cfg.Shots.Length, Elapsed);
            if (Index < 0 || Cfg.Shots[Index] == null)
            {
                return;
            }

            FBossPhaseCutShot Shot = Cfg.Shots[Index];
            Quaternion Basis = BossIntroCameraDirector.GetBasis(BossRoot);
            FCameraPose Follow = new FCameraPose
            {
                Position = FollowCamera.FollowPosition,
                Rotation = FollowCamera.FollowRotation,
                FieldOfView = FollowCamera.FollowFieldOfView,
            };

            if (Index != ActiveShot)
            {
                bool bFirst = ActiveShot < 0;
                ActiveShot = Index;
                if (!Shot.bReturnToPlayer) Anchor = ShotBones[Index].position + Basis * Shot.LookOffset;
                FromPose = !bFirst ? LastPose : bFar ? ComputeShotPose(Shot, Anchor, Basis, 0f) : Follow;
            }

            float Start = StartTimes[Index];
            float BlendRatio = Shot.BlendSeconds > 0f ? BossIntroShotRules.EaseInOut((Elapsed - Start) / Shot.BlendSeconds) : 1f;
            FCameraPose Pose;
            if (Shot.bReturnToPlayer)
            {
                Pose = bFar ? LastPose : BossIntroCameraDirector.BlendPose(FromPose, Follow, Anchor, BlendRatio);
            }
            else
            {
                float End = BossIntroShotRules.GetShotEndTime(StartTimes, Cfg.Shots.Length, Index, Cfg.TotalSeconds);
                FCameraPose Target = ComputeShotPose(Shot, Anchor, Basis, BossIntroShotRules.GetProgress(Start, End, Elapsed));
                Pose = BlendRatio >= 1f ? Target : BossIntroCameraDirector.BlendPose(FromPose, Target, Anchor, BlendRatio);
            }

            LastPose = Pose;
            FollowCamera.SetCinematicPose(Pose.Position, Pose.Rotation, Pose.FieldOfView);
        }

        public static FCameraPose ComputeShotPose(FBossPhaseCutShot Shot, Vector3 AnchorPoint, Quaternion Basis, float Progress)
        {
            float Distance = Mathf.Lerp(Shot.StartDistance, Shot.EndDistance, Progress);
            Vector3 Position = AnchorPoint + Basis * (Quaternion.Euler(-Shot.PitchDegrees, Shot.YawDegrees, 0f) * Vector3.forward) * Distance;
            return new FCameraPose
            {
                Position = Position,
                Rotation = Quaternion.LookRotation(AnchorPoint - Position, Vector3.up),
                FieldOfView = Mathf.Lerp(Shot.StartFieldOfView, Shot.EndFieldOfView, Progress),
            };
        }
    }
}
