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
        public readonly bool bReleasesGuard;
        public readonly float HitStunOverride;

        public FTraceHit(uint InAttackInstanceId, ECombatTeam InAttackerTeam, Transform InAttackerRoot, Hurtbox InTarget, Vector3 InPoint, bool bInParryable, float InKnockback, float InDamage, bool bInGuardable, float InStaminaDamage, bool bInReleasesGuard = false, float InHitStunOverride = 0f)
        {
            bReleasesGuard = bInReleasesGuard;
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
