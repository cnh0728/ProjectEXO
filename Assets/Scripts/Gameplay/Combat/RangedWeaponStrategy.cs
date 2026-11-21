using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class RangedWeaponStrategy : IWeaponStrategy
    {
        private readonly FRangedWeaponConfig Config;
        private readonly Projectile ProjectilePrefab;
        private IWeaponHost Host;

        private bool bCharging;
        private float ChargeStartTime;
        private float LastTickTime;

        public RangedWeaponStrategy(FRangedWeaponConfig InConfig, Projectile InProjectilePrefab)
        {
            Config = InConfig ?? new FRangedWeaponConfig();
            ProjectilePrefab = InProjectilePrefab;
        }

        public EWeaponType Type => EWeaponType.Ranged;
        public bool bAllowsLockOn => false;
        public bool bAllowsDodgeAttack => true;
        public bool bCanMoveWhileCharging => true;
        public float ChargeMoveSpeedScale => 1f;
        public bool bFacesAimWhileCharging => true;
        public bool bHasPendingInput => false;
        public float ChargeRatio => bCharging && Config.FullChargeTime > 0f
            ? Mathf.Clamp01((LastTickTime - ChargeStartTime) / Config.FullChargeTime)
            : 0f;
        public float FullChargeTime => Config.FullChargeTime;

        public void OnEquip(IWeaponHost InHost)
        {
            Host = InHost;
            bCharging = false;
        }

        public void OnUnequip()
        {
            bCharging = false;
            Host = null;
        }

        public void CancelPending()
        {
            bCharging = false;
        }

        public FWeaponRequest TickIdle(float Time, in FCombatInput Input)
        {
            LastTickTime = Time;
            if (Host == null || !Input.bAttack)
            {
                return FWeaponRequest.None;
            }

            if (!Host.TrySpendStamina(Config.StaminaCost, Time))
            {
                return FWeaponRequest.None;
            }

            bCharging = true;
            ChargeStartTime = Time;
            return FWeaponRequest.Charge();
        }

        public FWeaponRequest TickCharge(float Time, in FCombatInput Input)
        {
            LastTickTime = Time;
            if (Host == null)
            {
                bCharging = false;
                return FWeaponRequest.None;
            }

            if (!(Input.bAttackReleased || !Input.bAttackHeld))
            {
                return FWeaponRequest.None;
            }

            ComputeLaunch(Time, in Input, out Vector3 Origin, out Vector3 Velocity, out byte ChargePercent);
            uint InstanceId = Host.AllocateAttackInstanceId();

            Host.LaunchProjectile(ProjectilePrefab, Origin, Velocity, Config.ProjectileGravity, Config.ProjectileRadius, Config.ProjectileLifetime, InstanceId, ChargePercent);
            bCharging = false;

            return FWeaponRequest.Begin(new FActionSpec
            {
                State = EPlayerActionState.RangedRelease,
                Windup = 0f,
                Active = 0f,
                Recovery = Config.Recovery,
                Anim = EPlayerAnimAction.Attack1,
                Skill = EPlayerSkill.Ranged,
                bMarkCondition = false,
                ComboIndex = 0,
                ChargePercent = ChargePercent,
                bUsesWeaponTrace = false,
            });
        }

        public void OnActionFinished(float Time, in FActionSpec Finished)
        {
        }

        public bool bCanParryWhileCharging => Config.bCanParryWhileCharging;
        public bool bCanDodgeWhileCharging => Config.bCanDodgeWhileCharging;
        public bool bCanParryCancelInRecovery => Config.bCanParryCancelInRecovery;
        public bool bCanParryCancelDuringAttack => Config.bCanParryCancelDuringAttack;
        public EFeedbackCue ChargeCue => Config.ChargeCue;
        public FWeaponFeedbackCues FeedbackCues => Config.FeedbackCues;

        public bool TryGetAimSway(float Time, out float AmplitudeDegrees, out float Frequency)
        {
            AmplitudeDegrees = 0f;
            Frequency = Config.AimSwayFrequency;
            if (!bCharging || Config.AimSwayAmplitudeDegrees <= 0f)
            {
                return false;
            }

            float SinceSwayStart = Time - ChargeStartTime - Config.FullChargeTime - Config.AimSwayDelayAfterFull;
            if (SinceSwayStart <= 0f)
            {
                return false;
            }

            float Ramp = Config.AimSwayRampTime > 0f ? Mathf.Clamp01(SinceSwayStart / Config.AimSwayRampTime) : 1f;
            AmplitudeDegrees = Config.AimSwayAmplitudeDegrees * Ramp;
            return true;
        }

        private void ComputeLaunch(float Time, in FCombatInput Input, out Vector3 Origin, out Vector3 Velocity, out byte ChargePercent)
        {
            float Ratio = Config.FullChargeTime > 0f ? Mathf.Clamp01((Time - ChargeStartTime) / Config.FullChargeTime) : 1f;
            Ratio = Mathf.Max(Ratio, Config.MinChargeRatio);
            ChargePercent = (byte)Mathf.RoundToInt(Ratio * 100f);

            Vector3 Aim = Host.ResolveAimDirection(Input.AimDirection);
            Transform Muzzle = Host.MuzzleOrigin;
            Origin = Muzzle != null ? Muzzle.position : Host.Root.position + Vector3.up * Config.LaunchHeight;
            if (Input.bHasAimPoint)
            {
                Vector3 ToPoint = Input.AimPoint - Origin;
                if (ToPoint.sqrMagnitude > 0.01f)
                {
                    Aim = ToPoint.normalized;
                }
            }

            Origin += Aim * Config.LaunchForwardOffset;
            Velocity = Aim * Mathf.Lerp(Config.MinSpeed, Config.MaxSpeed, Ratio);
        }
    }
}
