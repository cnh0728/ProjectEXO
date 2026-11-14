using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>투사체가 피격 영역에 닿았다. 발사한 소유자가 호스트에 보고한다.</summary>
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

    /// <summary>
    /// [2026-10-30 추가] 원거리 공격 투사체 (한조식: 홀드 시간에 따라 속도·비거리·배율). 중력 포물선, 스피어캐스트로 통과 방지.
    /// 발사자 쪽 인스턴스만 적중을 판정하고(Networking/README §3 공격자 판정), 다른 피어의 복제는 연출용이라 판정하지 않는다.
    /// 자기 자신(발사자 루트 아래 콜라이더)은 무시한다. 수명이 끝나거나 무언가에 박히면 사라진다.
    /// 적분은 자체 Update의 deltaTime으로 한다 (시각 매개변수 규칙의 예외: 발사 후 소유자가 매 프레임 Tick할 대상이 아니다).
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[16];

        /// <summary>[2026-11-04 추가] 벽·바닥(피격 영역이 아닌 곳)에 맞으면 이 시간 동안 꽂혀 있다가 사라진다 (한조식 연출, DEC-033). 0이면 즉시 사라짐. 투사체 프리팹 데이터.</summary>
        [SerializeField] private float StickSeconds = 3f;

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
        // [2026-11-13 추가] 적 원거리 공격: 피격 영역에 근접 궤적과 같은 FTraceHit을 알려 맞은 쪽이 회피·패링·가드를 판정하게 한다
        private bool bStrikesHurtbox;
        private bool bStrikeParryable;
        private float StrikeKnockback;
        private float StrikeDamage;
        private bool bStrikeGuardable; // [2026-11-14 추가] DEC-064
        private float StrikeStaminaDamage;

        public event Action<Projectile, FProjectileHit> Hit;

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
        }

        /// <summary>
        /// [2026-11-13 추가] 적 투사체: 맞힌 피격 영역에 <see cref="Hurtbox.NotifyStruck"/>을 보낸다 (<see cref="WeaponTrace"/>와 같은 판정 경로).
        /// <see cref="Launch"/> 뒤에 부른다. 플레이어 화살은 부르지 않는다 (발사자가 적중을 보고하는 경로).
        /// </summary>
        public void ConfigureStrike(bool bParryable, float Knockback, float Damage, bool bGuardable, float StaminaDamage)
        {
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
            Velocity += Vector3.down * (Gravity * DeltaTime);
            Vector3 Next = Previous + Velocity * DeltaTime;
            Vector3 Step = Next - Previous;
            float Distance = Step.magnitude;

            if (Distance > 0.0001f)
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
                        continue; // 아군 피격 영역 통과
                    }

                    if (!bIsHurtbox && Candidate.isTrigger)
                    {
                        continue; // 피격 영역이 아닌 트리거는 무시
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
                        // [2026-11-04 추가] 지형에 꽂힌 채 잠시 남긴다 (판정은 이미 끝, 연출만)
                        bDone = true;
                        Hit = null;
                        transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);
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

        private void Finish()
        {
            bDone = true;
            Hit = null;
            Destroy(gameObject);
        }
    }
}
