using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 페이즈 전환 유지 연출(EEnemySustain.PhaseChange)로 켜지는 짧은 컷. 동기화되는 상태 값으로만 켜지므로 네트워크 메시지가 없다.
    // 연출 프리팹 루트에 붙이고, 피드백 데이터의 앵커는 뼈 없이 따라가기(bFollow)로 둬야 적 아래에 붙어 몸을 찾는다.
    [DefaultExecutionOrder(-50)]
    public sealed partial class BossPhaseCutSustain : MonoBehaviour, ISustainedCueVisual
    {
        [SerializeField] private BossPhaseCutData Data;
        [Tooltip("켜면 이 적이 세션에서 처음 전환할 때만 카메라 컷을 돈다. 그 뒤(재도전 전환)는 컷 없이 재도전 묶음만 켠다.")]
        [SerializeField] private bool bFirstTimeOnly;
        [Tooltip("처음 전환에만 켤 자식 (긴 연출용 이펙트·소리). 비워도 된다.")]
        [SerializeField] private GameObject FirstTimeGroup;
        [Tooltip("재도전 전환에만 켤 자식 (짧은 연출). bFirstTimeOnly일 때만 쓴다.")]
        [SerializeField] private GameObject RetryGroup;

        private ThirdPersonFollowCamera FollowCamera;
        private HitFeedback ShakeOption;
        private Animator Body;
        private Transform BossRoot;
        private EnemyBrain Brain;
        private readonly List<PlayerCombatController> Players = new List<PlayerCombatController>(2);
        private Transform FocusPoint;
        private Transform CameraPoint;
        private Quaternion FrozenBasis = Quaternion.identity;
        private float[] StartTimes = System.Array.Empty<float>();
        private Transform[] ShotBones = System.Array.Empty<Transform>();
        private float BeganAt;
        private bool bRunning;
        private bool bLocked;
        private bool bScreenHeld;
        private bool bFar;
        // 유지 연출 인스턴스는 적마다 한 번 만들어 재도전에도 남는다 — 서버의 "본 전환" 기록과 같은 순서로 켜진다
        private bool bPlayedOnce;
        private int ActiveShot = -1;
        private Vector3 Anchor;
        private FCameraPose FromPose;
        private FCameraPose LastPose;

        public BossPhaseCutData CutData => Data;
        public bool bIsRunning => bRunning;
        public int ActiveShotIndex => ActiveShot;
        public bool bCutsFirstTimeOnly => bFirstTimeOnly;
        public GameObject FirstTimeOnlyGroup => FirstTimeGroup;
        public GameObject RetryOnlyGroup => RetryGroup;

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
            bool bRetry = bFirstTimeOnly && bPlayedOnce;
            bPlayedOnce = true;
            if (FirstTimeGroup != null) FirstTimeGroup.SetActive(!bRetry);
            if (RetryGroup != null) RetryGroup.SetActive(bRetry);
            if (bRetry) return;

            BossRoot = Driver.transform;
            Body = Driver.Animator;
            Brain = Driver.GetComponentInParent<EnemyBrain>();
            Players.Clear();
            // 컷 시작 때 한 번만 찾는다 — 전환 중에는 접속 인원이 바뀌지 않는다
            Players.AddRange(FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None));
            CollectPlayerRenderers();
            PrepareShots(Cfg);

            if (FollowCamera == null) FollowCamera = FindFirstObjectByType<ThirdPersonFollowCamera>();
            if (ShakeOption == null) ShakeOption = FindFirstObjectByType<HitFeedback>();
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
            SetPlayersHidden(false);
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
                SetPlayersHidden(Shot.bHidePlayers && !Shot.bReturnToPlayer);
                if (!Shot.bReturnToPlayer)
                {
                    BossArena Arena = ResolvePointArena(Shot.PointArena);
                    FocusPoint = Shot.Focus == EBossCutFocus.ArenaPoint && Arena != null ? Arena.GetCutPoint(Shot.FocusPointIndex) : null;
                    CameraPoint = Shot.Placement == EBossCutPlacement.ArenaPoint && Arena != null ? Arena.GetCutPoint(Shot.CameraPointIndex) : null;
                    FrozenBasis = ComputeBasis(Shot.Focus);
                    Anchor = ComputeAnchor(Shot, ShotBones[Index], GetBasis(Shot));
                }

                FromPose = !bFirst ? LastPose : bFar ? ComputeTargetPose(Shot, Anchor, GetBasis(Shot), 0f) : Follow;
            }

            Quaternion Basis = GetBasis(Shot);
            if (!Shot.bReturnToPlayer && Shot.bTrackFocus)
            {
                Anchor = ComputeAnchor(Shot, ShotBones[Index], Basis);
            }

            float Start = StartTimes[Index];
            float BlendRatio = Shot.BlendSeconds > 0f ? BossIntroShotRules.EaseInOut((Elapsed - Start) / Shot.BlendSeconds) : 1f;
            FCameraPose Pose;
            float Progress = BossIntroShotRules.GetProgress(Start, BossIntroShotRules.GetShotEndTime(StartTimes, Cfg.Shots.Length, Index, Cfg.TotalSeconds), Elapsed);
            if (Shot.bReturnToPlayer)
            {
                Pose = bFar ? LastPose : BossIntroCameraDirector.BlendPose(FromPose, Follow, Anchor, BlendRatio);
            }
            else
            {
                FCameraPose Target = ComputeTargetPose(Shot, Anchor, Basis, Progress);
                Pose = BlendRatio >= 1f ? Target : BossIntroCameraDirector.BlendPose(FromPose, Target, Anchor, BlendRatio);
            }

            LastPose = Pose; // 다음 샷은 흔들림 없는 자세에서 이어 간다
            float Strength = Mathf.Lerp(Shot.ShakeStrength, Shot.ShakeEndStrength, Progress) * (ShakeOption != null ? ShakeOption.ShakeIntensityScale : 1f);
            Pose = ApplyShake(Pose, Cfg, Strength, Elapsed * Cfg.ShakeFrequencyHz);
            FollowCamera.SetCinematicPose(Pose.Position, Pose.Rotation, Pose.FieldOfView);
        }

        private BossArena ResolvePointArena(EBossCutArena Which)
        {
            if (Brain == null) return null;
            switch (Which)
            {
                case EBossCutArena.Entering: return Brain.PhaseCutEnteringArena;
                case EBossCutArena.Leaving: return Brain.PhaseCutLeavingArena;
                default: return Brain.BossArena;
            }
        }

        // 따라가기 카메라의 SetShakeOffset은 컷 자세에 섞이지 않아 컷이 직접 더한다
        public static FCameraPose ApplyShake(FCameraPose Pose, FBossPhaseCutConfig Cfg, float Strength, float NoisePhase)
        {
            if (Strength <= 0f || Cfg == null)
            {
                return Pose;
            }

            Vector3 Offset = new Vector3(Noise(NoisePhase, 0.13f), Noise(0.29f, NoisePhase), 0f) * (Cfg.ShakePositionMeters * Strength);
            Vector3 Euler = new Vector3(Noise(NoisePhase, 0.61f), Noise(0.83f, NoisePhase), Noise(NoisePhase, 0.97f)) * (Cfg.ShakeRotationDegrees * Strength);
            Pose.Position += Pose.Rotation * Offset;
            Pose.Rotation *= Quaternion.Euler(Euler);
            return Pose;
        }

        private static float Noise(float X, float Y)
        {
            return (Mathf.PerlinNoise(X, Y) - 0.5f) * 2f;
        }

        // 보스는 지금처럼 매 프레임 보스 정면을 쓰고, 나머지는 샷 시작 때 고정한다 — 달리며 꺾는 플레이어를 따라 카메라가 흔들리지 않게
        private Quaternion GetBasis(FBossPhaseCutShot Shot)
        {
            return Shot.Focus == EBossCutFocus.Boss ? BossIntroCameraDirector.GetBasis(BossRoot) : FrozenBasis;
        }

        private Quaternion ComputeBasis(EBossCutFocus Focus)
        {
            Transform Reference = Focus == EBossCutFocus.Boss ? BossRoot
                : Focus == EBossCutFocus.ArenaPoint ? FocusPoint
                : FollowCamera != null && FollowCamera.FollowTarget != null ? FollowCamera.FollowTarget : BossRoot;
            return BossIntroCameraDirector.GetBasis(Reference != null ? Reference : BossRoot);
        }

        private Vector3 ComputeAnchor(FBossPhaseCutShot Shot, Transform Bone, Quaternion Basis)
        {
            Vector3 Point;
            switch (Shot.Focus)
            {
                case EBossCutFocus.LocalPlayer:
                    Point = FollowCamera != null && FollowCamera.FollowTarget != null ? FollowCamera.FollowTarget.position : BossRoot.position;
                    break;
                case EBossCutFocus.PlayerCenter:
                    Point = ComputePlayerCenter();
                    break;
                case EBossCutFocus.ArenaPoint:
                    Point = FocusPoint != null ? FocusPoint.position : BossRoot.position;
                    break;
                default:
                    Point = Bone.position;
                    break;
            }

            return Point + Basis * Shot.LookOffset;
        }

        private Vector3 ComputePlayerCenter()
        {
            Vector3 Sum = Vector3.zero;
            int Count = 0;
            Vector3 AnySum = Vector3.zero;
            int AnyCount = 0;
            for (int I = 0; I < Players.Count; I++)
            {
                PlayerCombatController Player = Players[I];
                if (Player == null) continue;
                AnySum += Player.transform.position;
                AnyCount++;
                if (Player.bIsDead) continue;
                Sum += Player.transform.position;
                Count++;
            }

            if (Count > 0) return Sum / Count;
            return AnyCount > 0 ? AnySum / AnyCount : BossRoot.position;
        }

        private FCameraPose ComputeTargetPose(FBossPhaseCutShot Shot, Vector3 AnchorPoint, Quaternion Basis, float Progress)
        {
            if (Shot.Placement == EBossCutPlacement.ArenaPoint && CameraPoint != null)
            {
                return ComputeFixedPose(Shot, CameraPoint.position, AnchorPoint, Progress);
            }

            return ComputeShotPose(Shot, AnchorPoint, Basis, Progress);
        }

        public static FCameraPose ComputeFixedPose(FBossPhaseCutShot Shot, Vector3 CameraPosition, Vector3 AnchorPoint, float Progress)
        {
            Vector3 Look = AnchorPoint - CameraPosition;
            return new FCameraPose
            {
                Position = CameraPosition,
                Rotation = Look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Look, Vector3.up) : Quaternion.identity,
                FieldOfView = Mathf.Lerp(Shot.StartFieldOfView, Shot.EndFieldOfView, Progress),
            };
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
