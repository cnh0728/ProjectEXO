using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-03 추가] 동작 하나의 애니메이션 설정 (DEC-025·026).
    /// <see cref="Clip"/>은 길이 보정(ActionSpeed)과 검증용이며, 실제 재생 클립은 <see cref="PlayerAnimationSetData.Controller"/>의 같은 이름 상태가 정한다 (EditMode 테스트가 둘이 같은지 확인).
    /// </summary>
    [Serializable]
    public sealed class FActionAnimation
    {
        public EPlayerAnimAction Action;
        public AnimationClip Clip;
        /// <summary>true면 이 동작 동안 클립의 수평 루트 이동을 캐릭터 이동으로 쓴다 (소유자만). false면 코드 이동(회피 속도 곡선 등)을 쓴다.</summary>
        public bool bUseRootMotion;
        /// <summary>루트 이동 배율. 클립 이동량을 전투 수치(예: 회피 거리)에 맞출 때 쓴다.</summary>
        public float RootMotionScale = 1f;
        /// <summary>
        /// [2026-11-04 추가] true면 루트 이동이 적의 정지 거리(FPlayerCombatConfig.RootMotionStopDistance) 안으로 들어가지 않는다 (DEC-029).
        /// [2026-11-04 변경] 회피도 적에 막힌다(개발자 지시) — 쌍검은 공격·패링·회피 모두 켠다. 정면이면 멈추고 사선이면 적 둘레를 따라 비껴 지나간다(벽 슬라이드).
        /// </summary>
        public bool bStopAtTarget;
    }

    /// <summary>
    /// [2026-11-06 추가] DEC-044: 충전(활 당기기·강공격 모으기) 중 상체 자세. AC_Player의 상체 레이어 Charge 상태가 재생한다.
    /// 클립은 충전 비율 0~1에 맞춰 <see cref="StartNormalizedTime"/>~<see cref="EndNormalizedTime"/> 구간을 따라가고, 완충이면 끝 프레임에 멈춘다.
    /// <see cref="Clip"/>이 비어 있으면 충전 자세 없이 이동 동작만 나온다(이전 동작).
    /// [2026-11-06 변경] DEC-045: 상체 레이어는 평소 가중치 0이고 충전 중에만 1로 섞는다(빈 상태 방식은 쌍검 상체를 굳혀 폐기).
    /// </summary>
    [Serializable]
    public sealed class FChargeAnimation
    {
        [Tooltip("충전 중 상체 클립. 비우면 충전 자세 없음. 컨트롤러(Override)의 Charge 상태 클립과 같아야 한다 (EditMode 테스트가 검사).")]
        public AnimationClip Clip;
        [Tooltip("충전 0%일 때 보여 줄 클립 위치 (0~1, 클립 길이 비율). 예: 활을 들어 올리기 시작하는 지점.")]
        [Range(0f, 1f)] public float StartNormalizedTime = 0f;
        [Tooltip("완충(100%)일 때 멈출 클립 위치 (0~1). 예: 활시위를 끝까지 당긴 지점. 미리보기에서 확인해 맞춘다.")]
        [Range(0f, 1f)] public float EndNormalizedTime = 1f;
        // [2026-11-06 추가] DEC-045: 상체 레이어 가중치를 0↔1로 섞는 시간. 충전이 끝나면(발사·패링·회피·피격) 이 시간 안에 이동 상체로 돌아온다.
        [Tooltip("충전 시작 때 상체 자세가 덮이는 시간(초).")]
        [Min(0f)] public float BlendInSeconds = 0.12f;
        [Tooltip("충전이 끝났을 때(발사·캔슬) 원래 상체 동작으로 돌아오는 시간(초).")]
        [Min(0f)] public float BlendOutSeconds = 0.1f;

        // [2026-11-06 추가] DEC-046: 상체만 클립을 따르면 골반은 이동 동작을 따라가므로 조준선이 돌아간다 (측정: 서서 38°, 달리며 107° 왼쪽).
        // 켜면 애니메이션 뒤에 척추를 수직축으로 돌려 (AimFromBone → AimToBone) 선이 캐릭터 정면(=조준 방향)을 보게 한다.
        [Header("조준 보정")]
        [Tooltip("충전 자세 동안 척추를 돌려 조준선을 캐릭터 정면에 맞춘다.")]
        public bool bAlignAimToFacing;
        [Tooltip("조준선 시작 본 (시위를 당기는 손).")]
        public HumanBodyBones AimFromBone = HumanBodyBones.RightHand;
        [Tooltip("조준선 끝 본 (활을 쥔 손).")]
        public HumanBodyBones AimToBone = HumanBodyBones.LeftHand;
        [Tooltip("척추를 최대 몇 도까지 돌릴지.")]
        [Range(0f, 180f)] public float MaxAimCorrectionDegrees = 150f;

        // [2026-11-07 추가] DEC-048: 클립 자세(활 들어 올리기)를 충전의 앞부분에서 끝낸다. 남은 구간은 자세를 고정하고 코드(활 IK)가 시위만 당긴다.
        [Tooltip("충전 비율이 이 값에 이르면 클립이 끝 위치에 도착해 멈춘다. 1이면 충전 내내 클립을 늘려 재생(이전 동작).")]
        [Range(0.05f, 1f)] public float PoseCompleteRatio = 1f;

        public bool bHasPose => Clip != null;

        public float Evaluate(float ChargeRatio)
        {
            float Complete = PoseCompleteRatio > 0f ? PoseCompleteRatio : 1f;
            return Mathf.Lerp(StartNormalizedTime, EndNormalizedTime, Mathf.Clamp01(ChargeRatio / Complete));
        }
    }

    /// <summary>
    /// [2026-11-03 추가] 무기별 플레이어 애니메이션 세트 (DA_AnimSet_*, DEC-026).
    /// 무기 프리팹의 WeaponDefinition이 참조하고, 장착 시 PlayerAnimatorDriver가 컨트롤러·클립 길이·루트 모션 설정을 이것으로 바꾼다.
    /// 새 무기 애니메이션 = AC_Player 기반 AnimatorOverrideController + 이 에셋 하나 (코드 수정 없음).
    /// </summary>
    [CreateAssetMenu(fileName = "DA_AnimSet_", menuName = "ProjectEXO/Animation/Player Animation Set")]
    public sealed class PlayerAnimationSetData : ScriptableObject
    {
        /// <summary>AC_Player 또는 AC_Player를 기반으로 한 AnimatorOverrideController. 다른 컨트롤러는 파라미터가 달라 NetworkAnimator 동기화가 깨지므로 쓰지 않는다.</summary>
        [SerializeField] private RuntimeAnimatorController AnimatorController;
        [SerializeField] private FActionAnimation[] Actions = Array.Empty<FActionAnimation>();
        // [2026-11-06 추가] DEC-044: 충전 중 상체 자세 (상하체 분리)
        [SerializeField] private FChargeAnimation ChargeAnimation = new FChargeAnimation();
        // [2026-11-13 추가] 개발자 지시 "가드 누르는 동안 가드 자세 유지": Guard 상태는 클립을 재생하지 않고 이 위치의 자세에 멈춘다(GuardPoseTime).
        // 쌍검 Defence_02는 막는 자세가 0.17~0.42 구간이고 끝 프레임은 기본 자세라, 그냥 재생하면 가드가 풀려 보였다.
        [Tooltip("가드 중 고정할 Guard 클립 위치 (0~1, 클립 길이 비율). 막는 자세가 가장 잘 보이는 지점을 미리보기로 골라 넣는다.")]
        [SerializeField, Range(0f, 1f)] private float GuardPoseNormalizedTime = 0.3f;

        // [2026-11-13 추가] 가드 성공 반동 (개발자 지시): 팔(어깨 아래~손)은 가드 자세를 두고 나머지 몸만 피격 클립을 섞는 GuardReact 레이어의 섞임 시간.
        // 클립은 컨트롤러(Override)의 GuardHit 상태가 정한다 (쌍검 Hit_Head_Front, 활 Archer_Hit01).
        [Tooltip("가드 반동이 시작될 때 몸이 피격 클립으로 넘어가는 시간(초).")]
        [SerializeField, Min(0f)] private float GuardHitBlendInSeconds = 0.05f;
        [Tooltip("가드 반동 클립이 끝나기 전 가드 자세로 돌아오는 시간(초). 클립 끝에서 이만큼 앞부터 섞여 돌아온다.")]
        [SerializeField, Min(0f)] private float GuardHitBlendOutSeconds = 0.15f;

        // [2026-11-13 추가] 개발자 지시 "쌍검 가드 시 칼이 머리를 뚫음 → 팔을 펴서 칼을 앞으로": 가드 중 양손을 캐릭터 기준(x 오른쪽, y 위, z 앞)으로 이만큼 옮긴다(2본 IK, 손 회전은 클립 그대로).
        // 측정(Defence_02 0.3 지점): 보정 없으면 왼손 칼날이 머리 중심에서 0.06m, (0, -0.1, 0.3)이면 0.23m. 0이면 보정 없음(활).
        [Tooltip("가드 중 양손 위치 보정 (m, 캐릭터 기준 x 오른쪽·y 위·z 앞). 칼이 몸·머리를 뚫으면 z를 늘린다. 0이면 끈다.")]
        [SerializeField] private Vector3 GuardHandOffset = Vector3.zero;
        [Tooltip("가드 손 보정이 켜지고 꺼지는 섞임 시간(초).")]
        [SerializeField, Min(0f)] private float GuardHandBlendSeconds = 0.1f;

        public RuntimeAnimatorController Controller => AnimatorController;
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
