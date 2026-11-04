using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 전투 상태를 Animator 파라미터로 옮긴다. 소유자만 호출하고, 원격에서는 NetworkAnimator가 파라미터·트리거를 받아 재생한다.
    /// 동작 클립의 길이는 제각각이고 전투 타이밍은 설정값(초)이므로, 클립 길이 ÷ 원하는 길이를 ActionSpeed 파라미터(상태 속도 배수)로 넣어 맞춘다.
    /// 트리거는 <see cref="IAnimatorTriggerSink"/>를 통해 보낸다 (네트워크에서는 NetworkAnimator.SetTrigger).
    /// [2026-11-03 변경] 클립 이름 하드코딩 표를 없애고, 장착 무기의 애니메이션 세트(<see cref="PlayerAnimationSetData"/>)에서
    /// 컨트롤러·클립 길이·동작별 루트 모션 설정을 읽는다 (DEC-025·026·027). 트리거 이름 = <see cref="EPlayerAnimAction"/> 이름.
    /// </summary>
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string GroundedParameter = "bIsGrounded";
        public const string ActionSpeedParameter = "ActionSpeed";

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int GroundedHash = Animator.StringToHash(GroundedParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);
        // [2026-11-03 추가] 트리거 해시는 열거 이름에서 한 번만 만든다 (AC_Player 트리거 = 열거 이름, EditMode 테스트로 검증)
        private static readonly int[] TriggerHashes = BuildTriggerHashes();

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private float SpeedDampTime = 0.08f;
        [SerializeField] private float MinActionSpeed = 0.2f;
        [SerializeField] private float MaxActionSpeed = 12f;
        /// <summary>[2026-11-03 추가] 무기가 세트를 지정하지 않을 때 쓰는 세트 (DA_AnimSet_*).</summary>
        [SerializeField] private PlayerAnimationSetData DefaultAnimationSet;
        [SerializeField] private PlayerEquipment Equipment;
        [SerializeField] private AnimatorRootMotionRelay RootMotionRelay;

        private readonly float[] ClipLengths = new float[TriggerHashes.Length];
        private readonly bool[] bRootMotion = new bool[TriggerHashes.Length];
        private readonly float[] RootMotionScales = new float[TriggerHashes.Length];
        private readonly bool[] bStopAtTarget = new bool[TriggerHashes.Length];
        private IAnimatorTriggerSink TriggerSink;
        private bool bWarnedMissingSet;

        public Animator Animator => TargetAnimator;
        /// <summary>현재 적용된 세트 (테스트·HUD용). 없으면 null.</summary>
        public PlayerAnimationSetData ActiveSet { get; private set; }

        private void Awake()
        {
            TriggerSink = new DirectAnimatorTriggerSink(TargetAnimator);
            if (Equipment == null) Equipment = GetComponent<PlayerEquipment>();
            if (RootMotionRelay == null && TargetAnimator != null) RootMotionRelay = TargetAnimator.GetComponent<AnimatorRootMotionRelay>();
            ApplyAnimationSet(null);
        }

        private void OnEnable()
        {
            // [2026-11-03 추가] 장비가 바뀌면 모든 피어가 같은 세트로 바꾼다 (Equip은 모든 피어에서 호출된다)
            if (Equipment != null) Equipment.Equipped += OnEquipped;
        }

        private void OnDisable()
        {
            if (Equipment != null) Equipment.Equipped -= OnEquipped;
        }

        private void OnEquipped(int SlotIndex)
        {
            WeaponDefinition Definition = Equipment != null ? Equipment.CurrentDefinition : null;
            ApplyAnimationSet(Definition != null ? Definition.AnimationSet : null);
        }

        /// <summary>Networking 계층이 NetworkAnimator 경유 구현으로 바꾼다. null이면 Animator 직접 호출로 돌아간다.</summary>
        public void SetTriggerSink(IAnimatorTriggerSink InSink)
        {
            TriggerSink = InSink ?? new DirectAnimatorTriggerSink(TargetAnimator);
        }

        /// <summary>
        /// [2026-11-03 추가] 애니메이션 세트를 적용한다. null이면 기본 세트.
        /// 세트가 컨트롤러를 지정하면 교체한다 (AC_Player 기반 Override만 허용 — 파라미터가 같아야 NetworkAnimator가 동기화한다).
        /// </summary>
        public void ApplyAnimationSet(PlayerAnimationSetData InSet)
        {
            PlayerAnimationSetData Set = InSet != null ? InSet : DefaultAnimationSet;
            ActiveSet = Set;
            if (Set == null && !bWarnedMissingSet)
            {
                bWarnedMissingSet = true;
                Debug.LogError($"[PlayerAnimatorDriver] {name}: 애니메이션 세트(DA_AnimSet_*)가 없어 클립 길이 보정·루트 모션이 꺼집니다.", this);
            }

            if (Set != null && Set.Controller != null && TargetAnimator != null && TargetAnimator.runtimeAnimatorController != Set.Controller)
            {
                TargetAnimator.runtimeAnimatorController = Set.Controller;
            }

            for (int I = 0; I < TriggerHashes.Length; I++)
            {
                ClipLengths[I] = 0f;
                bRootMotion[I] = false;
                RootMotionScales[I] = 1f;
                bStopAtTarget[I] = false;
                if (Set != null && Set.TryGet((EPlayerAnimAction)I, out FActionAnimation Entry))
                {
                    ClipLengths[I] = Entry.Clip != null ? Entry.Clip.length : 0f;
                    bRootMotion[I] = Entry.bUseRootMotion;
                    RootMotionScales[I] = Entry.RootMotionScale;
                    bStopAtTarget[I] = Entry.bStopAtTarget; // [2026-11-04 추가] DEC-029
                }
            }
        }

        public void SetLocomotion(float NormalizedSpeed, bool bGrounded, float DeltaTime)
        {
            if (TargetAnimator == null)
            {
                return;
            }

            TargetAnimator.SetFloat(SpeedHash, NormalizedSpeed, SpeedDampTime, DeltaTime);
            TargetAnimator.SetBool(GroundedHash, bGrounded);
        }

        /// <summary>동작을 재생하고 클립이 <paramref name="DurationSeconds"/>에 끝나도록 속도 배수를 맞춘다. 0 이하면 원래 속도.</summary>
        public void PlayAction(EPlayerAnimAction Action, float DurationSeconds)
        {
            int Index = (int)Action;
            if (TargetAnimator == null || Action == EPlayerAnimAction.None || Index >= TriggerHashes.Length)
            {
                return;
            }

            float Speed = 1f;
            float ClipLength = ClipLengths[Index];
            if (DurationSeconds > 0f && ClipLength > 0f)
            {
                Speed = Mathf.Clamp(ClipLength / DurationSeconds, MinActionSpeed, MaxActionSpeed);
            }

            TargetAnimator.SetFloat(ActionSpeedHash, Speed);
            TriggerSink.SetTrigger(TriggerHashes[Index]);
        }

        public void ResetAction(EPlayerAnimAction Action)
        {
            int Index = (int)Action;
            if (Action != EPlayerAnimAction.None && Index < TriggerHashes.Length)
            {
                TriggerSink.ResetTrigger(TriggerHashes[Index]);
            }
        }

        /// <summary>
        /// [2026-11-03 추가] 이 동작이 루트 모션을 쓰면 true와 배율을 돌려준다 (세트 데이터, DEC-025).
        /// [2026-11-04 변경] 적 앞 정지 여부도 함께 돌려준다 (DEC-029).
        /// </summary>
        public bool TryGetRootMotion(EPlayerAnimAction Action, out float Scale, out bool bStopAtTargetOut)
        {
            int Index = (int)Action;
            if (Action != EPlayerAnimAction.None && Index < TriggerHashes.Length && bRootMotion[Index] && RootMotionRelay != null)
            {
                Scale = RootMotionScales[Index];
                bStopAtTargetOut = bStopAtTarget[Index];
                return true;
            }

            Scale = 0f;
            bStopAtTargetOut = false;
            return false;
        }

        /// <summary>[2026-11-03 추가] 지난 호출 뒤 쌓인 루트 수평 이동량. 쓰지 않는 프레임에도 불러 오래된 이동량을 버린다.</summary>
        public Vector3 ConsumeRootMotion()
        {
            return RootMotionRelay != null ? RootMotionRelay.ConsumePlanarDelta() : Vector3.zero;
        }

        private static int[] BuildTriggerHashes()
        {
            Array Values = Enum.GetValues(typeof(EPlayerAnimAction));
            int Max = 0;
            foreach (object Value in Values)
            {
                Max = Mathf.Max(Max, (int)(byte)Value);
            }

            int[] Hashes = new int[Max + 1];
            foreach (object Value in Values)
            {
                Hashes[(int)(byte)Value] = Animator.StringToHash(Value.ToString());
            }

            return Hashes;
        }
    }
}
