using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class EnemyBrain : MonoBehaviour
    {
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

        private Vector3 KnockbackDirection;
        private float KnockbackDistance;
        private float KnockbackStartTime = float.NegativeInfinity;

        public FEnemyCombatConfig CombatConfig => Config;
        public EEnemyState State { get; private set; } = EEnemyState.Normal;
        public bool IsStunned(float Time) => Time < StunnedUntil;
        public float PlanarSpeed { get; private set; }
        public BossDetourState BossDetour { get; } = new BossDetourState();
        private bool bBossApproaching;
        private float BossApproachSpeed;
        private Vector3 BossApproachDirection;
        private bool bHitCharacterThisMove;
        private Vector3 CharacterHitPoint;

        public event Action<int> AttackRequested;

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();

            PatrolA = transform.position;
            PatrolB = PatrolPointB != null ? PatrolPointB.position : PatrolA;
        }

        [Tooltip("일반몹 정찰 B 지점 (씬 배치 데이터). A 지점은 배치 위치. 비우면 제자리 대기.")]
        [SerializeField] private Transform PatrolPointB;
        private const float PatrolArriveDistance = 0.3f;
        private const float PatrolOffPathDistance = 0.5f;
        private Vector3 PatrolA;
        private Vector3 PatrolB;
        private bool bPatrolToB = true;
        private UnityEngine.AI.NavMeshPath Path;
        private readonly Vector3[] PathCorners = new Vector3[16];
        private float NextPathTime;
        private Vector3 Waypoint;

        public Vector3 PatrolStart => PatrolA;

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
                NextPathTime = 0f;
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
                    return Vector3.zero;
                }

                bPatrolToB = !bPatrolToB;
                Goal = bPatrolToB ? PatrolB : PatrolA;
            }

            return MoveAlong(SteerDirection(Goal, Time), Config.Mob.PatrolSpeed, DeltaTime);
        }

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

        public MobRuleState Mob { get; } = new MobRuleState();
        public event Action FullHealRequested;
        private Transform RangedChaseTarget;

        public void SetRangedChaseTarget(Transform Shooter) => RangedChaseTarget = Shooter;

        public void SetState(EEnemyState NewState)
        {
            if (Config.bUsesMobRules)
            {
                if (NewState == EEnemyState.Dead) MobRules.ApplyDeath(Mob);
                else if (NewState == EEnemyState.Normal)
                {
                    Mob.Reset();
                    bPatrolToB = true;
                    RangedChaseTarget = null;
                }
            }

            State = NewState;
            if (NewState != EEnemyState.Normal)
            {
                Playback?.Cancel();
            }
        }

        public void Stagger(float Time, float Duration)
        {
            Playback?.Cancel();
            StunnedUntil = Time + Duration;
            NextAttackAllowedTime = Mathf.Max(NextAttackAllowedTime, StunnedUntil + Config.AttackCooldown * 0.5f);
        }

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

        public bool IsKnockedBack(float Time) => KnockbackMotion.IsActive(KnockbackDistance, Config.KnockbackDuration, Time - KnockbackStartTime);

        public void Tick(float Time, float DeltaTime, Transform Target)
        {
            if (Controller == null || !Controller.enabled || DeltaTime <= 0f)
            {
                return;
            }

            Vector3 Motion = Vector3.zero;
            PlanarSpeed = 0f;
            bBossApproaching = false;

            bool bCanAct = State == EEnemyState.Normal && Time >= StunnedUntil && (Playback == null || !Playback.bIsPlaying);
            if (Config.bUsesBossRules)
            {
                if (State == EEnemyState.Normal)
                {
                    Motion = Time >= StunnedUntil ? TickBoss(Time, DeltaTime, Target) : BossStaggerMotion(Time);
                    if (Arena != null)
                    {
                        Motion = Arena.ClampMotion(transform.position, Motion);
                    }
                }
            }
            else if (Config.bUsesMobRules)
            {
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
            Vector3 BeforeMove = transform.position;
            bHitCharacterThisMove = false;
            Controller.Move(Motion);
            if (Config.bUsesBossRules)
            {
                ReportBossMotion(BeforeMove, Time, DeltaTime);
            }

            AnimatorDriver?.SetSpeed(Config.MoveSpeed > 0f ? PlanarSpeed / Config.MoveSpeed : 0f, DeltaTime);
        }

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
                return LungeMotion(Nearest, DeltaTime);
            }

            if (Mob.State == EEnemyState.Bowing)
            {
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
                if (GoalDistance > Cfg.StopDistance)
                {
                    return MoveAlong(SteerDirection(Goal.position, Time), Cfg.MoveSpeed, DeltaTime);
                }
            }

            Vector3 Direction = ToGoal / GoalDistance;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Direction, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);

            if (Decision.Action == EMobAction.Attack)
            {
                AttackRequested?.Invoke(Decision.AttackIndex);
            }

            return Vector3.zero;
        }

        public BossRuleState Boss { get; } = new BossRuleState();

        public void ResetBoss()
        {
            Boss.Reset();
            BossDetour.Reset();
            bBossStaggerPushing = false;
        }

        private void ReportBossMotion(Vector3 BeforeMove, float Time, float DeltaTime)
        {
            Vector3 Moved = transform.position - BeforeMove;
            Moved.y = 0f;
            float SideHint = 0f;
            if (bHitCharacterThisMove)
            {
                Vector3 ToHit = CharacterHitPoint - BeforeMove;
                SideHint = BossDetourRules.SideHint(BossApproachDirection.x, BossApproachDirection.z, ToHit.x, ToHit.z);
            }

            BossDetourRules.ReportMotion(BossDetour, Config.Boss, bBossApproaching, bHitCharacterThisMove, BossApproachSpeed, Moved.magnitude / DeltaTime, SideHint, Time);
        }

        private void OnControllerColliderHit(ControllerColliderHit Hit)
        {
            if (Hit.collider is CharacterController Other && Other != Controller)
            {
                bHitCharacterThisMove = true;
                CharacterHitPoint = Hit.point;
            }
        }

        [Tooltip("보스 전투 구역 (씬의 BossArena). 전투 전 대기를 쓰는 보스는 반드시 연결한다.")]
        [SerializeField] private BossArena Arena;
        public BossArena BossArena => Arena;

        public float BossHealthRatio { get; set; } = 1f;
        public event Action<EBossPhaseEvent> BossPhaseChanged;

        private Vector3 TickBoss(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            if (BossRules.IsWaitingForEngage(Boss, Cfg.Boss))
            {
                return Vector3.zero;
            }

            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);

            EBossPhaseEvent PhaseEvent = BossRules.TickPhase(Boss, Cfg.Boss, BossHealthRatio, bAttackPlaying, false, Time);
            if (PhaseEvent != EBossPhaseEvent.None)
            {
                BossPhaseChanged?.Invoke(PhaseEvent);
            }

            int AttackIndex = BossRules.TickAttack(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value, Time, UnityEngine.Random.value);
            int EntryIndex = BossRules.TickEntryLunge(Boss, Cfg.Boss, Cfg.Attacks, Distance, bAttackPlaying || AttackIndex >= 0, UnityEngine.Random.value, UnityEngine.Random.value, Time);
            if (AttackIndex < 0)
            {
                AttackIndex = EntryIndex;
            }

            if (bAttackPlaying)
            {
                return bIsBossMoving ? BossMoveMotion(Time, DeltaTime) : LungeMotion(Distance, DeltaTime);
            }

            if (Boss.bPhaseTransitioning || Target == null || Distance < 0.01f)
            {
                return Vector3.zero;
            }

            if (AttackIndex >= 0)
            {
                BeginBossMove(Cfg.GetAttack(AttackIndex), ToTarget, Distance);
                AttackRequested?.Invoke(AttackIndex);
                return Vector3.zero;
            }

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
