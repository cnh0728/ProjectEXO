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
        // [2026-11-13 추가] 가드 유지 Bool. AC_Player의 Guard 상태가 이 값이 꺼지면 이동으로 빠진다 (NetworkAnimator가 동기화).
        public const string GuardingParameter = "bIsGuarding";
        private static readonly int GuardingHash = Animator.StringToHash(GuardingParameter);
        // [2026-11-13 추가] 가드 자세 고정 위치 (Guard 상태 Motion Time). 장착 세트 값이라 각 피어가 스스로 쓰고 동기화하지 않는다.
        public const string GuardPoseTimeParameter = "GuardPoseTime";
        public static readonly int GuardPoseTimeHash = Animator.StringToHash(GuardPoseTimeParameter);
        // [2026-11-13 추가] 가드 성공 반동 레이어 (팔 제외 마스크). 트리거는 NetworkAnimator가 동기화하고, 가중치는 각 피어가 레이어 상태로 스스로 정한다.
        public const string GuardReactLayerName = "GuardReact";
        public const string GuardHitTrigger = "GuardHit";
        private static readonly int GuardHitHash = Animator.StringToHash(GuardHitTrigger);
        // [2026-11-13 추가] 가드 브레이크 경직 유지 Bool. 켜져 있는 동안 GuardBreak(반복 Stun 클립)에 머문다 (NetworkAnimator 동기화).
        public const string StunnedParameter = "bIsStunned";
        private static readonly int StunnedHash = Animator.StringToHash(StunnedParameter);
        // [2026-11-06 추가] DEC-044: 방향별 이동(2D 블렌드) 파라미터. NetworkAnimator가 소유자 값을 동기화한다.
        public const string MoveXParameter = "MoveX";
        public const string MoveYParameter = "MoveY";
        // [2026-11-06 변경] DEC-045: 상체 충전 자세는 동기화하지 않는다. 충전 시작·끝 이벤트만 받고 각 피어가 ChargeTime·레이어 가중치를 스스로 진행한다.
        // bIsCharging 파라미터는 없앴다 (가중치 0/1이 대신한다). ChargeTime은 Networking이 NetworkAnimator 동기화에서 뺀다.
        public const string ChargeTimeParameter = "ChargeTime";
        public const string UpperBodyLayerName = "UpperBody";
        private static readonly int MoveXHash = Animator.StringToHash(MoveXParameter);
        private static readonly int MoveYHash = Animator.StringToHash(MoveYParameter);
        public static readonly int ChargeTimeHash = Animator.StringToHash(ChargeTimeParameter);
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
        // [2026-11-06 추가] DEC-045: 로컬 충전 자세 진행 상태 (모든 피어)
        private int UpperBodyLayer = -1;
        private FChargePoseState ChargePose;
        private float ChargePoseStartTime;
        private float UpperBodyWeight;
        private readonly Transform[] SpineChain = new Transform[3]; // [2026-11-06 추가] DEC-046
        private int GuardReactLayer = -1; // [2026-11-13 추가]
        // [2026-11-13 추가] 가드 손 보정 (어깨·팔꿈치·손 — 오른팔, 왼팔)
        private readonly Transform[] ArmChain = new Transform[6];
        private float GuardHandWeight;
        private float GuardReactWeight;

        public Animator Animator => TargetAnimator;
        /// <summary>현재 적용된 세트 (테스트·HUD용). 없으면 null.</summary>
        public PlayerAnimationSetData ActiveSet { get; private set; }

        private void Awake()
        {
            TriggerSink = new DirectAnimatorTriggerSink(TargetAnimator);
            if (Equipment == null) Equipment = GetComponent<PlayerEquipment>();
            if (RootMotionRelay == null && TargetAnimator != null) RootMotionRelay = TargetAnimator.GetComponent<AnimatorRootMotionRelay>();
            // [2026-11-06 추가] DEC-046: 조준 보정에 쓰는 척추 본 (인체 본 매핑으로 찾는다)
            if (TargetAnimator != null && TargetAnimator.isHuman)
            {
                SpineChain[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.Spine);
                SpineChain[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.Chest);
                SpineChain[2] = TargetAnimator.GetBoneTransform(HumanBodyBones.UpperChest);
                ArmChain[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm); // [2026-11-13 추가] 가드 손 보정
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
            // [2026-11-06 추가] DEC-046: 클립이 움직이는 무기 본(활 Bow_Root 등)이 새로 붙었으면 Animator가 그 본을 묶도록 다시 바인딩한다
            if (Definition != null && Definition.bHasAnimatedBones && TargetAnimator != null)
            {
                TargetAnimator.Rebind();
            }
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

            // [2026-11-06 추가] DEC-045: 컨트롤러가 바뀌면 레이어 가중치가 기본값으로 돌아가므로 번호를 다시 찾고 다음 Tick에서 다시 쓴다
            UpperBodyLayer = TargetAnimator != null && TargetAnimator.runtimeAnimatorController != null
                ? TargetAnimator.GetLayerIndex(UpperBodyLayerName) : -1;
            GuardReactLayer = TargetAnimator != null && TargetAnimator.runtimeAnimatorController != null
                ? TargetAnimator.GetLayerIndex(GuardReactLayerName) : -1; // [2026-11-13 추가]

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

        /// <summary>
        /// [2026-11-06 추가] DEC-044: 캐릭터 기준 이동 방향(x = 오른쪽, y = 앞, 최대 속력 = 1)을 2D 이동 블렌드에 넣는다.
        /// 조준하며 옆·뒤로 움직이면 하체가 옆걸음·뒷걸음 클립을 재생한다.
        /// </summary>
        public void SetLocomotionDirection(Vector2 LocalMove, float DeltaTime)
        {
            if (TargetAnimator == null)
            {
                return;
            }

            TargetAnimator.SetFloat(MoveXHash, LocalMove.x, SpeedDampTime, DeltaTime);
            TargetAnimator.SetFloat(MoveYHash, LocalMove.y, SpeedDampTime, DeltaTime);
        }

        /// <summary>[2026-11-13 추가] 가드 자세 유지 여부 (소유자만 호출).</summary>
        public void SetGuarding(bool bGuarding)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(GuardingHash, bGuarding);
            }
        }

        /// <summary>[2026-11-13 추가] 가드 브레이크 경직 유지 (소유자만 호출).</summary>
        public void SetStunned(bool bStunned)
        {
            if (TargetAnimator != null)
            {
                TargetAnimator.SetBool(StunnedHash, bStunned);
            }
        }

        /// <summary>[2026-11-13 추가] 가드 성공 반동. 팔은 가드 자세 그대로, 나머지 몸이 피격 클립으로 움찔했다 돌아온다 (소유자만 호출, 트리거는 동기화).</summary>
        public void PlayGuardHit()
        {
            if (TargetAnimator != null && GuardReactLayer >= 0)
            {
                TriggerSink.SetTrigger(GuardHitHash);
            }
        }

        /// <summary>
        /// [2026-11-13 추가] 가드 반동 레이어 가중치. 레이어가 GuardHit 상태를 재생하는 동안만 올리고, 클립 끝 BlendOut초 전부터 내린다.
        /// 가드가 풀리면(bIsGuarding 꺼짐) 바로 내린다. 상태·Bool은 NetworkAnimator로 같아지므로 모든 피어가 같은 식으로 계산한다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-13 추가] 가드 중(bIsGuarding — NetworkAnimator 동기화라 모든 피어 같음) 양손을 세트 데이터만큼 옮겨 팔을 편다.
        /// 클립 자세에서 칼이 머리를 지나가는 쌍검 가드를 앞으로 빼기 위한 보정. 손 회전은 클립 값을 유지한다(TwoBoneIK).
        /// </summary>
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

        /// <summary>현재 충전 자세 상태 (소유자 → 네트워크 전파, 테스트용).</summary>
        public FChargePoseState CurrentChargePose => ChargePose;
        /// <summary>상체 레이어의 현재 가중치 (테스트·디버그용).</summary>
        public float UpperBodyLayerWeight => UpperBodyWeight;
        /// <summary>
        /// [2026-11-07 추가] DEC-048: 마지막으로 진행한 충전 비율 0~1. 충전이 끝나도 다음 충전 전까지 값을 유지한다
        /// (가중치가 내려가는 동안 손이 당긴 자리에서 섞여 돌아오게).
        /// </summary>
        public float CurrentChargeRatio => ChargeRatioNow;
        private float ChargeRatioNow;

        /// <summary>
        /// [2026-11-06 추가] DEC-045: 충전 자세 시작/끝. 소유자는 전투 컨트롤러가, 원격은 Networking이 시작·끝 이벤트를 받아 부른다.
        /// 이후 진행(충전 비율 → 클립 위치, 레이어 가중치 섞기)은 <see cref="TickChargePose"/>가 피어마다 스스로 한다.
        /// [변경 이유] DEC-044는 bIsCharging·ChargeTime을 매 틱 NetworkAnimator로 보냈고, 상체 레이어가 항상 가중치 1 + 빈 상태여서
        /// 쌍검 상체가 굳고 충전이 끝난 뒤 자세가 남았다. 이제 평소 가중치 0, 충전 중에만 1로 섞는다.
        /// </summary>
        /// <param name="Time">시작 시각(초, 이 피어의 시계).</param>
        /// <param name="FullChargeSeconds">완충까지 시간(초). 0 이하면 바로 완충 자세.</param>
        /// <param name="StartRatio">시작 순간 이미 쌓인 충전 비율 (근거리 강공격은 홀드 판정 뒤 들어오므로 0보다 클 수 있다).</param>
        public void BeginChargePose(float Time, float FullChargeSeconds, float StartRatio)
        {
            ChargePose = new FChargePoseState
            {
                bCharging = true,
                FullChargeSeconds = FullChargeSeconds,
                StartRatio = Mathf.Clamp01(StartRatio),
            };
            ChargePoseStartTime = Time;
            ChargeRatioNow = ChargePose.StartRatio; // [2026-11-07 추가] DEC-048
        }

        public void EndChargePose()
        {
            ChargePose = default;
        }

        /// <summary>충전 시작 뒤 지난 시간으로 구한 충전 비율 0~1 (모든 피어가 같은 식을 쓴다).</summary>
        public static float EvaluateChargeRatio(in FChargePoseState Pose, float Elapsed)
        {
            if (!Pose.bCharging)
            {
                return 0f;
            }

            return Pose.FullChargeSeconds > 0f ? Mathf.Clamp01(Pose.StartRatio + Elapsed / Pose.FullChargeSeconds) : 1f;
        }

        /// <summary>[2026-11-06 추가] DEC-045: 상체 충전 레이어를 진행한다. 세트에 충전 클립이 없으면(쌍검) 가중치는 0으로 남는다.</summary>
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
                float Ratio = EvaluateChargeRatio(ChargePose, Time - ChargePoseStartTime);
                ChargeRatioNow = Ratio; // [2026-11-07 추가] DEC-048: 활 IK가 같은 비율로 손을 당긴다
                TargetAnimator.SetFloat(ChargeTimeHash, Charge.Evaluate(Ratio));
            }

            // 끝날 때는 마지막 자세(ChargeTime)를 그대로 두고 가중치만 내린다 — 원래 상체 동작으로 섞여 돌아온다
            float Target = bShow ? 1f : 0f;
            float BlendSeconds = Charge == null ? 0f : (Target > UpperBodyWeight ? Charge.BlendInSeconds : Charge.BlendOutSeconds);
            UpperBodyWeight = BlendSeconds > 0f && DeltaTime > 0f
                ? Mathf.MoveTowards(UpperBodyWeight, Target, DeltaTime / BlendSeconds)
                : Target;

            // 컨트롤러 교체·네트워크 메시지가 가중치를 바꿔도 매 프레임 이 피어의 값으로 되돌린다
            if (TargetAnimator.GetLayerWeight(UpperBodyLayer) != UpperBodyWeight)
            {
                TargetAnimator.SetLayerWeight(UpperBodyLayer, UpperBodyWeight);
            }
        }

        private void Update()
        {
            // [2026-11-06 추가] DEC-045: 소유자·원격 모두 같은 경로로 진행 (원격은 전투 Tick이 돌지 않는다)
            TickChargePose(UnityEngine.Time.time, UnityEngine.Time.deltaTime);
            TickGuardReact(UnityEngine.Time.deltaTime); // [2026-11-13 추가]
            // [2026-11-13 추가] 가드 자세 위치. 컨트롤러 교체·Rebind(활 장착·부활)가 파라미터를 기본값으로 돌리므로 바뀌었을 때만 다시 쓴다.
            if (TargetAnimator != null && ActiveSet != null && TargetAnimator.runtimeAnimatorController != null
                && TargetAnimator.GetFloat(GuardPoseTimeHash) != ActiveSet.GuardPoseTime)
            {
                TargetAnimator.SetFloat(GuardPoseTimeHash, ActiveSet.GuardPoseTime);
            }
        }

        private void LateUpdate()
        {
            ApplyAimCorrection(); // [2026-11-06 추가] DEC-046: Animator 평가 뒤에 척추를 보정한다
            ApplyGuardHandOffset(UnityEngine.Time.deltaTime); // [2026-11-13 추가]
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-046: 충전 자세 가중치만큼 척추(Spine·Chest·UpperChest)를 수직축으로 나눠 돌려, 조준선이 캐릭터 정면을 보게 한다.
        /// 원격도 캐릭터 회전(NetworkTransform)을 기준으로 같은 보정을 하므로 추가 전송이 없다.
        /// </summary>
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

            // 위 본은 아래 본의 회전을 물려받으므로 각 본에 나눈 값을 더하면 합계만큼 돈다 (방향 벡터는 축 위치와 무관하게 합계 각만큼 회전)
            Quaternion Step = Quaternion.AngleAxis(Angle / Count, Vector3.up);
            for (int I = 0; I < SpineChain.Length; I++)
            {
                if (SpineChain[I] != null)
                {
                    SpineChain[I].rotation = Step * SpineChain[I].rotation;
                }
            }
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
        /// [2026-11-07 추가] 부활: 사망 자세에서 바로 선 상태로 돌아간다 (개발자 지시 "부활하면 일어난 상태로").
        /// AC_Player의 Death 상태는 나가는 전이가 없어(시체가 누워 있어야 하므로) 부활해도 애니메이터가 Death에 머물렀다.
        /// 상태 이름을 코드에 두지 않기 위해 <see cref="Animator.Rebind"/>로 기본 상태(Locomotion)·파라미터 초기값으로 되돌린다.
        /// 파라미터는 다음 Tick에서 다시 쓰이고, 상체 레이어 가중치도 Tick이 다시 적용한다. 원격 피어는 NetworkAnimator가 상태 변화를 받아 같은 상태를 재생한다.
        /// 기상 동작(Rise 클립)이 필요하면 Revive 동작을 세트 데이터에 추가하는 방식으로 바꾼다.
        /// </summary>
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

    /// <summary>
    /// [2026-11-06 추가] DEC-045: 충전 자세의 시작 정보. 소유자가 충전을 시작·끝낼 때만 바뀌며 Networking이 이 값을 전파한다.
    /// 진행 중의 충전 비율은 보내지 않는다 — 받는 쪽이 (받은 시각부터 지난 시간 ÷ 완충 시간)으로 스스로 계산한다.
    /// </summary>
    public struct FChargePoseState
    {
        public bool bCharging;
        public float FullChargeSeconds;
        public float StartRatio;
    }
}
