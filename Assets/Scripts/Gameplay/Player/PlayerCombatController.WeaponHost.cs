using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class PlayerCombatController
    {
        private void OnWeaponHit(FTraceHit Hit)
        {
            if (!bIsAttacking)
            {
                return;
            }

            bool bEmpowered = EmpoweredInstanceId != 0 && Hit.AttackInstanceId == EmpoweredInstanceId;

            bool bMarkCondition = CurrentAction.bMarkCondition;
            bool bComboFinisher = CurrentAction.Skill == EPlayerSkill.LightAttack && bMarkCondition;
            if (CurrentAction.Skill == EPlayerSkill.LightAttack && Hit.Target != null)
            {
                bool bLandedEveryHit = LightComboHits.RegisterHit(Hit.Target.GetInstanceID(), CurrentAction.ComboIndex);
                bMarkCondition = bMarkCondition && bLandedEveryHit;
            }

            AttackHit?.Invoke(new FAttackHitEvent(Hit.AttackInstanceId, CurrentAction.Skill, CurrentAction.ComboIndex, bMarkCondition, CurrentAction.ChargePercent, Hit.Target, Hit.Point, bEmpowered, bComboFinisher));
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

        public event Action StaminaShort;

        private bool TrySpendStamina(float Cost, float Time)
        {
            if (Stamina < Cost)
            {
                StaminaShort?.Invoke();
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
