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

        // [2026-11-07 추가] DEC-051: 피격 넉백 (호스트). 공격자 반대 방향으로 KnockbackDistance만큼 Config.KnockbackDuration 동안 감속 이동한다.
        private Vector3 KnockbackDirection;
        private float KnockbackDistance;
        private float KnockbackStartTime = float.NegativeInfinity;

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

            // [2026-11-14 추가] DEC-064 3단계: 정찰 경로 = 배치 위치(A) ↔ PatrolPointB(B). B가 자식이어도 따라 움직이지 않게 월드 좌표로 잡아 둔다
            PatrolA = transform.position;
            PatrolB = PatrolPointB != null ? PatrolPointB.position : PatrolA;
        }

        // [2026-11-14 추가] DEC-064 3단계: 정찰 경로·경로 탐색 (일반몹, 호스트)
        [Tooltip("일반몹 정찰 B 지점 (씬 배치 데이터). A 지점은 배치 위치. 비우면 제자리 대기.")]
        [SerializeField] private Transform PatrolPointB;
        private const float PatrolArriveDistance = 0.3f;   // 도착으로 보는 허용 오차
        private const float PatrolOffPathDistance = 0.5f;  // 이보다 경로에서 벗어나 있으면 먼저 경로 위 가장 가까운 지점으로 (복귀, N07)
        private Vector3 PatrolA;
        private Vector3 PatrolB;
        private bool bPatrolToB = true;
        private UnityEngine.AI.NavMeshPath Path;
        private readonly Vector3[] PathCorners = new Vector3[16];
        private float NextPathTime;
        private Vector3 Waypoint;

        /// <summary>재생성 위치 (정찰 A 지점).</summary>
        public Vector3 PatrolStart => PatrolA;

        /// <summary>정찰 경로(A~B 선분)까지의 수평 거리. 재생성 거리 조건에 쓴다 (기획안 4-5).</summary>
        public float PlanarDistanceToPatrolPath(Vector3 Position)
        {
            Vector3 Delta = Position - ClosestOnPatrolPath(Position);
            Delta.y = 0f;
            return Delta.magnitude;
        }

        private Vector3 ClosestOnPatrolPath(Vector3 Position)
        {
            Vector3 Segment = PatrolB - PatrolA;
            Segment.y = 0f;
            float LengthSqr = Segment.sqrMagnitude;
            if (LengthSqr < 0.0001f)
            {
                return PatrolA;
            }

            Vector3 FromA = Position - PatrolA;
            FromA.y = 0f;
            return PatrolA + (PatrolB - PatrolA) * Mathf.Clamp01(Vector3.Dot(FromA, Segment) / LengthSqr);
        }

        /// <summary>
        /// 목적지로 가는 수평 방향. NavMesh 경로의 다음 모서리를 따라가고, NavMesh가 없거나 경로를 못 구하면 직선 (개발자 선택 "NavMesh 경로 + 기존 이동").
        /// 경로는 <see cref="FEnemyCombatConfig.PathRefreshSeconds"/>마다 다시 구한다.
        /// </summary>
        private Vector3 SteerDirection(Vector3 Destination, float Time)
        {
            if (Time >= NextPathTime)
            {
                NextPathTime = Time + Config.PathRefreshSeconds;
                Waypoint = Destination;
                Path ??= new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.CalculatePath(transform.position, Destination, UnityEngine.AI.NavMesh.AllAreas, Path)
                    && Path.status != UnityEngine.AI.NavMeshPathStatus.PathInvalid
                    && Path.GetCornersNonAlloc(PathCorners) > 1)
                {
                    Waypoint = PathCorners[1];
                }
            }

            Vector3 To = Waypoint - transform.position;
            To.y = 0f;
            if (To.sqrMagnitude < PatrolArriveDistance * PatrolArriveDistance)
            {
                NextPathTime = 0f; // 모서리에 도착 → 다음 틱에 다시 구한다
                To = Destination - transform.position;
                To.y = 0f;
            }

            return To.sqrMagnitude > 0.0001f ? To.normalized : Vector3.zero;
        }

        private Vector3 MoveAlong(Vector3 Direction, float Speed, float DeltaTime)
        {
            if (Direction == Vector3.zero)
            {
                return Vector3.zero;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Direction, Vector3.up), Config.RotationSpeedDegrees * DeltaTime);
            PlanarSpeed = Speed;
            return Direction * Speed * DeltaTime;
        }

        /// <summary>N17 정찰 / N07 복귀: 경로에서 벗어나 있으면 경로 위 가장 가까운 지점으로 걸어간 뒤 두 지점을 왕복한다.</summary>
        private Vector3 PatrolMotion(float Time, float DeltaTime)
        {
            Vector3 Position = transform.position;
            Vector3 Goal = bPatrolToB ? PatrolB : PatrolA;
            if (PlanarDistanceToPatrolPath(Position) > PatrolOffPathDistance)
            {
                Goal = ClosestOnPatrolPath(Position);
            }
            else if (PlanarLength(Goal - Position) < PatrolArriveDistance)
            {
                if (PlanarLength(PatrolB - PatrolA) < PatrolArriveDistance)
                {
                    return Vector3.zero; // 경로 없음: 제자리 대기
                }

                bPatrolToB = !bPatrolToB;
                Goal = bPatrolToB ? PatrolB : PatrolA;
            }

            return MoveAlong(SteerDirection(Goal, Time), Config.Mob.PatrolSpeed, DeltaTime);
        }

        /// <summary>
        /// N15 감지 (개발자 추가 요청 "범위 안에서 시야에 보여야 감지"): 감지 범위 + 정면 시야각 + 눈높이 직선이 가리지 않음.
        /// [2026-11-17 변경] 개발자 요청: 호출자(NetworkEnemy)가 <see cref="CanSee"/>로 보이는 플레이어 중 가장 가까운 쪽을 골라 넘긴다 (이전 shortcut 해소).
        /// </summary>
        private bool CanDetect(Transform Target, Vector3 ToTarget, float Distance)
        {
            FEnemyCombatConfig Cfg = Config;
            if (Target == null || Distance > Cfg.Mob.DetectRange)
            {
                return false;
            }

            if (Cfg.Mob.DetectFovDegrees < 360f && Vector3.Angle(transform.forward, ToTarget) > Cfg.Mob.DetectFovDegrees * 0.5f)
            {
                return false;
            }

            Vector3 Eye = transform.position + Vector3.up * Cfg.EyeHeight;
            Vector3 TargetEye = Target.position + Vector3.up * Cfg.EyeHeight;
            return !Physics.Linecast(Eye, TargetEye, out RaycastHit Hit, Cfg.SightBlockerMask, QueryTriggerInteraction.Ignore) || Hit.transform.root == Target.root;
        }

        /// <summary>[2026-11-17 추가] 개발자 요청: 타겟을 고르기 전에 감지 조건(거리·시야각·가림)을 플레이어마다 물을 수 있게 연다.</summary>
        public bool CanSee(Transform Target)
        {
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);
            return CanDetect(Target, ToTarget, Distance);
        }

        private static float PlanarLength(Vector3 V)
        {
            V.y = 0f;
            return V.magnitude;
        }

        // [2026-11-14 추가] DEC-064 2단계: 일반몹 행동 상태 (호스트). Config.bUsesMobRules가 켜진 적만 쓴다.
        public MobRuleState Mob { get; } = new MobRuleState();
        /// <summary>전투 이탈·저격 회복: 호출자(호스트)가 HP를 최대로 되돌린다.</summary>
        public event Action FullHealRequested;
        private Transform RangedChaseTarget;

        /// <summary>비전투 중 이탈 거리 밖에서 쏜 플레이어. 원거리 추격(N15) 동안 이 대상을 쫓는다.</summary>
        public void SetRangedChaseTarget(Transform Shooter) => RangedChaseTarget = Shooter;

        public void SetState(EEnemyState NewState)
        {
            // [2026-11-14 추가] 일반몹: 사망·리셋을 규칙 상태에도 반영한다 (리셋 = 정찰부터)
            if (Config.bUsesMobRules)
            {
                if (NewState == EEnemyState.Dead) MobRules.ApplyDeath(Mob);
                else if (NewState == EEnemyState.Normal)
                {
                    Mob.Reset();
                    bPatrolToB = true; // [2026-11-14 추가] 3단계: 재생성·리셋은 A 지점에서 B로 출발
                    RangedChaseTarget = null;
                }
            }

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

        /// <summary>
        /// [2026-11-07 추가] DEC-051: 플레이어 공격에 맞아 밀려난다 (호스트만). 진행 중인 공격·행동은 끊지 않고 이동만 더한다.
        /// 새 넉백이 오면 이전 것을 덮어쓴다. 거리 0 이하는 무시.
        /// </summary>
        public void ApplyKnockback(Vector3 Direction, float Distance, float Time)
        {
            Direction.y = 0f;
            if (Distance <= 0f || Direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            KnockbackDirection = Direction.normalized;
            KnockbackDistance = Distance;
            KnockbackStartTime = Time;
        }

        /// <summary>테스트·디버그용: 넉백이 진행 중인지.</summary>
        public bool IsKnockedBack(float Time) => KnockbackMotion.IsActive(KnockbackDistance, Config.KnockbackDuration, Time - KnockbackStartTime);

        public void Tick(float Time, float DeltaTime, Transform Target)
        {
            if (Controller == null || !Controller.enabled || DeltaTime <= 0f)
            {
                return;
            }

            Vector3 Motion = Vector3.zero;
            PlanarSpeed = 0f;

            bool bCanAct = State == EEnemyState.Normal && Time >= StunnedUntil && (Playback == null || !Playback.bIsPlaying);
            if (Config.bUsesBossRules)
            {
                // [2026-11-16 추가] DEC-066 5-A단계: 보스 규칙을 쓰는 적은 BossRules가 공격을 고른다. 그로기·사망·경직 중에는 판단하지 않는다
                if (State == EEnemyState.Normal && Time >= StunnedUntil)
                {
                    Motion = TickBoss(Time, DeltaTime, Target);
                    // [2026-11-16 추가] 6-A단계: 보스는 전투 구역 밖으로 나가지 않는다 (기획안 3-2 "보스는 전투 이탈 없음"). 구역이 없으면 제한 없음
                    if (Arena != null)
                    {
                        Motion = Arena.ClampMotion(transform.position, Motion);
                    }
                }
            }
            else if (Config.bUsesMobRules)
            {
                // [2026-11-14 추가] DEC-064 2단계: 일반몹은 MobRules가 행동을 정한다. 패링 경직(StunnedUntil > 0초 데이터)은 그동안 판단을 멈춘다
                if (State != EEnemyState.Dead && Time >= StunnedUntil)
                {
                    Motion = TickMob(Time, DeltaTime, Target);
                }
            }
            else if (bCanAct && Target != null)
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

            // [2026-11-07 추가] DEC-051: 넉백은 상태(그로기·경직 포함)와 무관하게 이동에 더한다. 추격 이동과 겹치면 함께 적용된다.
            float KnockbackSpeed = KnockbackMotion.ComputeSpeed(KnockbackDistance, Config.KnockbackDuration, Time - KnockbackStartTime);
            if (KnockbackSpeed > 0f)
            {
                Motion += KnockbackDirection * KnockbackSpeed * DeltaTime;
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

        /// <summary>
        /// [2026-11-14 추가] DEC-064 2단계: 일반몹 한 틱. 관측값을 모아 <see cref="MobRules.Tick"/>에 묻고 결정(대기·추적·공격)을 실행한다.
        /// [2026-11-14 변경] 3단계: 감지 = 거리·시야각·가림 검사, 정찰 = A↔B 왕복(복귀 포함), 추적 = NavMesh 경로, 절 = 근정전(<see cref="BowFocusPoint"/>) 쪽으로 돌아섬.
        /// </summary>
        private Vector3 TickMob(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Nearest = PlanarDistance(Target, out Vector3 ToTarget);
            float ShooterDistance = PlanarDistance(RangedChaseTarget, out Vector3 ToShooter);
            FMobSenses Senses = new FMobSenses(CanDetect(Target, ToTarget, Nearest), Nearest, ShooterDistance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value);
            FMobDecision Decision = MobRules.Tick(Mob, Cfg.Mob, Cfg.Attacks, in Senses, Time);

            if (Decision.bHealFull)
            {
                RangedChaseTarget = null;
                FullHealRequested?.Invoke();
            }

            if (bAttackPlaying)
            {
                return LungeMotion(Nearest, DeltaTime); // 공격 중에는 방향을 바꾸지 않는다 (원래 방향으로 끝까지)
            }

            if (Mob.State == EEnemyState.Bowing)
            {
                // N02: 그 자리에서 근정전 쪽으로 돌아서 절한다. 씬에 기준점이 없으면 보던 방향 그대로
                BowFocusPoint Focus = BowFocusPoint.Current;
                Vector3 ToFocus = Focus != null ? Focus.transform.position - transform.position : Vector3.zero;
                ToFocus.y = 0f;
                if (ToFocus.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToFocus, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
                }

                return Vector3.zero;
            }

            if (Decision.Action == EMobAction.Patrol)
            {
                return PatrolMotion(Time, DeltaTime);
            }

            Transform Goal = Decision.bChaseShooter ? RangedChaseTarget : Target;
            Vector3 ToGoal = Decision.bChaseShooter ? ToShooter : ToTarget;
            float GoalDistance = Decision.bChaseShooter ? ShooterDistance : Nearest;
            if (!Mob.bEngaged || Goal == null || GoalDistance < 0.01f)
            {
                return Vector3.zero;
            }

            if (Decision.Action == EMobAction.Chase)
            {
                // N16: 경로를 따라 달려간다 (이동 방향을 본다). 멈출 거리 안이면 아래에서 타겟만 바라본다
                if (GoalDistance > Cfg.StopDistance)
                {
                    return MoveAlong(SteerDirection(Goal.position, Time), Cfg.MoveSpeed, DeltaTime);
                }
            }

            // 전투 중(감지 반응·가드·경직 포함)에는 타겟을 향해 돈다 — 등 뒤 피격 후 돌아섬(R04)을 겸한다
            Vector3 Direction = ToGoal / GoalDistance;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Direction, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);

            if (Decision.Action == EMobAction.Attack)
            {
                AttackRequested?.Invoke(Decision.AttackIndex);
            }

            return Vector3.zero;
        }

        // [2026-11-16 추가] DEC-066 5-A단계: 보스 행동 상태 (호스트). Config.bUsesBossRules가 켜진 적만 쓴다.
        public BossRuleState Boss { get; } = new BossRuleState();

        /// <summary>전투 시작·전멸 재도전: 첫 공격 규칙·타겟·페이즈를 처음으로 되돌린다. 그로기 종료(<see cref="SetState"/> Normal)에서는 부르지 않는다.</summary>
        public void ResetBoss() => Boss.Reset();

        // [2026-11-16 추가] DEC-066 6-A단계: 전투 구역 (씬 배치 데이터). 전투 시작 판정(호스트)과 보스 이동 제한에 쓴다. 비우면 구역 제한 없음.
        [Tooltip("보스 전투 구역 (씬의 BossArena). 전투 전 대기를 쓰는 보스는 반드시 연결한다.")]
        [SerializeField] private BossArena Arena;
        public BossArena BossArena => Arena;

        // [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환. HP는 호스트(Networking)가 소유하므로 비율만 받아 쓴다
        /// <summary>현재 HP ÷ 최대 HP. 호출자(호스트)가 매 틱 <see cref="Tick"/> 전에 넣는다.</summary>
        public float BossHealthRatio { get; set; } = 1f;
        /// <summary>페이즈 전환 연출의 시작·종료. 호출자가 상태 동기화·연출을 맡는다.</summary>
        public event Action<EBossPhaseEvent> BossPhaseChanged;

        /// <summary>
        /// [2026-11-16 추가] DEC-066 5-A단계: 보스 한 틱 (몬스터 기획안 5-3 N06·N10·N11·N13). 타겟은 호출자(호스트)가 <see cref="BossRules.SelectTarget"/>으로 골라 넘긴다.
        /// 공격 중에는 방향을 바꾸지 않고 끝까지 수행한다. 공격하지 않는 틱은 타겟에게 이동한다 — 멀면 추적 속도, 가까우면 걷기.
        /// </summary>
        private Vector3 TickBoss(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            // [2026-11-16 추가] 6-A단계: 전투 전 대기 (N01) — 전투가 시작되기 전에는 제자리에서 아무것도 하지 않는다
            if (BossRules.IsWaitingForEngage(Boss, Cfg.Boss))
            {
                return Vector3.zero;
            }

            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);

            // [2026-11-16 추가] 5-B단계: 페이즈 전환 (N04). 진행 중인 공격을 마친 뒤 시작한다. 그로기 중에는 이 함수가 돌지 않으므로 그로기가 끝난 뒤가 된다
            EBossPhaseEvent PhaseEvent = BossRules.TickPhase(Boss, Cfg.Boss, BossHealthRatio, bAttackPlaying, false, Time);
            if (PhaseEvent != EBossPhaseEvent.None)
            {
                BossPhaseChanged?.Invoke(PhaseEvent);
            }

            // 타겟이 없어도 매 틱 부른다 — 공격이 끝난 순간(공격 사이 간격·행동 수)을 놓치지 않게. 타겟이 없으면 거리가 최대라 후보가 없다
            int AttackIndex = BossRules.TickAttack(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value, Time);
            // [2026-11-16 추가] 5-B단계: 진입 돌진 (N12). 거리 추적 때문에 매 틱 부르고, 위에서 이미 공격을 골랐으면 고르지 않게 한다
            int EntryIndex = BossRules.TickEntryLunge(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying || AttackIndex >= 0, UnityEngine.Random.value, UnityEngine.Random.value);
            if (AttackIndex < 0)
            {
                AttackIndex = EntryIndex;
            }

            if (bAttackPlaying)
            {
                return LungeMotion(Distance, DeltaTime);
            }

            if (Boss.bPhaseTransitioning || Target == null || Distance < 0.01f)
            {
                return Vector3.zero; // 전환 연출 중에는 제자리
            }

            if (AttackIndex >= 0)
            {
                AttackRequested?.Invoke(AttackIndex);
                return Vector3.zero;
            }

            // [2026-11-16 추가] 5-B단계: 전환 후 첫 공격(N07)의 사거리보다 가까우면 타겟을 본 채 뒤로 물러난다. 멀면 아래의 일반 접근이 맞춘다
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

            // N13: 공격 사이 간격 동안 타겟에게 이동. 멈출 거리 안이면 타겟만 바라본다
            if (Distance > Cfg.StopDistance)
            {
                float Speed = Distance > Cfg.Boss.WalkWithinRange ? Cfg.MoveSpeed : Cfg.Boss.WalkSpeed;
                return MoveAlong(SteerDirection(Target.position, Time), Speed, DeltaTime);
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToTarget / Distance, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
            return Vector3.zero;
        }

        /// <summary>돌진 공격: 판정 구간 동안 정면으로 달려든다. 타겟 앞(StopDistance)에서 멈추고, 벽은 CharacterController가 막는다 (기획안 3-4 "관통 없음").</summary>
        private Vector3 LungeMotion(float TargetDistance, float DeltaTime)
        {
            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            if (Attack == null || Attack.LungeDistance <= 0f || Attack.StrikeDuration <= 0f || Playback.Phase != EEnemyAttackPhase.Active || TargetDistance <= Config.StopDistance)
            {
                return Vector3.zero;
            }

            return transform.forward * (Attack.LungeDistance / Attack.StrikeDuration) * DeltaTime;
        }

        private float PlanarDistance(Transform Other, out Vector3 To)
        {
            if (Other == null)
            {
                To = Vector3.zero;
                return float.MaxValue;
            }

            To = Other.position - transform.position;
            To.y = 0f;
            return To.magnitude;
        }
    }
}
