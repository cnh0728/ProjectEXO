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

        private FEnemyAttackDefinition Current;
        private uint CurrentInstanceId;
        private float StartTime;
        private int OpenHit = -1;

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

        public void Play(FEnemyAttackDefinition Attack, uint InstanceId, float Time)
        {
            if (Attack == null)
            {
                return;
            }

            Cancel();
            Current = Attack;
            CurrentInstanceId = InstanceId;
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

            Weapon?.EndWindow();
            OpenHit = -1;
            Current = null;
            SetPhase(EEnemyAttackPhase.None);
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
                    if (Current.bIsRanged)
                    {
                        LaunchProjectile(HitInstanceId, Knockback);
                    }
                    else
                    {
                        Weapon?.BeginWindow(HitInstanceId, Current.bParryable, Knockback, Current.Damage, Current.bGuardable, Current.StaminaDamage, Current.TraceLength, Current.GuardBreakStun, Current.HitStunOverride);
                    }

                    SetPhase(EEnemyAttackPhase.Active);
                }
                else if (!bInWindow && OpenHit >= 0)
                {
                    Weapon?.EndWindow();
                    OpenHit = -1;
                }

                if (OpenHit >= 0)
                {
                    Weapon?.Tick();
                }

                return;
            }

            if (Phase == EEnemyAttackPhase.Active || Phase == EEnemyAttackPhase.Windup)
            {
                Weapon?.EndWindow();
                OpenHit = -1;
                SetPhase(EEnemyAttackPhase.Recovery);
            }

            if (Elapsed >= Current.TotalDuration)
            {
                Current = null;
                SetPhase(EEnemyAttackPhase.None);
            }
        }

        private void LaunchProjectile(uint HitInstanceId, float Knockback)
        {
            if (!Current.ProjectilePrefab.TryGetComponent(out Projectile Prefab))
            {
                Debug.LogError($"[EnemyAttackPlayback] '{Current.Name}' 투사체 프리팹에 Projectile 컴포넌트가 없습니다.", this);
                return;
            }

            Projectile Spawned = Instantiate(Prefab);
            Spawned.Launch(transform.TransformPoint(Current.ProjectileSpawnOffset), transform.forward * Current.ProjectileSpeed,
                Current.ProjectileGravity, Current.ProjectileRadius, Current.ProjectileLifetime, ECombatTeam.Enemy, transform, HitInstanceId, 0, true);
            Spawned.ConfigureStrike(Current.bParryable, Knockback, Current.Damage, Current.bGuardable, Current.StaminaDamage);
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
