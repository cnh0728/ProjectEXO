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
        // 긴 프레임·앞당기기를 직선 한 번으로 Sweep하면 휘는 경로가 플레이어 쪽으로 모이는 부분을 건너뛰어 빗나간다
        private const float FlyStepSeconds = 1f / 60f;

        [Tooltip("벽·몸에 꽂힌 뒤 남아 있는 시간(초). 0 = 벽에 닿으면 바로 사라진다.")]
        [SerializeField] private float StickSeconds = 5f;
        [SerializeField] private FBodyStickConfig BodyStickConfig;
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
        private Func<Hurtbox, bool> StrikeFilter;

        public event Action<Projectile, FProjectileHit> Hit;
        public event Action<Vector3> Stuck;
        public event Action<Projectile> Ended;
        public bool bIsDone => bDone;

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
            StrikeFilter = null;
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

        // 칠 수 있는 Hurtbox만 true. 거른 Hurtbox와 그 몸의 이동 충돌체는 없는 것처럼 지나간다.
        public void SetStrikeFilter(Func<Hurtbox, bool> Filter)
        {
            StrikeFilter = Filter;
        }

        // 늦게 만든 투사체를 늦은 만큼 날린다. 출발점부터 지나온 길의 벽·몸 닿음도 판정한다
        public void Advance(float Seconds)
        {
            Seconds = Mathf.Clamp(Seconds, 0f, DieTime - Time.time);
            DieTime -= Seconds;
            Fly(Seconds);
            if (!bDone && Time.time >= DieTime)
            {
                Finish();
            }
        }

        public void ForceEnd()
        {
            if (!bDone)
            {
                Finish();
            }
        }

        // 맞은 사람 화면이 아닌 곳에서는 몸을 지나쳐 날고 있으므로, 맞았다는 소식을 받은 뒤 지금 날아가는 선 기준으로 꽂는다
        public void StickTo(Transform Body)
        {
            if (!bDone && !TryStickToBody(Body, transform.position, transform.forward))
            {
                Finish();
            }
        }

        private bool TryStickToBody(Transform Body, Vector3 Origin, Vector3 Direction)
        {
            if (!BodyStickConfig.bEnabled || StickSeconds <= 0f || !BodyStick.TryResolve(Body, Origin, Direction, BodyStickConfig, out Transform Bone, out Vector3 Tip))
            {
                return false;
            }

            Settle(Tip, Direction);
            transform.SetParent(Bone, true);
            return true;
        }

        private void Settle(Vector3 Tip, Vector3 Direction)
        {
            bDone = true;
            Hit = null;
            Stuck = null;
            transform.SetPositionAndRotation(Tip, Quaternion.LookRotation(Direction, Vector3.up));
            StopTrails();
            ReleaseLingering();
            RaiseEnded();
            Destroy(gameObject, StickSeconds);
        }

        private void Update()
        {
            if (bDone)
            {
                return;
            }

            Fly(Time.deltaTime);
            if (!bDone && Time.time >= DieTime)
            {
                Finish();
            }
        }

        private void Fly(float Seconds)
        {
            if (Seconds <= 0f)
            {
                return;
            }

            // 0.25 여유: 60fps 근처의 프레임이 1조각 + 아주 작은 조각으로 쪼개지지 않게
            int Steps = Mathf.Max(1, Mathf.CeilToInt(Seconds / FlyStepSeconds - 0.25f));
            float Delta = Seconds / Steps;
            for (int I = 0; I < Steps && !bDone; I++)
            {
                MoveBy(Delta);
            }
        }

        // 멈췄으면 true
        private bool MoveBy(float DeltaTime)
        {
            Vector3 Previous = transform.position;
            Vector3 Next = ComputeNext(Previous, DeltaTime);
            if (Step(Previous, Next))
            {
                return true;
            }

            transform.position = Next;
            return false;
        }

        private bool CanStrike(Hurtbox Target)
        {
            return Target.CombatTeam != Team && (StrikeFilter == null || StrikeFilter(Target));
        }

        // 멈췄으면 true
        private bool Step(Vector3 Previous, Vector3 Next)
        {
            Vector3 Delta = Next - Previous;
            float Distance = Delta.magnitude;
            if (Distance <= 0.0001f)
            {
                return false;
            }

            if (bPierce)
            {
                return PierceStep(Previous, Delta / Distance, Distance);
            }

            Vector3 Direction = Delta / Distance;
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
                if (bIsHurtbox && !CanStrike(Target))
                {
                    continue;
                }

                // 네트워크 적 투사체: 캐릭터 이동 충돌체는 벽이 아니다 (거른 원격 플레이어 몸을 지나가야 한다)
                if (!bIsHurtbox && (Candidate.isTrigger || (StrikeFilter != null && Candidate is CharacterController)))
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
                Hurtbox Struck = bBestIsHurtbox ? HitBuffer[BestIndex].collider.GetComponent<Hurtbox>() : null;
                if (Struck != null && bJudgeHits)
                {
                    FProjectileHit Result = new FProjectileHit(InstanceId, ChargePercent, Struck, Point);
                    Hit?.Invoke(this, Result);
                    if (bStrikesHurtbox)
                    {
                        FTraceHit Strike = new FTraceHit(InstanceId, Team, OwnerRoot, Struck, Point, bStrikeParryable, StrikeKnockback, StrikeDamage, bStrikeGuardable, StrikeStaminaDamage);
                        Struck.NotifyStruck(Strike);
                    }
                }

                // 동료는 Hurtbox가 걸러져 이동 캡슐에 닿는다. 벽처럼 캡슐 표면에 멈추면 화살이 허공에 뜬다
                if (HitBuffer[BestIndex].collider is CharacterController && TryStickToBody(HitBuffer[BestIndex].collider.transform, Previous, Direction))
                {
                    return true;
                }

                if (!bBestIsHurtbox && StickSeconds > 0f)
                {
                    Stuck?.Invoke(Point);
                    Settle(transform.position + Direction * (Radius + BodyStickConfig.HeadDepth), Direction);
                    return true;
                }

                // 패링·회피·가드로 막은 화살은 꽂히지 않는다
                bool bBlocked = bStrikesHurtbox && Struck != null && Struck.Owner.TryGetComponent(out PlayerCombatController Victim) && !Victim.WasHitBy(InstanceId);
                if (Struck != null && !bBlocked && TryStickToBody(Struck.Owner, Previous, Direction))
                {
                    return true;
                }

                Finish();
                return true;
            }

            transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);
            return false;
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
                    || !CanStrike(Target) || Target.bIsProjectileOnly || PiercedThisFlight.Contains(Target))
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
            RaiseEnded();
            Destroy(gameObject);
        }

        private void RaiseEnded()
        {
            Action<Projectile> Handler = Ended;
            Ended = null;
            Handler?.Invoke(this);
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
