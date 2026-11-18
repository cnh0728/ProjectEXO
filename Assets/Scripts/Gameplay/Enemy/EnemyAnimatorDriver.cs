using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 적 애니메이터 파라미터. 호스트가 호출하고 NetworkAnimator(서버 권한)가 전파한다.
    /// 공격 클립 길이를 공격 정의의 총 시간에 맞추기 위해 ActionSpeed 배수를 쓴다 (플레이어와 같은 방식).
    /// </summary>
    public sealed class EnemyAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string ActionSpeedParameter = "ActionSpeed";
        public const string GroggyParameter = "bGroggy";
        public const string HitTrigger = "Hit";
        public const string DeathTrigger = "Death";
        // [2026-11-18 추가] DEC-070: 보스 전투 전 대기 동작(춤 등). 이 파라미터가 있는 컨트롤러에서만 쓴다 (AC_Enemy_MiniBoss01). 없는 컨트롤러(AC_Enemy)는 건너뛴다.
        public const string PreFightParameter = "bPreFight";

        private static readonly int PreFightHash = Animator.StringToHash(PreFightParameter);
        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);
        private static readonly int GroggyHash = Animator.StringToHash(GroggyParameter);
        private static readonly int HitHash = Animator.StringToHash(HitTrigger);
        private static readonly int DeathHash = Animator.StringToHash(DeathTrigger);

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private float SpeedDampTime = 0.1f;
        [SerializeField] private float MinActionSpeed = 0.2f;
        [SerializeField] private float MaxActionSpeed = 12f;

        private IAnimatorTriggerSink TriggerSink;

        public Animator Animator => TargetAnimator;

        private void Awake()
        {
            TriggerSink = new DirectAnimatorTriggerSink(TargetAnimator);
        }

        public void SetTriggerSink(IAnimatorTriggerSink InSink)
        {
            TriggerSink = InSink ?? new DirectAnimatorTriggerSink(TargetAnimator);
        }

        public void SetSpeed(float NormalizedSpeed, float DeltaTime)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetFloat(SpeedHash, NormalizedSpeed, SpeedDampTime, DeltaTime);
            }
        }

        public void SetGroggy(bool bGroggy)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(GroggyHash, bGroggy);
            }
        }

        // [2026-11-18 추가] DEC-070: 전투 전 대기 파라미터가 컨트롤러에 있는지 (처음 쓸 때 한 번만 확인)
        private bool bPreFightChecked;
        private bool bHasPreFightParameter;

        /// <summary>
        /// [2026-11-18 추가] DEC-070: 전투 전 대기 동작을 켜고 끈다. 컨트롤러에 <see cref="PreFightParameter"/>가 없으면 아무것도 하지 않는다 —
        /// 금군·훈련 보스(AC_Enemy)는 영향이 없다.
        /// </summary>
        public void SetPreFight(bool bPreFight)
        {
            if (TargetAnimator == null || TargetAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            if (!bPreFightChecked)
            {
                bPreFightChecked = true;
                AnimatorControllerParameter[] Parameters = TargetAnimator.parameters;
                for (int I = 0; I < Parameters.Length; I++)
                {
                    if (Parameters[I].nameHash == PreFightHash && Parameters[I].type == AnimatorControllerParameterType.Bool)
                    {
                        bHasPreFightParameter = true;
                        break;
                    }
                }
            }

            if (bHasPreFightParameter)
            {
                TargetAnimator.SetBool(PreFightHash, bPreFight);
            }
        }

        public void PlayAttack(FEnemyAttackDefinition Attack)
        {
            if (TargetAnimator == null || Attack == null)
            {
                return;
            }

            // [2026-11-03 변경] 데이터의 클립 참조를 우선한다 (이름 매칭은 이전 데이터 호환용)
            float ClipLength = Attack.Clip != null ? Attack.Clip.length : FindClipLength(Attack.ClipName);
            float Speed = ClipLength > 0f && Attack.TotalDuration > 0f
                ? Mathf.Clamp(ClipLength / Attack.TotalDuration, MinActionSpeed, MaxActionSpeed)
                : 1f;
            TargetAnimator.SetFloat(ActionSpeedHash, Speed);
            TriggerSink.SetTrigger(Animator.StringToHash(Attack.AnimatorTrigger));
        }

        public void PlayHit()
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetFloat(ActionSpeedHash, 1f);
                TriggerSink.SetTrigger(HitHash);
            }
        }

        public void PlayDeath()
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetFloat(ActionSpeedHash, 1f);
                TriggerSink.SetTrigger(DeathHash);
            }
        }

        private float FindClipLength(string ClipName)
        {
            RuntimeAnimatorController Controller = TargetAnimator.runtimeAnimatorController;
            if (Controller == null || string.IsNullOrEmpty(ClipName))
            {
                return 0f;
            }

            AnimationClip[] Clips = Controller.animationClips;
            for (int I = 0; I < Clips.Length; I++)
            {
                if (Clips[I] != null && Clips[I].name == ClipName)
                {
                    return Clips[I].length;
                }
            }

            return 0f;
        }
    }
}
