using System;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-10-30 추가] 원거리 무기 수치 [임시]. <see cref="FPlayerCombatConfig"/>에서 떼어 내 <see cref="RangedWeaponDefinition"/>으로 옮겼다 (DEC-014).
    /// 한조식 홀드 (DEC-010): 홀드 비율에 따라 속도·비거리·배율을 보간한다. 값은 이전과 같다.
    /// </summary>
    [Serializable]
    public sealed class FRangedWeaponConfig
    {
        [Header("발사 [임시]")]
        public float StaminaCost = 10f;
        public float FullChargeTime = 1.0f;
        /// <summary>즉시 놓아도 이 비율만큼은 당긴 것으로 본다.</summary>
        public float MinChargeRatio = 0.2f;
        public float MinSpeed = 18f;
        public float MaxSpeed = 45f;
        /// <summary>직접 타격 배율의 최소(살짝 당김)~최대(완전 당김). 최대는 Combat_Player.md §9의 0.6.</summary>
        public float MinMultiplier = 0.25f;
        public float MaxMultiplier = 0.6f;
        public float EffectiveRange = 15f;
        public float Recovery = 0.25f;
        /// <summary>발사 마커(Muzzle)가 없을 때의 발사 높이.</summary>
        public float LaunchHeight = 1.4f;
        public float LaunchForwardOffset = 0.4f;

        [Header("투사체 [임시]")]
        public float ProjectileGravity = 9.81f;
        public float ProjectileRadius = 0.08f;
        public float ProjectileLifetime = 4f;
    }
}
