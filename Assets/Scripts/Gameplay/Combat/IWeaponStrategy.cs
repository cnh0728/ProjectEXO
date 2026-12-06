using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FActionSpec
    {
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
        public bool bCanChainCancel;
        public float ChainCancelDelay;

        public float TotalDuration => Windup + Active + Recovery;
    }

    public enum EWeaponRequestKind : byte
    {
        None = 0,
        BeginCharge = 1,
        BeginAction = 2,
        EndCharge = 3
    }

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
        public static FWeaponRequest EndCharge() => new FWeaponRequest(EWeaponRequestKind.EndCharge, default);
    }

    public interface IWeaponHost
    {
        FPlayerCombatConfig Config { get; }
        ItemStatSheet ItemStats { get; }
        float ComboGraceBonus { get; }
        Transform Root { get; }
        float Stamina { get; }
        Transform MuzzleOrigin { get; }
        bool TrySpendStamina(float Cost, float Time);
        void DrainStamina(float Time);
        uint AllocateAttackInstanceId();
        Vector3 ResolveAimDirection(Vector3 InputAim);
        void LaunchProjectile(Projectile Prefab, Vector3 Origin, Vector3 Velocity, float Gravity, float Radius, float Lifetime, uint InstanceId, byte ChargePercent);
    }

    public interface IWeaponStrategy
    {
        EWeaponType Type { get; }
        bool bAllowsLockOn { get; }
        bool bAllowsDodgeAttack { get; }
        bool bCanMoveWhileCharging { get; }
        float ChargeMoveSpeedScale { get; }
        bool bFacesAimWhileCharging { get; }
        bool bHasPendingInput { get; }
        float ChargeRatio { get; }
        float FullChargeTime { get; }
        bool bCanParryWhileCharging { get; }
        bool bCanDodgeWhileCharging { get; }
        bool bCanParryCancelInRecovery { get; }
        bool bCanParryCancelDuringAttack { get; }
        EFeedbackCue ChargeCue { get; }
        FWeaponFeedbackCues FeedbackCues { get; }
        bool TryGetAimSway(float Time, out float AmplitudeDegrees, out float Frequency);

        void OnEquip(IWeaponHost Host);
        void OnUnequip();
        void CancelPending();
        FWeaponRequest TickIdle(float Time, in FCombatInput Input);
        FWeaponRequest TickCharge(float Time, in FCombatInput Input);
        void OnActionFinished(float Time, in FActionSpec Finished);
    }
}
