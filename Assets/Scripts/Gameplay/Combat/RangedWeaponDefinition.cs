using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class RangedWeaponDefinition : WeaponDefinition
    {
        [SerializeField] private RangedWeaponData Data;
        [SerializeField] private Projectile ProjectilePrefab;
        private static readonly FRangedWeaponConfig FallbackConfig = new FRangedWeaponConfig();
        private FRangedWeaponConfig Config
        {
            get
            {
                if (Data == null)
                {
                    Debug.LogError($"[RangedWeaponDefinition] {name}: RangedWeaponData가 비어 있어 코드 기본값으로 동작합니다.", this);
                    return FallbackConfig;
                }

                return Data.Config;
            }
        }

        public FRangedWeaponConfig RangedConfig => Config;
        public override EWeaponType Type => EWeaponType.Ranged;

        public override IWeaponStrategy CreateStrategy()
        {
            return new RangedWeaponStrategy(Config, ProjectilePrefab);
        }

        public override bool TryResolveMotionMultiplier(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out float Multiplier)
        {
            if (Skill == EPlayerSkill.Ranged)
            {
                Multiplier = Mathf.Lerp(Config.MinMultiplier, Config.MaxMultiplier, Mathf.Clamp01(ChargePercent / 100f));
                return true;
            }

            if (Skill == EPlayerSkill.Counter)
            {
                Multiplier = Config.CounterMultiplier;
                return true;
            }

            Multiplier = 1f;
            return false;
        }

        public override bool TryResolveHitImpact(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out FHitImpact Impact)
        {
            if (Skill == EPlayerSkill.Ranged)
            {
                Impact = Config.GetImpact(Mathf.Clamp01(ChargePercent / 100f));
                return true;
            }

            Impact = FHitImpact.None;
            return false;
        }

        public override Projectile SpawnCosmeticProjectile(Transform Owner, Vector3 Origin, Vector3 Velocity)
        {
            if (ProjectilePrefab == null)
            {
                return null;
            }

            Projectile Spawned = Instantiate(ProjectilePrefab);
            Spawned.Launch(Origin, Velocity, Config.ProjectileGravity, Config.ProjectileRadius, Config.ProjectileLifetime,
                ECombatTeam.Player, Owner, 0, 0, false);
            return Spawned;
        }
    }
}
