using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public readonly struct FProjectileHit
    {
        public readonly uint AttackInstanceId;
        public readonly byte ChargePercent;
        public readonly Hurtbox Target;
        public readonly Vector3 Point;

        public FProjectileHit(uint InAttackInstanceId, byte InChargePercent, Hurtbox InTarget, Vector3 InPoint)
        {
            AttackInstanceId = InAttackInstanceId;
            ChargePercent = InChargePercent;
            Target = InTarget;
            Point = InPoint;
        }
    }

    public class Projectile : MonoBehaviour
    {
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[16];

        [SerializeField] private float StickSeconds = 3f;
        [Tooltip("날아가는 동안 그리는 트레일. 적중으로 화살이 사라지면 떼어 내 남은 꼬리가 자연스럽게 사라지게 한다.")]
        [SerializeField] private TrailRenderer[] Trails = Array.Empty<TrailRenderer>();
        [Tooltip("투사체가 끝날 때 떼어 낼 자식(파티클·소리). 방출만 멈추고 남은 입자·소리가 끝까지 재생된 뒤 지워진다.")]
        [SerializeField] private Transform[] Lingering = Array.Empty<Transform>();

        private Vector3 Velocity;
        private float Gravity;
        private float Radius;
        private float DieTime;
        private ECombatTeam Team;
        private Transform OwnerRoot;
        private uint InstanceId;
        private byte ChargePercent;
        private bool bJudgeHits;
        private bool bDone;
        private bool bStrikesHurtbox;
        private bool bStrikeParryable;
        private float StrikeKnockback;
        private float StrikeDamage;
        private bool bStrikeGuardable;
        private float StrikeStaminaDamage;
        private bool bPierce;
        private readonly System.Collections.Generic.List<Hurtbox> PiercedThisFlight = new System.Collections.Generic.List<Hurtbox>(2);

        public event Action<Projectile, FProjectileHit> Hit;
        public event Action<Vector3> Stuck;

        public void Launch(Vector3 Origin, Vector3 InVelocity, float InGravity, float InRadius, float Lifetime,
            ECombatTeam InTeam, Transform InOwnerRoot, uint InInstanceId, byte InChargePercent, bool bInJudgeHits)
        {
            transform.position = Origin;
            Velocity = InVelocity;
            Gravity = InGravity;
            Radius = InRadius;
            DieTime = Time.time + Lifetime;
            Team = InTeam;
            OwnerRoot = InOwnerRoot;
            InstanceId = InInstanceId;
            ChargePercent = InChargePercent;
            bJudgeHits = bInJudgeHits;
            bDone = false;
            bStrikesHurtbox = false;
            if (Velocity.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(Velocity.normalized, Vector3.up);
            }

            for (int I = 0; I < Trails.Length; I++)
            {
                if (Trails[I] == null) continue;
                Trails[I].Clear();
                Trails[I].emitting = true;
            }

            OnLaunched(Origin, InVelocity, Lifetime, InInstanceId);
        }

        protected virtual void OnLaunched(Vector3 Origin, Vector3 InVelocity, float Lifetime, uint InInstanceId)
        {
        }

        // 발사 순간 타겟까지 수평 거리(m). 0이면 모름. 직선 투사체는 쓰지 않는다.
        public virtual void SetTargetDistance(float Distance)
        {
        }

        public virtual void SetTarget(Transform Target)
        {
        }
        protected virtual Vector3 ComputeNext(Vector3 Previous, float DeltaTime)
        {
            Velocity += Vector3.down * (Gravity * DeltaTime);
            return Previous + Velocity * DeltaTime;
        }

        public void ConfigureStrike(bool bParryable, float Knockback, float Damage, bool bGuardable, float StaminaDamage, bool bInPierce = false)
        {
            bPierce = bInPierce;
            PiercedThisFlight.Clear();
            bStrikesHurtbox = true;
            bStrikeParryable = bParryable;
            StrikeKnockback = Knockback;
            StrikeDamage = Damage;
            bStrikeGuardable = bGuardable;
            StrikeStaminaDamage = StaminaDamage;
        }

        private void Update()
        {
            if (bDone)
            {
                return;
            }

            float DeltaTime = Time.deltaTime;
            Vector3 Previous = transform.position;
            Vector3 Next = ComputeNext(Previous, DeltaTime);
            Vector3 Step = Next - Previous;
            float Distance = Step.magnitude;

            if (bPierce && Distance > 0.0001f)
            {
                if (PierceStep(Previous, Step / Distance, Distance))
                {
                    return;
                }
            }
            else if (Distance > 0.0001f)
            {
                Vector3 Direction = Step / Distance;
                int Count = Physics.SphereCastNonAlloc(Previous, Radius, Direction, HitBuffer, Distance, ~0, QueryTriggerInteraction.Collide);
                float BestDistance = float.MaxValue;
                int BestIndex = -1;
                bool bBestIsHurtbox = false;

                for (int I = 0; I < Count; I++)
                {
                    Collider Candidate = HitBuffer[I].collider;
                    if (Candidate == null || (OwnerRoot != null && Candidate.transform.IsChildOf(OwnerRoot)))
                    {
                        continue;
                    }

                    bool bIsHurtbox = Candidate.TryGetComponent(out Hurtbox Target);
                    if (bIsHurtbox && Target.CombatTeam == Team)
                    {
                        continue;
                    }

                    if (!bIsHurtbox && Candidate.isTrigger)
                    {
                        continue;
                    }

                    if (HitBuffer[I].distance < BestDistance)
                    {
                        BestDistance = HitBuffer[I].distance;
                        BestIndex = I;
                        bBestIsHurtbox = bIsHurtbox;
                    }
                }

                if (BestIndex >= 0)
                {
                    Vector3 Point = HitBuffer[BestIndex].point;
                    transform.position = Previous + Direction * Mathf.Max(0f, BestDistance);
                    if (bBestIsHurtbox && bJudgeHits && HitBuffer[BestIndex].collider.TryGetComponent(out Hurtbox Struck))
                    {
                        FProjectileHit Result = new FProjectileHit(InstanceId, ChargePercent, Struck, Point);
                        Hit?.Invoke(this, Result);
                        if (bStrikesHurtbox)
                        {
                            FTraceHit Strike = new FTraceHit(InstanceId, Team, OwnerRoot, Struck, Point, bStrikeParryable, StrikeKnockback, StrikeDamage, bStrikeGuardable, StrikeStaminaDamage);
                            Struck.NotifyStruck(Strike);
                        }
                    }

                    if (!bBestIsHurtbox && StickSeconds > 0f)
                    {
                        bDone = true;
                        Hit = null;
                        Stuck?.Invoke(Point);
                        Stuck = null;
                        transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);
                        StopTrails();
                        ReleaseLingering();
                        Destroy(gameObject, StickSeconds);
                        return;
                    }

                    Finish();
                    return;
                }

                transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);
            }

            transform.position = Next;
            if (Time.time >= DieTime)
            {
                Finish();
            }
        }

        // 관통: 이번 이동 구간에서 벽보다 앞에 있는 맞는 쪽을 모두 친다. 벽·기둥에 닿으면 멈춘다. 멈췄으면 true.
        private bool PierceStep(Vector3 Previous, Vector3 Direction, float Distance)
        {
            int Count = Physics.SphereCastNonAlloc(Previous, Radius, Direction, HitBuffer, Distance, ~0, QueryTriggerInteraction.Collide);
            float BlockDistance = float.MaxValue;
            int BlockIndex = -1;
            for (int I = 0; I < Count; I++)
            {
                Collider Candidate = HitBuffer[I].collider;
                // 캐릭터 이동 충돌체는 막는 벽이 아니다 — 맞는 판정은 Hurtbox가 한다
                if (Candidate == null || Candidate.isTrigger || Candidate is CharacterController || (OwnerRoot != null && Candidate.transform.IsChildOf(OwnerRoot))
                    || Candidate.TryGetComponent(out Hurtbox _))
                {
                    continue;
                }

                if (HitBuffer[I].distance < BlockDistance)
                {
                    BlockDistance = HitBuffer[I].distance;
                    BlockIndex = I;
                }
            }

            for (int I = 0; I < Count && bJudgeHits && bStrikesHurtbox; I++)
            {
                Collider Candidate = HitBuffer[I].collider;
                if (Candidate == null || HitBuffer[I].distance > BlockDistance || !Candidate.TryGetComponent(out Hurtbox Target)
                    || Target.CombatTeam == Team || Target.bIsProjectileOnly || PiercedThisFlight.Contains(Target))
                {
                    continue;
                }

                PiercedThisFlight.Add(Target);
                Vector3 Point = HitBuffer[I].distance > 0f ? HitBuffer[I].point : Candidate.ClosestPoint(Previous);
                Target.NotifyStruck(new FTraceHit(InstanceId, Team, OwnerRoot, Target, Point, bStrikeParryable, StrikeKnockback, StrikeDamage, bStrikeGuardable, StrikeStaminaDamage));
            }

            if (BlockIndex < 0)
            {
                transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);
                return false;
            }

            transform.position = Previous + Direction * Mathf.Max(0f, BlockDistance);
            Finish();
            return true;
        }

        private void Finish()
        {
            bDone = true;
            Hit = null;
            for (int I = 0; I < Trails.Length; I++)
            {
                TrailRenderer Trail = Trails[I];
                if (Trail == null) continue;
                Trail.emitting = false;
                Trail.transform.SetParent(null, true);
                Destroy(Trail.gameObject, Trail.time);
            }

            ReleaseLingering();
            Destroy(gameObject);
        }

        private void ReleaseLingering()
        {
            for (int I = 0; I < Lingering.Length; I++)
            {
                Transform Child = Lingering[I];
                if (Child == null) continue;
                Child.SetParent(null, true);
                float Seconds = 0f;
                foreach (ParticleSystem Particles in Child.GetComponentsInChildren<ParticleSystem>())
                {
                    Particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    Seconds = Mathf.Max(Seconds, Particles.main.startLifetime.constantMax);
                }

                foreach (AudioSource Source in Child.GetComponentsInChildren<AudioSource>())
                {
                    if (Source.clip != null) Seconds = Mathf.Max(Seconds, Source.clip.length - Source.time);
                }

                Destroy(Child.gameObject, Seconds);
            }

            Lingering = Array.Empty<Transform>();
        }

        private void StopTrails()
        {
            for (int I = 0; I < Trails.Length; I++)
            {
                if (Trails[I] != null) Trails[I].emitting = false;
            }
        }
    }
}
