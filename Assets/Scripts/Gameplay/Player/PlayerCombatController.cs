using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public enum EPlayerActionState : byte
    {
        Idle = 0,
        LightAttack = 1,
        Charging = 2,
        HeavyAttack = 3,
        Dodge = 4,
        Guard = 5,
        DodgeAttack = 7,
        HitStun = 8,
        Dead = 9,
        RangedRelease = 10
    }

    public struct FCombatInput
    {
        public Vector2 Move;
        public bool bJump;
        public bool bAttack;
        public bool bAttackHeld;
        public bool bAttackReleased;
        public bool bParry;
        public bool bGuardHeld;
        public bool bDodge;
        public float CameraYawDegrees;
        public Vector3 AimDirection;
        public bool bHasAimPoint;
        public Vector3 AimPoint;
    }

    public readonly struct FAttackHitEvent
    {
        public readonly uint AttackInstanceId;
        public readonly EPlayerSkill Skill;
        public readonly byte ComboIndex;
        public readonly bool bMarkCondition;
        public readonly byte ChargePercent;
        public readonly Hurtbox Target;
        public readonly Vector3 Point;
        public readonly bool bEmpowered;

        public FAttackHitEvent(uint InAttackInstanceId, EPlayerSkill InSkill, byte InComboIndex, bool bInMarkCondition, byte InChargePercent, Hurtbox InTarget, Vector3 InPoint, bool bInEmpowered)
        {
            bEmpowered = bInEmpowered;
            AttackInstanceId = InAttackInstanceId;
            Skill = InSkill;
            ComboIndex = InComboIndex;
            bMarkCondition = bInMarkCondition;
            ChargePercent = InChargePercent;
            Target = InTarget;
            Point = InPoint;
        }
    }

    public readonly struct FIncomingAttackJudgement
    {
        public readonly uint AttackInstanceId;
        public readonly Transform AttackerRoot;
        public readonly EIncomingAttackResult Result;
        public readonly bool bPreciseDodge;
        public readonly float GuardStamina;
        public readonly float IncomingDamage;
        public readonly bool bGuardBroken;

        public FIncomingAttackJudgement(uint InAttackInstanceId, Transform InAttackerRoot, EIncomingAttackResult InResult, bool bInPreciseDodge, float InGuardStamina, float InIncomingDamage, bool bInGuardBroken)
        {
            bGuardBroken = bInGuardBroken;
            GuardStamina = InGuardStamina;
            IncomingDamage = InIncomingDamage;
            AttackInstanceId = InAttackInstanceId;
            AttackerRoot = InAttackerRoot;
            Result = InResult;
            bPreciseDodge = bInPreciseDodge;
        }
    }

    public readonly struct FProjectileLaunch
    {
        public readonly uint AttackInstanceId;
        public readonly Vector3 Origin;
        public readonly Vector3 Velocity;

        public FProjectileLaunch(uint InAttackInstanceId, Vector3 InOrigin, Vector3 InVelocity)
        {
            AttackInstanceId = InAttackInstanceId;
            Origin = InOrigin;
            Velocity = InVelocity;
        }
    }

    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerCombatController : MonoBehaviour, IWeaponHost
    {
        [SerializeField] private PlayerCombatData Data;
        [SerializeField] private PlayerMotor Motor;
        [SerializeField] private PlayerAnimatorDriver AnimatorDriver;
        [SerializeField] private WeaponTrace Weapon;
        [SerializeField] private Hurtbox OwnHurtbox;
        [SerializeField] private LockOnTargeting Targeting;
        [SerializeField] private PlayerEquipment Equipment;

        private EPlayerActionState State;
        private float StateStartTime;
        private EPlayerAnimAction CurrentAnim;

        private IWeaponStrategy Strategy;
        private FActionSpec CurrentAction;
        private bool bWindowOpened;
        private bool bWindowClosed;
        private uint NextInstanceId = 1;

        private Vector3 DodgeDirection;
        private bool bPreciseDodgeHappened;
        private bool bDodgeAttackQueued;
        private bool bFacingLockedForLocomotion;

        private float HitStunUntil;
        private float EmpowerUntil = float.NegativeInfinity;
        private uint EmpoweredInstanceId;
        private bool bGuardCanParry;
        private Vector3 KnockbackDirection;
        private float KnockbackDistance;
        private float KnockbackStartTime = float.NegativeInfinity;
        private float LastStaminaSpendTime = float.NegativeInfinity;
        private uint LastJudgedIncomingId;
        private readonly Collider[] StopQueryBuffer = new Collider[16];
        private float LastTickTime;

        private static readonly FPlayerCombatConfig FallbackConfig = new FPlayerCombatConfig();
        private bool bWarnedMissingData;
        private FPlayerCombatConfig Config
        {
            get
            {
                if (Data != null)
                {
                    return Data.Config;
                }

                if (!bWarnedMissingData)
                {
                    bWarnedMissingData = true;
                    Debug.LogError($"[PlayerCombatController] {name}: PlayerCombatData(DA_PlayerCombat)가 비어 있어 코드 기본값으로 동작합니다.", this);
                }

                return FallbackConfig;
            }
        }

        public FPlayerCombatConfig CombatConfig => Config;
        public EPlayerActionState CurrentState => State;
        public float Stamina { get; private set; }
        public float Health { get; private set; }
        public bool bIsDead => State == EPlayerActionState.Dead;
        public bool bIsAttacking => State == EPlayerActionState.LightAttack || State == EPlayerActionState.HeavyAttack
                                     || State == EPlayerActionState.DodgeAttack;
        public EPlayerAnimAction CurrentActionAnim => CurrentAction.Anim;
        public float ActionProgress => CurrentAction.TotalDuration > 0f
            ? Mathf.Clamp01((LastTickTime - StateStartTime) / CurrentAction.TotalDuration) : 1f;
        public bool bHasParryEmpower => LastTickTime <= EmpowerUntil;
        public bool bIsAiming => Strategy != null && Strategy.bFacesAimWhileCharging
                                 && (State == EPlayerActionState.Charging || State == EPlayerActionState.RangedRelease);
        public EFeedbackCue ActiveChargeCue => State == EPlayerActionState.Charging && Strategy != null ? Strategy.ChargeCue : EFeedbackCue.None;
        public FWeaponFeedbackCues WeaponCues => Strategy != null ? Strategy.FeedbackCues : default;

        public bool TryGetAimSway(out float AmplitudeDegrees, out float Frequency)
        {
            AmplitudeDegrees = 0f;
            Frequency = 0f;
            return State == EPlayerActionState.Charging && Strategy != null && Strategy.TryGetAimSway(LastTickTime, out AmplitudeDegrees, out Frequency);
        }

        public float ChargeRatio => Strategy != null ? Strategy.ChargeRatio : 0f;
        public LockOnTargeting LockOn => Targeting;
        public PlayerEquipment EquipmentRef => Equipment;
        public IWeaponStrategy ActiveWeapon => Strategy;
        public EWeaponType WeaponType => Strategy != null ? Strategy.Type : (Equipment != null ? Equipment.CurrentType : EWeaponType.Melee);
        public bool bCanSwapWeapon => State == EPlayerActionState.Idle && !(Strategy != null && Strategy.bHasPendingInput);
        public bool bCanLockOn => Strategy == null || Strategy.bAllowsLockOn;

        public event Action<FAttackHitEvent> AttackHit;
        public event Action<FIncomingAttackJudgement> IncomingAttackJudged;
        public event Action<FProjectileLaunch> ProjectileFired;
        public event Action<EPlayerActionState> StateChanged;
        public event Action<FChargePoseState> ChargePoseChanged;
        public event Action<EPlayerSkill> SwingStarted;
        public event Action<Vector3> ProjectileStuck;

        private void Awake()
        {
            if (Motor == null) Motor = GetComponent<PlayerMotor>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<PlayerAnimatorDriver>();
            if (Weapon == null) Weapon = GetComponentInChildren<WeaponTrace>();
            if (OwnHurtbox == null) OwnHurtbox = GetComponentInChildren<Hurtbox>();
            if (Targeting == null) Targeting = GetComponent<LockOnTargeting>();
            if (Equipment == null) Equipment = GetComponent<PlayerEquipment>();

            Stamina = Config.MaxStamina;
            Health = Config.MaxHealth;
        }

        private void OnEnable()
        {
            if (Weapon != null) Weapon.Hit += OnWeaponHit;
            if (OwnHurtbox != null) OwnHurtbox.Struck += OnStruck;
            if (Motor != null) Motor.Jumped += OnJumped;
            if (Equipment != null) Equipment.Equipped += OnEquipped;
            SyncStrategy();
        }

        private void OnDisable()
        {
            if (Weapon != null) Weapon.Hit -= OnWeaponHit;
            if (OwnHurtbox != null) OwnHurtbox.Struck -= OnStruck;
            if (Motor != null) Motor.Jumped -= OnJumped;
            if (Equipment != null) Equipment.Equipped -= OnEquipped;
        }

        private void OnEquipped(int SlotIndex)
        {
            SyncStrategy();
        }

        private void SyncStrategy()
        {
            WeaponDefinition Definition = Equipment != null ? Equipment.CurrentDefinition : null;
            Strategy?.OnUnequip();
            Strategy = Definition != null ? Definition.CreateStrategy() : null;
            Strategy?.OnEquip(this);

            if (State == EPlayerActionState.Charging)
            {
                ChangeState(EPlayerActionState.Idle, LastTickTime);
            }
        }

        public void SetHealth(float InHealth, float Time)
        {
            Health = InHealth;
            if (Health <= 0f && State != EPlayerActionState.Dead)
            {
                EnterDead(Time);
            }
        }

        public void ResetForRespawn(float Time)
        {
            Stamina = Config.MaxStamina;
            Health = Config.MaxHealth;
            Weapon?.EndWindow();
            Strategy?.CancelPending();
            KnockbackDistance = 0f;
            EmpowerUntil = float.NegativeInfinity;
            ChangeState(EPlayerActionState.Idle, Time);
            CurrentAnim = EPlayerAnimAction.None;
            AnimatorDriver?.PlayRevive();
        }

        public void Tick(float Time, float DeltaTime, in FCombatInput Input)
        {
            LastTickTime = Time;
            RegenerateStamina(Time, DeltaTime);

            switch (State)
            {
                case EPlayerActionState.Idle:
                    TickIdle(Time, Input);
                    break;
                case EPlayerActionState.LightAttack:
                case EPlayerActionState.HeavyAttack:
                case EPlayerActionState.DodgeAttack:
                case EPlayerActionState.RangedRelease:
                    TickAction(Time, Input);
                    break;
                case EPlayerActionState.Charging:
                    TickCharge(Time, Input);
                    break;
                case EPlayerActionState.Dodge:
                    if (Input.bAttack) bDodgeAttackQueued = true;
                    if (Time - StateStartTime >= Config.DodgeDuration) OnDodgeFinished(Time);
                    break;
                case EPlayerActionState.Guard:
                    TickGuard(Time, Input);
                    break;
                case EPlayerActionState.HitStun:
                    if (Time >= HitStunUntil) ChangeState(EPlayerActionState.Idle, Time);
                    break;
                case EPlayerActionState.Dead:
                    break;
            }

            TickMotor(Time, DeltaTime, Input);

            if (Weapon != null && Weapon.bIsWindowOpen)
            {
                Weapon.Tick();
            }

            if (Targeting != null)
            {
                if (!bCanLockOn && Targeting.bHasTarget)
                {
                    Targeting.Clear();
                }

                Targeting.Tick(transform.position, Input.AimDirection);
            }

            if (AnimatorDriver != null && Motor != null)
            {
                float Normalized = Motor.MaxSpeed > 0f ? Motor.PlanarSpeed / Motor.MaxSpeed : 0f;
                AnimatorDriver.SetLocomotion(Normalized, Motor.bIsGrounded, DeltaTime);
                Vector2 LocalMove = new Vector2(0f, Normalized);
                if (bFacingLockedForLocomotion)
                {
                    Vector3 LocalVelocity = transform.InverseTransformDirection(Motor.CurrentPlanarVelocity);
                    LocalMove = Motor.MaxSpeed > 0f ? new Vector2(LocalVelocity.x, LocalVelocity.z) / Motor.MaxSpeed : Vector2.zero;
                }

                AnimatorDriver.SetLocomotionDirection(Vector2.ClampMagnitude(LocalMove, 1f), DeltaTime);
            }
        }

        private void TickIdle(float Time, in FCombatInput Input)
        {
            if (!Motor.bIsGrounded)
            {
                Strategy?.CancelPending();
                return;
            }

            if (Input.bDodge && TrySpendStamina(Config.DodgeStaminaCost, Time))
            {
                Strategy?.CancelPending();
                EnterDodge(Time, Input);
                return;
            }

            if (Input.bParry && TrySpendStamina(Config.ParryStaminaCost, Time))
            {
                Strategy?.CancelPending();
                EnterGuard(Time);
                return;
            }

            if (Input.bGuardHeld && !Input.bAttack && !Input.bAttackHeld && (Strategy == null || !Strategy.bHasPendingInput))
            {
                EnterGuard(Time, false);
                return;
            }

            if (Strategy != null)
            {
                ApplyRequest(Strategy.TickIdle(Time, in Input), Time);
            }
        }

        private void TickCharge(float Time, in FCombatInput Input)
        {
            if (Strategy == null)
            {
                ChangeState(EPlayerActionState.Idle, Time);
                return;
            }

            if (Strategy.bCanDodgeWhileCharging && Input.bDodge && TrySpendStamina(Config.DodgeStaminaCost, Time))
            {
                Strategy.CancelPending();
                EnterDodge(Time, Input);
                return;
            }

            if (Strategy.bCanParryWhileCharging && Input.bParry && TrySpendStamina(Config.ParryStaminaCost, Time))
            {
                Strategy.CancelPending();
                EnterGuard(Time);
                return;
            }

            ApplyRequest(Strategy.TickCharge(Time, in Input), Time);
        }

        private void TickGuard(float Time, in FCombatInput Input)
        {
            if (Input.bAttack || Input.bDodge)
            {
                ChangeState(EPlayerActionState.Idle, Time);
                TickIdle(Time, Input);
                return;
            }

            if (!Input.bGuardHeld && Time - StateStartTime >= Config.ParryWindow + Config.ParryRecovery)
            {
                ChangeState(EPlayerActionState.Idle, Time);
            }
        }

        private void ApplyRequest(in FWeaponRequest Request, float Time)
        {
            switch (Request.Kind)
            {
                case EWeaponRequestKind.BeginCharge:
                    ChangeState(EPlayerActionState.Charging, Time);
                    break;
                case EWeaponRequestKind.BeginAction:
                    BeginAction(in Request.Action, Time);
                    break;
                case EWeaponRequestKind.EndCharge:
                    ChangeState(EPlayerActionState.Idle, Time);
                    break;
            }
        }

        public void SpawnCosmeticProjectile(Vector3 Origin, Vector3 Velocity)
        {
            WeaponDefinition Definition = Equipment != null ? Equipment.CurrentDefinition : null;
            Projectile Spawned = Definition != null ? Definition.SpawnCosmeticProjectile(transform, Origin, Velocity) : null;
            if (Spawned != null) Spawned.Stuck += OnProjectileStuck;
        }

        private Vector3 ResolveAimDirection(Vector3 InputAim)
        {
            if (Targeting != null && Targeting.bHasTarget)
            {
                Vector3 ToTarget = Targeting.Current.AimPosition - (transform.position + Vector3.up * Config.AimOriginHeight);
                if (ToTarget.sqrMagnitude > 0.0001f)
                {
                    return ToTarget.normalized;
                }
            }

            return InputAim.sqrMagnitude > 0.0001f ? InputAim.normalized : transform.forward;
        }

        private readonly LightComboHitTracker LightComboHits = new LightComboHitTracker();

        private void BeginAction(in FActionSpec Spec, float Time)
        {
            if (Spec.Skill != EPlayerSkill.LightAttack || Spec.ComboIndex <= 1)
            {
                LightComboHits.BeginCombo();
            }

            CurrentAction = Spec;
            bWindowOpened = false;
            bWindowClosed = false;
            ChangeState(Spec.State, Time);
            PlayAnim(Spec.Anim, Spec.TotalDuration);
        }

        private void TickAction(float Time, in FCombatInput Input)
        {
            float Elapsed = Time - StateStartTime;
            float ActiveEnd = CurrentAction.Windup + CurrentAction.Active;

            if (Elapsed >= ActiveEnd)
            {
                if (Config.bAllowDodgeCancelInRecovery && Input.bDodge && TrySpendStamina(Config.DodgeStaminaCost, Time))
                {
                    Weapon?.EndWindow();
                    EnterDodge(Time, Input);
                    return;
                }
            }

            if (Input.bParry && Strategy != null
                && ParryRules.CanParryCancelAction(Elapsed, ActiveEnd, Strategy.bCanParryCancelInRecovery, Strategy.bCanParryCancelDuringAttack)
                && TrySpendStamina(Config.ParryStaminaCost, Time))
            {
                Weapon?.EndWindow();
                Strategy.CancelPending();
                EnterGuard(Time);
                return;
            }

            if (CurrentAction.bCanChainCancel && Input.bAttack && Strategy != null
                && Elapsed >= ActiveEnd + CurrentAction.ChainCancelDelay)
            {
                OnActionFinished(Time);
                TickIdle(Time, Input);
                return;
            }

            if (CurrentAction.bUsesWeaponTrace)
            {
                if (!bWindowOpened && Elapsed >= CurrentAction.Windup)
                {
                    bWindowOpened = true;
                    uint InstanceId = NextInstanceId++;
                    TryConsumeEmpower(InstanceId, Time);
                    Weapon?.BeginWindow(InstanceId, false);
                    SwingStarted?.Invoke(CurrentAction.Skill);
                }

                if (bWindowOpened && !bWindowClosed && Elapsed >= ActiveEnd)
                {
                    bWindowClosed = true;
                    Weapon?.EndWindow();
                }
            }

            if (Elapsed >= CurrentAction.TotalDuration)
            {
                OnActionFinished(Time);
            }
        }

        private void OnActionFinished(float Time)
        {
            Weapon?.EndWindow();
            Strategy?.OnActionFinished(Time, in CurrentAction);
            ChangeState(EPlayerActionState.Idle, Time);
        }

        private void EnterGuard(float Time, bool bCanParry = true)
        {
            bGuardCanParry = bCanParry;
            ChangeState(EPlayerActionState.Guard, Time);
            PlayAnim(EPlayerAnimAction.Guard, 0f);
        }

        private void EnterDodge(float Time, in FCombatInput Input)
        {
            Quaternion CameraYaw = Quaternion.Euler(0f, Input.CameraYawDegrees, 0f);
            Vector3 Direction = CameraYaw * new Vector3(Input.Move.x, 0f, Input.Move.y);
            if (Direction.sqrMagnitude < 0.01f)
            {
                Direction = -transform.forward;
            }

            DodgeDirection = Direction.normalized;
            bPreciseDodgeHappened = false;
            bDodgeAttackQueued = false;
            ChangeState(EPlayerActionState.Dodge, Time);
            PlayAnim(EPlayerAnimAction.Dodge, Config.DodgeDuration);
        }

        private void OnDodgeFinished(float Time)
        {
            if (bDodgeAttackQueued && Strategy != null && Strategy.bAllowsDodgeAttack)
            {
                BeginAction(new FActionSpec
                {
                    State = EPlayerActionState.DodgeAttack,
                    Windup = Config.DodgeAttackWindup,
                    Active = Config.DodgeAttackActive,
                    Recovery = Config.DodgeAttackRecovery,
                    Anim = EPlayerAnimAction.Attack1,
                    Skill = EPlayerSkill.DodgeAttack,
                    bMarkCondition = bPreciseDodgeHappened,
                    ComboIndex = 0,
                    ChargePercent = 0,
                    bUsesWeaponTrace = true,
                }, Time);
                return;
            }

            ChangeState(EPlayerActionState.Idle, Time);
        }

        private void TryConsumeEmpower(uint InstanceId, float Time)
        {
            if (Time <= EmpowerUntil)
            {
                EmpoweredInstanceId = InstanceId;
                EmpowerUntil = float.NegativeInfinity;
            }
        }

        private void SetKnockback(float Time, Vector3 KnockbackFrom, float Knockback)
        {
            Vector3 Away = transform.position - KnockbackFrom;
            Away.y = 0f;
            if (Knockback > 0f && Away.sqrMagnitude > 0.0001f)
            {
                KnockbackDirection = Away.normalized;
                KnockbackDistance = Knockback;
                KnockbackStartTime = Time;
            }
            else
            {
                KnockbackDistance = 0f;
            }
        }

        private void EnterHitStun(float Time, Vector3 KnockbackFrom, float Knockback, float Duration, EPlayerAnimAction Anim)
        {
            Weapon?.EndWindow();
            Strategy?.CancelPending();
            HitStunUntil = Time + Duration;

            SetKnockback(Time, KnockbackFrom, Knockback);
            ChangeState(EPlayerActionState.HitStun, Time);
            bool bHoldStun = Anim == EPlayerAnimAction.GuardBreak;
            PlayAnim(Anim, bHoldStun ? 0f : Duration);
            AnimatorDriver?.SetStunned(bHoldStun);
        }

        private void EnterDead(float Time)
        {
            Weapon?.EndWindow();
            Strategy?.CancelPending();
            Targeting?.Clear();
            ChangeState(EPlayerActionState.Dead, Time);
            PlayAnim(EPlayerAnimAction.Death, 0f);
        }

        private void ChangeState(EPlayerActionState NewState, float Time)
        {
            bool bWasCharging = State == EPlayerActionState.Charging;
            bool bNowCharging = NewState == EPlayerActionState.Charging;
            if (bNowCharging != bWasCharging && AnimatorDriver != null)
            {
                if (bNowCharging)
                {
                    AnimatorDriver.BeginChargePose(Time, Strategy != null ? Strategy.FullChargeTime : 0f, Strategy != null ? Strategy.ChargeRatio : 0f);
                }
                else
                {
                    AnimatorDriver.EndChargePose();
                }

                ChargePoseChanged?.Invoke(AnimatorDriver.CurrentChargePose);
            }

            if ((NewState == EPlayerActionState.Guard) != (State == EPlayerActionState.Guard))
            {
                AnimatorDriver?.SetGuarding(NewState == EPlayerActionState.Guard);
            }

            if (State == EPlayerActionState.HitStun && NewState != EPlayerActionState.HitStun)
            {
                AnimatorDriver?.SetStunned(false);
            }

            State = NewState;
            StateStartTime = Time;
            CurrentAnim = EPlayerAnimAction.None;
            StateChanged?.Invoke(NewState);
        }

        private Vector3 LimitRootMotionNearTargets(Vector3 Delta)
        {
            float Step = Delta.magnitude;
            if (Step < 0.00001f)
            {
                return Delta;
            }

            FPlayerCombatConfig Cfg = Config;
            float Radius = Cfg.RootMotionStopDistance + Step + Cfg.RootMotionStopSearchMargin;
            float CosHeadOn = Mathf.Cos(Cfg.RootMotionHeadOnAngle * Mathf.Deg2Rad);
            ECombatTeam OwnTeam = OwnHurtbox != null ? OwnHurtbox.CombatTeam : ECombatTeam.Player;
            int Count = Physics.OverlapSphereNonAlloc(transform.position, Radius, StopQueryBuffer, ~0, QueryTriggerInteraction.Collide);
            for (int I = 0; I < Count; I++)
            {
                Collider Candidate = StopQueryBuffer[I];
                if (Candidate == null || !Candidate.TryGetComponent(out Hurtbox Target) || Target.CombatTeam == OwnTeam || Target.Owner == transform)
                {
                    continue;
                }

                Delta = RootMotionLimiter.LimitTowardTarget(Delta, Target.Owner.position - transform.position, Cfg.RootMotionStopDistance, CosHeadOn);
            }

            return Delta;
        }

        private void PlayAnim(EPlayerAnimAction Action, float DurationSeconds)
        {
            CurrentAnim = Action;
            AnimatorDriver?.PlayAction(Action, DurationSeconds);
        }

        private void TickMotor(float Time, float DeltaTime, in FCombatInput Input)
        {
            bool bCharging = State == EPlayerActionState.Charging;
            bool bLock = State != EPlayerActionState.Idle && !(bCharging && Strategy != null && Strategy.bCanMoveWhileCharging);
            bool bHasPending = Strategy != null && Strategy.bHasPendingInput;
            FMotorInput MotorInput = new FMotorInput
            {
                Move = bCharging && Strategy != null ? Input.Move * Strategy.ChargeMoveSpeedScale : Input.Move,
                bJump = Input.bJump && State == EPlayerActionState.Idle && !bHasPending && Stamina >= Config.JumpStaminaCost,
                CameraYawDegrees = Input.CameraYawDegrees,
                bLockMovement = bLock,
            };

            Vector3 RootDelta = AnimatorDriver != null ? AnimatorDriver.ConsumeRootMotion() : Vector3.zero;
            float RootScale = 0f;
            bool bStopAtTarget = false;
            bool bRootMotion = State != EPlayerActionState.Idle && State != EPlayerActionState.Charging
                               && AnimatorDriver != null && AnimatorDriver.TryGetRootMotion(CurrentAnim, out RootScale, out bStopAtTarget);
            if (bRootMotion)
            {
                RootDelta *= RootScale;
                if (State == EPlayerActionState.Dodge)
                {
                    RootDelta = DodgeDirection * RootDelta.magnitude;
                }

                if (bStopAtTarget)
                {
                    RootDelta = LimitRootMotionNearTargets(RootDelta);
                }

                MotorInput.bUseRootMotion = true;
                MotorInput.RootMotionDelta = RootDelta;
            }

            if (State == EPlayerActionState.HitStun || State == EPlayerActionState.Guard)
            {
                float KnockbackSpeed = KnockbackMotion.ComputeSpeed(KnockbackDistance, Config.KnockbackDuration, Time - KnockbackStartTime);
                if (KnockbackSpeed > 0f)
                {
                    if (bRootMotion)
                    {
                        MotorInput.RootMotionDelta += KnockbackDirection * KnockbackSpeed * DeltaTime;
                    }
                    else
                    {
                        MotorInput.bUseDash = true;
                        MotorInput.DashVelocity = KnockbackDirection * KnockbackSpeed;
                    }
                }
            }

            if (State == EPlayerActionState.Dodge)
            {
                if (!bRootMotion)
                {
                    float Elapsed = Time - StateStartTime;
                    float Progress = Config.DodgeDuration > 0f ? Mathf.Clamp01(Elapsed / Config.DodgeDuration) : 1f;
                    float Speed = Config.DodgeDuration > 0f ? 2f * Config.DodgeDistance / Config.DodgeDuration * (1f - Progress) : 0f;
                    MotorInput.bUseDash = true;
                    MotorInput.DashVelocity = DodgeDirection * Speed;
                }

                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = transform.position + DodgeDirection;
            }
            else if (Targeting != null && Targeting.bHasTarget && State != EPlayerActionState.Dead && State != EPlayerActionState.HitStun)
            {
                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = Targeting.Current.AimPosition;
            }
            else if (bCharging && Strategy != null && Strategy.bFacesAimWhileCharging)
            {
                Vector3 Aim = ResolveAimDirection(Input.AimDirection);
                Aim.y = 0f;
                if (Aim.sqrMagnitude > 0.0001f)
                {
                    MotorInput.bHasFacingTarget = true;
                    MotorInput.FacingTargetPosition = transform.position + Aim;
                }
            }

            bFacingLockedForLocomotion = MotorInput.bHasFacingTarget && State != EPlayerActionState.Dodge;
            Motor.Tick(in MotorInput, DeltaTime);
        }

        private void OnWeaponHit(FTraceHit Hit)
        {
            if (!bIsAttacking)
            {
                return;
            }

            bool bEmpowered = EmpoweredInstanceId != 0 && Hit.AttackInstanceId == EmpoweredInstanceId;

            bool bMarkCondition = CurrentAction.bMarkCondition;
            if (CurrentAction.Skill == EPlayerSkill.LightAttack && Hit.Target != null)
            {
                bool bLandedEveryHit = LightComboHits.RegisterHit(Hit.Target.GetInstanceID(), CurrentAction.ComboIndex);
                bMarkCondition = bMarkCondition && bLandedEveryHit;
            }

            AttackHit?.Invoke(new FAttackHitEvent(Hit.AttackInstanceId, CurrentAction.Skill, CurrentAction.ComboIndex, bMarkCondition, CurrentAction.ChargePercent, Hit.Target, Hit.Point, bEmpowered));
        }

        private void OnProjectileHit(Projectile Source, FProjectileHit Hit)
        {
            bool bEmpowered = EmpoweredInstanceId != 0 && Hit.AttackInstanceId == EmpoweredInstanceId;
            AttackHit?.Invoke(new FAttackHitEvent(Hit.AttackInstanceId, EPlayerSkill.Ranged, 0, false, Hit.ChargePercent, Hit.Target, Hit.Point, bEmpowered));
        }

        private void OnProjectileStuck(Vector3 Point)
        {
            ProjectileStuck?.Invoke(Point);
        }

        private void OnStruck(FTraceHit Hit)
        {
            if (Hit.AttackerTeam != ECombatTeam.Enemy || State == EPlayerActionState.Dead)
            {
                return;
            }

            if (Hit.AttackInstanceId == LastJudgedIncomingId)
            {
                return;
            }

            LastJudgedIncomingId = Hit.AttackInstanceId;
            float Time = LastTickTime;
            Vector3 AttackerPosition = Hit.AttackerRoot != null ? Hit.AttackerRoot.position : Hit.Point;
            Vector3 ToAttacker = AttackerPosition - transform.position;
            Vector3 Forward = transform.forward;
            bool bFromParryArc = ParryRules.IsInParryArc(Forward.x, Forward.z, ToAttacker.x, ToAttacker.z, Config.ParryFrontArcDegrees);
            EIncomingAttackResult Result = JudgeIncoming(Hit.bParryable, Hit.bGuardable, bFromParryArc, Time, out bool bPrecise);
            float GuardStamina = Stamina;
            bool bGuardBroken = false;

            switch (Result)
            {
                case EIncomingAttackResult.Parried:
                    EmpowerUntil = Time + Config.ParryEmpowerDuration;
                    PlayAnim(EPlayerAnimAction.Parry, 0f);
                    break;
                case EIncomingAttackResult.Guarded:
                    bGuardBroken = ApplyGuardedHit(Time, AttackerPosition, in Hit);
                    break;
                case EIncomingAttackResult.Hit:
                    EnterHitStun(Time, AttackerPosition, Hit.Knockback, Config.HitStunDuration, EPlayerAnimAction.Hit);
                    break;
                case EIncomingAttackResult.Dodged:
                    if (bPrecise) bPreciseDodgeHappened = true;
                    break;
            }

            IncomingAttackJudged?.Invoke(new FIncomingAttackJudgement(Hit.AttackInstanceId, Hit.AttackerRoot, Result, bPrecise, GuardStamina, Hit.Damage, bGuardBroken));
        }

        private bool ApplyGuardedHit(float Time, Vector3 AttackerPosition, in FTraceHit Hit)
        {
            FPlayerCombatConfig Cfg = Config;
            float Overflow = ParryRules.ResolveGuard(Hit.Damage, Hit.StaminaDamage, Stamina, Cfg.GuardStaminaPerDamage, out float StaminaCost);
            Stamina = Mathf.Max(0f, Stamina - StaminaCost);
            LastStaminaSpendTime = Time;

            if (Overflow > 0f)
            {
                float Stun = ParryRules.ComputeGuardBreakStun(Overflow, Cfg.GuardBreakStunPerDamage, Cfg.GuardBreakStunMin, Cfg.GuardBreakStunMax);
                EnterHitStun(Time, AttackerPosition, Hit.Knockback, Stun, EPlayerAnimAction.GuardBreak);
                return true;
            }

            SetKnockback(Time, AttackerPosition, Cfg.GuardBlockPushback);
            AnimatorDriver?.PlayGuardHit();
            return false;
        }

        private EIncomingAttackResult JudgeIncoming(bool bParryable, bool bGuardable, bool bFromParryArc, float Time, out bool bPreciseDodge)
        {
            float Elapsed = Time - StateStartTime;
            bool bDodgeInvulnerable = State == EPlayerActionState.Dodge && Elapsed >= Config.DodgeInvulnerableStart && Elapsed <= Config.DodgeInvulnerableEnd;
            bool bGuarding = State == EPlayerActionState.Guard;
            bool bParryWindow = bGuarding && bGuardCanParry && Elapsed <= Config.ParryWindow;

            EIncomingAttackResult Result = ParryRules.Resolve(bParryable, bGuardable, bDodgeInvulnerable, bParryWindow, bGuarding, bFromParryArc);
            bPreciseDodge = Result == EIncomingAttackResult.Dodged && Elapsed <= Config.PreciseDodgeWindow;
            return Result;
        }

        private void OnJumped()
        {
            if (Config.JumpStaminaCost > 0f)
            {
                TrySpendStamina(Config.JumpStaminaCost, LastTickTime);
            }
        }

        private bool TrySpendStamina(float Cost, float Time)
        {
            if (Stamina < Cost)
            {
                return false;
            }

            Stamina -= Cost;
            LastStaminaSpendTime = Time;
            return true;
        }

        private void RegenerateStamina(float Time, float DeltaTime)
        {
            if (Stamina >= Config.MaxStamina || Time - LastStaminaSpendTime < Config.StaminaRegenDelay)
            {
                return;
            }

            if (State == EPlayerActionState.Charging || State == EPlayerActionState.Guard)
            {
                return;
            }

            Stamina = Mathf.Min(Config.MaxStamina, Stamina + Config.StaminaRegenPerSecond * DeltaTime);
        }

        FPlayerCombatConfig IWeaponHost.Config => Config;
        Transform IWeaponHost.Root => transform;
        Transform IWeaponHost.MuzzleOrigin => Equipment != null ? Equipment.MuzzleOrigin : null;

        bool IWeaponHost.TrySpendStamina(float Cost, float Time)
        {
            return TrySpendStamina(Cost, Time);
        }

        void IWeaponHost.DrainStamina(float Time)
        {
            Stamina = 0f;
            LastStaminaSpendTime = Time;
        }

        uint IWeaponHost.AllocateAttackInstanceId()
        {
            return NextInstanceId++;
        }

        Vector3 IWeaponHost.ResolveAimDirection(Vector3 InputAim)
        {
            return ResolveAimDirection(InputAim);
        }

        void IWeaponHost.LaunchProjectile(Projectile Prefab, Vector3 Origin, Vector3 Velocity, float Gravity, float Radius, float Lifetime, uint InstanceId, byte ChargePercent)
        {
            TryConsumeEmpower(InstanceId, LastTickTime);

            if (Prefab != null)
            {
                Projectile Spawned = Instantiate(Prefab);
                Spawned.Hit += OnProjectileHit;
                Spawned.Stuck += OnProjectileStuck;
                Spawned.Launch(Origin, Velocity, Gravity, Radius, Lifetime, ECombatTeam.Player, transform, InstanceId, ChargePercent, true);
            }

            ProjectileFired?.Invoke(new FProjectileLaunch(InstanceId, Origin, Velocity));
        }
    }
}
