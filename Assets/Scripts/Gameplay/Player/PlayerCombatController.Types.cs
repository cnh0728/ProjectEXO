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
        RangedRelease = 10,
        Bell = 11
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
        public bool bBell;
        public bool bCrouchToggle;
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
        public readonly bool bComboFinisher;

        public FAttackHitEvent(uint InAttackInstanceId, EPlayerSkill InSkill, byte InComboIndex, bool bInMarkCondition, byte InChargePercent, Hurtbox InTarget, Vector3 InPoint, bool bInEmpowered, bool bInComboFinisher = false)
        {
            bComboFinisher = bInComboFinisher;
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
}
