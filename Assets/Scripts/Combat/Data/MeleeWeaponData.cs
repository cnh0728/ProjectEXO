using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-01 추가] Phase C: 근거리 무기 수치 ScriptableObject (DA_Weapon_*). 무기 프리팹의 MeleeWeaponDefinition이 참조한다 (DEC-014·017).</summary>
    [CreateAssetMenu(fileName = "DA_Weapon_Melee", menuName = "ProjectEXO/Combat/Melee Weapon Data")]
    public sealed class MeleeWeaponData : ScriptableObject
    {
        [SerializeField] private FMeleeWeaponConfig Values = new FMeleeWeaponConfig();

        public FMeleeWeaponConfig Config => Values;
    }
}
