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

    /// <summary>
    /// 적 공격 타임라인 재생. 호스트가 결정한 공격을 모든 피어가 각자 재생하고(Networking/README §3 "수신 시점부터 재생"),
    /// 활성 구간에 <see cref="WeaponTrace"/>를 열어 자기 화면의 플레이어 피격 영역과 겹침을 찾는다.
    /// 피격 판정 자체는 맞은 플레이어의 <see cref="PlayerCombatController"/>가 한다.
    /// </summary>
    public sealed class EnemyAttackPlayback : MonoBehaviour
    {
        [SerializeField] private WeaponTrace Weapon;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;

        private FEnemyAttackDefinition Current;
        private uint CurrentInstanceId;
        private float StartTime;
        private int OpenHit = -1; // [2026-11-14 추가] 지금 판정 창이 열린 타 번호 (-1 = 닫힘)

        public EEnemyAttackPhase Phase { get; private set; }
        public bool bIsPlaying => Phase != EEnemyAttackPhase.None;
        public FEnemyAttackDefinition CurrentAttack => Current;
        public uint ActiveInstanceId => CurrentInstanceId;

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

        /// <summary>패링당하거나 사망하면 중단한다. 무기 창도 닫는다.</summary>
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

            // [2026-11-14 변경] DEC-064 2단계: 다단 공격. 준비 → (판정 → 간격) × 타수 → 빈틈. 타마다 창을 따로 열고 인스턴스 ID를 +1 해
            // 피해자·호스트가 타마다 따로 판정한다 (호스트가 타수만큼 ID를 예약한다). 1타 공격은 이전과 같은 타임라인이다.
            float Elapsed = Time - StartTime;
            float StrikeTime = Elapsed - Current.Windup;
            if (StrikeTime < 0f)
            {
                return;
            }

            if (StrikeTime < Current.StrikeDuration)
            {
                float Cycle = Current.Active + Current.HitInterval;
                int Hit = Cycle > 0f ? Mathf.Min((int)(StrikeTime / Cycle), Current.Hits - 1) : 0;
                bool bInWindow = StrikeTime - Hit * Cycle < Current.Active;
                if (bInWindow && OpenHit != Hit)
                {
                    OpenHit = Hit;
                    uint HitInstanceId = CurrentInstanceId + (uint)Hit;
                    float Knockback = Hit == Current.Hits - 1 ? Current.Knockback : 0f; // 넉백은 마지막 타만 (기획안 4-3)
                    if (Current.bIsRanged)
                    {
                        LaunchProjectile(HitInstanceId, Knockback); // [2026-11-13 추가] 원거리 공격: 무기 창 대신 투사체
                    }
                    else
                    {
                        Weapon?.BeginWindow(HitInstanceId, Current.bParryable, Knockback, Current.Damage, Current.bGuardable, Current.StaminaDamage);
                    }

                    SetPhase(EEnemyAttackPhase.Active);
                }
                else if (!bInWindow && OpenHit >= 0)
                {
                    Weapon?.EndWindow(); // 타 사이 간격: 창만 닫고 Active 단계는 유지한다
                    OpenHit = -1;
                }

                if (OpenHit >= 0)
                {
                    Weapon?.Tick();
                }

                return; // 적중 이벤트 처리 중 Cancel로 재생이 끊겼어도 여기서 끝난다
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

        /// <summary>
        /// [2026-11-13 추가] 적 원거리 공격. 근접 궤적처럼 모든 피어가 각자 같은 투사체를 쏘고, 맞은 플레이어 쪽에서 <see cref="Hurtbox.NotifyStruck"/>으로
        /// 근접과 같은 피격 판정을 받는다. 발사자 = 적 루트(NetworkObject)라 판정 보고·패링 경직·전방 범위가 근접과 같은 경로를 쓴다.
        /// </summary>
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
