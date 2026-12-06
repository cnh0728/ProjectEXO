using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        public BossRuleState Boss { get; } = new BossRuleState();
        private BossBrain BossLogicCache;
        private BossBrain BossLogic => BossLogicCache ??= BossBrain.Create(this, Config.Boss.RuleSet);

        // 그로기 종료(SetState Normal)에서는 부르지 않는다.
        public void ResetBoss()
        {
            Boss.Reset();
            BossLogic.Reset();
            BossDetour.Reset();
            bBossStaggerPushing = false;
            SetArenaStage(0);
            SetPhaseCutStage(0);
        }

        [Tooltip("보스 전투 구역 (씬의 BossArena). 전투 전 대기를 쓰는 보스는 반드시 연결한다.")]
        [SerializeField] private BossArena Arena;
        [Tooltip("페이즈 2부터 순서대로 옮겨 갈 전투 구역 (미니보스 1: 연못). 칸이 비면 앞 구역을 그대로 쓴다. 옮기는 시각은 보스 데이터의 페이즈 RelocateSeconds.")]
        [SerializeField] private BossArena[] PhaseArenas = Array.Empty<BossArena>();

        private int ArenaStage;
        public int BossArenaStage => ArenaStage;
        public BossArena BossArena => GetArenaForStage(ArenaStage);
        public bool bHasPhaseArenas => PhaseArenas != null && PhaseArenas.Length > 0;
        public int BossArenaCount => 1 + (PhaseArenas != null ? PhaseArenas.Length : 0);

        public BossArena GetBossArenaAt(int Index) => Index == 0 ? Arena : PhaseArenas[Index - 1];

        // 단계 = 들어선 페이즈 번호 (0 = 처음 구역)
        public BossArena GetArenaForStage(int Stage)
        {
            for (int I = Mathf.Min(Stage, PhaseArenas != null ? PhaseArenas.Length : 0); I > 0; I--)
            {
                if (PhaseArenas[I - 1] != null) return PhaseArenas[I - 1];
            }

            return Arena;
        }

        public void SetArenaStage(int Stage)
        {
            ArenaStage = Mathf.Max(0, Stage);
        }

        // 호스트는 전장 이동 시각에야 ArenaStage를 올리므로, 전환 컷은 전환 시작 때 모든 피어가 같은 값으로 넣는 이 단계를 쓴다
        private int PhaseCutStage;
        public int BossPhaseCutStage => PhaseCutStage;
        public BossArena PhaseCutEnteringArena => GetArenaForStage(PhaseCutStage);
        public BossArena PhaseCutLeavingArena => GetArenaForStage(PhaseCutStage - 1);

        public void SetPhaseCutStage(int Stage)
        {
            PhaseCutStage = Mathf.Max(0, Stage);
        }

        // HP는 호스트(Networking)가 소유하므로 비율만 받는다. 호출자가 매 틱 Tick 전에 넣는다.
        public float BossHealthRatio { get; set; } = 1f;
        public event Action<EBossPhaseEvent> BossPhaseChanged;
        // 혼자 남았는지 판단용. 호출자가 타겟을 고를 때 생존·접속 인원을 넣는다.
        public int BossAlivePlayerCount { get; set; } = 2;

        // 타겟은 호출자(호스트)가 BossRules.SelectTarget으로 골라 넘긴다. 공격 중에는 방향을 바꾸지 않는다.
        private Vector3 TickBoss(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            if (BossRules.IsWaitingForEngage(Boss, Cfg.Boss))
            {
                return Vector3.zero;
            }

            BossBrain Logic = BossLogic;
            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);

            if (BossRules.IsInEngageGrace(Boss, Time))
            {
                if (Target != null && Distance > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToTarget / Distance, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
                }

                return Vector3.zero;
            }

            // 그로기 중에는 이 함수가 돌지 않으므로 전환은 그로기가 끝난 뒤가 된다
            EBossPhaseEvent PhaseEvent = BossRules.TickPhase(Boss, Cfg.Boss, BossHealthRatio, bAttackPlaying, false, Time);
            if (PhaseEvent != EBossPhaseEvent.None)
            {
                BossPhaseChanged?.Invoke(PhaseEvent);
            }

            Logic.BeforeAttackTick(Time, Target, ToTarget, Distance, bAttackPlaying);
            // 타겟이 없어도 매 틱 부른다 — 공격이 끝난 순간(공격 사이 간격·행동 수)을 놓치지 않게
            int AttackIndex = Logic.Rules.TickAttack(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value, Time, UnityEngine.Random.value);
            Logic.AfterAttackTick();

            int EntryIndex = Logic.Rules.TickEntryLunge(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying || AttackIndex >= 0, UnityEngine.Random.value, UnityEngine.Random.value, Time);
            if (AttackIndex < 0)
            {
                AttackIndex = EntryIndex;
            }

            if (bAttackPlaying)
            {
                return Logic.PlayingMotion(Time, DeltaTime, Target, ToTarget, Distance);
            }

            if (Boss.bPhaseTransitioning || Target == null || Distance < 0.01f)
            {
                return Vector3.zero;
            }

            if (AttackIndex >= 0)
            {
                Logic.OnAttackStarted(AttackIndex, ToTarget, Distance);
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

        // 보스 고유 동작은 이 클래스를 상속해 EnemyBrain.<보스>.cs에 둔다. 중첩 클래스라 EnemyBrain의 private 멤버를 그대로 쓴다.
        // 새 보스 추가: EBossRuleSet 값 + 아래 Create의 case 한 줄 + 보스 파일. 공통 규칙만 쓰는 보스는 Default로 코드 없이 붙는다.
        private class BossBrain
        {
            protected readonly EnemyBrain Brain;
            public readonly BossAttackRules Rules;

            public BossBrain(EnemyBrain InBrain, BossAttackRules InRules = null)
            {
                Brain = InBrain;
                Rules = InRules ?? BossAttackRules.Default;
            }

            public static BossBrain Create(EnemyBrain Brain, EBossRuleSet RuleSet)
            {
                switch (RuleSet)
                {
                    case EBossRuleSet.MiniBoss01: return new MiniBoss01Brain(Brain);
                    case EBossRuleSet.MiniBoss02: return new MiniBoss02Brain(Brain);
                    case EBossRuleSet.FinalBoss: return new FinalBossBrain(Brain);
                    default: return new BossBrain(Brain);
                }
            }

            public virtual void Reset() => Rules.Reset();

            public virtual void BeforeAttackTick(float Time, Transform Target, Vector3 ToTarget, float Distance, bool bAttackPlaying)
            {
            }

            public virtual void AfterAttackTick()
            {
            }

            public virtual void OnAttackStarted(int Index, Vector3 ToTarget, float Distance)
            {
            }

            public virtual Vector3 PlayingMotion(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                return Brain.LungeMotion(Distance, DeltaTime);
            }
        }
    }
}
