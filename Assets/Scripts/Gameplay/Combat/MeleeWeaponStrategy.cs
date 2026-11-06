using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-10-30 추가] 근거리 공격 전략 (DEC-010·012·014). 이전에 <see cref="PlayerCombatController"/> 안에 있던 탭/홀드·연타·강공격 충전 로직을 그대로 옮겼다.
    /// 좌클릭 짧게 = 일반공격 (후딜 뒤 유예 안 재입력으로 다음 타), 길게 = 강공격 충전, 놓으면 강공격. 기력은 호스트에서 빌려 쓴다.
    /// </summary>
    public sealed class MeleeWeaponStrategy : IWeaponStrategy
    {
        private readonly FMeleeWeaponConfig Config;
        private IWeaponHost Host;

        private bool bPressPending;
        private float PressTime;
        private bool bCharging;
        private bool bFullyCharged;
        private float LastTickTime;

        private int ComboProgress;
        private float ComboGraceUntil = float.NegativeInfinity;

        public MeleeWeaponStrategy(FMeleeWeaponConfig InConfig)
        {
            Config = InConfig ?? new FMeleeWeaponConfig();
        }

        public EWeaponType Type => EWeaponType.Melee;
        public bool bAllowsLockOn => true;
        public bool bAllowsDodgeAttack => true;
        public bool bCanMoveWhileCharging => false;
        public bool bFacesAimWhileCharging => false;
        // [2026-11-04 추가] DEC-033: 값은 무기 수치 데이터 (근거리 기본 = 충전 중 방어 불가, 연출 없음, 흔들림 없음)
        public bool bCanParryWhileCharging => Config.bCanParryWhileCharging;
        public bool bCanDodgeWhileCharging => Config.bCanDodgeWhileCharging;
        // [2026-11-06 추가] DEC-041: 공격 중 패링 캔슬 (무기 데이터)
        public bool bCanParryCancelInRecovery => Config.bCanParryCancelInRecovery;
        public bool bCanParryCancelDuringAttack => Config.bCanParryCancelDuringAttack;
        public EFeedbackCue ChargeCue => Config.ChargeCue;

        public bool TryGetAimSway(float Time, out float AmplitudeDegrees, out float Frequency)
        {
            AmplitudeDegrees = 0f;
            Frequency = 0f;
            return false;
        }
        public bool bHasPendingInput => bPressPending;
        public float ChargeRatio => bCharging && Config.HeavyChargeTime > 0f
            ? Mathf.Clamp01((LastTickTime - PressTime) / Config.HeavyChargeTime)
            : 0f;

        public float FullChargeTime => Config.HeavyChargeTime; // [2026-11-06 추가] DEC-045

        /// <summary>테스트·HUD용: 마지막으로 나간 타 번호.</summary>
        public int CurrentComboProgress => ComboProgress;

        public void OnEquip(IWeaponHost InHost)
        {
            Host = InHost;
            CancelPending();
            ComboProgress = 0;
            ComboGraceUntil = float.NegativeInfinity;
        }

        public void OnUnequip()
        {
            CancelPending();
            Host = null;
        }

        public void CancelPending()
        {
            bPressPending = false;
            bCharging = false;
            bFullyCharged = false;
        }

        public FWeaponRequest TickIdle(float Time, in FCombatInput Input)
        {
            LastTickTime = Time;
            if (Host == null)
            {
                return FWeaponRequest.None;
            }

            if (Input.bAttack)
            {
                bPressPending = true;
                PressTime = Time;
            }

            if (!bPressPending)
            {
                return FWeaponRequest.None;
            }

            bool bReleased = Input.bAttackReleased || !Input.bAttackHeld;
            if (bReleased)
            {
                // 짧게 누름 → 일반공격 (연타 유예 안이면 다음 타)
                bPressPending = false;
                int NextCombo = Time <= ComboGraceUntil ? ComboProgress + 1 : 1;
                if (NextCombo > Config.LightComboCount)
                {
                    NextCombo = 1;
                }

                if (!Host.TrySpendStamina(Config.LightStaminaCost, Time))
                {
                    return FWeaponRequest.None;
                }

                ComboProgress = NextCombo;
                return FWeaponRequest.Begin(BuildLightSpec(NextCombo));
            }

            if (Time - PressTime >= Config.HeavyTapThreshold)
            {
                // 길게 누름 → 강공격 충전 시작 (기력은 놓을 때 소모)
                bPressPending = false;
                if (Host.Stamina >= Config.HeavyStaminaCost)
                {
                    bFullyCharged = false;
                    bCharging = true;
                    return FWeaponRequest.Charge();
                }
            }

            return FWeaponRequest.None;
        }

        public FWeaponRequest TickCharge(float Time, in FCombatInput Input)
        {
            LastTickTime = Time;
            if (Host == null)
            {
                return FWeaponRequest.None;
            }

            if (!bFullyCharged && Time - PressTime >= Config.HeavyChargeTime)
            {
                bFullyCharged = true;
            }

            if (!(Input.bAttackReleased || !Input.bAttackHeld))
            {
                return FWeaponRequest.None;
            }

            float Cost = bFullyCharged ? Config.HeavyChargedStaminaCost : Config.HeavyStaminaCost;
            if (!Host.TrySpendStamina(Cost, Time))
            {
                // 충전 중 기력이 모자라면 짧은 강공격으로라도 나간다 (기력 전부 소모)
                Host.DrainStamina(Time);
                bFullyCharged = false;
            }

            bool bCharged = bFullyCharged;
            bCharging = false;
            bFullyCharged = false;
            return FWeaponRequest.Begin(BuildHeavySpec(bCharged));
        }

        public void OnActionFinished(float Time, in FActionSpec Finished)
        {
            if (Finished.Skill == EPlayerSkill.LightAttack)
            {
                // 연타는 버퍼 없이, 후딜이 끝난 뒤 유예 시간 안에 다시 누르면 다음 타로 이어진다
                ComboGraceUntil = ComboProgress < Config.LightComboCount ? Time + Config.LightComboGrace : float.NegativeInfinity;
            }
        }

        private FActionSpec BuildLightSpec(int ComboIndex)
        {
            bool bFinal = ComboIndex >= Config.LightComboCount;
            return new FActionSpec
            {
                State = EPlayerActionState.LightAttack,
                Windup = Config.LightWindup,
                Active = Config.LightActive,
                Recovery = bFinal ? Config.LightFinalRecovery : Config.LightRecovery,
                Anim = ComboIndex == 1 ? EPlayerAnimAction.Attack1 : ComboIndex == 2 ? EPlayerAnimAction.Attack2 : EPlayerAnimAction.Attack3,
                Skill = EPlayerSkill.LightAttack,
                bMarkCondition = bFinal,
                ComboIndex = (byte)ComboIndex,
                ChargePercent = 0,
                bUsesWeaponTrace = true,
                // [2026-11-06 추가] DEC-042: 마지막 타가 아니면 후딜 캔슬로 다음 타에 이어질 수 있다 (음수면 끔)
                bCanChainCancel = !bFinal && Config.LightComboCancelDelay >= 0f,
                ChainCancelDelay = Mathf.Max(0f, Config.LightComboCancelDelay),
            };
        }

        private FActionSpec BuildHeavySpec(bool bCharged)
        {
            return new FActionSpec
            {
                State = EPlayerActionState.HeavyAttack,
                Windup = Config.HeavyWindup,
                Active = Config.HeavyActive,
                Recovery = Config.HeavyRecovery,
                Anim = EPlayerAnimAction.Heavy,
                Skill = EPlayerSkill.HeavyAttack,
                bMarkCondition = bCharged,
                ComboIndex = 0,
                ChargePercent = (byte)(bCharged ? 100 : 0),
                bUsesWeaponTrace = true,
            };
        }
    }
}
