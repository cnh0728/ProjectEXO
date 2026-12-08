using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FActionAnimation
    {
        public EPlayerAnimAction Action;
        public AnimationClip Clip;
        public bool bUseRootMotion;
        [Tooltip("루트 모션 이동 배율. 회피(Dodge)는 이 값을 쓰지 않고 클립 이동을 DA_PlayerCombat의 DodgeDistance에 맞춘다.")]
        public float RootMotionScale = 1f;
        public bool bStopAtTarget;
        [Tooltip("무기 트레일을 켤 구간 시작 (0~1, 동작 시간 비율). 칼을 손에서 돌리는 준비 동작 등을 빼고 싶을 때 올린다.")]
        [Range(0f, 1f)] public float TrailStart = 0f;
        [Tooltip("무기 트레일을 끌 구간 끝 (0~1, 동작 시간 비율). 1이면 동작 끝까지.")]
        [Range(0f, 1f)] public float TrailEnd = 1f;

        public bool IsTrailActive(float Progress) => Progress >= TrailStart && Progress <= TrailEnd;

        public float PlanarRootDistance => Clip != null ? new Vector2(Clip.averageSpeed.x, Clip.averageSpeed.z).magnitude * Clip.length : 0f;
    }

    [Serializable]
    public sealed class FChargeAnimation
    {
        [Tooltip("충전 중 상체 클립. 비우면 충전 자세 없음. 컨트롤러(Override)의 Charge 상태 클립과 같아야 한다 (EditMode 테스트가 검사).")]
        public AnimationClip Clip;
        [Tooltip("충전 0%일 때 보여 줄 클립 위치 (0~1, 클립 길이 비율). 예: 활을 들어 올리기 시작하는 지점.")]
        [Range(0f, 1f)] public float StartNormalizedTime = 0f;
        [Tooltip("완충(100%)일 때 멈출 클립 위치 (0~1). 예: 활시위를 끝까지 당긴 지점. 미리보기에서 확인해 맞춘다.")]
        [Range(0f, 1f)] public float EndNormalizedTime = 1f;
        [Tooltip("충전 시작 때 상체 자세가 덮이는 시간(초).")]
        [Min(0f)] public float BlendInSeconds = 0.12f;
        [Tooltip("충전이 끝났을 때(발사·캔슬) 원래 상체 동작으로 돌아오는 시간(초).")]
        [Min(0f)] public float BlendOutSeconds = 0.1f;

        [Header("조준 보정")]
        [Tooltip("충전 자세 동안 척추를 돌려 조준선을 캐릭터 정면에 맞춘다.")]
        public bool bAlignAimToFacing;
        [Tooltip("조준선 시작 본 (시위를 당기는 손).")]
        public HumanBodyBones AimFromBone = HumanBodyBones.RightHand;
        [Tooltip("조준선 끝 본 (활을 쥔 손).")]
        public HumanBodyBones AimToBone = HumanBodyBones.LeftHand;
        [Tooltip("척추를 최대 몇 도까지 돌릴지.")]
        [Range(0f, 180f)] public float MaxAimCorrectionDegrees = 150f;

        [Tooltip("충전 비율이 이 값에 이르면 클립이 끝 위치에 도착해 멈춘다. 1이면 충전 내내 클립을 늘려 재생(이전 동작).")]
        [Range(0.05f, 1f)] public float PoseCompleteRatio = 1f;

        [Header("완충 후 숨쉬기")]
        [Tooltip("완충 뒤 끝 위치에서 앞쪽으로 되돌아갔다 오는 폭 (0~1, 클립 길이 비율). 0이면 흔들지 않는다.")]
        [Range(0f, 1f)] public float HoldSwayNormalized = 0f;
        [Tooltip("완충 뒤 흔들림 한 번(갔다 오기)에 걸리는 시간(초).")]
        [Min(0.1f)] public float HoldSwayPeriodSeconds = 2.2f;

        public bool bHasPose => Clip != null;

        public float Evaluate(float ChargeRatio)
        {
            float Complete = PoseCompleteRatio > 0f ? PoseCompleteRatio : 1f;
            return Mathf.Lerp(StartNormalizedTime, EndNormalizedTime, Mathf.Clamp01(ChargeRatio / Complete));
        }

        public float EvaluateHold(float SecondsSinceFull)
        {
            float End = Evaluate(1f);
            if (HoldSwayNormalized <= 0f || SecondsSinceFull <= 0f)
            {
                return End;
            }

            float Period = Mathf.Max(0.1f, HoldSwayPeriodSeconds);
            float Wave = 0.5f - 0.5f * Mathf.Cos(SecondsSinceFull / Period * 2f * Mathf.PI);
            float Direction = EndNormalizedTime >= StartNormalizedTime ? -1f : 1f;
            return Mathf.Clamp01(End + Direction * HoldSwayNormalized * Wave);
        }
    }

    [Serializable]
    public sealed class FFinisherAnimation
    {
        [Tooltip("보스 막타 컷씬에서 처치자가 하는 동작. 비우면 동작 없이 카메라만 움직인다.")]
        public AnimationClip Clip;
        [Tooltip("칼·화살이 보스에 맞는 순간 (0~1, 클립 길이 비율). 이 순간 보스가 사망 동작을 시작한다.")]
        [Range(0f, 1f)] public float ImpactNormalizedTime = 0.5f;
        [Min(0.05f)] public float PlaybackSpeed = 1f;
        [Tooltip("켜면 보스 정면 가까이 세운다 (근접 무기). 끄면 제자리에서 보스를 본다 (활).")]
        public bool bApproachTarget = true;
        [Min(0f)] public float BlendInSeconds = 0.1f;
        [Min(0f)] public float BlendOutSeconds = 0.3f;

        public bool bHasClip => Clip != null;

        public float ImpactSeconds => Clip != null ? Clip.length * ImpactNormalizedTime / PlaybackSpeed : 0f;
    }

    [CreateAssetMenu(fileName = "DA_AnimSet_",menuName = "ProjectEXO/Animation/Player Animation Set")]
    public sealed class PlayerAnimationSetData : ScriptableObject
    {
        [SerializeField] private RuntimeAnimatorController AnimatorController;
        [SerializeField] private FActionAnimation[] Actions = Array.Empty<FActionAnimation>();
        [SerializeField] private FChargeAnimation ChargeAnimation = new FChargeAnimation();
        [Tooltip("가드 중 고정할 Guard 클립 위치 (0~1, 클립 길이 비율). 막는 자세가 가장 잘 보이는 지점을 미리보기로 골라 넣는다.")]
        [SerializeField, Range(0f, 1f)] private float GuardPoseNormalizedTime = 0.3f;

        [Tooltip("가드 반동이 시작될 때 몸이 피격 클립으로 넘어가는 시간(초).")]
        [SerializeField, Min(0f)] private float GuardHitBlendInSeconds = 0.05f;
        [Tooltip("가드 반동 클립이 끝나기 전 가드 자세로 돌아오는 시간(초). 클립 끝에서 이만큼 앞부터 섞여 돌아온다.")]
        [SerializeField, Min(0f)] private float GuardHitBlendOutSeconds = 0.15f;

        [Tooltip("가드 중 양손 위치 보정 (m, 캐릭터 기준 x 오른쪽·y 위·z 앞). 칼이 몸·머리를 뚫으면 z를 늘린다. 0이면 끈다.")]
        [SerializeField] private Vector3 GuardHandOffset = Vector3.zero;
        [Tooltip("가드 손 보정이 켜지고 꺼지는 섞임 시간(초).")]
        [SerializeField, Min(0f)] private float GuardHandBlendSeconds = 0.1f;

        [Header("보스 막타 피니셔")]
        [SerializeField] private FFinisherAnimation FinisherAnimation = new FFinisherAnimation();

        public RuntimeAnimatorController Controller => AnimatorController;
        public FFinisherAnimation Finisher => FinisherAnimation;
        public Vector3 GuardHandOffsetLocal => GuardHandOffset;
        public float GuardHandBlend => GuardHandBlendSeconds;
        public float GuardHitBlendIn => GuardHitBlendInSeconds;
        public float GuardHitBlendOut => GuardHitBlendOutSeconds;
        public float GuardPoseTime => GuardPoseNormalizedTime;
        public FActionAnimation[] ActionAnimations => Actions;
        public FChargeAnimation Charge => ChargeAnimation;

        public bool TryGet(EPlayerAnimAction Action, out FActionAnimation Result)
        {
            if (Actions != null)
            {
                for (int I = 0; I < Actions.Length; I++)
                {
                    if (Actions[I] != null && Actions[I].Action == Action)
                    {
                        Result = Actions[I];
                        return true;
                    }
                }
            }

            Result = null;
            return false;
        }
    }
}
