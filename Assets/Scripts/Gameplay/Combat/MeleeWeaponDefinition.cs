using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-10-30 추가] 근거리 무기 정의 (PF_Weapon_Sword). 전략은 <see cref="MeleeWeaponStrategy"/>.</summary>
    public sealed class MeleeWeaponDefinition : WeaponDefinition
    {
        [SerializeField] private FMeleeWeaponConfig Config = new FMeleeWeaponConfig();

        public FMeleeWeaponConfig MeleeConfig => Config;
        public override EWeaponType Type => EWeaponType.Melee;

        public override IWeaponStrategy CreateStrategy()
        {
            return new MeleeWeaponStrategy(Config);
        }

        public override bool TryResolveMotionMultiplier(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out float Multiplier)
        {
            switch (Skill)
            {
                case EPlayerSkill.LightAttack:
                    Multiplier = Config.GetLightMultiplier(ComboIndex);
                    return true;
                case EPlayerSkill.HeavyAttack:
                    Multiplier = bMarkCondition ? Config.HeavyChargedMultiplier : Config.HeavyMultiplier;
                    return true;
                default:
                    Multiplier = 1f;
                    return false;
            }
        }
    }
}
