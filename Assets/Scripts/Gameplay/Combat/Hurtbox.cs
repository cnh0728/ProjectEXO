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

        public FTraceHit(uint InAttackInstanceId, ECombatTeam InAttackerTeam, Transform InAttackerRoot, Hurtbox InTarget, Vector3 InPoint, bool bInParryable)
        {
            AttackInstanceId = InAttackInstanceId;
            AttackerTeam = InAttackerTeam;
            AttackerRoot = InAttackerRoot;
            Target = InTarget;
            Point = InPoint;
            bParryable = bInParryable;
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
