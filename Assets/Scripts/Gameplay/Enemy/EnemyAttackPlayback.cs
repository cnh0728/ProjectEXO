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
        private float StartTime;
        private int OpenHit = -1;
        private int NextLaunchHit;
        private EnemyAreaStrike Area;
        private EnemyChainStrike ChainStrike;
        private EnemyPassThrough PassThrough;

        public EEnemyAttackPhase Phase { get; private set; }
        public bool bIsPlaying => Phase != EEnemyAttackPhase.None;
        public FEnemyAttackDefinition CurrentAttack => Current;
        public uint ActiveInstanceId => CurrentInstanceId;
        public float GetElapsed(float Time) => bIsPlaying ? Time - StartTime : 0f;

        public event Action<EEnemyAttackPhase> PhaseChanged;
        public event Action<FEnemyProjectileRequest> ProjectileRequested;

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
            NextLaunchHit = 0;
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
            PassThrough?.End();
            OpenHit = -1;
        }

        public void Tick(float Time)
        {
            if (!bIsPlaying || Current == null)
            {
                return;
            }

            float Elapsed = Time - StartTime;
            AnimatorDriver?.TickAttackSpeed(Elapsed);

            float StrikeTime = Elapsed - Current.StrikeStart;
            if (StrikeTime < 0f)
            {
                return;
            }

            if (Current.bIsRanged && Current.bDealsDamage)
            {
                RequestDueProjectiles(Elapsed);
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
                        // 발사는 RequestDueProjectiles가 맡는다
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
                        if (Current.bSweepsPath)
                        {
                            PassThrough ??= new EnemyPassThrough(GetComponent<CharacterController>());
                            PassThrough.Begin(Current.MoveDistance);
                        }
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

        // 프레임이 판정 창(Active)보다 길게 끊겨도 발을 빠뜨리지 않도록 시작 시각이 지난 발은 모두 요청한다.
        // 발사는 호스트만 정한다 — 요청은 호스트의 NetworkEnemy만 받는다 (DEC-134).
        private void RequestDueProjectiles(float Elapsed)
        {
            while (NextLaunchHit < Current.Hits && Elapsed >= Current.GetHitStart(NextLaunchHit))
            {
                ProjectileRequested?.Invoke(new FEnemyProjectileRequest(CurrentInstanceId + (uint)NextLaunchHit, NextLaunchHit, GetProjectileOrigin(), transform.forward * Current.ProjectileSpeed, Elapsed - Current.GetHitStart(NextLaunchHit)));
                NextLaunchHit++;
            }
        }

        private Vector3 GetProjectileOrigin()
        {
            Animator Model = AnimatorDriver != null ? AnimatorDriver.Animator : null;
            Transform Bone = Current.ProjectileSpawnBone != HumanBodyBones.LastBone && Model != null && Model.isHuman ? Model.GetBoneTransform(Current.ProjectileSpawnBone) : null;
            return Bone != null ? Bone.position : transform.TransformPoint(Current.ProjectileSpawnOffset);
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
