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
        public float FullChargeTime => Config.FullChargeTime; // [2026-11-06 추가] DEC-045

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

            // [2026-11-04 변경] 발사 계산을 ComputeLaunch로 묶었다 (DEC-033)
            ComputeLaunch(Time, in Input, out Vector3 Origin, out Vector3 Velocity, out byte ChargePercent);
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

        // ---- [2026-11-04 추가] DEC-033 ----

        public bool bCanParryWhileCharging => Config.bCanParryWhileCharging;
        public bool bCanDodgeWhileCharging => Config.bCanDodgeWhileCharging;
        // [2026-11-06 추가] DEC-041: 공격 중 패링 캔슬 (무기 데이터)
        public bool bCanParryCancelInRecovery => Config.bCanParryCancelInRecovery;
        public bool bCanParryCancelDuringAttack => Config.bCanParryCancelDuringAttack;
        public EFeedbackCue ChargeCue => Config.ChargeCue;

        /// <summary>완충 뒤 AimSwayDelayAfterFull초가 지나면 AimSwayRampTime 동안 세기가 0→최대로 오른다 (장력으로 팔이 떨림).</summary>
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

        /// <summary>
        /// 지금 시각에 놓았을 때의 발사 위치·속도.
        /// [2026-11-04 추가] 조준선 지점이 있으면 활에서 그 지점을 향해 쏜다 (어깨 너머 카메라와 활 위치 차이 보정, DEC-032).
        /// </summary>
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
