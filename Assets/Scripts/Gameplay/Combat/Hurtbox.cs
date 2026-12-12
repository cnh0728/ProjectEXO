using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public readonly struct FTraceHit
    {
        public readonly uint AttackInstanceId;
        public readonly ECombatTeam AttackerTeam;
        public readonly Transform AttackerRoot;
        public readonly Hurtbox Target;
        public readonly Vector3 Point;
        public readonly bool bParryable;
        public readonly float Knockback;
        public readonly float Damage;
        public readonly bool bGuardable;
        public readonly float StaminaDamage;
        public readonly float GuardBreakStun;
        public readonly float HitStunOverride;
        public readonly bool bGuardBlocksFirstContact;
        public readonly uint ContactGroup;
        // 빠르게 지나가는 공격은 판정할 때 공격자가 이미 등 뒤에 있을 수 있어, 패링 방향을 이 지점으로 잰다
        public readonly Vector3? AttackOrigin;

        public FTraceHit(uint InAttackInstanceId, ECombatTeam InAttackerTeam, Transform InAttackerRoot, Hurtbox InTarget, Vector3 InPoint, bool bInParryable, float InKnockback, float InDamage, bool bInGuardable, float InStaminaDamage, float InGuardBreakStun = 0f, float InHitStunOverride = 0f,
            bool bInGuardBlocksFirstContact = false, uint InContactGroup = 0, Vector3? InAttackOrigin = null)
        {
            AttackOrigin = InAttackOrigin;
            bGuardBlocksFirstContact = bInGuardBlocksFirstContact;
            ContactGroup = InContactGroup;
            GuardBreakStun = InGuardBreakStun;
            HitStunOverride = InHitStunOverride;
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

    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private ECombatTeam Team = ECombatTeam.Player;
        [SerializeField] private Transform OwnerRoot;
        [Tooltip("켜면 투사체만 이 영역에 맞는다 (근접 무기 궤적은 무시). 약점 부위처럼 몸 피격 영역과 겹치는 보조 영역용.")]
        [SerializeField] private bool bProjectileOnly;

        public ECombatTeam CombatTeam => Team;
        public Transform Owner => OwnerRoot != null ? OwnerRoot : transform.root;
        public bool bIsProjectileOnly => bProjectileOnly;

        public event Action<FTraceHit> Struck;

        public void Configure(ECombatTeam InTeam, Transform InOwnerRoot)
        {
            Team = InTeam;
            OwnerRoot = InOwnerRoot;
        }

        public void Configure(ECombatTeam InTeam, Transform InOwnerRoot, bool bInProjectileOnly)
        {
            Configure(InTeam, InOwnerRoot);
            bProjectileOnly = bInProjectileOnly;
        }

        internal void NotifyStruck(in FTraceHit Hit)
        {
            Struck?.Invoke(Hit);
        }
    }
}
