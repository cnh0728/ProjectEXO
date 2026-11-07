using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-07 추가] 공격 한 동작이 맞은 상대에게 주는 "충격" 수치 (DEC-051, 개발자 지시: 모든 공격에 기획이 넉백·그로기 축적량을 기입).
    /// HP 피해·배율과는 별도 계산이며 공격력에 영향받지 않는다. 무기 수치(DA_Weapon_*)·플레이어 수치(DA_PlayerCombat)·적 공격 정의에 중첩해 인스펙터로 노출한다.
    /// </summary>
    [Serializable]
    public struct FHitImpact
    {
        [Tooltip("넉백 거리(m). 맞은 상대가 공격자 반대 방향으로 밀려나는 수평 거리. 0 = 넉백 없음. 밀려나는 시간은 맞는 쪽 데이터(KnockbackDuration)가 정한다.")]
        public float Knockback;
        [Tooltip("그로기 축적량. 태세(그로기) 게이지를 쓰는 적에게만 쌓이고, 최대치만큼 쌓이면 그로기 상태가 된다. 0 = 쌓지 않음.")]
        public float GroggyDamage;

        public FHitImpact(float InKnockback, float InGroggyDamage)
        {
            Knockback = InKnockback;
            GroggyDamage = InGroggyDamage;
        }

        public static FHitImpact None => default;

        /// <summary>두 충격 수치를 비율로 보간한다 (원거리 홀드 비율 등).</summary>
        public static FHitImpact Lerp(in FHitImpact A, in FHitImpact B, float T)
        {
            float Clamped = Mathf.Clamp01(T);
            return new FHitImpact(Mathf.Lerp(A.Knockback, B.Knockback, Clamped), Mathf.Lerp(A.GroggyDamage, B.GroggyDamage, Clamped));
        }
    }
}
