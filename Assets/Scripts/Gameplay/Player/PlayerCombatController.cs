using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [RequireComponent(typeof(PlayerMotor))]
    public sealed partial class PlayerCombatController : MonoBehaviour, IWeaponHost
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
        private float PaidParryStamina;
        private bool bParrySucceeded;
        private Vector3 KnockbackDirection;
        private float KnockbackDistance;
        private float KnockbackStartTime = float.NegativeInfinity;
        private float LastStaminaSpendTime = float.NegativeInfinity;
        private uint LastJudgedIncomingId;
        private uint LastGuardBlockedGroup;
        private readonly Collider[] StopQueryBuffer = new Collider[16];
        private float LastTickTime;

        private static readonly FPlayerCombatConfig FallbackConfig = new FPlayerCombatConfig();
        private bool bWarnedMissingData;
        private FPlayerCombatConfig Config
        {
            get
            {
                if (ItemConfig != null)
                {
                    return ItemConfig;
                }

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
                    if (!TickStealthInput(Time, Input)) TickIdle(Time, Input);
                    break;
                case EPlayerActionState.Bell:
                    TickBell(Time);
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

            if (bParrySucceeded && Config.bParryAgainOnSuccess && Input.bParry && TrySpendStamina(Config.ParryStaminaCost, Time))
            {
                EnterGuard(Time);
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
            bParrySucceeded = false;
            // 패링 가드는 호출 직전에 ParryStaminaCost를 냈다 — 성공 시 이 값을 돌려준다
            PaidParryStamina = bCanParry ? Config.ParryStaminaCost : 0f;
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

            // 앉은 채 공격·회피·피격하면 일어선다. 방울은 앉은 채로 쓴다 (기획안 3-1)
            if (NewState != EPlayerActionState.Idle && NewState != EPlayerActionState.Bell)
            {
                SetCrouching(false);
            }

            State = NewState;
            StateStartTime = Time;
            CurrentAnim = EPlayerAnimAction.None;
            StateChanged?.Invoke(NewState);
        }

        private void PlayAnim(EPlayerAnimAction Action, float DurationSeconds)
        {
            CurrentAnim = Action;
            AnimatorDriver?.PlayAction(Action, DurationSeconds);
        }
    }
}
