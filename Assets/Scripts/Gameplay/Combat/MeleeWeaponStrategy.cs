using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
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
        public bool bCanMoveWhileCharging => Config.ChargeMoveSpeedScale > 0f;
        public float ChargeMoveSpeedScale => Config.ChargeMoveSpeedScale;
        public bool bFacesAimWhileCharging => false;
        public bool bCanParryWhileCharging => Config.bCanParryWhileCharging;
        public bool bCanDodgeWhileCharging => Config.bCanDodgeWhileCharging;
        public bool bCanParryCancelInRecovery => Config.bCanParryCancelInRecovery;
        public bool bCanParryCancelDuringAttack => Config.bCanParryCancelDuringAttack;
        public EFeedbackCue ChargeCue => Config.ChargeCue;
        public FWeaponFeedbackCues FeedbackCues => Config.FeedbackCues;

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

        public float FullChargeTime => Config.HeavyChargeTime;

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

            if (!bFullyCharged)
            {
                bCharging = false;
                return FWeaponRequest.EndCharge();
            }

            float Cost = Config.HeavyChargedStaminaCost;
            if (!Host.TrySpendStamina(Cost, Time))
            {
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
                ComboGraceUntil = ComboProgress < Config.LightComboCount ? Time + Mathf.Max(0f, Config.LightComboGrace + (Host != null ? Host.ItemStats.Get(EItemStatField.LightComboGrace) + Host.ComboGraceBonus : 0f)) : float.NegativeInfinity;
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
