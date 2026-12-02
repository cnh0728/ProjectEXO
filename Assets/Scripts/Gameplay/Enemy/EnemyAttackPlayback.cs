using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public enum EEnemyAttackPhase : byte
    {
        None = 0,
        Windup = 1,
        Active = 2,
        Recovery = 3
    }

    public sealed class EnemyAttackPlayback : MonoBehaviour
    {
        [SerializeField] private WeaponTrace Weapon;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [Tooltip("본 체인 판정(HitShape = Chain)이 쓰는 체인. 공격 데이터 ChainParts의 Chain = 이 배열 번호.")]
        [SerializeField] private EnemyStrikeChain[] StrikeChains = new EnemyStrikeChain[0];

        private FEnemyAttackDefinition Current;
        private uint CurrentInstanceId;
        private float CurrentTargetDistance;
        private Transform CurrentTarget;
        private float StartTime;
        private int OpenHit = -1;
        private EnemyAreaStrike Area;
        private EnemyChainStrike ChainStrike;

        public EEnemyAttackPhase Phase { get; private set; }
        public bool bIsPlaying => Phase != EEnemyAttackPhase.None;
        public FEnemyAttackDefinition CurrentAttack => Current;
        public uint ActiveInstanceId => CurrentInstanceId;
        public float GetElapsed(float Time) => bIsPlaying ? Time - StartTime : 0f;

        public event Action<EEnemyAttackPhase> PhaseChanged;

        public void Configure(WeaponTrace InWeapon, EnemyAnimatorDriver InDriver)
        {
            Weapon = InWeapon;
            AnimatorDriver = InDriver;
        }

        public void Play(FEnemyAttackDefinition Attack, uint InstanceId, float Time, float TargetDistance = 0f, Transform Target = null)
        {
            if (Attack == null)
            {
                return;
            }

            Cancel();
            Current = Attack;
            CurrentInstanceId = InstanceId;
            CurrentTargetDistance = TargetDistance;
            CurrentTarget = Target;
            StartTime = Time;
            OpenHit = -1;
            SetPhase(EEnemyAttackPhase.Windup);
            AnimatorDriver?.PlayAttack(Attack);
        }

        public void Cancel()
        {
            if (!bIsPlaying)
            {
                return;
            }

            CloseWindow();
            Current = null;
            SetPhase(EEnemyAttackPhase.None);
        }

        private void CloseWindow()
        {
            Weapon?.EndWindow();
            Area?.End();
            ChainStrike?.End();
            OpenHit = -1;
        }

        public void Tick(float Time)
        {
            if (!bIsPlaying || Current == null)
            {
                return;
            }

            float Elapsed = Time - StartTime;
            float StrikeTime = Elapsed - Current.StrikeStart;
            if (StrikeTime < 0f)
            {
                return;
            }

            if (StrikeTime < Current.StrikeDuration)
            {
                if (Current.bIsMove)
                {
                    return;
                }

                int Hit = Current.GetHitAt(Elapsed);
                bool bInWindow = Elapsed - Current.GetHitStart(Hit) < Current.Active;
                if (bInWindow && OpenHit != Hit)
                {
                    OpenHit = Hit;
                    uint HitInstanceId = CurrentInstanceId + (uint)Hit;
                    float Knockback = Hit == Current.Hits - 1 ? Current.Knockback : 0f;
                    bool bHitParryable = Current.IsHitParryable(Hit);
                    if (!Current.bDealsDamage)
                    {
                        // 물러나기처럼 판정 없는 행동은 타임라인(Active 구간)만 쓴다
                    }
                    else if (Current.bIsRanged)
                    {
                        LaunchProjectile(HitInstanceId, Knockback, bHitParryable);
                    }
                    else if (Current.bUsesChain)
                    {
                        ChainStrike ??= new EnemyChainStrike(transform, StrikeChains);
                        ChainStrike.Begin(Current, CurrentInstanceId, Hit, bHitParryable, Knockback);
                    }
                    else if (Current.bUsesAreaShape)
                    {
                        Area ??= new EnemyAreaStrike(transform);
                        Area.Begin(Current, HitInstanceId, Knockback, bHitParryable);
                    }
                    else
                    {
                        Weapon?.BeginWindow(HitInstanceId, bHitParryable, Knockback, Current.Damage, Current.bGuardable, Current.StaminaDamage, Current.TraceLength, Current.GuardBreakStun, Current.HitStunOverride);
                    }

                    SetPhase(EEnemyAttackPhase.Active);
                }
                else if (!bInWindow && OpenHit >= 0)
                {
                    CloseWindow();
                }

                if (OpenHit >= 0 && Current.bDealsDamage)
                {
                    if (Current.bUsesChain) ChainStrike?.Tick(Time);
                    else if (Current.bUsesAreaShape) Area?.Tick();
                    else Weapon?.Tick();
                }

                return;
            }

            if (Phase == EEnemyAttackPhase.Active || Phase == EEnemyAttackPhase.Windup)
            {
                CloseWindow();
                SetPhase(EEnemyAttackPhase.Recovery);
            }

            if (Elapsed >= Current.TotalDuration)
            {
                Current = null;
                SetPhase(EEnemyAttackPhase.None);
            }
        }

        private void LaunchProjectile(uint HitInstanceId, float Knockback, bool bHitParryable)
        {
            if (!Current.ProjectilePrefab.TryGetComponent(out Projectile Prefab))
            {
                Debug.LogError($"[EnemyAttackPlayback] '{Current.Name}' 투사체 프리팹에 Projectile 컴포넌트가 없습니다.", this);
                return;
            }

            Projectile Spawned = Instantiate(Prefab);
            Spawned.Launch(transform.TransformPoint(Current.ProjectileSpawnOffset), transform.forward * Current.ProjectileSpeed,
                Current.ProjectileGravity, Current.ProjectileRadius, Current.ProjectileLifetime, ECombatTeam.Enemy, transform, HitInstanceId, 0, true);
            Spawned.ConfigureStrike(bHitParryable, Knockback, Current.Damage, Current.bGuardable, Current.StaminaDamage, Current.bPierce);
            Spawned.SetTargetDistance(CurrentTargetDistance);
            Spawned.SetTarget(CurrentTarget);
        }

        private void SetPhase(EEnemyAttackPhase NewPhase)
        {
            if (Phase == NewPhase)
            {
                return;
            }

            Phase = NewPhase;
            PhaseChanged?.Invoke(NewPhase);
        }
    }
}
