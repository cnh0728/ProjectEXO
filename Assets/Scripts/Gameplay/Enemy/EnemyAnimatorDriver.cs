using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class EnemyAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string ActionSpeedParameter = "ActionSpeed";
        public const string GroggyParameter = "bGroggy";
        public const string HitTrigger = "Hit";
        public const string HitLightTrigger = "HitLight";
        public const string DeathTrigger = "Death";
        public const string PreFightParameter = "bPreFight";
        public const string PhaseChangeParameter = "bPhaseChange";
        // 보스 공격 사이 횡이동 (오른쪽 +, MoveSpeed로 나눈 값). 파라미터가 없는 컨트롤러는 건너뛴다.
        public const string StrafeParameter = "StrafeX";
        private static readonly int StrafeHash = Animator.StringToHash(StrafeParameter);
        // 일반몹 소리 확인 자세 (0 없음, 1 멈춰서 봄, 2 둘러보기). 호스트가 쓰고 NetworkAnimator가 옮긴다.
        public const string InvestigatePoseParameter = "InvestigatePose";
        public const int InvestigatePoseNone = 0;
        public const int InvestigatePoseTurn = 1;
        public const int InvestigatePoseLook = 2;
        private static readonly int InvestigatePoseHash = Animator.StringToHash(InvestigatePoseParameter);

        private static readonly int PreFightHash = Animator.StringToHash(PreFightParameter);
        private static readonly int PhaseChangeHash = Animator.StringToHash(PhaseChangeParameter);
        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);
        private static readonly int GroggyHash = Animator.StringToHash(GroggyParameter);
        private static readonly int HitHash = Animator.StringToHash(HitTrigger);
        private static readonly int HitLightHash = Animator.StringToHash(HitLightTrigger);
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

        public void SetStrafe(float NormalizedSpeed, float DeltaTime)
        {
            if (HasOptionalParameters() && bHasStrafeParameter)
            {
                TargetAnimator.SetFloat(StrafeHash, NormalizedSpeed, SpeedDampTime, DeltaTime);
            }
        }

        public void SetGroggy(bool bGroggy)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(GroggyHash, bGroggy);
            }
        }

        private bool bOptionalParametersChecked;
        private bool bHasPreFightParameter;
        private bool bHasPhaseChangeParameter;
        private bool bHasInvestigatePoseParameter;
        private bool bHasStrafeParameter;
        private int InvestigatePose;

        // 상모 끈(BoneChainMotion)이 전투 전 느린 상모를 고를 때 읽는다. 상태 변경 때 모든 피어에서 불린다.
        public bool bIsPreFight { get; private set; }

        public void SetPreFight(bool bPreFight)
        {
            bIsPreFight = bPreFight;
            if (HasOptionalParameters() && bHasPreFightParameter)
            {
                TargetAnimator.SetBool(PreFightHash, bPreFight);
            }
        }

        public void SetPhaseChange(bool bPhaseChange)
        {
            if (HasOptionalParameters() && bHasPhaseChangeParameter)
            {
                TargetAnimator.SetBool(PhaseChangeHash, bPhaseChange);
            }
        }

        // 이름은 보스 데이터가 정한다. 파라미터가 없는 컨트롤러는 건너뛴다
        public void SetOptionalBool(string ParameterName, bool bValue)
        {
            if (TargetAnimator == null || string.IsNullOrEmpty(ParameterName))
            {
                return;
            }

            int Hash = Animator.StringToHash(ParameterName);
            AnimatorControllerParameter[] Parameters = TargetAnimator.parameters;
            for (int I = 0; I < Parameters.Length; I++)
            {
                if (Parameters[I].nameHash == Hash && Parameters[I].type == AnimatorControllerParameterType.Bool)
                {
                    TargetAnimator.SetBool(Hash, bValue);
                    return;
                }
            }

            Debug.LogError($"[{nameof(EnemyAnimatorDriver)}] {name}: 애니메이터에 bool 파라미터 {ParameterName}가 없습니다.", this);
        }

        public void SetInvestigatePose(int Pose)
        {
            if (Pose != InvestigatePose && HasOptionalParameters() && bHasInvestigatePoseParameter)
            {
                InvestigatePose = Pose;
                TargetAnimator.SetInteger(InvestigatePoseHash, Pose);
            }
        }

        private bool HasOptionalParameters()
        {
            if (TargetAnimator == null || TargetAnimator.runtimeAnimatorController == null)
            {
                return false;
            }

            if (!bOptionalParametersChecked)
            {
                bOptionalParametersChecked = true;
                AnimatorControllerParameter[] Parameters = TargetAnimator.parameters;
                for (int I = 0; I < Parameters.Length; I++)
                {
                    if (Parameters[I].type == AnimatorControllerParameterType.Int && Parameters[I].nameHash == InvestigatePoseHash)
                    {
                        bHasInvestigatePoseParameter = true;
                    }

                    if (Parameters[I].type == AnimatorControllerParameterType.Float && Parameters[I].nameHash == StrafeHash)
                    {
                        bHasStrafeParameter = true;
                    }

                    if (Parameters[I].type != AnimatorControllerParameterType.Bool)
                    {
                        continue;
                    }

                    if (Parameters[I].nameHash == PreFightHash)
                    {
                        bHasPreFightParameter = true;
                    }
                    else if (Parameters[I].nameHash == PhaseChangeHash)
                    {
                        bHasPhaseChangeParameter = true;
                    }
                }
            }

            return true;
        }

        public void PlayAttack(FEnemyAttackDefinition Attack)
        {
            if (TargetAnimator == null || Attack == null)
            {
                return;
            }

            float ClipLength = GetClipLength(Attack);
            float Speed = HasUsableLead(Attack, ClipLength)
                ? Mathf.Clamp(Attack.LeadSpeed, MinActionSpeed, MaxActionSpeed)
                : FitSpeed(ClipLength, Attack.TotalDuration);
            TargetAnimator.SetFloat(ActionSpeedHash, Speed);
            TriggerSink.SetTrigger(Animator.StringToHash(Attack.AnimatorTrigger));
        }

        public void PlayAttackAfterLead(FEnemyAttackDefinition Attack)
        {
            if (TargetAnimator == null || Attack == null)
            {
                return;
            }

            float ClipLength = GetClipLength(Attack);
            if (HasUsableLead(Attack, ClipLength))
            {
                TargetAnimator.SetFloat(ActionSpeedHash, FitSpeed(ClipLength - Attack.LeadClipSeconds, Attack.TotalDuration - Attack.LeadDuration));
            }
        }

        private static bool HasUsableLead(FEnemyAttackDefinition Attack, float ClipLength)
        {
            return Attack.bHasLead && ClipLength > Attack.LeadClipSeconds && Attack.TotalDuration > Attack.LeadDuration;
        }

        private float FitSpeed(float ClipSeconds, float DurationSeconds)
        {
            return ClipSeconds > 0f && DurationSeconds > 0f ? Mathf.Clamp(ClipSeconds / DurationSeconds, MinActionSpeed, MaxActionSpeed) : 1f;
        }

        private float GetClipLength(FEnemyAttackDefinition Attack)
        {
            return Attack.Clip != null ? Attack.Clip.length : FindClipLength(Attack.ClipName);
        }

        public void PlayHit()
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetFloat(ActionSpeedHash, 1f);
                TriggerSink.SetTrigger(HitHash);
            }
        }

        public void PlayHitLight()
        {
            if (TargetAnimator != null)
            {
                TriggerSink.SetTrigger(HitLightHash);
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
