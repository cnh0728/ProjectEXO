using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class ButterflyProjectile : Projectile
    {
        [SerializeField] private ProjectileFlightData Flight;

        private Vector3 Origin;
        private Vector3 Forward;
        private Vector3 Side;
        private float Speed;
        private float Range;
        private float Lifetime;
        private float Elapsed;
        private float SideSign;
        private float TargetDistance;

        protected override void OnLaunched(Vector3 InOrigin, Vector3 InVelocity, float InLifetime, uint InInstanceId)
        {
            Lifetime = InLifetime;
            Origin = InOrigin;
            Speed = InVelocity.magnitude;
            Forward = Speed > 0.0001f ? InVelocity / Speed : transform.forward;
            Side = Vector3.Cross(Vector3.up, Forward).normalized;
            Range = Speed * Lifetime;
            Elapsed = 0f;
            TargetDistance = 0f;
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

        protected override Vector3 ComputeNext(Vector3 Previous, float DeltaTime)
        {
            if (Flight == null)
            {
                return base.ComputeNext(Previous, DeltaTime);
            }

            FProjectileArcConfig Cfg = Flight.Settings;
            Elapsed += DeltaTime;
            float Along = Lifetime > 0f ? ProjectileArcPath.EasedDistance(Range, Elapsed / Lifetime, Cfg.StartSpeedRatio, Cfg.AccelerationPower) : Speed * Elapsed;
            float Converge = ProjectileArcPath.ResolveConvergeDistance(TargetDistance, Cfg.DefaultConvergeDistance,
                Cfg.MinConvergeDistance, Mathf.Max(Cfg.MinConvergeDistance, Range * Cfg.MaxConvergeRatio));
            FArcOffset Offset = ProjectileArcPath.Evaluate(Along, Elapsed, Converge, SideSign, Cfg.ArcWidth, Cfg.FlutterAmplitude, Cfg.FlutterFrequency);
            return Origin + Forward * Along + Side * Offset.Lateral + Vector3.up * Offset.Vertical;
        }
    }
}
