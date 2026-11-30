using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        public BossRuleState Boss { get; } = new BossRuleState();

        // 그로기 종료(SetState Normal)에서는 부르지 않는다.
        public void ResetBoss()
        {
            Boss.Reset();
            BossDetour.Reset();
            bBossStaggerPushing = false;
        }

        [Tooltip("보스 전투 구역 (씬의 BossArena). 전투 전 대기를 쓰는 보스는 반드시 연결한다.")]
        [SerializeField] private BossArena Arena;
        public BossArena BossArena => Arena;

        // HP는 호스트(Networking)가 소유하므로 비율만 받는다. 호출자가 매 틱 Tick 전에 넣는다.
        public float BossHealthRatio { get; set; } = 1f;
        public event Action<EBossPhaseEvent> BossPhaseChanged;

        // 타겟은 호출자(호스트)가 BossRules.SelectTarget으로 골라 넘긴다. 공격 중에는 방향을 바꾸지 않는다.
        private Vector3 TickBoss(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            if (BossRules.IsWaitingForEngage(Boss, Cfg.Boss))
            {
                return Vector3.zero;
            }

            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);

            // 그로기 중에는 이 함수가 돌지 않으므로 전환은 그로기가 끝난 뒤가 된다
            EBossPhaseEvent PhaseEvent = BossRules.TickPhase(Boss, Cfg.Boss, BossHealthRatio, bAttackPlaying, false, Time);
            if (PhaseEvent != EBossPhaseEvent.None)
            {
                BossPhaseChanged?.Invoke(PhaseEvent);
            }

            bool bRetreatBlocked = bAttackPlaying || Time < Boss.NextAttackTime || !FindRetreatDirections(Target, ToTarget, Distance);

            // 타겟이 없어도 매 틱 부른다 — 공격이 끝난 순간(공격 사이 간격·행동 수)을 놓치지 않게
            int AttackIndex = BossRules.TickAttack(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value, Time,
                UnityEngine.Random.value, UnityEngine.Random.value, BossAlivePlayerCount <= 1, bRetreatBlocked);
            if (BossRules.ConsumeSummonRequest(Boss))
            {
                BossSummonRequested?.Invoke();
            }

            int EntryIndex = BossRules.TickEntryLunge(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying || AttackIndex >= 0, UnityEngine.Random.value, UnityEngine.Random.value, Time);
            if (AttackIndex < 0)
            {
                AttackIndex = EntryIndex;
            }

            if (bAttackPlaying)
            {
                if (bIsBossMoving)
                {
                    return BossMoveMotion(Time, DeltaTime);
                }

                FEnemyAttackDefinition Playing = Playback.CurrentAttack;
                if (Playing != null && Playing.bTurnsToTarget && Target != null && Distance > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToTarget / Distance, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
                }

                return Playing != null && Playing.Kind == EBossActionKind.Retreat ? RetreatMotion(DeltaTime) : LungeMotion(Distance, DeltaTime);
            }

            if (Boss.bPhaseTransitioning || Target == null || Distance < 0.01f)
            {
                return Vector3.zero;
            }

            if (AttackIndex >= 0)
            {
                if (Cfg.Attacks[AttackIndex].Kind == EBossActionKind.Retreat)
                {
                    RetreatDirection = RetreatDirectionCount > 0 ? RetreatDirections[UnityEngine.Random.Range(0, RetreatDirectionCount)] : -transform.forward;
                }

                BeginBossMove(Cfg.GetAttack(AttackIndex), ToTarget, Distance);
                AttackRequested?.Invoke(AttackIndex);
                return Vector3.zero;
            }

            // 전환 후 고정 첫 공격의 사거리보다 가까우면 타겟을 본 채 뒤로 물러난다. 멀면 아래의 일반 접근이 맞춘다
            if (Boss.bPhaseFirstAttackPending)
            {
                int FixedIndex = BossRules.GetPhaseFirstAttackIndex(Boss, Cfg.Boss, Cfg.Attacks);
                if (FixedIndex >= 0 && Distance < Cfg.Attacks[FixedIndex].MinRange)
                {
                    Vector3 Away = -ToTarget / Distance;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-Away, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
                    PlanarSpeed = Cfg.Boss.WalkSpeed;
                    return Away * Cfg.Boss.WalkSpeed * DeltaTime;
                }
            }

            // 타겟 앞(StopDistance)에서 멈추고, 벽은 CharacterController가 막는다 (기획안 3-4 "관통 없음").
            if (Distance > Cfg.StopDistance)
            {
                float Speed = Distance > Cfg.Boss.WalkWithinRange ? Cfg.MoveSpeed : Cfg.Boss.WalkSpeed;
                Vector3 Steer = SteerDirection(Target.position, Time);
                BossDetourRules.Steer(BossDetour, Cfg.Boss, Time, Steer.x, Steer.z, out float DetourX, out float DetourZ);
                bBossApproaching = true;
                BossApproachSpeed = Speed;
                BossApproachDirection = Steer;
                return MoveAlong(new Vector3(DetourX, 0f, DetourZ), Speed, DeltaTime);
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToTarget / Distance, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
            return Vector3.zero;
        }

        // 넋 소환처럼 보스 공격과 따로 도는 보조 행동. 호출자(호스트)가 소환체를 만든다.
        public event Action BossSummonRequested;
        // 혼자 남았는지 판단용. 호출자가 타겟을 고를 때 생존·접속 인원을 넣는다.
        public int BossAlivePlayerCount { get; set; } = 2;

        private readonly Vector3[] RetreatDirections = new Vector3[3];
        private int RetreatDirectionCount;
        private Vector3 RetreatDirection;
        private readonly RaycastHit[] RetreatHits = new RaycastHit[8];

        // 타겟에게서 멀어지는 쪽 + 좌우 가운데 막히지 않은 방향을 모은다. 하나라도 있으면 true.
        // shortcut: "가장 가까운 플레이어" 대신 현재 타겟을 기준으로 잡는다, 타겟 주기 전환으로 둘이 자주 어긋나면 가장 가까운 플레이어를 넘겨받는다
        private bool FindRetreatDirections(Transform Target, Vector3 ToTarget, float Distance)
        {
            RetreatDirectionCount = 0;
            float RetreatDistance = GetRetreatDistance();
            if (Target == null || Distance < 0.01f || RetreatDistance <= 0f)
            {
                return false;
            }

            Vector3 Away = -ToTarget / Distance;
            TryAddRetreatDirection(Away, RetreatDistance);
            TryAddRetreatDirection(new Vector3(-Away.z, 0f, Away.x), RetreatDistance);
            TryAddRetreatDirection(new Vector3(Away.z, 0f, -Away.x), RetreatDistance);
            return RetreatDirectionCount > 0;
        }

        private void TryAddRetreatDirection(Vector3 Direction, float RetreatDistance)
        {
            Vector3 Origin = transform.position;
            if (Arena != null && !Arena.Contains(Origin + Direction * RetreatDistance))
            {
                return;
            }

            Vector3 RayOrigin = Origin + Vector3.up * (Controller.height * 0.5f);
            int Count = Physics.RaycastNonAlloc(RayOrigin, Direction, RetreatHits, RetreatDistance + Controller.radius, Config.RetreatBlockerMask, QueryTriggerInteraction.Ignore);
            for (int I = 0; I < Count; I++)
            {
                if (RetreatHits[I].transform.root != transform.root)
                {
                    return;
                }
            }

            RetreatDirections[RetreatDirectionCount++] = Direction;
        }

        private float GetRetreatDistance()
        {
            FEnemyAttackDefinition[] Attacks = Config.Attacks;
            for (int I = 0; Attacks != null && I < Attacks.Length; I++)
            {
                if (Attacks[I] != null && Attacks[I].Kind == EBossActionKind.Retreat)
                {
                    return Attacks[I].LungeDistance;
                }
            }

            return 0f;
        }

        // 몸 방향은 그대로 두고(타겟을 본 채) 판정 구간 동안 정해 둔 방향으로 이동한다.
        private Vector3 RetreatMotion(float DeltaTime)
        {
            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            if (Attack.LungeDistance <= 0f || Attack.StrikeDuration <= 0f || Playback.Phase != EEnemyAttackPhase.Active)
            {
                return Vector3.zero;
            }

            return RetreatDirection * (Attack.LungeDistance / Attack.StrikeDuration) * DeltaTime;
        }
    }
}
