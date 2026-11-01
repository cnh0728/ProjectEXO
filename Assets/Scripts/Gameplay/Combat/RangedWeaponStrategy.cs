using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-10-30 추가] 원거리 공격 전략 (DEC-010·012·014). 누르는 순간 당기기 시작, 놓으면 홀드 비율에 따라 속도·배율이 커진 투사체를 쏜다.
    /// 락온 불가(직접 조준), 당기는 동안 이동 가능. 이전 <see cref="PlayerCombatController"/>의 TickRangedCharge를 옮겼다.
    /// [2026-10-31 변경] 회피공격은 원거리 장비 중에도 가능 (Combat_Player.md §3 확인됨 항목 — 이전 구현이 근거리 전용으로 막고 있던 것을 설계서에 맞춤).
    /// </summary>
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
        public bool bFacesAimWhileCharging => true;
        public bool bHasPendingInput => false;
        public float ChargeRatio => bCharging && Config.FullChargeTime > 0f
            ? Mathf.Clamp01((LastTickTime - ChargeStartTime) / Config.FullChargeTime)
            : 0f;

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

            float Ratio = Config.FullChargeTime > 0f ? Mathf.Clamp01((Time - ChargeStartTime) / Config.FullChargeTime) : 1f;
            Ratio = Mathf.Max(Ratio, Config.MinChargeRatio);
            byte ChargePercent = (byte)Mathf.RoundToInt(Ratio * 100f);

            Vector3 Aim = Host.ResolveAimDirection(Input.AimDirection);
            Transform Muzzle = Host.MuzzleOrigin;
            Vector3 Origin = Muzzle != null ? Muzzle.position : Host.Root.position + Vector3.up * Config.LaunchHeight;
            Origin += Aim * Config.LaunchForwardOffset;
            Vector3 Velocity = Aim * Mathf.Lerp(Config.MinSpeed, Config.MaxSpeed, Ratio);
            uint InstanceId = Host.AllocateAttackInstanceId();

            Host.LaunchProjectile(ProjectilePrefab, Origin, Velocity, Config.ProjectileGravity, Config.ProjectileRadius, Config.ProjectileLifetime, InstanceId, ChargePercent);
            bCharging = false;

            // 발사 후딜: 궤적 판정 없는 동작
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
    }
}
