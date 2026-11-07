using ProjectEXO.Combat.Data;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-10-30 추가] 근거리 무기 정의 (PF_Weapon_DualBlade 등, [2026-11-03 변경] 쌍검·양손검 공용). 전략은 <see cref="MeleeWeaponStrategy"/>.</summary>
    public sealed class MeleeWeaponDefinition : WeaponDefinition
    {
        // [2026-11-01 변경] Phase C: 수치는 ScriptableObject(DA_Weapon_*)에서 읽는다 (DEC-017)
        [SerializeField] private MeleeWeaponData Data;
        private static readonly FMeleeWeaponConfig FallbackConfig = new FMeleeWeaponConfig();
        private FMeleeWeaponConfig Config
        {
            get
            {
                if (Data == null)
                {
                    Debug.LogError($"[MeleeWeaponDefinition] {name}: MeleeWeaponData가 비어 있어 코드 기본값으로 동작합니다.", this);
                    return FallbackConfig;
                }

                return Data.Config;
            }
        }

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

        /// <summary>[2026-11-07 추가] DEC-051: 일반·강공격 충격은 무기 데이터, 반격·회피공격은 플레이어 수치가 맡는다 (배율과 같은 분담).</summary>
        public override bool TryResolveHitImpact(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out FHitImpact Impact)
        {
            switch (Skill)
            {
                case EPlayerSkill.LightAttack:
                    Impact = Config.GetLightImpact(ComboIndex);
                    return true;
                case EPlayerSkill.HeavyAttack:
                    Impact = bMarkCondition ? Config.HeavyChargedImpact : Config.HeavyImpact;
                    return true;
                default:
                    Impact = FHitImpact.None;
                    return false;
            }
        }
    }
}
