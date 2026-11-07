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
            if (Phase == EEnemyAttackPhase.Windup && Elapsed >= Current.Windup)
            {
                Weapon?.BeginWindow(CurrentInstanceId, Current.bParryable, Current.Knockback); // [2026-11-07 변경] DEC-051: 넉백 거리를 피격 쪽에 전달
                SetPhase(EEnemyAttackPhase.Active);
            }

            if (Phase == EEnemyAttackPhase.Active)
            {
                Weapon?.Tick();
                // 적중 이벤트 처리 중(패링 성공 → 호스트가 같은 프레임에 Cancel) 재생이 끊길 수 있다
                if (Current == null || Phase != EEnemyAttackPhase.Active)
                {
                    return;
                }

                if (Elapsed >= Current.Windup + Current.Active)
                {
                    Weapon?.EndWindow();
                    SetPhase(EEnemyAttackPhase.Recovery);
                }
            }

            if (Phase == EEnemyAttackPhase.Recovery && Elapsed >= Current.TotalDuration)
            {
                Current = null;
                SetPhase(EEnemyAttackPhase.None);
            }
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
