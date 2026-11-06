using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-10-30 추가] 무기 전략이 컨트롤러에 요청하는 공격 동작 한 번의 사양 (DEC-014).
    /// 컨트롤러의 공통 액션 실행기가 윈드업 → 활성(무기 궤적) → 후딜 순서로 재생한다. 반격·회피공격도 같은 사양을 쓴다.
    /// </summary>
    public struct FActionSpec
    {
        /// <summary>HUD·외부 표시용 상태 라벨. 컨트롤러 로직은 이 값으로 분기하지 않는다.</summary>
        public EPlayerActionState State;
        public float Windup;
        public float Active;
        public float Recovery;
        public EPlayerAnimAction Anim;
        public EPlayerSkill Skill;
        public bool bMarkCondition;
        public byte ComboIndex;
        public byte ChargePercent;
        public bool bUsesWeaponTrace;
        // [2026-11-06 추가] DEC-042: 연타 후딜 캔슬. true면 후딜 시작 후 ChainCancelDelay초부터 공격 입력이 후딜을 끊고 다음 타로 이어진다.
        // 기본값(false)이면 기존처럼 후딜이 끝나야 다음 입력을 받는다 — 강공격·반격·발사는 켜지 않는다.
        public bool bCanChainCancel;
        public float ChainCancelDelay;

        public float TotalDuration => Windup + Active + Recovery;
    }

    public enum EWeaponRequestKind : byte
    {
        None = 0,
        /// <summary>충전 상태로 들어간다. 이후 <see cref="IWeaponStrategy.TickCharge"/>가 호출된다.</summary>
        BeginCharge = 1,
        /// <summary><see cref="FWeaponRequest.Action"/>을 재생한다.</summary>
        BeginAction = 2
    }

    /// <summary>[2026-10-30 추가] 전략 Tick의 결과. 할당 없이 값으로 돌려준다.</summary>
    public readonly struct FWeaponRequest
    {
        public readonly EWeaponRequestKind Kind;
        public readonly FActionSpec Action;

        private FWeaponRequest(EWeaponRequestKind InKind, in FActionSpec InAction)
        {
            Kind = InKind;
            Action = InAction;
        }

        public static FWeaponRequest None => default;
        public static FWeaponRequest Charge() => new FWeaponRequest(EWeaponRequestKind.BeginCharge, default);
        public static FWeaponRequest Begin(in FActionSpec Spec) => new FWeaponRequest(EWeaponRequestKind.BeginAction, in Spec);
    }

    /// <summary>
    /// [2026-10-30 추가] 전략이 컨트롤러에게서 빌려 쓰는 서비스. 기력·인스턴스 ID·조준·투사체 발사만 노출하고 상태기계는 감춘다.
    /// 테스트에서는 가짜 구현으로 바꿔 끼운다.
    /// </summary>
    public interface IWeaponHost
    {
        FPlayerCombatConfig Config { get; }
        Transform Root { get; }
        float Stamina { get; }
        /// <summary>장비의 발사 마커. 없으면 null.</summary>
        Transform MuzzleOrigin { get; }
        bool TrySpendStamina(float Cost, float Time);
        /// <summary>기력을 0으로 만든다 (충전 중 기력 부족 시 약한 공격으로라도 나가는 규칙).</summary>
        void DrainStamina(float Time);
        uint AllocateAttackInstanceId();
        /// <summary>락온 대상이 있으면 대상 조준점, 아니면 입력 조준 방향.</summary>
        Vector3 ResolveAimDirection(Vector3 InputAim);
        /// <summary>소유자 판정 투사체를 생성하고 발사 이벤트를 올린다.</summary>
        void LaunchProjectile(Projectile Prefab, Vector3 Origin, Vector3 Velocity, float Gravity, float Radius, float Lifetime, uint InstanceId, byte ChargePercent);
    }

    /// <summary>
    /// [2026-10-30 추가] 무기별 공격 입력 해석 (전략 패턴, DEC-014).
    /// 장비한 무기의 <see cref="WeaponDefinition"/>이 만들어 주며, 컨트롤러는 Idle·Charging 상태에서 공격 입력 처리를 이 객체에 위임한다.
    /// 순수 C# 클래스라 Play Mode 없이 EditMode에서 검증한다.
    /// </summary>
    public interface IWeaponStrategy
    {
        EWeaponType Type { get; }
        /// <summary>false면 락온이 해제되고 토글도 무시된다 (원거리, DEC-012).</summary>
        bool bAllowsLockOn { get; }
        /// <summary>회피 직후 공격 입력으로 회피공격이 나가는지.</summary>
        bool bAllowsDodgeAttack { get; }
        bool bCanMoveWhileCharging { get; }
        /// <summary>충전 중 캐릭터가 조준 방향을 보는지 (락온이 없을 때).</summary>
        bool bFacesAimWhileCharging { get; }
        /// <summary>탭/홀드 판정 대기 등 아직 소비되지 않은 입력이 있는지. 무기 교체·점프를 막는 데 쓴다.</summary>
        bool bHasPendingInput { get; }
        /// <summary>충전 비율 0~1. 충전 중이 아니면 0.</summary>
        float ChargeRatio { get; }
        /// <summary>[2026-11-06 추가] DEC-045: 완충까지 걸리는 시간(초, 무기 수치). 원격 피어가 충전 자세를 스스로 진행할 때 쓴다.</summary>
        float FullChargeTime { get; }
        // [2026-11-04 추가] DEC-033: 충전 중 방어 허용·충전 연출 큐·조준 흔들림. 값은 무기 수치 데이터에서 온다. (낙차 예측은 DEC-035로 제거)
        /// <summary>충전 중 패링 입력을 받는지. 받으면 충전은 버려지고 처음부터 다시 당긴다.</summary>
        bool bCanParryWhileCharging { get; }
        /// <summary>충전 중 회피 입력을 받는지. 받으면 충전은 버려지고 처음부터 다시 당긴다.</summary>
        bool bCanDodgeWhileCharging { get; }
        // [2026-11-06 추가] DEC-041: 공격 중 패링 캔슬 허용 범위. 값은 무기 수치 데이터에서 온다. 반격·회피공격도 들고 있는 무기 값을 따른다.
        /// <summary>공격 후딜 구간에서 패링으로 끊을 수 있는지.</summary>
        bool bCanParryCancelInRecovery { get; }
        /// <summary>선딜·판정 구간을 포함한 공격 전체에서 패링으로 끊을 수 있는지.</summary>
        bool bCanParryCancelDuringAttack { get; }
        /// <summary>충전을 시작할 때 재생할 연출 큐 (활시위 당기는 소리 등). 없으면 None. 충전이 끝나면 멈춘다.</summary>
        EFeedbackCue ChargeCue { get; }
        /// <summary>충전 중 조준 흔들림(장력). 흔들리지 않으면 false.</summary>
        bool TryGetAimSway(float Time, out float AmplitudeDegrees, out float Frequency);

        void OnEquip(IWeaponHost Host);
        void OnUnequip();
        /// <summary>피격·사망·공중 등으로 대기 입력과 충전을 버린다.</summary>
        void CancelPending();
        FWeaponRequest TickIdle(float Time, in FCombatInput Input);
        FWeaponRequest TickCharge(float Time, in FCombatInput Input);
        void OnActionFinished(float Time, in FActionSpec Finished);
    }
}
