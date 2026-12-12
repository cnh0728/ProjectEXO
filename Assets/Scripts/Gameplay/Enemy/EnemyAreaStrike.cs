using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 무기 궤적 대신 모양(원·부채꼴·직사각형)으로 판정하는 적 공격. WeaponTrace와 같은 FTraceHit를 만들어 맞은 쪽이 스스로 판정한다.
    public sealed class EnemyAreaStrike
    {
        private const int BufferSize = 32;
        // 플레이어 몸 반지름만큼 모양을 넓혀, 몸 가장자리만 걸쳐도 맞게 한다
        private const float BodyMargin = 0.35f;

        private readonly Transform Owner;
        private readonly Collider[] Buffer = new Collider[BufferSize];
        private readonly List<Hurtbox> HitThisWindow = new List<Hurtbox>(4);

        private FEnemyAttackDefinition Attack;
        private uint InstanceId;
        private float Knockback;
        private bool bParryable;
        private Vector3 StartCenter;
        private Vector3 LastCenter;

        public bool bIsOpen { get; private set; }

        public EnemyAreaStrike(Transform InOwner)
        {
            Owner = InOwner;
        }

        public void Begin(FEnemyAttackDefinition InAttack, uint InInstanceId, float InKnockback, bool bInParryable)
        {
            bParryable = bInParryable;
            Attack = InAttack;
            InstanceId = InInstanceId;
            Knockback = InKnockback;
            HitThisWindow.Clear();
            StartCenter = LastCenter = Owner.position;
            bIsOpen = true;
        }

        public void End()
        {
            bIsOpen = false;
            Attack = null;
            HitThisWindow.Clear();
        }

        public void Tick()
        {
            if (!bIsOpen || Attack == null || Owner == null)
            {
                return;
            }

            Vector3 Center = Owner.position;
            float BackLength = Attack.bSweepsPath ? Mathf.Max(0f, Vector3.Dot(Center - LastCenter, Owner.forward)) : 0f;
            LastCenter = Center;
            float Bound = EnemyHitShapeRules.BoundingRadius(Attack.HitShape, Attack.ShapeRadius, Attack.ShapeLength, Attack.ShapeWidth, BodyMargin) + BackLength;
            int Count = Physics.OverlapSphereNonAlloc(Center, Bound, Buffer, ~0, QueryTriggerInteraction.Collide);
            for (int I = 0; I < Count; I++)
            {
                Collider Candidate = Buffer[I];
                if (Candidate == null || !Candidate.TryGetComponent(out Hurtbox Target))
                {
                    continue;
                }

                if (Target.bIsProjectileOnly || Target.CombatTeam == ECombatTeam.Enemy || Target.Owner == Owner || HitThisWindow.Contains(Target))
                {
                    continue;
                }

                Vector3 Local = Owner.InverseTransformDirection(Candidate.bounds.center - Center);
                if (!EnemyHitShapeRules.Contains(Attack.HitShape, Attack.ShapeRadius, Attack.ShapeAngle, Attack.ShapeLength, Attack.ShapeWidth, Local.x, Local.z, BodyMargin, BackLength))
                {
                    continue;
                }

                HitThisWindow.Add(Target);
                FTraceHit Result = new FTraceHit(InstanceId, ECombatTeam.Enemy, Owner, Target, Candidate.ClosestPoint(Center), bParryable, Knockback, Attack.Damage,
                    Attack.bGuardable, Attack.StaminaDamage, InAttackOrigin: Attack.bSweepsPath ? StartCenter : (Vector3?)null);
                Target.NotifyStruck(Result);
            }
        }
    }
}
