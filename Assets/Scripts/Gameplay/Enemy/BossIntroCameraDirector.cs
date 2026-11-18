using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-11-18 추가] DEC-073: 카메라 자세 하나 (위치·방향·화각).</summary>
    public struct FCameraPose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float FieldOfView;
    }

    /// <summary>
    /// [2026-11-18 추가] DEC-073: 보스전 진입 컷씬의 카메라·화면 연출 (보스 프리팹, 모든 피어). 네트워크를 모른다.
    /// <see cref="BossIntroPlayer"/>의 이벤트에 붙는다: <c>Started</c> = 레터박스·HUD 숨김을 켜고 컷을 돌리기 시작, <c>Finished</c> = 카메라를 놓고 화면을 되돌린다.
    /// 카메라는 새로 만들지 않고 이 피어의 <see cref="ThirdPersonFollowCamera"/>를 컷씬 동안 넘겨받는다 — 매 프레임 자세만 넘기고,
    /// 놓은 뒤 플레이어 시점으로 돌아오는 것은 카메라가 스스로 한다(이 오브젝트가 디스폰돼도 돌아온다).
    /// 컷의 구도·시각은 전부 <see cref="BossIntroCameraData"/>에 있다. 부위는 본 이름이 아니라 Humanoid 부위로 찾는다.
    /// LateUpdate가 카메라보다 먼저 돌도록 실행 순서를 앞당겼다(애니메이션이 본을 옮긴 뒤, 카메라가 자세를 쓰기 전).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class BossIntroCameraDirector : MonoBehaviour
    {
        [SerializeField] private BossIntroPlayer Intro;
        [SerializeField] private BossIntroCameraData Data;
        [Tooltip("부위(본)를 찾을 Humanoid Animator. 비우면 자식에서 찾는다.")]
        [SerializeField] private Animator BodyAnimator;

        private ThirdPersonFollowCamera FollowCamera;
        private Transform[] ShotBones = System.Array.Empty<Transform>();
        private Transform[] ShotFromBones = System.Array.Empty<Transform>(); // [2026-11-18 추가] 스캔 컷 시작 부위
        private float[] ShotStartTimes = System.Array.Empty<float>();
        private float TotalDuration;
        private bool bRunning;
        private bool bScreenHeld;
        private bool bFar;
        private int ActiveShot = -1;
        private Vector3 Anchor;
        private FCameraPose FromPose;
        private FCameraPose LastPose;

        public FBossIntroCameraConfig Config => Data != null ? Data.Config : null;
        public BossIntroCameraData CameraData => Data;
        public bool bIsRunning => bRunning;
        /// <summary>지금 보여 주는 컷 번호 (없으면 -1).</summary>
        public int ActiveShotIndex => ActiveShot;

        private void Reset()
        {
            Intro = GetComponent<BossIntroPlayer>();
        }

        private void Awake()
        {
            if (Intro == null) Intro = GetComponent<BossIntroPlayer>();
            if (BodyAnimator == null) BodyAnimator = FindHumanoidAnimator();
        }

        private void OnEnable()
        {
            if (Intro != null)
            {
                Intro.Started += OnIntroStarted;
                Intro.Finished += OnIntroFinished;
            }
        }

        private void OnDisable()
        {
            if (Intro != null)
            {
                Intro.Started -= OnIntroStarted;
                Intro.Finished -= OnIntroFinished;
            }

            End(); // 컷씬 중에 꺼져도 카메라·레터박스·HUD가 남지 않게
        }

        private Animator FindHumanoidAnimator()
        {
            Animator[] Animators = GetComponentsInChildren<Animator>(true);
            for (int I = 0; I < Animators.Length; I++)
            {
                if (Animators[I].isHuman)
                {
                    return Animators[I];
                }
            }

            return null;
        }

        private void OnIntroStarted()
        {
            FBossIntroCameraConfig Cfg = Config;
            if (Cfg == null || bRunning)
            {
                return;
            }

            bRunning = true;
            ActiveShot = -1;
            CinematicScreen.Begin(Cfg.Screen);
            bScreenHeld = true;
            // 열려 있던 인벤토리는 닫는다 — 닫기 키(Esc)가 컷씬 동안 건너뛰기로 쓰여 닫을 방법이 없고, 레터박스 위에 떠 있게 된다
            LocalUiFocus.SetInventoryOpen(false);

            if (FollowCamera == null)
            {
                FollowCamera = FindFirstObjectByType<ThirdPersonFollowCamera>(); // 컷씬 시작 때 한 번만 찾는다
            }

            PrepareShots(Cfg);
            bFar = FollowCamera != null && Vector3.Distance(FollowCamera.FollowPosition, transform.position) > Cfg.FarCutDistance;
        }

        private void OnIntroFinished(bool bCutShort)
        {
            End();
        }

        private void End()
        {
            if (bRunning)
            {
                bRunning = false;
                if (FollowCamera != null)
                {
                    FBossIntroCameraConfig Cfg = Config;
                    // 멀리 있던 플레이어는 즉시 컷으로 돌아온다 (벽 너머로 날아오지 않게)
                    FollowCamera.ReleaseCinematic(bFar || Cfg == null ? 0f : Cfg.ReleaseSeconds);
                }
            }

            if (bScreenHeld)
            {
                bScreenHeld = false;
                CinematicScreen.End();
            }
        }

        /// <summary>컷마다 시작 시각과 바라볼 본을 한 번만 구해 둔다 (매 프레임 찾지 않는다).</summary>
        private void PrepareShots(FBossIntroCameraConfig Cfg)
        {
            int Count = Cfg.Shots.Length;
            if (ShotBones.Length != Count)
            {
                ShotBones = new Transform[Count];
                ShotFromBones = new Transform[Count];
                ShotStartTimes = new float[Count];
            }

            FBossIntroConfig IntroConfig = Intro != null ? Intro.Config : null;
            TotalDuration = BossIntroRules.GetTotalDuration(IntroConfig);
            for (int I = 0; I < Count; I++)
            {
                FBossIntroShot Shot = Cfg.Shots[I];
                ShotStartTimes[I] = Shot != null ? BossIntroShotRules.GetShotStartTime(IntroConfig, Shot.Timing) : -1f;
                Transform Bone = Shot != null && BodyAnimator != null && BodyAnimator.isHuman ? BodyAnimator.GetBoneTransform(Shot.Bone) : null;
                ShotBones[I] = Bone != null ? Bone : transform; // 그 부위가 없는 모델이면 보스 루트를 본다
                // [2026-11-18 추가] 스캔 컷 시작 부위 (없으면 보스 루트)
                Transform From = Shot != null && Shot.bScan && BodyAnimator != null && BodyAnimator.isHuman ? BodyAnimator.GetBoneTransform(Shot.ScanFromBone) : null;
                ShotFromBones[I] = From != null ? From : transform;
            }
        }

        private void LateUpdate()
        {
            if (!bRunning || FollowCamera == null || Intro == null)
            {
                return;
            }

            FBossIntroCameraConfig Cfg = Config;
            float Elapsed = Intro.Elapsed;
            int Index = BossIntroShotRules.FindActiveShot(ShotStartTimes, Cfg.Shots.Length, Elapsed);
            if (Index < 0 || Cfg.Shots[Index] == null)
            {
                return; // 아직 첫 컷 전 — 플레이어 시점 그대로
            }

            FBossIntroShot Shot = Cfg.Shots[Index];
            Quaternion Basis = GetBasis(transform);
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
                if (!Shot.bReturnToPlayer)
                {
                    Anchor = GetAnchor(Shot, ShotBones[Index], Basis); // 복귀 컷은 앞 컷이 보던 점을 중심으로 돌아 나온다
                }

                if (!bFirst)
                {
                    FromPose = LastPose;
                }
                else if (bFar && Shot.bPlayerShoulder)
                {
                    // [2026-11-18 추가] DEC-074: 멀리 있는 플레이어의 첫 컷이 숄더 컷이면 그 구도에서 바로 시작한다 (보스 정면에 서 있다고 본 자리)
                    FromPose = ComputeShoulderPose(Shot, GetShoulderStand(Basis, Cfg), Anchor, 0f);
                }
                else if (bFar && !Shot.bReturnToPlayer)
                {
                    // 멀리 있는 플레이어: 자기 카메라에서 날아오지 않고, 첫 컷의 각도 그대로 조금 먼 곳에서 출발한다
                    FromPose = ComputeShotPose(Shot, Anchor, Basis, 0f);
                    FromPose.Position = Anchor + (FromPose.Position - Anchor).normalized * Cfg.FarStartDistance;
                    FromPose.FieldOfView = Follow.FieldOfView;
                }
                else
                {
                    FromPose = Follow;
                }
            }

            float Start = ShotStartTimes[Index];
            float BlendRatio = Shot.Timing.BlendSeconds > 0f
                ? BossIntroShotRules.EaseInOut((Elapsed - Start) / Shot.Timing.BlendSeconds)
                : 1f;

            FCameraPose Pose;
            if (Shot.bReturnToPlayer)
            {
                // 멀리 있는 플레이어는 마지막 컷을 그대로 들고 있다가 컷씬이 끝날 때 즉시 컷으로 돌아간다
                Pose = bFar ? LastPose : BlendPose(FromPose, Follow, Anchor, BlendRatio);
            }
            else
            {
                float End = BossIntroShotRules.GetShotEndTime(ShotStartTimes, Cfg.Shots.Length, Index, TotalDuration);
                float Progress = BossIntroShotRules.GetProgress(Start, End, Elapsed);
                if (Shot.bScan)
                {
                    // [2026-11-18 추가] 스캔 컷: 바라보는 점이 시작 부위 → 바라보는 부위로 느리게 출발·멈추며 올라간다 (부위는 매 프레임 따라감)
                    Anchor = ComputeScanAnchor(Basis * Shot.ScanFromOffset + ShotFromBones[Index].position, GetAnchor(Shot, ShotBones[Index], Basis), Progress);
                }
                else if (Shot.TrackSharpness > 0f)
                {
                    Anchor = Vector3.Lerp(Anchor, GetAnchor(Shot, ShotBones[Index], Basis), 1f - Mathf.Exp(-Shot.TrackSharpness * Time.deltaTime));
                }

                // [2026-11-18 변경] DEC-074: 숄더 컷은 플레이어 위치(매 프레임 — 멈추며 걷는 동안 따라간다) 기준
                FCameraPose Target = Shot.bPlayerShoulder
                    ? ComputeShoulderPose(Shot, GetShoulderStand(Basis, Cfg), Anchor, Progress)
                    : ComputeShotPose(Shot, Anchor, Basis, Progress);
                Pose = BlendRatio >= 1f ? Target : BlendPose(FromPose, Target, Anchor, BlendRatio);
            }

            LastPose = Pose;
            FollowCamera.SetCinematicPose(Pose.Position, Pose.Rotation, Pose.FieldOfView);
        }

        /// <summary>컷의 기준 방향 = 보스가 보는 수평 방향 (정면 0°에서 얼굴이 보인다).</summary>
        public static Quaternion GetBasis(Transform BossRoot)
        {
            Vector3 Forward = BossRoot.forward;
            Forward.y = 0f;
            return Forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Forward.normalized, Vector3.up) : Quaternion.identity;
        }

        /// <summary>컷이 바라보는 점 = 부위 위치 + 보스 기준 오프셋.</summary>
        public static Vector3 GetAnchor(FBossIntroShot Shot, Transform Bone, Quaternion Basis)
        {
            return Bone.position + Basis * Shot.LookOffset;
        }

        /// <summary>
        /// 컷의 카메라 자세. <paramref name="Progress"/>(0~1)는 컷 안에서의 진행도 — 거리·화각이 시작 값에서 끝 값으로 간다.
        /// 위치 = 바라보는 점에서 (보스 정면 기준 좌우·높이 각도) 방향으로 거리만큼, 방향 = 바라보는 점을 향함.
        /// </summary>
        public static FCameraPose ComputeShotPose(FBossIntroShot Shot, Vector3 AnchorPoint, Quaternion Basis, float Progress)
        {
            float Distance = Mathf.Lerp(Shot.StartDistance, Shot.EndDistance, Progress);
            Vector3 Direction = Basis * (Quaternion.Euler(-Shot.PitchDegrees, Shot.YawDegrees, 0f) * Vector3.forward);
            Vector3 Position = AnchorPoint + Direction * Distance;
            return new FCameraPose
            {
                Position = Position,
                Rotation = Quaternion.LookRotation(AnchorPoint - Position, Vector3.up),
                FieldOfView = Mathf.Lerp(Shot.StartFieldOfView, Shot.EndFieldOfView, Progress),
            };
        }

        /// <summary>[2026-11-18 추가] 스캔 컷의 바라보는 점 — 진행도(0~1)에 따라 시작 점에서 끝 점으로, 느리게 출발해 멈춘다.</summary>
        public static Vector3 ComputeScanAnchor(Vector3 From, Vector3 To, float Progress)
        {
            return Vector3.Lerp(From, To, BossIntroShotRules.EaseInOut(Progress));
        }

        /// <summary>[2026-11-18 추가] DEC-074: 숄더 컷의 기준이 되는 플레이어 위치. 멀리 있는 플레이어(2인)는 보스 정면 FarStartDistance에 서 있다고 본다.</summary>
        private Vector3 GetShoulderStand(Quaternion Basis, FBossIntroCameraConfig Cfg)
        {
            Transform Player = FollowCamera != null ? FollowCamera.FollowTarget : null;
            return !bFar && Player != null ? Player.position : transform.position + Basis * Vector3.forward * Cfg.FarStartDistance;
        }

        /// <summary>
        /// [2026-11-18 추가] DEC-074: 숄더 컷 자세 — 플레이어 뒤(보스 반대쪽)로 거리만큼, 오른쪽으로 <see cref="FBossIntroShot.ShoulderSide"/>,
        /// 발 기준 높이 <see cref="FBossIntroShot.ShoulderHeight"/>에 두고 바라보는 점을 본다. 플레이어가 화면 왼쪽, 보스가 가운데에 온다.
        /// </summary>
        public static FCameraPose ComputeShoulderPose(FBossIntroShot Shot, Vector3 PlayerPosition, Vector3 AnchorPoint, float Progress)
        {
            Vector3 ToBoss = AnchorPoint - PlayerPosition;
            ToBoss.y = 0f;
            Vector3 Forward = ToBoss.sqrMagnitude > 0.0001f ? ToBoss.normalized : Vector3.forward;
            Vector3 Right = Vector3.Cross(Vector3.up, Forward);
            float Back = Mathf.Lerp(Shot.StartDistance, Shot.EndDistance, Progress);
            Vector3 Position = PlayerPosition + Vector3.up * Shot.ShoulderHeight + Right * Shot.ShoulderSide - Forward * Back;
            return new FCameraPose
            {
                Position = Position,
                Rotation = LookAt(Position, AnchorPoint),
                FieldOfView = Mathf.Lerp(Shot.StartFieldOfView, Shot.EndFieldOfView, Progress),
            };
        }

        /// <summary>
        /// 두 자세를 섞는다. 위치는 직선이 아니라 <paramref name="Pivot"/>을 중심으로 한 방위·높이 각도·거리로 섞는다 —
        /// 보스 반대편에서 출발해도 몸을 뚫지 않고 돌아서 간다.
        /// </summary>
        public static FCameraPose BlendPose(FCameraPose From, FCameraPose To, Vector3 Pivot, float Ratio)
        {
            if (Ratio <= 0f) return From;
            if (Ratio >= 1f) return To;

            ToPolar(From.Position - Pivot, out float FromDistance, out float FromYaw, out float FromPitch);
            ToPolar(To.Position - Pivot, out float ToDistance, out float ToYaw, out float ToPitch);
            float Distance = Mathf.Lerp(FromDistance, ToDistance, Ratio);
            float Yaw = Mathf.LerpAngle(FromYaw, ToYaw, Ratio);
            float Pitch = Mathf.Lerp(FromPitch, ToPitch, Ratio);
            Vector3 Position = Pivot + Quaternion.Euler(-Pitch, Yaw, 0f) * Vector3.forward * Distance;
            // 방향은 "중심점을 바라보는 방향에서 얼마나 틀어져 있는가"를 섞는다 — 돌아가는 도중에도 중심점이 화면에서 벗어나지 않는다
            Quaternion FromDelta = Quaternion.Inverse(LookAt(From.Position, Pivot)) * From.Rotation;
            Quaternion ToDelta = Quaternion.Inverse(LookAt(To.Position, Pivot)) * To.Rotation;
            return new FCameraPose
            {
                Position = Position,
                Rotation = LookAt(Position, Pivot) * Quaternion.Slerp(FromDelta, ToDelta, Ratio),
                FieldOfView = Mathf.Lerp(From.FieldOfView, To.FieldOfView, Ratio),
            };
        }

        private static Quaternion LookAt(Vector3 Position, Vector3 Point)
        {
            Vector3 Direction = Point - Position;
            return Direction.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(Direction, Vector3.up) : Quaternion.identity;
        }

        private static void ToPolar(Vector3 Offset, out float Distance, out float Yaw, out float Pitch)
        {
            Distance = Offset.magnitude;
            if (Distance < 0.0001f)
            {
                Yaw = 0f;
                Pitch = 0f;
                return;
            }

            Yaw = Mathf.Atan2(Offset.x, Offset.z) * Mathf.Rad2Deg;
            Pitch = Mathf.Asin(Mathf.Clamp(Offset.y / Distance, -1f, 1f)) * Mathf.Rad2Deg;
        }
    }
}
