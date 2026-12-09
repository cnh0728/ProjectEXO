using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 실행 순서: 카메라 디렉터(-50)보다 먼저 꺾어야 카메라가 꺾인 관절을 본다
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-60)]
    public sealed class BossIntroBodyDirector : MonoBehaviour
    {
        public const string PoseParameter = "IntroPose";
        private static readonly int PoseHash = Animator.StringToHash(PoseParameter);

        [SerializeField] private BossIntroPlayer Intro;
        [Tooltip("자세·부위를 다룰 Humanoid Animator. 비우면 자식에서 찾는다.")]
        [SerializeField] private Animator BodyAnimator;

        private bool bRunning;
        private bool bParamChecked;
        private bool bHasPoseParam;
        private int AppliedPose;
        private int SnapCount;
        private Transform[] SnapBones = System.Array.Empty<Transform>();
        private float[] SnapTimes = System.Array.Empty<float>();
        private Vector3[] SnapEulers = System.Array.Empty<Vector3>();
        private float ReleaseTime = -1f;
        // 모델마다 뼈 축이 달라 기본 자세에서 얼굴·위 방향을 한 번 잰다
        private Transform NeckBone;
        private Transform HeadBone;
        private Vector3 HeadFaceLocal = Vector3.forward;
        private Vector3 HeadUpLocal = Vector3.up;
        private float LookStartTime = -1f;
        private float LookReleaseTime = -1f;
        private Camera ViewCamera;

        public int CurrentPose => AppliedPose;
        public Animator Body => BodyAnimator;

        private void Reset()
        {
            Intro = GetComponent<BossIntroPlayer>();
        }

        private void Awake()
        {
            if (Intro == null) Intro = GetComponent<BossIntroPlayer>();
            if (BodyAnimator == null) BodyAnimator = FindHumanoidAnimator();
            CaptureFaceAxes(); // 애니메이션이 돌기 전(프리팹 기본 자세)에 재야 한다
        }

        private void CaptureFaceAxes()
        {
            if (BodyAnimator == null || BodyAnimator.avatar == null || !BodyAnimator.avatar.isHuman)
            {
                return;
            }

            NeckBone = BodyAnimator.GetBoneTransform(HumanBodyBones.Neck);
            HeadBone = BodyAnimator.GetBoneTransform(HumanBodyBones.Head);
            if (HeadBone != null)
            {
                HeadFaceLocal = Quaternion.Inverse(HeadBone.rotation) * transform.forward;
                HeadUpLocal = Quaternion.Inverse(HeadBone.rotation) * transform.up;
            }
        }

        // 애니메이션·꺾임이 적용된 뒤(LateUpdate)에 불러야 덮어쓰이지 않는다
        public static void ApplyLookAt(Transform Neck, Transform Head, Vector3 FaceLocal, Vector3 UpLocal, Vector3 Target, float Weight, float NeckShare)
        {
            if (Head == null || Weight <= 0f)
            {
                return;
            }

            if (Neck != null && NeckShare > 0f)
            {
                Quaternion NeckDelta = LookDelta(Head, FaceLocal, UpLocal, Target);
                Neck.rotation = Quaternion.Slerp(Quaternion.identity, NeckDelta, Mathf.Clamp01(Weight) * NeckShare) * Neck.rotation;
            }

            Quaternion HeadDelta = LookDelta(Head, FaceLocal, UpLocal, Target);
            Head.rotation = Quaternion.Slerp(Quaternion.identity, HeadDelta, Mathf.Clamp01(Weight)) * Head.rotation;
        }

        private static Quaternion LookDelta(Transform Head, Vector3 FaceLocal, Vector3 UpLocal, Vector3 Target)
        {
            Vector3 ToTarget = Target - Head.position;
            if (ToTarget.sqrMagnitude < 0.0001f)
            {
                return Quaternion.identity;
            }

            Quaternion Current = Quaternion.LookRotation(Head.rotation * FaceLocal, Head.rotation * UpLocal);
            Quaternion Wanted = Quaternion.LookRotation(ToTarget, Vector3.up);
            return Wanted * Quaternion.Inverse(Current);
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

            End();
        }

        private Animator FindHumanoidAnimator()
        {
            Animator[] Animators = GetComponentsInChildren<Animator>(true);
            for (int I = 0; I < Animators.Length; I++)
            {
                if (Animators[I].avatar != null && Animators[I].avatar.isHuman)
                {
                    return Animators[I];
                }
            }

            return null;
        }

        private void OnIntroStarted()
        {
            BossIntroData Data = Intro != null ? Intro.IntroData : null;
            if (Data == null)
            {
                return;
            }

            bRunning = true;
            PrepareSnaps(Data);
            // 다음 Update까지 기다리면 그 한 프레임에 애니메이터가 대기 자세로 가는 전이를 먼저 시작한다
            ApplyPoseForElapsed();
        }

        private void OnIntroFinished(bool bCutShort)
        {
            End();
        }

        private void End()
        {
            bRunning = false;
            SetFrozen(false);
            SetPose(0);
        }

        private void PrepareSnaps(BossIntroData Data)
        {
            int Total = Data.Beats != null ? Data.Beats.Length : 0;
            if (SnapBones.Length < Total)
            {
                SnapBones = new Transform[Total];
                SnapTimes = new float[Total];
                SnapEulers = new Vector3[Total];
            }

            SnapCount = 0;
            bool bHuman = BodyAnimator != null && BodyAnimator.avatar != null && BodyAnimator.avatar.isHuman;
            for (int I = 0; I < Total; I++)
            {
                FBossIntroBeat Beat = Data.Beats[I];
                if (Beat == null || !Beat.bSnap || !bHuman)
                {
                    continue;
                }

                Transform Bone = BodyAnimator.GetBoneTransform(Beat.SnapBone);
                float Time = Data.GetBeatTime(I);
                if (Bone == null || Time < 0f)
                {
                    continue; // 부위가 없는 모델 — 그 꺾임만 건너뛴다
                }

                SnapBones[SnapCount] = Bone;
                SnapTimes[SnapCount] = Time;
                SnapEulers[SnapCount] = Beat.SnapEuler;
                SnapCount++;
            }

            ReleaseTime = Data.GetSnapReleaseTime();
            LookReleaseTime = Data.GetLookReleaseTime();
            LookStartTime = -1f;
            for (int I = 0; I < Total && LookStartTime < 0f; I++)
            {
                if (Data.Beats[I] != null && Data.Beats[I].bLookAtCamera) LookStartTime = Data.GetBeatTime(I);
            }
        }

        private void Update()
        {
            if (bRunning)
            {
                ApplyPoseForElapsed();
            }
        }

        private void ApplyPoseForElapsed()
        {
            // 지난 박자 중 마지막 것을 쓰므로 건너뛴 박자가 있어도 지금 시각 기준으로 맞는다
            BossIntroData Data = Intro.IntroData;
            float Elapsed = Intro.Elapsed;
            int Pose = 0;
            bool bFreeze = false;
            for (int I = 0; Data != null && Data.Beats != null && I < Data.Beats.Length; I++)
            {
                FBossIntroBeat Beat = Data.Beats[I];
                if (Beat == null || (Beat.AnimatorPose < 0 && !Beat.bFreezePose))
                {
                    continue;
                }

                float Time = Data.GetBeatTime(I);
                if (Time >= 0f && Time <= Elapsed)
                {
                    if (Beat.AnimatorPose >= 0)
                    {
                        Pose = Beat.AnimatorPose;
                        bFreeze = false;
                    }

                    if (Beat.bFreezePose) bFreeze = true;
                }
            }

            SetFrozen(bFreeze); // 자세를 바꾸기 전에 풀어야 전이가 진행된다
            SetPose(Pose);
        }

        // Animator 재생 속도는 동기화 대상이 아니라 각 피어가 따로 멈춘다
        private bool bFrozen;

        private void SetFrozen(bool bFreeze)
        {
            if (bFreeze == bFrozen || BodyAnimator == null)
            {
                return;
            }

            bFrozen = bFreeze;
            BodyAnimator.speed = bFreeze ? 0f : 1f;
        }

        private void LateUpdate()
        {
            if (!bRunning || (SnapCount == 0 && LookStartTime < 0f))
            {
                return;
            }

            FBossIntroPresentation P = Intro.IntroData.Presentation;
            float Elapsed = Intro.Elapsed;
            float Release = BossIntroBeatRules.ReleaseWeight(Elapsed, ReleaseTime, P.SnapReleaseSeconds);

            // 축은 보스 루트 기준: 월드 회전 = 루트 × 꺾임 × 루트⁻¹ 을 뼈의 월드 회전 앞에 곱한다 (뼈의 축과 무관)
            Quaternion Root = transform.rotation;
            Quaternion RootInverse = Quaternion.Inverse(Root);
            for (int I = 0; I < SnapCount && Release > 0f; I++) // 꺾임이 다 풀려도 아래 응시는 계속한다
            {
                float Weight = BossIntroBeatRules.SnapWeight(Elapsed - SnapTimes[I], P.SnapSeconds, P.SnapOvershoot) * Release;
                if (Weight <= 0f || SnapBones[I] == null)
                {
                    continue;
                }

                SnapBones[I].rotation = Root * Quaternion.Euler(SnapEulers[I] * Weight) * RootInverse * SnapBones[I].rotation;
            }

            if (LookStartTime >= 0f && Elapsed >= LookStartTime)
            {
                float Ratio = Mathf.Clamp01((Elapsed - LookStartTime) / Mathf.Max(0.1f, P.LookAtCameraSeconds));
                // 응시는 꺾임과 따로 풀린다 (꺾임은 고개를 들 때, 응시는 포효 때)
                float LookWeight = Ratio * Ratio * (3f - 2f * Ratio) * BossIntroBeatRules.ReleaseWeight(Elapsed, LookReleaseTime, P.LookReleaseSeconds);
                if (ViewCamera == null || !ViewCamera.isActiveAndEnabled) ViewCamera = Camera.main;
                if (ViewCamera != null)
                {
                    ApplyLookAt(NeckBone, HeadBone, HeadFaceLocal, HeadUpLocal, ViewCamera.transform.position, LookWeight, P.LookAtNeckShare);
                }
            }
        }

        private void SetPose(int Pose)
        {
            if (Pose == AppliedPose || BodyAnimator == null || BodyAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            if (!bParamChecked)
            {
                bParamChecked = true;
                AnimatorControllerParameter[] Parameters = BodyAnimator.parameters;
                for (int I = 0; I < Parameters.Length; I++)
                {
                    if (Parameters[I].nameHash == PoseHash && Parameters[I].type == AnimatorControllerParameterType.Int)
                    {
                        bHasPoseParam = true;
                        break;
                    }
                }
            }

            AppliedPose = Pose;
            if (bHasPoseParam && BodyAnimator.isActiveAndEnabled) // 디스폰으로 꺼지는 중이면 꺼진 Animator 경고가 난다
            {
                BodyAnimator.SetInteger(PoseHash, Pose);
            }
        }
    }
}
