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
        /// <summary>[2026-10-30 변경] 무기 종류와 무관한 충전 상태 (이전 HeavyCharge·RangedCharge 통합, DEC-014). 내용은 전략이 안다.</summary>
        Charging = 2,
        HeavyAttack = 3,
        Dodge = 4,
        /// <summary>[2026-11-13 변경] Parry → Guard. 우클릭을 누르는 동안 가드, 올린 직후 패링 창. 값 5 유지.</summary>
        Guard = 5,
        // [2026-11-13 삭제] Counter = 6: 패링 자동 반격 제거 (개발자 지시). 값 6은 비워 둔다.
        DodgeAttack = 7,
        HitStun = 8,
        Dead = 9,
        /// <summary>발사 직후 짧은 후딜.</summary>
        RangedRelease = 10
    }

    /// <summary>한 프레임의 전투 입력. <see cref="PlayerInputReader.ReadCombatInput"/>가 채운다.</summary>
    public struct FCombatInput
    {
        public Vector2 Move;
        public bool bJump;
        /// <summary>좌클릭 누른 프레임.</summary>
        public bool bAttack;
        /// <summary>좌클릭 유지/뗀 프레임. 해석(탭/홀드)은 장비한 무기 전략이 한다.</summary>
        public bool bAttackHeld;
        public bool bAttackReleased;
        /// <summary>우클릭 누른 프레임 = 가드 올리기 (패링 창 시작).</summary>
        public bool bParry;
        /// <summary>[2026-11-13 추가] 우클릭 유지 = 가드 유지.</summary>
        public bool bGuardHeld;
        public bool bDodge;
        public float CameraYawDegrees;
        /// <summary>조준 방향 (카메라 전방, 피치 포함). 호출자가 채운다.</summary>
        public Vector3 AimDirection;
        /// <summary>[2026-11-04 추가] 조준선(화면 중앙)이 가리키는 월드 지점. 있으면 원거리 발사는 발사 위치에서 이 지점을 향한다 (DEC-032).</summary>
        public bool bHasAimPoint;
        public Vector3 AimPoint;
    }

    /// <summary>내 공격(근거리 궤적 또는 투사체)이 적 피격 영역에 닿았다. 공격자 클라이언트가 호스트에 보고할 내용이다 (피해량은 없다).</summary>
    public readonly struct FAttackHitEvent
    {
        public readonly uint AttackInstanceId;
        public readonly EPlayerSkill Skill;
        /// <summary>일반공격의 타 번호(1부터). 다른 스킬은 0.</summary>
        public readonly byte ComboIndex;
        /// <summary>표식 조건 충족 여부 (Combat_Player.md §4.2). 공격자 화면 기준.</summary>
        public readonly bool bMarkCondition;
        /// <summary>홀드 충전 비율 0~100 (강공격·원거리). 호스트가 배율 보간에 쓴다.</summary>
        public readonly byte ChargePercent;
        public readonly Hurtbox Target;
        public readonly Vector3 Point;
        /// <summary>[2026-11-13 추가] 패링 성공 뒤 강화된 공격. 호스트가 반격 배율·'반격' 표식 조건·금 주스킬 보너스를 적용한다.</summary>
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

    /// <summary>적 공격이 나에게 닿았을 때 내 화면 기준으로 내린 판정. 피해자 클라이언트가 호스트에 보고한다.</summary>
    public readonly struct FIncomingAttackJudgement
    {
        public readonly uint AttackInstanceId;
        public readonly Transform AttackerRoot;
        public readonly EIncomingAttackResult Result;
        public readonly bool bPreciseDodge;
        /// <summary>[2026-11-13 추가] Guarded일 때 막기 직전 기력. 호스트가 같은 식(ParryRules.ResolveGuard)으로 HP 피해를 계산한다.</summary>
        public readonly float GuardStamina;

        public FIncomingAttackJudgement(uint InAttackInstanceId, Transform InAttackerRoot, EIncomingAttackResult InResult, bool bInPreciseDodge, float InGuardStamina)
        {
            GuardStamina = InGuardStamina;
            AttackInstanceId = InAttackInstanceId;
            AttackerRoot = InAttackerRoot;
            Result = InResult;
            bPreciseDodge = bInPreciseDodge;
        }
    }

    /// <summary>투사체를 발사했다. 소유자가 다른 피어에 연출용 복제를 알리는 데 쓴다.</summary>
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

    /// <summary>
    /// 플레이어 전투 상태기계. 네트워크를 모른다. 소유자가 매 프레임 <see cref="Tick"/>을 호출하고 시간은 매개변수로 받는다 (Time.time 직접 사용 금지).
    /// [2026-10-30 변경] 무기별 공격 해석을 <see cref="IWeaponStrategy"/>로 위임한다 (전략 패턴, DEC-014).
    /// 컨트롤러는 공통 상태(Idle·Charging·공격 동작·회피·패링·반격·피격·사망)와 공통 액션 실행기(<see cref="FActionSpec"/> 윈드업→활성→후딜)만 가진다.
    /// 좌클릭이 무엇을 하는지(탭/홀드, 연타, 충전, 발사)는 장비한 무기의 <see cref="WeaponDefinition"/>이 만든 전략이 결정한다.
    /// 우클릭 = 패링, Shift = 회피, T = 락온(캐릭터 방향 고정)은 무기와 무관하므로 여기서 처리한다.
    /// HP는 호스트가 소유하므로 외부에서 넣어 준 값만 가진다. 기력은 소유자 로컬이다.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerCombatController : MonoBehaviour, IWeaponHost
    {
        // [2026-11-01 변경] Phase C: 수치는 ScriptableObject(DA_PlayerCombat)에서 읽는다. 인라인 설정 필드는 제거 (DEC-017).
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

        // [2026-10-30 추가] 장비가 준 전략과 현재 재생 중인 액션 사양 (DEC-014)
        private IWeaponStrategy Strategy;
        private FActionSpec CurrentAction;
        private bool bWindowOpened;
        private bool bWindowClosed;
        private uint NextInstanceId = 1;

        private Vector3 DodgeDirection;
        private bool bPreciseDodgeHappened;
        private bool bDodgeAttackQueued;
        private bool bFacingLockedForLocomotion; // [2026-11-06 추가] DEC-045

        private float HitStunUntil;
        // [2026-11-13 추가] 패링 강화: 대기 중이면 EmpowerUntil까지 시작한 첫 공격의 인스턴스 ID를 EmpoweredInstanceId로 잡는다
        private float EmpowerUntil = float.NegativeInfinity;
        private uint EmpoweredInstanceId;
        private bool bGuardCanParry; // [2026-11-13 추가] 이번 가드가 새로 누른 것이라 패링 창이 있는지
        // [2026-11-07 추가] DEC-051: 적 공격에 맞아 밀려나는 넉백 (피격자 로컬, 위치는 NetworkTransform이 동기화)
        private Vector3 KnockbackDirection;
        private float KnockbackDistance;
        private float KnockbackStartTime = float.NegativeInfinity;
        private float LastStaminaSpendTime = float.NegativeInfinity;
        private uint LastJudgedIncomingId;
        // [2026-11-04 추가] 루트 모션 적 앞 정지용 겹침 버퍼 (핫패스 할당 없음, DEC-029)
        private readonly Collider[] StopQueryBuffer = new Collider[16];
        private float LastTickTime;

        // [2026-11-01 추가] 에셋이 비어 있으면 기본값으로 동작하되 한 번 경고한다 (수치 출처는 에셋 하나로 유지)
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
        /// <summary>[2026-11-13 추가] 패링 강화가 다음 공격을 기다리는 중 (HUD용).</summary>
        public bool bHasParryEmpower => LastTickTime <= EmpowerUntil;
        /// <summary>
        /// [2026-11-04 추가] 조준 중 (DEC-032): 조준 방향을 보며 당기는 무기(활)로 충전 중이거나 막 쏜 직후.
        /// 카메라 조준 시점·HUD 조준선이 이 값을 본다. 무기 종류로 분기하지 않고 전략의 bFacesAimWhileCharging을 쓴다.
        /// </summary>
        public bool bIsAiming => Strategy != null && Strategy.bFacesAimWhileCharging
                                 && (State == EPlayerActionState.Charging || State == EPlayerActionState.RangedRelease);
        /// <summary>[2026-11-04 추가] 지금 충전 중인 무기의 충전 연출 큐 (DEC-033). 충전 중이 아니면 None.</summary>
        public EFeedbackCue ActiveChargeCue => State == EPlayerActionState.Charging && Strategy != null ? Strategy.ChargeCue : EFeedbackCue.None;

        /// <summary>[2026-11-04 추가] 조준 흔들림(장력, DEC-033). 카메라가 조준 방향에 더한다.</summary>
        public bool TryGetAimSway(out float AmplitudeDegrees, out float Frequency)
        {
            AmplitudeDegrees = 0f;
            Frequency = 0f;
            return State == EPlayerActionState.Charging && Strategy != null && Strategy.TryGetAimSway(LastTickTime, out AmplitudeDegrees, out Frequency);
        }

        /// <summary>충전 비율 0~1 (HUD용). 전략이 계산한다.</summary>
        public float ChargeRatio => Strategy != null ? Strategy.ChargeRatio : 0f;
        public LockOnTargeting LockOn => Targeting;
        public PlayerEquipment EquipmentRef => Equipment;
        /// <summary>[2026-10-30 추가] 현재 장비의 전략 (HUD·테스트용). 장비가 없으면 null.</summary>
        public IWeaponStrategy ActiveWeapon => Strategy;
        public EWeaponType WeaponType => Strategy != null ? Strategy.Type : (Equipment != null ? Equipment.CurrentType : EWeaponType.Melee);
        /// <summary>무기 교체는 행동 중이 아니고 전략에 대기 입력이 없을 때만.</summary>
        public bool bCanSwapWeapon => State == EPlayerActionState.Idle && !(Strategy != null && Strategy.bHasPendingInput);
        /// <summary>[2026-10-30 변경] 락온 가능 여부는 전략이 결정한다 (원거리 = 불가, DEC-012).</summary>
        public bool bCanLockOn => Strategy == null || Strategy.bAllowsLockOn;

        public event Action<FAttackHitEvent> AttackHit;
        public event Action<FIncomingAttackJudgement> IncomingAttackJudged;
        public event Action<FProjectileLaunch> ProjectileFired;
        public event Action<EPlayerActionState> StateChanged;
        /// <summary>[2026-11-06 추가] DEC-045: 충전 자세 시작·끝 (소유자에서만 발생). Networking이 다른 피어에 전파한다.</summary>
        public event Action<FChargePoseState> ChargePoseChanged;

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
            if (Motor != null) Motor.Jumped += OnJumped; // [2026-11-07 추가] DEC-051: 실제로 뛰어오른 프레임에 기력 소모
            // [2026-10-30 추가] 장비가 바뀌면 전략을 갈아 끼운다 (DEC-014)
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

        /// <summary>[2026-10-30 추가] 장비의 <see cref="WeaponDefinition"/>에서 전략을 받아 교체한다. 충전 중이었다면 Idle로 돌린다.</summary>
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

        /// <summary>호스트가 소유한 HP를 소유자가 넣어 준다. 0 이하면 사망 처리.</summary>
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
            KnockbackDistance = 0f; // [2026-11-07 추가] 남은 넉백 제거
            EmpowerUntil = float.NegativeInfinity; // [2026-11-13 추가] 남은 패링 강화 제거
            ChangeState(EPlayerActionState.Idle, Time);
            // [2026-11-07 추가] 개발자 지시: 부활하면 바로 선 상태. Death 상태에 머물던 애니메이터를 기본 상태로 되돌린다.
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
                // 공격 진행 중에는 다른 스킬 입력을 받지 않는다 (DEC-012). 패링·회피 캔슬만 설정 플래그로 길을 열어 둔다.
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
                // 락온을 허용하지 않는 무기(원거리)를 들면 해제한다 (DEC-012: 직접 조준)
                if (!bCanLockOn && Targeting.bHasTarget)
                {
                    Targeting.Clear();
                }

                // 시야각·자동 전환 판단에 카메라 전방(AimDirection)을 넘긴다 (DEC-011)
                Targeting.Tick(transform.position, Input.AimDirection);
            }

            if (AnimatorDriver != null && Motor != null)
            {
                float Normalized = Motor.MaxSpeed > 0f ? Motor.PlanarSpeed / Motor.MaxSpeed : 0f;
                AnimatorDriver.SetLocomotion(Normalized, Motor.bIsGrounded, DeltaTime);
                // [2026-11-06 추가] DEC-044: 하체 방향별 이동(캐릭터 기준)과 상체 충전 자세. 충전 비율은 장비 전략이 안다.
                // [2026-11-06 변경] DEC-045: 옆·뒷걸음 블렌드는 몸 방향이 고정될 때(락온·조준)만 쓴다. 평소에는 몸이 이동 방향으로 돌므로
                // 앞 방향 축만 넣는다 — 회전하는 순간 발 위상이 다른 대각선 클립이 섞여 다리가 뭉개지던 문제 수정 (DEC-044 이전 모양과 같음).
                Vector2 LocalMove = new Vector2(0f, Normalized);
                if (bFacingLockedForLocomotion)
                {
                    Vector3 LocalVelocity = transform.InverseTransformDirection(Motor.CurrentPlanarVelocity);
                    LocalMove = Motor.MaxSpeed > 0f ? new Vector2(LocalVelocity.x, LocalVelocity.z) / Motor.MaxSpeed : Vector2.zero;
                }

                AnimatorDriver.SetLocomotionDirection(Vector2.ClampMagnitude(LocalMove, 1f), DeltaTime);
                // [2026-11-06 변경] DEC-045: 충전 자세는 ChangeState에서 시작·끝만 알리고 진행은 AnimatorDriver가 스스로 한다 (매 틱 SetCharge 제거)
            }
        }

        // ---- 상태별 처리 ----

        private void TickIdle(float Time, in FCombatInput Input)
        {
            if (!Motor.bIsGrounded)
            {
                Strategy?.CancelPending();
                return; // 공중에서는 행동 입력을 받지 않는다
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

            // [2026-11-13 추가] 개발자 지시 "우클릭 누르는 동안 가드 유지": 피격·공격·회피·착지 등으로 가드가 끊겨도 아직 누르고 있으면 가드로 돌아간다.
            // 새로 누른 입력이 아니므로 기력 소모와 패링 창은 없다(패링은 가드를 새로 올린 직후에만). 공격 입력·대기 중에는 공격이 먼저다.
            if (Input.bGuardHeld && !Input.bAttack && !Input.bAttackHeld && (Strategy == null || !Strategy.bHasPendingInput))
            {
                EnterGuard(Time, false);
                return;
            }

            // [2026-10-30 변경] 공격 입력 해석은 장비 전략에 위임 (DEC-014). 장비가 없으면 공격 불가.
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

            // [2026-11-04 추가] DEC-033: 무기 데이터가 허용하면 당기는 중 회피·패링. 충전은 버려져 다음에 처음부터 다시 당긴다.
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

        /// <summary>
        /// [2026-11-13 추가] 가드 유지. 우클릭을 떼면(최소 패링 창 + ParryRecovery 뒤) 대기로 돌아간다.
        /// 공격·회피 입력은 가드를 풀고 같은 프레임에 대기 상태 처리로 넘긴다 — 패링 직후 강화 공격을 바로 낼 수 있게.
        /// </summary>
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

        /// <summary>[2026-10-30 추가] 전략의 요청을 상태기계에 반영한다.</summary>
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
            }
        }

        /// <summary>다른 피어가 보낸 발사를 연출만 한다 (판정 없음). 투사체 종류는 그 피어와 같은 장비 정의가 안다.</summary>
        public void SpawnCosmeticProjectile(Vector3 Origin, Vector3 Velocity)
        {
            WeaponDefinition Definition = Equipment != null ? Equipment.CurrentDefinition : null;
            Definition?.SpawnCosmeticProjectile(transform, Origin, Velocity);
        }

        private Vector3 ResolveAimDirection(Vector3 InputAim)
        {
            // 락온 중이면 대상 조준점으로, 아니면 카메라 전방으로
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

        /// <summary>[2026-10-30 변경] 공통 액션 실행기 진입. 무기 전략·반격·회피공격이 모두 <see cref="FActionSpec"/>으로 들어온다.</summary>
        // [2026-11-16 추가] DEC-068 (개발자 지시, 기획자 확인): 일반공격 연계 조건 = 한 콤보의 1·2·3타를 같은 대상에게 모두 적중 (11/12 회의)
        private readonly LightComboHitTracker LightComboHits = new LightComboHitTracker();

        private void BeginAction(in FActionSpec Spec, float Time)
        {
            // [2026-11-16 추가] DEC-068: 새 콤보(1타)나 일반공격이 아닌 행동이 시작되면 이전 콤보의 적중 기록을 지운다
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

            // 후딜 구간 회피 캔슬 (DEC-012: 회피는 추후 결정, 기본 꺼짐)
            if (Elapsed >= ActiveEnd)
            {
                if (Config.bAllowDodgeCancelInRecovery && Input.bDodge && TrySpendStamina(Config.DodgeStaminaCost, Time))
                {
                    Weapon?.EndWindow();
                    EnterDodge(Time, Input);
                    return;
                }
            }

            // [2026-11-06 변경] DEC-041 (개발자 지시): 패링 캔슬은 무기 데이터로 정한다. 기본 = 후딜만 허용, 전 구간은 플래그로.
            // 반격·회피공격·활 발사도 같은 판정이다(들고 있는 무기 값). 판정 창을 닫고 대기 입력을 버린 뒤 패링으로 넘어간다.
            if (Input.bParry && Strategy != null
                && ParryRules.CanParryCancelAction(Elapsed, ActiveEnd, Strategy.bCanParryCancelInRecovery, Strategy.bCanParryCancelDuringAttack)
                && TrySpendStamina(Config.ParryStaminaCost, Time))
            {
                Weapon?.EndWindow();
                Strategy.CancelPending();
                EnterGuard(Time);
                return;
            }

            // [2026-11-06 추가] DEC-042 (개발자 지시): 연타 후딜 캔슬. 캔슬 시점 이후 공격 입력이 오면 동작을 정상 종료(연타 유예 설정)하고
            // 같은 프레임 입력을 대기 상태 처리로 넘긴다 — 탭/홀드 해석은 전략이 그대로 한다(탭 = 다음 타, 홀드 = 강공격 충전).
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
                    TryConsumeEmpower(InstanceId, Time); // [2026-11-13 추가] 패링 강화는 판정 창을 연 첫 공격이 가져간다
                    Weapon?.BeginWindow(InstanceId, false);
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
            // [2026-10-30 변경] 연타 유예 등 무기별 후처리는 전략이 한다 (DEC-014)
            Strategy?.OnActionFinished(Time, in CurrentAction);
            ChangeState(EPlayerActionState.Idle, Time);
        }

        /// <summary>[2026-11-13 변경] 패링 → 가드 올리기. 패링 창은 가드 시작부터 ParryWindow 동안이다.</summary>
        /// <param name="bCanParry">[2026-11-13 추가] false = 누르고 있던 가드로 복귀 (패링 창 없음).</param>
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
                Direction = -transform.forward; // 입력 없으면 뒤로 물러난다
            }

            DodgeDirection = Direction.normalized;
            bPreciseDodgeHappened = false;
            bDodgeAttackQueued = false;
            ChangeState(EPlayerActionState.Dodge, Time);
            PlayAnim(EPlayerAnimAction.Dodge, Config.DodgeDuration);
        }

        private void OnDodgeFinished(float Time)
        {
            // [2026-10-30 변경] 회피공격 가능 여부는 전략이 정한다 (근거리만, DEC-014)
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

        // [2026-11-13 삭제] EnterCounter: 패링 자동 반격 제거 (개발자 지시). 대신 TryConsumeEmpower가 다음 공격 1회를 강화한다.

        /// <summary>[2026-11-13 추가] 패링 강화가 남아 있으면 이 공격 인스턴스에 붙이고 소모한다. 판정 창을 연 근거리 공격·발사한 화살이 부른다.</summary>
        private void TryConsumeEmpower(uint InstanceId, float Time)
        {
            if (Time <= EmpowerUntil)
            {
                EmpoweredInstanceId = InstanceId;
                EmpowerUntil = float.NegativeInfinity;
            }
        }

        /// <param name="KnockbackFrom">[2026-11-07 추가] DEC-051: 공격자 위치. 그 반대 방향으로 <paramref name="Knockback"/>(m)만큼 밀려난다. 0이면 넉백 없음.</param>
        /// <param name="Duration">[2026-11-13 추가] 경직 시간. 일반 피격은 HitStunDuration, 가드 브레이크는 초과 피해에 비례.</param>
        /// <param name="Anim">[2026-11-13 추가] 일반 피격 = Hit, 가드 브레이크 = GuardBreak.</param>
        /// <summary>[2026-11-13 추가] 넉백 시작 (피격 경직·가드 성공 공통). 공격자 반대 방향 수평, 0이면 넉백 없음.</summary>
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
            // [2026-11-13 변경] 가드 브레이크(그로기)는 반복 Stun 클립을 제 속도로 틀고 경직이 끝날 때까지(bIsStunned) 붙잡는다. 일반 피격은 경직 시간에 맞춰 늘린다.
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
            // [2026-11-06 추가] DEC-045: 충전 자세 시작·끝은 상태가 바뀌는 순간에만 알린다 (발사·패링·회피·피격·사망 모두 이 경로)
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

            // [2026-11-13 추가] 가드 자세 유지 여부. AC_Player의 Guard 상태가 이 값이 꺼지면 빠진다 (NetworkAnimator가 동기화)
            if ((NewState == EPlayerActionState.Guard) != (State == EPlayerActionState.Guard))
            {
                AnimatorDriver?.SetGuarding(NewState == EPlayerActionState.Guard);
            }

            if (State == EPlayerActionState.HitStun && NewState != EPlayerActionState.HitStun)
            {
                AnimatorDriver?.SetStunned(false); // [2026-11-13 추가] 경직이 끝나면 GuardBreak에서 빠진다
            }

            State = NewState;
            StateStartTime = Time;
            CurrentAnim = EPlayerAnimAction.None; // [2026-11-03 추가] 새 상태가 재생하는 동작만 루트 모션 대상이 된다
            StateChanged?.Invoke(NewState);
        }

        /// <summary>
        /// [2026-11-04 추가] 루트 이동이 적(다른 진영 피격 영역)의 정지 거리 안으로 들어가지 않게 한다 (DEC-029).
        /// [2026-11-04 변경] 벽 슬라이드: 적 방향 성분만 덜어 내고 옆 성분은 남겨 사선이면 비껴 지나간다. 앞쪽 원뿔 판정은 없앴다(벽은 모든 방향에서 막는다).
        /// [2026-11-04 변경] DEC-031: 정면(RootMotionHeadOnAngle 이내)이면 그 자리 정지, 사선이면 슬라이드.
        /// 거리·탐색 여유는 DA_PlayerCombat, 적용 여부는 동작 데이터(bStopAtTarget). 여러 적이면 차례로 덜어 낸다.
        /// [2026-11-04 검토] DEC-040: 피격 영역 레지스트리 순회·균일 격자로 바꾸는 안을 벤치마크(적 3~100개)로 비교했으나,
        /// 질의자 1명 구조에서는 30~40개부터 이득이 없어 물리 쿼리를 유지하기로 함(수치는 Combat_Spike.md §5).
        /// </summary>
        private Vector3 LimitRootMotionNearTargets(Vector3 Delta)
        {
            float Step = Delta.magnitude;
            if (Step < 0.00001f)
            {
                return Delta;
            }

            FPlayerCombatConfig Cfg = Config;
            float Radius = Cfg.RootMotionStopDistance + Step + Cfg.RootMotionStopSearchMargin;
            float CosHeadOn = Mathf.Cos(Cfg.RootMotionHeadOnAngle * Mathf.Deg2Rad); // [2026-11-04 추가] DEC-031 정면 기준 각도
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

        /// <summary>[2026-11-03 추가] 동작 재생 + 현재 동작 기록. 루트 모션 사용 여부는 이 동작의 세트 데이터가 정한다 (DEC-025).</summary>
        private void PlayAnim(EPlayerAnimAction Action, float DurationSeconds)
        {
            CurrentAnim = Action;
            AnimatorDriver?.PlayAction(Action, DurationSeconds);
        }

        // ---- 이동 ----

        private void TickMotor(float Time, float DeltaTime, in FCombatInput Input)
        {
            // [2026-10-30 변경] 충전 중 이동 가능 여부는 전략이 정한다 (활 = 가능, 강공격 = 불가). 그 외 행동 중에는 이동 잠금.
            bool bCharging = State == EPlayerActionState.Charging;
            bool bLock = State != EPlayerActionState.Idle && !(bCharging && Strategy != null && Strategy.bCanMoveWhileCharging);
            bool bHasPending = Strategy != null && Strategy.bHasPendingInput;
            FMotorInput MotorInput = new FMotorInput
            {
                Move = Input.Move,
                // [2026-11-07 변경] DEC-051: 기력이 점프 비용보다 적으면 점프하지 않는다. 실제 소모는 모터가 뛰어오른 프레임(Jumped)에 한다.
                bJump = Input.bJump && State == EPlayerActionState.Idle && !bHasPending && Stamina >= Config.JumpStaminaCost,
                CameraYawDegrees = Input.CameraYawDegrees,
                bLockMovement = bLock,
            };

            // [2026-11-03 추가] 상태별 루트 모션 (DEC-025): 현재 동작의 세트 데이터가 켠 경우에만 클립 이동을 쓴다.
            // 쓰지 않는 프레임에도 꺼내서 버려야 다음 동작에 오래된 이동량이 섞이지 않는다.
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
                    // 몸이 회피 방향으로 도는 동안에도 이동은 회피 방향으로만 (클립의 속도 곡선은 유지)
                    // [2026-11-04 변경] 방향을 먼저 바꾼 뒤 적 앞 정지를 적용해야 회피도 적에 막힌다 (이전 순서는 정지 결과를 덮어썼다)
                    RootDelta = DodgeDirection * RootDelta.magnitude;
                }

                if (bStopAtTarget)
                {
                    RootDelta = LimitRootMotionNearTargets(RootDelta); // [2026-11-04 추가] 적 앞 정지 (DEC-029)
                }

                MotorInput.bUseRootMotion = true;
                MotorInput.RootMotionDelta = RootDelta;
            }

            // [2026-11-07 추가] DEC-051: 피격 경직 중 넉백 — 공격자 반대 방향으로 감속 이동. 피격 클립이 루트 모션이면 그 이동량에 더하고, 아니면 대시 속도로 준다.
            if (State == EPlayerActionState.HitStun || State == EPlayerActionState.Guard) // [2026-11-13 변경] 가드 성공 밀림도 같은 경로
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
                    // 앞부분에서 빠르고 뒤로 갈수록 느려지는 속도 곡선 (적분하면 DodgeDistance)
                    float Speed = Config.DodgeDuration > 0f ? 2f * Config.DodgeDistance / Config.DodgeDuration * (1f - Progress) : 0f;
                    MotorInput.bUseDash = true;
                    MotorInput.DashVelocity = DodgeDirection * Speed;
                }

                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = transform.position + DodgeDirection;
            }
            else if (Targeting != null && Targeting.bHasTarget && State != EPlayerActionState.Dead && State != EPlayerActionState.HitStun)
            {
                // 락온: 캐릭터 방향을 대상에 고정 (DEC-010)
                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = Targeting.Current.AimPosition;
            }
            else if (bCharging && Strategy != null && Strategy.bFacesAimWhileCharging)
            {
                // 활 당기는 동안은 조준 방향을 본다
                Vector3 Aim = ResolveAimDirection(Input.AimDirection);
                Aim.y = 0f;
                if (Aim.sqrMagnitude > 0.0001f)
                {
                    MotorInput.bHasFacingTarget = true;
                    MotorInput.FacingTargetPosition = transform.position + Aim;
                }
            }

            // [2026-11-06 추가] DEC-045: 몸 방향이 대상·조준에 고정된 프레임만 방향별(옆·뒷걸음) 이동 블렌드를 쓴다. 회피는 회피 클립이 재생된다.
            bFacingLockedForLocomotion = MotorInput.bHasFacingTarget && State != EPlayerActionState.Dodge;
            Motor.Tick(in MotorInput, DeltaTime);
        }

        // ---- 적중·피격 ----

        private void OnWeaponHit(FTraceHit Hit)
        {
            if (!bIsAttacking)
            {
                return;
            }

            bool bEmpowered = EmpoweredInstanceId != 0 && Hit.AttackInstanceId == EmpoweredInstanceId; // [2026-11-13 추가] 패링 강화

            // [2026-11-16 변경] DEC-068: 일반공격은 마지막 타만으로는 연계 조건이 아니다 — 같은 대상에게 1타부터 이 타까지 빠짐없이 맞아야 한다.
            // 마지막 타 여부(CurrentAction.bMarkCondition)는 그대로 무기 전략이 정하고, 여기서는 "앞 타가 모두 맞았는가"만 더한다.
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
            // 원거리 표식 조건(발화)은 Phase B. 지금은 HP 피해만 보고한다.
            bool bEmpowered = EmpoweredInstanceId != 0 && Hit.AttackInstanceId == EmpoweredInstanceId; // [2026-11-13 추가] 패링 강화된 화살
            AttackHit?.Invoke(new FAttackHitEvent(Hit.AttackInstanceId, EPlayerSkill.Ranged, 0, false, Hit.ChargePercent, Hit.Target, Hit.Point, bEmpowered));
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
            // [2026-11-06 추가] DEC-047: 공격자 방향(루트, 없으면 맞은 지점)이 전방 패링 범위 안인지
            Vector3 AttackerPosition = Hit.AttackerRoot != null ? Hit.AttackerRoot.position : Hit.Point;
            Vector3 ToAttacker = AttackerPosition - transform.position;
            Vector3 Forward = transform.forward;
            bool bFromParryArc = ParryRules.IsInParryArc(Forward.x, Forward.z, ToAttacker.x, ToAttacker.z, Config.ParryFrontArcDegrees);
            EIncomingAttackResult Result = JudgeIncoming(Hit.bParryable, Hit.bGuardable, bFromParryArc, Time, out bool bPrecise); // [2026-11-14 변경] DEC-064: 가드 가능 여부 분리
            float GuardStamina = Stamina;

            switch (Result)
            {
                case EIncomingAttackResult.Parried:
                    // [2026-11-13 변경] 자동 반격 제거 → 다음 공격 1회 강화. 가드는 그대로 유지하고 패링 동작만 재생한다.
                    EmpowerUntil = Time + Config.ParryEmpowerDuration;
                    PlayAnim(EPlayerAnimAction.Parry, 0f);
                    break;
                case EIncomingAttackResult.Guarded:
                    ApplyGuardedHit(Time, AttackerPosition, in Hit);
                    break;
                case EIncomingAttackResult.Hit:
                    EnterHitStun(Time, AttackerPosition, Hit.Knockback, Config.HitStunDuration, EPlayerAnimAction.Hit); // [2026-11-07 변경] DEC-051: 적 공격 정의의 넉백 거리
                    break;
                case EIncomingAttackResult.Dodged:
                    if (bPrecise) bPreciseDodgeHappened = true;
                    break;
            }

            IncomingAttackJudged?.Invoke(new FIncomingAttackJudgement(Hit.AttackInstanceId, Hit.AttackerRoot, Result, bPrecise, GuardStamina));
        }

        /// <summary>
        /// [2026-11-13 추가] 가드로 막음: 막은 피해 × 계수만큼 기력을 깎는다. 기력을 넘은 피해가 있으면(HP는 호스트가 같은 식으로 깎는다)
        /// 가드 브레이크 — 초과 피해에 비례한 경직 + 적 공격 넉백. 아니면 가드를 유지하고 막는 동작을 다시 재생한다.
        /// </summary>
        private void ApplyGuardedHit(float Time, Vector3 AttackerPosition, in FTraceHit Hit)
        {
            FPlayerCombatConfig Cfg = Config;
            float Overflow = ParryRules.ResolveGuard(Hit.Damage, Hit.StaminaDamage, Stamina, Cfg.GuardStaminaPerDamage, out float StaminaCost); // [2026-11-14 변경] DEC-064: 공격별 기력 피해
            Stamina = Mathf.Max(0f, Stamina - StaminaCost);
            LastStaminaSpendTime = Time;

            if (Overflow > 0f)
            {
                float Stun = ParryRules.ComputeGuardBreakStun(Overflow, Cfg.GuardBreakStunPerDamage, Cfg.GuardBreakStunMin, Cfg.GuardBreakStunMax);
                EnterHitStun(Time, AttackerPosition, Hit.Knockback, Stun, EPlayerAnimAction.GuardBreak);
                return;
            }

            // [2026-11-13 변경] 개발자 지시 "가드 성공 시 움찔하며 뒤로 주춤했다 원상복구": 팔은 가드 자세 그대로 몸만 반동 클립(GuardReact 레이어)
            // + 공격자 반대 방향으로 GuardBlockPushback만큼 밀림. 효과음·이펙트는 PlayerFeedbackPlayer가 Guarded 판정에서 낸다(GuardBlock 큐).
            SetKnockback(Time, AttackerPosition, Cfg.GuardBlockPushback);
            AnimatorDriver?.PlayGuardHit();
        }

        /// <summary>
        /// 내 화면 기준 판정 (Combat_Player.md §3, §11-10). 패링 불가 공격에 패링 중이면 그대로 맞는다.
        /// [2026-10-31 변경] 판정 규칙 자체는 Combat.Core의 <see cref="ParryRules"/>가 담당하고, 여기서는 창(시간) 안인지만 계산한다 (Phase B).
        /// </summary>
        private EIncomingAttackResult JudgeIncoming(bool bParryable, bool bGuardable, bool bFromParryArc, float Time, out bool bPreciseDodge)
        {
            float Elapsed = Time - StateStartTime;
            bool bDodgeInvulnerable = State == EPlayerActionState.Dodge && Elapsed >= Config.DodgeInvulnerableStart && Elapsed <= Config.DodgeInvulnerableEnd;
            bool bGuarding = State == EPlayerActionState.Guard;
            bool bParryWindow = bGuarding && bGuardCanParry && Elapsed <= Config.ParryWindow; // [2026-11-13 변경] 새로 올린 가드만 패링

            // [2026-11-06 변경] DEC-047: 전방 범위 밖 공격은 패링 창이어도 맞는다
            // [2026-11-13 변경] 가드 중이면 패링 창 밖이어도 같은 범위의 패링 가능 공격은 막는다
            EIncomingAttackResult Result = ParryRules.Resolve(bParryable, bGuardable, bDodgeInvulnerable, bParryWindow, bGuarding, bFromParryArc);
            bPreciseDodge = Result == EIncomingAttackResult.Dodged && Elapsed <= Config.PreciseDodgeWindow;
            return Result;
        }

        // ---- 기력 ----

        /// <summary>[2026-11-07 추가] DEC-051: 모터가 실제로 뛰어오른 프레임. 사전 검사(bJump 조건)를 통과했으므로 여기서는 소모만 한다.</summary>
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

            // [2026-11-13 변경] 개발자 지시: 가드 중에는 기력이 차지 않는다
            if (State == EPlayerActionState.Charging || State == EPlayerActionState.Guard)
            {
                return;
            }

            Stamina = Mathf.Min(Config.MaxStamina, Stamina + Config.StaminaRegenPerSecond * DeltaTime);
        }

        // ---- IWeaponHost (전략에 빌려주는 서비스) ----
        // [2026-10-30 추가] DEC-014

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
            TryConsumeEmpower(InstanceId, LastTickTime); // [2026-11-13 추가] 패링 강화는 다음 화살 1발이 가져간다

            if (Prefab != null)
            {
                Projectile Spawned = Instantiate(Prefab);
                Spawned.Hit += OnProjectileHit;
                Spawned.Launch(Origin, Velocity, Gravity, Radius, Lifetime, ECombatTeam.Player, transform, InstanceId, ChargePercent, true);
            }

            ProjectileFired?.Invoke(new FProjectileLaunch(InstanceId, Origin, Velocity));
        }
    }
}
