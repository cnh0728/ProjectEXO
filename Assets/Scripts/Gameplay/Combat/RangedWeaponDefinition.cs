using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-10-30 추가] 원거리 무기 정의 (PF_Weapon_Bow). 투사체 프리팹도 무기가 든다. 전략은 <see cref="RangedWeaponStrategy"/>.</summary>
    public sealed class RangedWeaponDefinition : WeaponDefinition
    {
        // [2026-11-01 변경] Phase C: 수치는 ScriptableObject(DA_Weapon_*)에서 읽는다 (DEC-017)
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
                // 원거리: 홀드 비율로 최소~최대 배율 보간 (한조식)
                Multiplier = Mathf.Lerp(Config.MinMultiplier, Config.MaxMultiplier, Mathf.Clamp01(ChargePercent / 100f));
                return true;
            }

            if (Skill == EPlayerSkill.Counter)
            {
                // [2026-11-04 추가] 활로 패링한 뒤 활 자체로 때리는 반격 — 검보다 약하게 (DEC-033)
                Multiplier = Config.CounterMultiplier;
                return true;
            }

            Multiplier = 1f;
            return false;
        }

        /// <summary>[2026-11-07 추가] DEC-051: 직접 타격 충격은 홀드 비율로 보간. 활 반격은 무기 배율을 쓰지만 충격은 플레이어 수치(CounterImpact)를 따른다.</summary>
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
