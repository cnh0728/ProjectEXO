using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 호스트에서만 Tick한다. 네트워크를 모르고, 실제 재생과 전파는 호출자가 한다.
    // 공격 애니메이션은 제자리이고 이동은 CharacterController로만 한다 (Networking/README §3).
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

            // B가 자식이어도 따라 움직이지 않게 월드 좌표로 잡아 둔다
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

        // NavMesh가 없거나 경로를 못 구하면 직선 (개발자 선택 "NavMesh 경로 + 기존 이동").
        private Vector3 SteerDirection(Vector3 Destination, float Time)
        {
            if (Time >= NextPathTime)
            {
                NextPathTime = Time + Config.PathRefreshSeconds;
                Waypoint = Destination;
                Path ??= new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.CalculatePath(transform.position, Destination, UnityEngine.AI.NavMesh.AllAreas, Path)
                    && Path.status != UnityEngine.AI.NavMeshPathStatus.PathInvalid)
                {
                    Waypoint = PickWaypoint(PathCorners, Path.GetCornersNonAlloc(PathCorners), transform.position, Destination, PatrolArriveDistance);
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

        // 이미 도착 거리 안인 모서리를 고르면 아래 도착 처리가 목적지로 직진시켜, 모서리 옆 장애물에 계속 부딪친다
        public static Vector3 PickWaypoint(Vector3[] Corners, int Count, Vector3 Position, Vector3 Destination, float ArriveDistance)
        {
            for (int I = 1; I < Count; I++)
            {
                Vector3 To = Corners[I] - Position;
                To.y = 0f;
                if (To.sqrMagnitude >= ArriveDistance * ArriveDistance)
                {
                    return Corners[I];
                }
            }

            return Destination;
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

        // 호스트가 플레이어마다 부른다. 앉은 플레이어는 낮은 높이로 선을 그어 낮은 엄폐물이 사이에 있으면 가려지게 한다 (기획안 3-1 낮은 엄폐물 판정).
        public bool CanDetectPlayer(Transform Target, bool bCrouching, float PlayerPlanarSpeed)
        {
            FEnemyCombatConfig Cfg = Config;
            float Distance = PlanarDistance(Target, out Vector3 ToTarget);
            if (Target == null)
            {
                return false;
            }

            float Angle = Vector3.Angle(transform.forward, ToTarget);
            switch (StealthRules.Classify(Cfg.Mob, Distance, Angle, bCrouching, PlayerPlanarSpeed))
            {
                case EStealthSight.Detected:
                    return true;
                case EStealthSight.NotDetected:
                    return false;
            }

            float EyeHeight = bCrouching ? Cfg.Mob.CrouchSightHeight : Cfg.EyeHeight;
            float TargetHeight = bCrouching ? Cfg.Mob.CrouchSightHeight : Cfg.EyeHeight;
            Vector3 Eye = transform.position + Vector3.up * EyeHeight;
            Vector3 TargetPoint = Target.position + Vector3.up * TargetHeight;
            return !Physics.Linecast(Eye, TargetPoint, out RaycastHit Hit, Cfg.SightBlockerMask, QueryTriggerInteraction.Ignore) || Hit.transform.root == Target.root;
        }

        private static float PlanarLength(Vector3 V)
        {
            V.y = 0f;
            return V.magnitude;
        }

        public MobRuleState Mob { get; } = new MobRuleState();
        // 호스트가 Tick 전에 채운다: 지금 타겟이 이 몹이 감지한 플레이어인지
        public bool bMobTargetDetected { get; set; }
        private Vector3 InvestigateDestination;
        private Vector3 InvestigateFacing;

        public bool HearSound(Vector3 SoundPosition, Vector3 ArrivalOffset, float Time)
        {
            if (!Config.bUsesMobRules || State == EEnemyState.Dead || !MobRules.HearSound(Mob, Config.Mob, Time))
            {
                return false;
            }

            InvestigateDestination = ReachablePoint(SoundPosition + ArrivalOffset);
            ArrivalOffset.y = 0f;
            InvestigateFacing = ArrivalOffset;
            NextPathTime = 0f;
            return true;
        }

        // 금천 건너편처럼 갈 수 없는 곳이면 갈 수 있는 가장 가까운 지점 (기획안 3-1). NavMesh가 없으면 그 자리 그대로(직선 이동).
        private Vector3 ReachablePoint(Vector3 Destination)
        {
            if (UnityEngine.AI.NavMesh.SamplePosition(Destination, out UnityEngine.AI.NavMeshHit Hit, Config.Mob.BellHearRange, UnityEngine.AI.NavMesh.AllAreas))
            {
                Destination = Hit.position;
            }

            Path ??= new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.CalculatePath(transform.position, Destination, UnityEngine.AI.NavMesh.AllAreas, Path)
                && Path.status == UnityEngine.AI.NavMeshPathStatus.PathPartial)
            {
                int Count = Path.GetCornersNonAlloc(PathCorners);
                if (Count > 0)
                {
                    Destination = PathCorners[Count - 1];
                }
            }

            return Destination;
        }

        private Vector3 InvestigateMotion(in FMobDecision Decision, float Time, float DeltaTime)
        {
            if (Decision.Action == EMobAction.Investigate)
            {
                return MoveAlong(SteerDirection(InvestigateDestination, Time), Config.Mob.InvestigateSpeed, DeltaTime);
            }

            Vector3 Face = Mob.InvestigatePhase == EMobInvestigatePhase.Turn ? InvestigateDestination - transform.position : InvestigateFacing;
            Face.y = 0f;
            if (Face.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Face, Vector3.up), Config.RotationSpeedDegrees * DeltaTime);
            }

            return Vector3.zero;
        }

        private void UpdateInvestigatePose()
        {
            int Pose = Mob.State != EEnemyState.Investigate ? EnemyAnimatorDriver.InvestigatePoseNone
                : Mob.InvestigatePhase == EMobInvestigatePhase.Turn ? EnemyAnimatorDriver.InvestigatePoseTurn
                : Mob.InvestigatePhase == EMobInvestigatePhase.LookAround ? EnemyAnimatorDriver.InvestigatePoseLook
                : EnemyAnimatorDriver.InvestigatePoseNone;
            AnimatorDriver?.SetInvestigatePose(Pose);
        }
        public event Action FullHealRequested;
        private Transform RangedChaseTarget;

        public void SetRangedChaseTarget(Transform Shooter) => RangedChaseTarget = Shooter;

        public void SetState(EEnemyState NewState)
        {
            if (Config.bUsesMobRules)
            {
                AnimatorDriver?.SetInvestigatePose(EnemyAnimatorDriver.InvestigatePoseNone);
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
                BossRules.InterruptAction(Boss);
            }
        }

        public void Stagger(float Time, float Duration)
        {
            Playback?.Cancel();
            BossRules.InterruptAction(Boss);
            StunnedUntil = Time + Duration;
            NextAttackAllowedTime = Mathf.Max(NextAttackAllowedTime, StunnedUntil + Config.AttackCooldown * 0.5f);
        }

        // 진행 중인 공격·행동은 끊지 않고 이동만 더한다. 새 넉백이 오면 이전 것을 덮어쓴다 (DEC-051).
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
            // The host may tick before its art scene (the floor) finishes loading; gravity then drops every enemy through the world.
            if (Controller == null || !Controller.enabled || DeltaTime <= 0f || !LevelSceneLoader.bAllReady)
            {
                return;
            }

            Vector3 Motion = Vector3.zero;
            PlanarSpeed = 0f;
            BossStrafeAnim = 0f;
            bBossApproaching = false;

            bool bCanAct = State == EEnemyState.Normal && Time >= StunnedUntil && (Playback == null || !Playback.bIsPlaying);
            if (Config.bUsesBossRules)
            {
                if (State == EEnemyState.Normal)
                {
                    // 보스는 전투 이탈이 없다 (기획안 3-2)
                    Motion = Time >= StunnedUntil ? TickBoss(Time, DeltaTime, Target) : BossStaggerMotion(Time);
                    BossArena CurrentArena = BossArena;
                    if (CurrentArena != null)
                    {
                        Motion = CurrentArena.ClampMotion(transform.position, Motion);
                    }
                }
            }
            else if (Config.bUsesMobRules)
            {
                if (State != EEnemyState.Dead && Time >= StunnedUntil)
                {
                    Motion = bRunScripted ? TickScripted(Time, DeltaTime) : TickMob(Time, DeltaTime, Target);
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

            // 넉백은 상태(그로기·경직 포함)와 무관하게 이동에 더한다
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
            AnimatorDriver?.SetStrafe(BossStrafeAnim, DeltaTime);
        }

        private Vector3 TickMob(float Time, float DeltaTime, Transform Target)
        {
            FEnemyCombatConfig Cfg = Config;
            bool bAttackPlaying = Playback != null && Playback.bIsPlaying;
            float Nearest = PlanarDistance(Target, out Vector3 ToTarget);
            float ShooterDistance = PlanarDistance(RangedChaseTarget, out Vector3 ToShooter);
            bool bArrived = Mob.State == EEnemyState.Investigate && PlanarLength(InvestigateDestination - transform.position) < PatrolArriveDistance;
            FMobSenses Senses = new FMobSenses(Target != null && bMobTargetDetected, Nearest, ShooterDistance, bAttackPlaying, UnityEngine.Random.value, UnityEngine.Random.value, bArrived);
            FMobDecision Decision = MobRules.Tick(Mob, Cfg.Mob, Cfg.Attacks, in Senses, Time);
            UpdateInvestigatePose();

            if (Decision.bHealFull)
            {
                RangedChaseTarget = null;
                FullHealRequested?.Invoke();
            }

            if (bAttackPlaying)
            {
                return LungeMotion(Time, Nearest, DeltaTime);
            }

            if (Mob.State == EEnemyState.Bowing)
            {
                // 씬에 기준점이 없으면 보던 방향 그대로 절한다
                BowFocusPoint Focus = BowFocusPoint.Current;
                Vector3 ToFocus = Focus != null ? Focus.transform.position - transform.position : Vector3.zero;
                ToFocus.y = 0f;
                if (ToFocus.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ToFocus, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);
                }

                return Vector3.zero;
            }

            if (Mob.State == EEnemyState.Investigate)
            {
                return InvestigateMotion(in Decision, Time, DeltaTime);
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

            // 전투 중에는 타겟을 향해 돈다 — 등 뒤 피격 후 돌아섬(R04)을 겸한다
            Vector3 Direction = ToGoal / GoalDistance;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Direction, Vector3.up), Cfg.RotationSpeedDegrees * DeltaTime);

            if (Decision.Action == EMobAction.Attack)
            {
                AttackRequested?.Invoke(Decision.AttackIndex);
            }

            return Vector3.zero;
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

        private Vector3 LungeMotion(float Time, float TargetDistance, float DeltaTime)
        {
            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            if (Attack == null || Attack.LungeDistance <= 0f || TargetDistance <= Config.StopDistance)
            {
                return Vector3.zero;
            }

            // 곡선이 있으면 클립의 몸 이동과 같은 때에 나가 예비 동작·빈틈에서 제자리 미끄러짐이 없다
            if (Attack.bHasLungeCurve)
            {
                return transform.forward * Attack.GetLungeStep(Playback.GetElapsed(Time), DeltaTime);
            }

            if (Attack.StrikeDuration <= 0f || Playback.Phase != EEnemyAttackPhase.Active)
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
