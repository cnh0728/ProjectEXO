using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-074: 진입 컷씬 동안 보스의 몸 연출 (보스 프리팹, 모든 피어). 네트워크를 모른다.
    /// (1) 애니메이터 자세: 박자 데이터의 <c>AnimatorPose</c>를 Int 파라미터 <see cref="PoseParameter"/>에 넣는다
    ///     (1 = 가면에 손 올리기, 2 = 관절 뒤틀림 클립 — 어느 값이 어느 상태인지는 AC_Enemy_MiniBoss01의 전이가 정한다).
    ///     모든 피어가 같은 상태 값(컷씬)으로 같은 값을 넣는다 — 호스트의 NetworkAnimator가 보내는 값과 같다(bPreFight와 같은 방식).
    /// (2) 관절 꺾임: 애니메이션이 본을 옮긴 뒤(LateUpdate) 박자의 부위를 보스 루트 기준 각도로 덧씌워 꺾는다. 컷씬 동안만, 이 피어 화면에서만.
    /// 컷씬이 어떻게 끝나든(끝까지·건너뛰기·리셋·디스폰) 자세는 0(대기)으로 돌리고 꺾임은 그 프레임부터 그리지 않는다 —
    /// 애니메이터가 다음 프레임에 본을 다시 쓰므로 남는 것이 없다.
    /// 실행 순서: 카메라 디렉터(-50)보다 먼저 꺾어야 카메라가 꺾인 관절을 본다.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-60)]
    public sealed class BossIntroBodyDirector : MonoBehaviour
    {
        /// <summary>컷씬 자세 Int 파라미터 (0 = 대기). 이 파라미터가 없는 컨트롤러는 자세를 건너뛴다 (테스트가 미니보스 1 컨트롤러를 검사).</summary>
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
        // [2026-11-18 추가] 카메라 응시: 기본 자세(T포즈)에서 얼굴이 보스 정면을 볼 때의 머리 뼈 기준 얼굴·위 방향 (모델마다 뼈 축이 달라 처음에 한 번 잰다)
        private Transform NeckBone;
        private Transform HeadBone;
        private Vector3 HeadFaceLocal = Vector3.forward;
        private Vector3 HeadUpLocal = Vector3.up;
        private float LookStartTime = -1f;
        private float LookReleaseTime = -1f; // [2026-11-19 추가]
        private Camera ViewCamera;

        /// <summary>지금 넣어 둔 자세 값 (확인용).</summary>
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
            CaptureFaceAxes(); // [2026-11-18 추가] 애니메이션이 돌기 전(프리팹 기본 자세)에 잰다
        }

        /// <summary>[2026-11-18 추가] 기본 자세에서 얼굴 = 보스 정면, 머리 위 = 보스 위라고 보고 머리 뼈 기준 축을 기억한다.</summary>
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

        /// <summary>
        /// [2026-11-18 추가] 머리(와 목)를 돌려 얼굴이 <paramref name="Target"/>을 보게 한다 (가중치 1이면 정확히, 고개 기울기도 바로 선다).
        /// 목이 <paramref name="NeckShare"/>만큼 먼저 돌고 머리가 나머지를 맡는다. 애니메이션·꺾임이 적용된 뒤(LateUpdate)에 부른다.
        /// </summary>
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
            PrepareSnaps(Data); // 부위·시각은 컷씬 시작 때 한 번만 구한다
        }

        private void OnIntroFinished(bool bCutShort)
        {
            End();
        }

        private void End()
        {
            bRunning = false;
            SetFrozen(false); // [2026-11-18 추가] 건너뛰기·리셋·디스폰에도 멈춤을 푼다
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
            // [2026-11-18 추가] 카메라 응시 시작 시각 (없으면 -1)
            LookReleaseTime = Data.GetLookReleaseTime(); // [2026-11-19 추가]
            LookStartTime = -1f;
            for (int I = 0; I < Total && LookStartTime < 0f; I++)
            {
                if (Data.Beats[I] != null && Data.Beats[I].bLookAtCamera) LookStartTime = Data.GetBeatTime(I);
            }
        }

        private void Update()
        {
            if (!bRunning)
            {
                return;
            }

            // 자세 = 지금까지 지난 박자 중 자세를 정한 마지막 것 (건너뛴 박자가 있어도 지금 시각 기준으로 맞는다)
            BossIntroData Data = Intro.IntroData;
            float Elapsed = Intro.Elapsed;
            int Pose = 0;
            bool bFreeze = false; // [2026-11-18 추가] 자세 멈춤 — 다음 자세 박자에서 풀린다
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

        // [2026-11-18 추가] 애니메이션 멈춤 (각 피어 로컬 — Animator 재생 속도는 동기화 대상이 아니다)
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
            for (int I = 0; I < SnapCount && Release > 0f; I++) // [2026-11-19 변경] 꺾임이 다 풀려도 아래 응시는 계속한다
            {
                float Weight = BossIntroBeatRules.SnapWeight(Elapsed - SnapTimes[I], P.SnapSeconds, P.SnapOvershoot) * Release;
                if (Weight <= 0f || SnapBones[I] == null)
                {
                    continue;
                }

                SnapBones[I].rotation = Root * Quaternion.Euler(SnapEulers[I] * Weight) * RootInverse * SnapBones[I].rotation;
            }

            // [2026-11-18 추가] 얼굴 공개 뒤 고개를 스르륵 들어 이 피어의 카메라를 본다 (꺾임 위에 덧씌움, 꺾임이 풀릴 때 함께 풀림)
            if (LookStartTime >= 0f && Elapsed >= LookStartTime)
            {
                float Ratio = Mathf.Clamp01((Elapsed - LookStartTime) / Mathf.Max(0.1f, P.LookAtCameraSeconds));
                // [2026-11-19 변경] 응시는 꺾임과 따로 풀린다 (꺾임은 고개를 들 때 풀리고 응시는 포효 때)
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
            if (bHasPoseParam && BodyAnimator.isActiveAndEnabled) // 디스폰으로 꺼지는 중이면 쓰지 않는다 (꺼진 Animator 경고 방지)
            {
                BodyAnimator.SetInteger(PoseHash, Pose);
            }
        }
    }
}
