using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class ButterflyProjectile : Projectile
    {
        [SerializeField] private ProjectileFlightData Flight;

        private Vector3 Spine;
        private Vector3 Heading;
        private Vector3 Side;
        private float Speed;
        private float Range;
        private float Lifetime;
        private float Elapsed;
        private float Along;
        private float SideSign;
        private float TargetDistance;
        private float HomingConverge;
        private bool bHomingLocked;
        private Transform Target;

        protected override void OnLaunched(Vector3 InOrigin, Vector3 InVelocity, float InLifetime, uint InInstanceId)
        {
            Lifetime = InLifetime;
            Spine = InOrigin;
            Speed = InVelocity.magnitude;
            Heading = Speed > 0.0001f ? InVelocity / Speed : transform.forward;
            Side = Vector3.Cross(Vector3.up, Heading).normalized;
            Range = Speed * Lifetime;
            Elapsed = 0f;
            Along = 0f;
            TargetDistance = 0f;
            HomingConverge = 0f;
            bHomingLocked = false;
            Target = null;
            // 발 번호(인스턴스 ID)로 휘는 쪽을 정해 연속 발사가 좌우로 번갈아 나가고 모든 피어에서 같다
            SideSign = (InInstanceId & 1u) == 0u ? 1f : -1f;
            if (Flight == null)
            {
                Debug.LogError($"[ButterflyProjectile] '{name}'에 ProjectileFlightData가 없어 직선으로 날아갑니다.", this);
            }
        }

        public override void SetTargetDistance(float Distance)
        {
            TargetDistance = Distance;
        }

        public override void SetTarget(Transform InTarget)
        {
            Target = InTarget;
        }

        protected override Vector3 ComputeNext(Vector3 Previous, float DeltaTime)
        {
            if (Flight == null)
            {
                return base.ComputeNext(Previous, DeltaTime);
            }

            FProjectileArcConfig Cfg = Flight.Settings;
            Elapsed += DeltaTime;
            float NextAlong = Lifetime > 0f ? ProjectileArcPath.EasedDistance(Range, Elapsed / Lifetime, Cfg.StartSpeedRatio, Cfg.AccelerationPower) : Speed * Elapsed;
            float Step = NextAlong - Along;
            Along = NextAlong;

            float Converge = ProjectileArcPath.ResolveConvergeDistance(TargetDistance, Cfg.DefaultConvergeDistance,
                Cfg.MinConvergeDistance, Mathf.Max(Cfg.MinConvergeDistance, Range * Cfg.MaxConvergeRatio));
            if (Target != null && Cfg.HomingTurnRate > 0f)
            {
                if (!bHomingLocked)
                {
                    Vector3 Aim = Target.position + Vector3.up * Cfg.HomingAimHeight;
                    float Remaining = Vector3.Distance(Spine, Aim);
                    bHomingLocked = Remaining <= Cfg.HomingStopDistance;
                    if (!bHomingLocked)
                    {
                        Heading = ProjectileHoming.Steer(Heading, Spine, Aim, Cfg.HomingTurnRate, DeltaTime);
                    }

                    // 남은 거리로 수렴점을 다시 잡아 초승달이 움직이는 타겟 위치에서 닫힌다
                    HomingConverge = Mathf.Max(Cfg.MinConvergeDistance, Along + Remaining);
                }

                Converge = HomingConverge;
                Vector3 FlatSide = Vector3.Cross(Vector3.up, Heading);
                if (FlatSide.sqrMagnitude > 0.0001f)
                {
                    Side = FlatSide.normalized;
                }
            }

            Spine += Heading * Step;
            FArcOffset Offset = ProjectileArcPath.Evaluate(Along, Elapsed, Converge, SideSign, Cfg.ArcWidth, Cfg.FlutterAmplitude, Cfg.FlutterFrequency);
            return Spine + Side * Offset.Lateral + Vector3.up * Offset.Vertical;
        }
    }
}
