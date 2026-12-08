using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string GroundedParameter = "bIsGrounded";
        public const string ActionSpeedParameter = "ActionSpeed";

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int GroundedHash = Animator.StringToHash(GroundedParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);
        public const string GuardingParameter = "bIsGuarding";
        private static readonly int GuardingHash = Animator.StringToHash(GuardingParameter);
        public const string GuardPoseTimeParameter = "GuardPoseTime";
        public static readonly int GuardPoseTimeHash = Animator.StringToHash(GuardPoseTimeParameter);
        public const string GuardReactLayerName = "GuardReact";
        public const string GuardHitTrigger = "GuardHit";
        private static readonly int GuardHitHash = Animator.StringToHash(GuardHitTrigger);
        public const string StunnedParameter = "bIsStunned";
        public const string CrouchingParameter = "bIsCrouching";
        private static readonly int CrouchingHash = Animator.StringToHash(CrouchingParameter);
        private static readonly int StunnedHash = Animator.StringToHash(StunnedParameter);
        public const string MoveXParameter = "MoveX";
        public const string MoveYParameter = "MoveY";
        public const string ChargeTimeParameter = "ChargeTime";
        public const string UpperBodyLayerName = "UpperBody";
        private static readonly int MoveXHash = Animator.StringToHash(MoveXParameter);
        private static readonly int MoveYHash = Animator.StringToHash(MoveYParameter);
        public static readonly int ChargeTimeHash = Animator.StringToHash(ChargeTimeParameter);
        private static readonly int[] TriggerHashes = BuildTriggerHashes();

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private float SpeedDampTime = 0.08f;
        [SerializeField] private float MinActionSpeed = 0.2f;
        [SerializeField] private float MaxActionSpeed = 12f;
        [SerializeField] private PlayerAnimationSetData DefaultAnimationSet;
        [SerializeField] private PlayerEquipment Equipment;
        [SerializeField] private AnimatorRootMotionRelay RootMotionRelay;

        private readonly float[] ClipLengths = new float[TriggerHashes.Length];
        private readonly bool[] bRootMotion = new bool[TriggerHashes.Length];
        private readonly float[] RootMotionScales = new float[TriggerHashes.Length];
        private readonly float[] RootDistances = new float[TriggerHashes.Length];
        private readonly bool[] bStopAtTarget = new bool[TriggerHashes.Length];
        private IAnimatorTriggerSink TriggerSink;
        private bool bWarnedMissingSet;
        private int UpperBodyLayer = -1;
        private FChargePoseState ChargePose;
        private float ChargePoseStartTime;
        private float UpperBodyWeight;
        private readonly Transform[] SpineChain = new Transform[3];
        private int GuardReactLayer = -1;
        private readonly Transform[] ArmChain = new Transform[6];
        private float GuardHandWeight;
        private float GuardReactWeight;

        public Animator Animator => TargetAnimator;
        public PlayerAnimationSetData ActiveSet { get; private set; }

        private void Awake()
        {
            TriggerSink = new DirectAnimatorTriggerSink(TargetAnimator);
            if (Equipment == null) Equipment = GetComponent<PlayerEquipment>();
            if (RootMotionRelay == null && TargetAnimator != null) RootMotionRelay = TargetAnimator.GetComponent<AnimatorRootMotionRelay>();
            if (TargetAnimator != null && TargetAnimator.isHuman)
            {
                SpineChain[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.Spine);
                SpineChain[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.Chest);
                SpineChain[2] = TargetAnimator.GetBoneTransform(HumanBodyBones.UpperChest);
                ArmChain[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                ArmChain[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                ArmChain[2] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                ArmChain[3] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                ArmChain[4] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                ArmChain[5] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            ApplyAnimationSet(null);
        }

        private void OnEnable()
        {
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
            if (Definition != null && Definition.bHasAnimatedBones && TargetAnimator != null)
            {
                TargetAnimator.Rebind();
            }
        }

        public void SetCrouching(bool bCrouching)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(CrouchingHash, bCrouching);
            }
        }

        public void SetTriggerSink(IAnimatorTriggerSink InSink)
        {
            TriggerSink = InSink ?? new DirectAnimatorTriggerSink(TargetAnimator);
        }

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

            UpperBodyLayer = TargetAnimator != null && TargetAnimator.runtimeAnimatorController != null
                ? TargetAnimator.GetLayerIndex(UpperBodyLayerName) : -1;
            GuardReactLayer = TargetAnimator != null && TargetAnimator.runtimeAnimatorController != null
                ? TargetAnimator.GetLayerIndex(GuardReactLayerName) : -1;

            for (int I = 0; I < TriggerHashes.Length; I++)
            {
                ClipLengths[I] = 0f;
                bRootMotion[I] = false;
                RootMotionScales[I] = 1f;
                RootDistances[I] = 0f;
                bStopAtTarget[I] = false;
                if (Set != null && Set.TryGet((EPlayerAnimAction)I, out FActionAnimation Entry))
                {
                    ClipLengths[I] = Entry.Clip != null ? Entry.Clip.length : 0f;
                    bRootMotion[I] = Entry.bUseRootMotion;
                    RootMotionScales[I] = Entry.RootMotionScale;
                    RootDistances[I] = Entry.PlanarRootDistance;
                    bStopAtTarget[I] = Entry.bStopAtTarget;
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

        public void SetLocomotionDirection(Vector2 LocalMove, float DeltaTime)
        {
            if (TargetAnimator == null)
            {
                return;
            }

            TargetAnimator.SetFloat(MoveXHash, LocalMove.x, SpeedDampTime, DeltaTime);
            TargetAnimator.SetFloat(MoveYHash, LocalMove.y, SpeedDampTime, DeltaTime);
        }

        public void SetGuarding(bool bGuarding)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(GuardingHash, bGuarding);
            }
        }

        public void SetStunned(bool bStunned)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(StunnedHash, bStunned);
            }
        }

        public void PlayGuardHit()
        {
            if (TargetAnimator != null && GuardReactLayer >= 0)
            {
                TriggerSink.SetTrigger(GuardHitHash);
            }
        }

        private void TickGuardReact(float DeltaTime)
        {
            if (TargetAnimator == null || GuardReactLayer < 0 || ActiveSet == null)
            {
                return;
            }

            float Target = 0f;
            AnimatorStateInfo Info = TargetAnimator.GetCurrentAnimatorStateInfo(GuardReactLayer);
            if (Info.shortNameHash == GuardHitHash && TargetAnimator.GetBool(GuardingHash) && Info.length > 0f)
            {
                float Remaining = (1f - Mathf.Clamp01(Info.normalizedTime)) * Info.length;
                Target = ActiveSet.GuardHitBlendOut > 0f ? Mathf.Clamp01(Remaining / ActiveSet.GuardHitBlendOut) : 1f;
            }

            GuardReactWeight = Target > GuardReactWeight && ActiveSet.GuardHitBlendIn > 0f && DeltaTime > 0f
                ? Mathf.MoveTowards(GuardReactWeight, Target, DeltaTime / ActiveSet.GuardHitBlendIn)
                : Target;
            if (TargetAnimator.GetLayerWeight(GuardReactLayer) != GuardReactWeight)
            {
                TargetAnimator.SetLayerWeight(GuardReactLayer, GuardReactWeight);
            }
        }

        private void ApplyGuardHandOffset(float DeltaTime)
        {
            if (TargetAnimator == null || ActiveSet == null || ArmChain[2] == null || ArmChain[5] == null)
            {
                return;
            }

            Vector3 Offset = ActiveSet.GuardHandOffsetLocal;
            float Target = Offset != Vector3.zero && TargetAnimator.GetBool(GuardingHash) ? 1f : 0f;
            float Blend = ActiveSet.GuardHandBlend;
            GuardHandWeight = Blend > 0f && DeltaTime > 0f ? Mathf.MoveTowards(GuardHandWeight, Target, DeltaTime / Blend) : Target;
            if (GuardHandWeight <= 0f)
            {
                return;
            }

            Vector3 World = TargetAnimator.transform.TransformVector(Offset);
            TwoBoneIK.Solve(ArmChain[0], ArmChain[1], ArmChain[2], ArmChain[2].position + World, GuardHandWeight);
            TwoBoneIK.Solve(ArmChain[3], ArmChain[4], ArmChain[5], ArmChain[5].position + World, GuardHandWeight);
        }

        public FChargePoseState CurrentChargePose => ChargePose;
        public float UpperBodyLayerWeight => UpperBodyWeight;
        public float CurrentChargeRatio => ChargeRatioNow;
        private float ChargeRatioNow;

        public void BeginChargePose(float Time, float FullChargeSeconds, float StartRatio)
        {
            ChargePose = new FChargePoseState
            {
                bCharging = true,
                FullChargeSeconds = FullChargeSeconds,
                StartRatio = Mathf.Clamp01(StartRatio),
            };
            ChargePoseStartTime = Time;
            ChargeRatioNow = ChargePose.StartRatio;
        }

        public void EndChargePose()
        {
            ChargePose = default;
        }

        public static float SecondsSinceFullCharge(in FChargePoseState Pose, float Elapsed)
        {
            return Elapsed - Mathf.Max(0f, 1f - Pose.StartRatio) * Mathf.Max(0f, Pose.FullChargeSeconds);
        }

        public static float EvaluateChargeRatio(in FChargePoseState Pose, float Elapsed)
        {
            if (!Pose.bCharging)
            {
                return 0f;
            }

            return Pose.FullChargeSeconds > 0f ? Mathf.Clamp01(Pose.StartRatio + Elapsed / Pose.FullChargeSeconds) : 1f;
        }

        public void TickChargePose(float Time, float DeltaTime)
        {
            if (TargetAnimator == null || UpperBodyLayer < 0)
            {
                return;
            }

            FChargeAnimation Charge = ActiveSet != null ? ActiveSet.Charge : null;
            bool bShow = ChargePose.bCharging && Charge != null && Charge.bHasPose;
            if (bShow)
            {
                float Elapsed = Time - ChargePoseStartTime;
                float Ratio = EvaluateChargeRatio(ChargePose, Elapsed);
                ChargeRatioNow = Ratio;
                TargetAnimator.SetFloat(ChargeTimeHash, Ratio >= 1f
                    ? Charge.EvaluateHold(SecondsSinceFullCharge(ChargePose, Elapsed))
                    : Charge.Evaluate(Ratio));
            }

            float Target = bShow ? 1f : 0f;
            float BlendSeconds = Charge == null ? 0f : (Target > UpperBodyWeight ? Charge.BlendInSeconds : Charge.BlendOutSeconds);
            UpperBodyWeight = BlendSeconds > 0f && DeltaTime > 0f
                ? Mathf.MoveTowards(UpperBodyWeight, Target, DeltaTime / BlendSeconds)
                : Target;

            float Applied = UpperBodyWeight * UpperBodyWeight * (3f - 2f * UpperBodyWeight);
            if (TargetAnimator.GetLayerWeight(UpperBodyLayer) != Applied)
            {
                TargetAnimator.SetLayerWeight(UpperBodyLayer, Applied);
            }
        }

        private void Update()
        {
            TickChargePose(UnityEngine.Time.time, UnityEngine.Time.deltaTime);
            TickGuardReact(UnityEngine.Time.deltaTime);
            if (TargetAnimator != null && ActiveSet != null && TargetAnimator.runtimeAnimatorController != null
                && TargetAnimator.GetFloat(GuardPoseTimeHash) != ActiveSet.GuardPoseTime)
            {
                TargetAnimator.SetFloat(GuardPoseTimeHash, ActiveSet.GuardPoseTime);
            }
        }

        private void LateUpdate()
        {
            ApplyAimCorrection();
            ApplyGuardHandOffset(UnityEngine.Time.deltaTime);
        }

        public void ApplyAimCorrection()
        {
            if (UpperBodyWeight <= 0f || TargetAnimator == null || !TargetAnimator.isHuman)
            {
                return;
            }

            FChargeAnimation Charge = ActiveSet != null ? ActiveSet.Charge : null;
            if (Charge == null || !Charge.bAlignAimToFacing)
            {
                return;
            }

            Transform From = TargetAnimator.GetBoneTransform(Charge.AimFromBone);
            Transform To = TargetAnimator.GetBoneTransform(Charge.AimToBone);
            if (From == null || To == null)
            {
                return;
            }

            Vector3 Aim = To.position - From.position;
            Vector3 Facing = transform.forward;
            Aim.y = 0f;
            Facing.y = 0f;
            if (Aim.sqrMagnitude < 0.0001f || Facing.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float Angle = Mathf.Clamp(Vector3.SignedAngle(Aim, Facing, Vector3.up), -Charge.MaxAimCorrectionDegrees, Charge.MaxAimCorrectionDegrees) * UpperBodyWeight;
            int Count = 0;
            for (int I = 0; I < SpineChain.Length; I++)
            {
                if (SpineChain[I] != null) Count++;
            }

            if (Count == 0)
            {
                return;
            }

            Quaternion Step = Quaternion.AngleAxis(Angle / Count, Vector3.up);
            for (int I = 0; I < SpineChain.Length; I++)
            {
                if (SpineChain[I] != null)
                {
                    SpineChain[I].rotation = Step * SpineChain[I].rotation;
                }
            }
        }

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

        public void PlayRevive()
        {
            if (TargetAnimator == null)
            {
                return;
            }

            ResetAction(EPlayerAnimAction.Death);
            TargetAnimator.SetFloat(ActionSpeedHash, 1f);
            TargetAnimator.Rebind();
            TargetAnimator.Update(0f);
        }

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

        public float GetRootDistance(EPlayerAnimAction Action)
        {
            int Index = (int)Action;
            return Index >= 0 && Index < RootDistances.Length ? RootDistances[Index] : 0f;
        }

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

    public struct FChargePoseState
    {
        public bool bCharging;
        public float FullChargeSeconds;
        public float StartRatio;
    }
}
