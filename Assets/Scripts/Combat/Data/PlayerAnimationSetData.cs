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

        public RuntimeAnimatorController Controller => AnimatorController;
        public FActionAnimation[] ActionAnimations => Actions;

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
