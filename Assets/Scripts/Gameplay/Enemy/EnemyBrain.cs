using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 적 행동 결정 (호스트에서만 Tick). 가장 가까운 플레이어에게 접근하고 사거리 안이면 쿨타임마다 공격을 요청한다.
    /// 공격 종류는 패링 가능(휘두르기)과 패링 불가(잡기)를 번갈아 쓴다. 네트워크를 모른다. 실제 재생과 전파는 호출자가 한다.
    /// 공격 애니메이션은 제자리이고 이동은 CharacterController로만 한다 (Networking/README §3 "애니메이션 이동" 대응).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        // [2026-11-01 변경] Phase C: 수치는 ScriptableObject(DA_Enemy_*)에서 읽는다 (DEC-017)
        [SerializeField] private EnemyCombatData Data;
        private static readonly FEnemyCombatConfig FallbackConfig = new FEnemyCombatConfig();
        private bool bWarnedMissingData;
        private FEnemyCombatConfig Config
        {
            get
            {
                if (Data != null)
                {
                    return Data.Config;
                }

                if (!bWarnedMissingData)
                {
                    bWarnedMissingData = true;
                    Debug.LogError($"[EnemyBrain] {name}: EnemyCombatData(DA_Enemy_*)가 비어 있어 코드 기본값으로 동작합니다.", this);
                }

                return FallbackConfig;
            }
        }
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private float Gravity = -25f;

        private CharacterController Controller;
        private float NextAttackAllowedTime;
        private float StunnedUntil;
        private int NextAttackIndex;
        private float VerticalVelocity;

        public FEnemyCombatConfig CombatConfig => Config;
        public EEnemyState State { get; private set; } = EEnemyState.Normal;
        public bool IsStunned(float Time) => Time < StunnedUntil;
        public float PlanarSpeed { get; private set; }

        /// <summary>공격 인덱스. 호출자가 인스턴스 ID를 붙여 전파하고 <see cref="EnemyAttackPlayback.Play"/>를 호출한다.</summary>
        public event Action<int> AttackRequested;

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
        }

        public void SetState(EEnemyState NewState)
        {
            State = NewState;
            if (NewState != EEnemyState.Normal)
            {
                Playback?.Cancel();
            }
        }

        /// <summary>패링당했을 때 등. 공격을 끊고 잠시 멈춘다.</summary>
        public void Stagger(float Time, float Duration)
        {
            Playback?.Cancel();
            StunnedUntil = Time + Duration;
            NextAttackAllowedTime = Mathf.Max(NextAttackAllowedTime, StunnedUntil + Config.AttackCooldown * 0.5f);
        }

        public void Tick(float Time, float DeltaTime, Transform Target)
        {
            if (Controller == null || !Controller.enabled || DeltaTime <= 0f)
            {
                return;
            }

            Vector3 Motion = Vector3.zero;
            PlanarSpeed = 0f;

            bool bCanAct = State == EEnemyState.Normal && Time >= StunnedUntil && (Playback == null || !Playback.bIsPlaying);
            if (bCanAct && Target != null)
            {
                Vector3 ToTarget = Target.position - transform.position;
                ToTarget.y = 0f;
                float Distance = ToTarget.magnitude;

                if (Distance <= Config.AggroRange && Distance > 0.01f)
                {
                    Vector3 Direction = ToTarget / Distance;
                    Quaternion Look = Quaternion.LookRotation(Direction, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Look, Config.RotationSpeedDegrees * DeltaTime);

                    FEnemyAttackDefinition Candidate = Config.GetAttack(NextAttackIndex);
                    float AttackRange = Candidate != null ? Candidate.Range : Config.StopDistance;
                    if (Distance <= AttackRange && Time >= NextAttackAllowedTime && Candidate != null)
                    {
                        int Index = NextAttackIndex;
                        NextAttackIndex = Config.Attacks.Length > 0 ? (NextAttackIndex + 1) % Config.Attacks.Length : 0;
                        NextAttackAllowedTime = Time + Candidate.TotalDuration + Config.AttackCooldown;
                        AttackRequested?.Invoke(Index);
                    }
                    else if (Distance > Config.StopDistance)
                    {
                        Motion = Direction * Config.MoveSpeed * DeltaTime;
                        PlanarSpeed = Config.MoveSpeed;
                    }
                }
            }

            if (Controller.isGrounded && VerticalVelocity < 0f)
            {
                VerticalVelocity = -2f;
            }
            VerticalVelocity += Gravity * DeltaTime;
            Motion.y = VerticalVelocity * DeltaTime;
            Controller.Move(Motion);

            AnimatorDriver?.SetSpeed(Config.MoveSpeed > 0f ? PlanarSpeed / Config.MoveSpeed : 0f, DeltaTime);
        }
    }
}
