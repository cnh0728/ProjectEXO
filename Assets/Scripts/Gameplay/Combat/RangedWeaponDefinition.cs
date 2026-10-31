using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-10-30 추가] 원거리 무기 정의 (PF_Weapon_Bow). 투사체 프리팹도 무기가 든다. 전략은 <see cref="RangedWeaponStrategy"/>.</summary>
    public sealed class RangedWeaponDefinition : WeaponDefinition
    {
        [SerializeField] private FRangedWeaponConfig Config = new FRangedWeaponConfig();
        [SerializeField] private Projectile ProjectilePrefab;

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
                // 원거리: 홀드 비율로 최소~최대 배율 보간 (한조식)
                Multiplier = Mathf.Lerp(Config.MinMultiplier, Config.MaxMultiplier, Mathf.Clamp01(ChargePercent / 100f));
                return true;
            }

            Multiplier = 1f;
            return false;
        }

        public override void SpawnCosmeticProjectile(Transform Owner, Vector3 Origin, Vector3 Velocity)
        {
            if (ProjectilePrefab == null)
            {
                return;
            }

            Projectile Spawned = Instantiate(ProjectilePrefab);
            Spawned.Launch(Origin, Velocity, Config.ProjectileGravity, Config.ProjectileRadius, Config.ProjectileLifetime,
                ECombatTeam.Player, Owner, 0, 0, false);
        }
    }
}
