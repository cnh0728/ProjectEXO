using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FCameraPose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float FieldOfView;
    }

    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class BossIntroCameraDirector : MonoBehaviour
    {
        [SerializeField] private BossIntroPlayer Intro;
        [SerializeField] private BossIntroCameraData Data;
        [Tooltip("부위(본)를 찾을 Humanoid Animator. 비우면 자식에서 찾는다.")]
        [SerializeField] private Animator BodyAnimator;
        [Tooltip("컷이 번호(AnchorIndex)로 가리키는 씬 기준점. 씬에 놓인 보스 인스턴스에서 채운다 (프리팹에서는 비워 둔다).")]
        [SerializeField] private Transform[] ShotAnchors = new Transform[0];

        private ThirdPersonFollowCamera FollowCamera;
        private Transform[] ShotBones = System.Array.Empty<Transform>();
        private Transform[] ShotFromBones = System.Array.Empty<Transform>(); // 스캔 컷 시작 부위
        private float[] ShotStartTimes = System.Array.Empty<float>();
        private float TotalDuration;
        private bool bRunning;
        private bool bScreenHeld;
        private bool bFar;
        private int ActiveShot = -1;
        private Vector3 Anchor;
        private Quaternion FixedBasis = Quaternion.identity;
        private FCameraPose FromPose;
        private FCameraPose LastPose;
        private readonly RaycastHit[] WallHits = new RaycastHit[16];

        public FBossIntroCameraConfig Config => Data != null ? Data.Config : null;
        public BossIntroCameraData CameraData => Data;
        public bool bIsRunning => bRunning;
        public int ActiveShotIndex => ActiveShot;
        public int ShotAnchorCount => ShotAnchors != null ? ShotAnchors.Length : 0;

        public Transform GetShotAnchor(int Index)
        {
            return ShotAnchors != null && Index >= 0 && Index < ShotAnchors.Length ? ShotAnchors[Index] : null;
        }

        public Transform GetShotTarget(int Index)
        {
            return Index >= 0 && Index < ShotBones.Length && ShotBones[Index] != null ? ShotBones[Index] : transform;
        }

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
                Transform Bone;
                if (Shot != null && Shot.AnchorIndex >= 0)
                {
                    Bone = GetShotAnchor(Shot.AnchorIndex);
                    if (Bone == null) Debug.LogError($"{name}: 컷 {I}의 씬 기준점 {Shot.AnchorIndex}번이 비어 있어 보스를 대신 찍습니다.", this);
                }
                else
                {
                    Bone = Shot != null && BodyAnimator != null && BodyAnimator.isHuman ? BodyAnimator.GetBoneTransform(Shot.Bone) : null;
                }

                ShotBones[I] = Bone != null ? Bone : transform; // 그 부위가 없는 모델이면 보스 루트를 본다
                // 스캔 컷 시작 부위 (없으면 보스 루트)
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
            if (Index != ActiveShot && Shot.bPlayerSideBasis)
            {
                FixedBasis = GetPlayerSideBasis();
            }

            bool bAnchored = Shot.AnchorIndex >= 0 && ShotBones[Index] != transform;
            Quaternion Basis = bAnchored ? GetBasis(ShotBones[Index]) : Shot.bPlayerSideBasis ? FixedBasis : GetBasis(transform);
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
                    // DEC-074: 멀리 있는 플레이어의 첫 컷이 숄더 컷이면 그 구도에서 바로 시작한다 (보스 정면에 서 있다고 본 자리)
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
                    // 스캔 컷: 바라보는 점이 시작 부위 → 바라보는 부위로 느리게 출발·멈추며 올라간다 (부위는 매 프레임 따라감)
                    Anchor = ComputeScanAnchor(Basis * Shot.ScanFromOffset + ShotFromBones[Index].position, GetAnchor(Shot, ShotBones[Index], Basis), Progress);
                }
                else if (Shot.TrackSharpness > 0f)
                {
                    Anchor = Vector3.Lerp(Anchor, GetAnchor(Shot, ShotBones[Index], Basis), 1f - Mathf.Exp(-Shot.TrackSharpness * Time.deltaTime));
                }

                // DEC-074: 숄더 컷은 플레이어 위치(매 프레임 — 멈추며 걷는 동안 따라간다) 기준
                FCameraPose Target = Shot.bPlayerShoulder
                    ? ComputeShoulderPose(Shot, GetShoulderStand(Basis, Cfg), Anchor, Progress)
                    : ComputeShotPose(Shot, Anchor, Basis, Progress);
                Pose = BlendRatio >= 1f ? Target : BlendPose(FromPose, Target, Anchor, BlendRatio);
                Pose.Position = PullInFromWalls(Anchor, Pose.Position, Cfg.WallProbeRadius, transform, WallHits);
            }

            LastPose = Pose;
            FollowCamera.SetCinematicPose(Pose.Position, Pose.Rotation, Pose.FieldOfView);
        }

        public static Quaternion GetBasis(Transform BossRoot)
        {
            Vector3 Forward = BossRoot.forward;
            Forward.y = 0f;
            return Forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Forward.normalized, Vector3.up) : Quaternion.identity;
        }

        private Quaternion GetPlayerSideBasis()
        {
            Transform Player = FollowCamera != null ? FollowCamera.FollowTarget : null;
            return !bFar && Player != null ? GetPlayerSideBasis(transform.position, Player.position, transform) : GetBasis(transform);
        }

        public static Quaternion GetPlayerSideBasis(Vector3 BossPosition, Vector3 PlayerPosition, Transform BossRoot)
        {
            Vector3 ToPlayer = PlayerPosition - BossPosition;
            ToPlayer.y = 0f;
            return ToPlayer.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(ToPlayer.normalized, Vector3.up) : GetBasis(BossRoot);
        }

        public static Vector3 GetAnchor(FBossIntroShot Shot, Transform Bone, Quaternion Basis)
        {
            return Bone.position + Basis * Shot.LookOffset;
        }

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

        // 플레이어 위치·보스 크기에 따라 컷 자리가 벽·바닥·천장 너머로 나가도 보스 쪽으로 당겨 온다
        public static Vector3 PullInFromWalls(Vector3 Pivot, Vector3 Position, float Radius, Transform IgnoreRoot, RaycastHit[] Buffer)
        {
            Vector3 Delta = Position - Pivot;
            float Length = Delta.magnitude;
            if (Radius <= 0f || Length < 0.0001f)
            {
                return Position;
            }

            Vector3 Direction = Delta / Length;
            int Count = Physics.SphereCastNonAlloc(Pivot, Radius, Direction, Buffer, Length, ~0, QueryTriggerInteraction.Ignore);
            float Nearest = Length;
            for (int I = 0; I < Count; I++)
            {
                RaycastHit Hit = Buffer[I];
                Collider Col = Hit.collider;
                // 시작점이 이미 겹친 콜라이더(거리 0)와 움직이는 것(보스·플레이어·물리 물체)은 벽이 아니다
                if (Hit.distance <= 0f || Col is CharacterController || Col.attachedRigidbody != null || (IgnoreRoot != null && Col.transform.IsChildOf(IgnoreRoot)) || Col.TryGetComponent(out Hurtbox _))
                {
                    continue;
                }

                Nearest = Mathf.Min(Nearest, Hit.distance);
            }

            return Pivot + Direction * Nearest;
        }

        public static Vector3 ComputeScanAnchor(Vector3 From, Vector3 To, float Progress)
        {
            return Vector3.Lerp(From, To, BossIntroShotRules.EaseInOut(Progress));
        }

        private Vector3 GetShoulderStand(Quaternion Basis, FBossIntroCameraConfig Cfg)
        {
            Transform Player = FollowCamera != null ? FollowCamera.FollowTarget : null;
            return !bFar && Player != null ? Player.position : transform.position + Basis * Vector3.forward * Cfg.FarStartDistance;
        }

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
