using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>무기 궤적이 어떤 피격 영역에 닿았는지 알리는 값 타입 이벤트.</summary>
    public readonly struct FTraceHit
    {
        public readonly uint AttackInstanceId;
        public readonly ECombatTeam AttackerTeam;
        public readonly Transform AttackerRoot;
        public readonly Hurtbox Target;
        public readonly Vector3 Point;
        /// <summary>적 공격일 때만 의미 있다. 플레이어 공격은 항상 false.</summary>
        public readonly bool bParryable;
        /// <summary>[2026-11-07 추가] DEC-051: 적 공격일 때 맞은 플레이어가 밀려나는 거리(m). 플레이어 공격은 0 (적 넉백은 호스트가 공격 데이터로 정한다).</summary>
        public readonly float Knockback;
        /// <summary>[2026-11-13 추가] 가드: 적 공격 정의의 피해값. 피해자 소유자가 가드 기력 소모·브레이크 경직을 계산한다 (HP는 호스트가 자기 데이터로 계산). 플레이어 공격은 0.</summary>
        public readonly float Damage;
        /// <summary>[2026-11-14 추가] DEC-064: 적 공격을 가드로 막을 수 있는지 (패링 가능 여부와 별개). 플레이어 공격은 false.</summary>
        public readonly bool bGuardable;
        /// <summary>[2026-11-14 추가] DEC-064: 가드로 막았을 때 깎이는 기력. 0이면 피해 × 계수.</summary>
        public readonly float StaminaDamage;

        public FTraceHit(uint InAttackInstanceId, ECombatTeam InAttackerTeam, Transform InAttackerRoot, Hurtbox InTarget, Vector3 InPoint, bool bInParryable, float InKnockback, float InDamage, bool bInGuardable, float InStaminaDamage)
        {
            AttackInstanceId = InAttackInstanceId;
            AttackerTeam = InAttackerTeam;
            AttackerRoot = InAttackerRoot;
            Target = InTarget;
            Point = InPoint;
            bParryable = bInParryable;
            Knockback = InKnockback;
            Damage = InDamage;
            bGuardable = bInGuardable;
            StaminaDamage = InStaminaDamage;
        }
    }

    /// <summary>
    /// 피격 영역. 트리거 콜라이더와 같은 오브젝트에 둔다. <see cref="WeaponTrace"/>가 겹침을 찾으면 <see cref="Struck"/>을 올린다.
    /// 피해자 쪽 판정(패링·회피·피격)은 이 이벤트를 받은 소유자가 자기 화면 기준으로 한다 (Networking/README §3).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private ECombatTeam Team = ECombatTeam.Player;
        [SerializeField] private Transform OwnerRoot;

        public ECombatTeam CombatTeam => Team;
        public Transform Owner => OwnerRoot != null ? OwnerRoot : transform.root;

        public event Action<FTraceHit> Struck;

        public void Configure(ECombatTeam InTeam, Transform InOwnerRoot)
        {
            Team = InTeam;
            OwnerRoot = InOwnerRoot;
        }

        internal void NotifyStruck(in FTraceHit Hit)
        {
            Struck?.Invoke(Hit);
        }
    }
}
