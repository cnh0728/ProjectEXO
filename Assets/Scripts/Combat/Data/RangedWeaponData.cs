using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-01 추가] Phase C: 원거리 무기 수치 ScriptableObject (DA_Weapon_*). 무기 프리팹의 RangedWeaponDefinition이 참조한다 (DEC-014·017).</summary>
    [CreateAssetMenu(fileName = "DA_Weapon_Ranged", menuName = "ProjectEXO/Combat/Ranged Weapon Data")]
    public sealed class RangedWeaponData : ScriptableObject
    {
        [SerializeField] private FRangedWeaponConfig Values = new FRangedWeaponConfig();

        public FRangedWeaponConfig Config => Values;
    }
}
