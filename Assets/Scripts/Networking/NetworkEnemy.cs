using ProjectEXO.Combat.Data;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    [RequireComponent(typeof(EnemyBrain))]
    [RequireComponent(typeof(EnemyAttackPlayback))]
    [RequireComponent(typeof(EnemyAnimatorDriver))]
    public sealed partial class NetworkEnemy : NetworkBehaviour
    {
        // 상모처럼 접촉마다 번호를 쓰는 공격은 한 행동에 번호가 여럿 필요하다
        private const int RecentAttackCapacity = 64;
        public const long NoMarkOwner = -1;

        public static readonly MarkCooldownTracker SharedMarkCooldowns = new MarkCooldownTracker();

        public static readonly List<NetworkEnemy> Registry = new List<NetworkEnemy>(16);

        [SerializeField] private EnemyBrain Brain;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private NetworkAnimator NetAnimator;
        [SerializeField] private LockOnTarget LockTarget;
        [SerializeField] private Collider HurtCollider;
        [SerializeField] private CharacterController Controller;
        [SerializeField] private int CheckpointIndexOnDeath = -1;

        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> Posture = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> StateValue = new NetworkVariable<byte>((byte)EEnemyState.Normal, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<long> MarkOwner = new NetworkVariable<long>(NoMarkOwner, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> MarkExpireServerTime = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<sbyte> WeakPointBone = new NetworkVariable<sbyte>(WeakPointRules.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly HashSet<ulong> ProcessedMeleeHits = new HashSet<ulong>();
        private readonly HashSet<ulong> ProcessedIncoming = new HashSet<ulong>();
        private readonly Dictionary<uint, FRecentAttack> RecentAttacks = new Dictionary<uint, FRecentAttack>(RecentAttackCapacity);
        private readonly HashSet<ulong> ServerGuardBlockedGroups = new HashSet<ulong>();
        private readonly Queue<uint> RecentAttackOrder = new Queue<uint>(RecentAttackCapacity);
        private readonly List<NetworkPlayer> PlayerCache = new List<NetworkPlayer>(2);
        private readonly List<IBackAttackKillPresenter> BackAttackKillPresenters = new List<IBackAttackKillPresenter>(1);
        private readonly List<IKillFinisherPresenter> KillFinisherPresenters = new List<IKillFinisherPresenter>(1);
        private NetworkPlayer ServerLastAttacker;

        private EnemyRuleState Rules;
        private readonly EmberTracker Embers = new EmberTracker();

        private uint NextInstanceId = 1;

        public FEnemyCombatConfig Config => Brain != null ? Brain.CombatConfig : null;
        public EEnemyState State => (EEnemyState)StateValue.Value;
        public float LastDamageApplied { get; private set; }

        public bool LastBackAttack { get; private set; }
        public EMarkOutcome LastMarkOutcome { get; private set; }
        public FHitImpact LastImpactApplied { get; private set; }
        public EnemyRuleState HostRules => Rules;
        public EmberTracker HostEmbers => Embers;
        public bool LastWeakPointHit { get; private set; }
        public bool bHasMark => MarkOwner.Value != NoMarkOwner;
        public float MarkDuration => Config != null ? Config.Rules.MarkDuration : 0f;

        public float MarkRemainingSeconds
        {
            get
            {
                if (!bHasMark || NetworkManager == null)
                {
                    return 0f;
                }

                return Mathf.Max(0f, MarkExpireServerTime.Value - NetworkManager.ServerTime.TimeAsFloat);
            }
        }

        private EnemyWeakPoint WeakPointView;
        private BossAttackPauseCheat AttackPause;
        private float WeakPointCycleElapsed;
        private NetworkPlayer LocalPlayer;

        private void Reset()
        {
            Brain = GetComponent<EnemyBrain>();
            Playback = GetComponent<EnemyAttackPlayback>();
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            NetAnimator = GetComponent<NetworkAnimator>();
            LockTarget = GetComponent<LockOnTarget>();
            Controller = GetComponent<CharacterController>();
        }

        public override void OnNetworkSpawn()
        {
            if (!Registry.Contains(this))
            {
                Registry.Add(this);
            }

            if (NetAnimator != null)
            {
                AnimatorDriver.SetTriggerSink(new NetworkAnimatorTriggerSink(NetAnimator));
            }

            StateValue.OnValueChanged += OnStateChanged;
            TryGetComponent(out DeathDissolve);
            ApplyStateVisuals((EEnemyState)StateValue.Value);
            // 이미 죽은 보스를 나중에 받은 피어는 분해를 다시 보지 않고 바로 사라진 상태로 둔다
            if (DeathDissolve != null && State == EEnemyState.Dead) DeathDissolve.CompleteImmediately();

            TryGetComponent(out Feedback);
            TryGetComponent(out AttackPause);
            Health.OnValueChanged += OnHealthChangedForFeedback;
            if (TryGetComponent(out Intro))
            {
                Intro.SkipRequested += OnIntroSkipRequestedLocally;
                Intro.Revealed += OnIntroRevealed;
            }
            HookPhaseSkip(Config.bUsesBossRules);
            if (TryGetComponent(out WeakPointView))
            {
                WeakPointView.Configure(Config.WeakPoint, transform);
                WeakPointBone.OnValueChanged += OnWeakPointBoneChanged;
                WeakPointView.SetActive(WeakPointBone.Value);
            }

            if (IsServer)
            {
                FEnemyCombatConfig Cfg = Config;
                Rules = new EnemyRuleState(Cfg.MaxPosture, Cfg.bUsesPosture);
                Embers.Reset();
                Health.Value = Cfg.MaxHealth;
                Posture.Value = Rules.Posture;
                StateValue.Value = (byte)ServerInitialState;
                MarkOwner.Value = NoMarkOwner;
                Brain.AttackRequested += OnAttackRequested;
                Brain.FullHealRequested += OnFullHealRequested;
                Brain.BossPhaseChanged += OnBossPhaseChanged;
                Brain.BossSummonRequested += OnBossSummonRequested;
                Playback.ProjectileRequested += ServerOnProjectileRequested;
                BossSpawnRotation = transform.rotation;
                LastBowCycle = Cfg.Mob.BowPeriod > 0f ? (int)(Time.time / Cfg.Mob.BowPeriod) : 0;
            }

            ApplyArenaLock(State);
            ApplyStatePresentation(State);
            if (Feedback != null) Feedback.SyncState(State);
            GetComponentsInChildren(true, BackAttackKillPresenters);
            GetComponentsInChildren(true, KillFinisherPresenters);
        }

        public override void OnNetworkDespawn()
        {
            Registry.Remove(this);
            StateValue.OnValueChanged -= OnStateChanged;
            Health.OnValueChanged -= OnHealthChangedForFeedback;
            if (WeakPointView != null)
            {
                WeakPointBone.OnValueChanged -= OnWeakPointBoneChanged;
                WeakPointView.SetActive(WeakPointRules.None);
            }
            if (Intro != null)
            {
                Intro.SkipRequested -= OnIntroSkipRequestedLocally;
                Intro.Revealed -= OnIntroRevealed;
                Intro.SetRunning(false);
            }
            HookPhaseSkip(false);
            ApplyArenaLock(EEnemyState.Dead);
            if (IsServer && Brain != null)
            {
                Brain.AttackRequested -= OnAttackRequested;
                Brain.FullHealRequested -= OnFullHealRequested;
                Brain.BossPhaseChanged -= OnBossPhaseChanged;
                Brain.BossSummonRequested -= OnBossSummonRequested;
                Playback.ProjectileRequested -= ServerOnProjectileRequested;
            }

            DismissLocalSpirit();
        }

        public override void OnDestroy()
        {
            Registry.Remove(this);
            base.OnDestroy();
        }

        private void Update()
        {
            if (!IsSpawned)
            {
                return;
            }

            float Now = Time.time;
            Playback.Tick(Now);

            if (WeakPointView != null && WeakPointBone.Value != WeakPointRules.None)
            {
                WeakPointView.SetLocalVisible(LocalPlayerHoldsBow());
            }

            if (IsServer && State == EEnemyState.Dead && Config.bUsesMobRules)
            {
                ServerTickMobCorpse(Now);
            }

            if (IsServer)
            {
                ServerTickWeakPoint();
            }

            if (IsServer && State != EEnemyState.Dead)
            {
                ServerTickRules(Now);
                ServerTickSummon(Now);

                if (Config.bUsesMobRules && Config.Mob.BowPeriod > 0f && !bTutorialActive)
                {
                    int BowCycle = (int)(Now / Config.Mob.BowPeriod);
                    if (BowCycle != LastBowCycle)
                    {
                        LastBowCycle = BowCycle;
                        MobRules.TryStartBow(Brain.Mob, Config.Mob, Now);
                    }
                }

                NetworkSessionGate Gate = NetworkSessionGate.Instance;
                bool bCanAct = Gate != null && Gate.bIsStarted;
                if (Config.bUsesBossRules && BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss))
                {
                    ServerTickBossPreFight(bCanAct);
                }

                if (Config.bUsesBossRules)
                {
                    ServerTickPhaseStage(Now);
                }

                bool bAttacksPaused = AttackPause != null && AttackPause.bAttacksPaused;
                Transform Target = !bCanAct || bAttacksPaused ? null : Config.bUsesBossRules ? ServerSelectBossTarget() : Config.bUsesMobRules ? (bTutorialActive ? ServerTickTutorialMob(Now) : ServerSelectMobTarget()) : FindNearestAlivePlayer();
                ServerCurrentTarget = Target;
                Brain.BossHealthRatio = Config.MaxHealth > 0f ? Health.Value / Config.MaxHealth : 0f;
                Brain.Tick(Now, Time.deltaTime, Target);

                if (Config.bUsesMobRules && State != EEnemyState.Dead && StateValue.Value != (byte)Brain.Mob.State)
                {
                    StateValue.Value = (byte)Brain.Mob.State;
                }
            }
        }

        private void ServerTickRules(float Now)
        {
            if (Rules == null)
            {
                return;
            }

            FCoopRuleConfig RuleCfg = Config.Rules;
            FRuleTickEvents Events = CoopMarkRules.Tick(Rules, RuleCfg, Now);
            if (Events.bMarkExpired)
            {
                MarkOwner.Value = NoMarkOwner;
            }

            if (Events.bGroggyEnded)
            {
                StateValue.Value = (byte)EEnemyState.Normal;
                Posture.Value = Rules.Posture;
                Brain.SetState(EEnemyState.Normal);
                MarkOwner.Value = NoMarkOwner;
            }

            int Ticks = Embers.Tick(Now, RuleCfg);
            for (int I = 0; I < Ticks && State != EEnemyState.Dead; I++)
            {
                float TickDamage = Embers.ComputeTickDamage(RuleCfg, CoopMarkRules.GetStateMultiplier(Rules, RuleCfg));
                ServerApplyHpDamage(TickDamage, Embers.IgniterId);
            }
        }

        private void OnAttackRequested(int AttackIndex)
        {
            PlayAttackRpc(AttackIndex, ReserveAttackInstance(AttackIndex));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PlayAttackRpc(int AttackIndex, uint InstanceId)
        {
            Playback.Play(Config.GetAttack(AttackIndex), InstanceId, Time.time);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StaggerRpc()
        {
            Playback.Cancel();
            AnimatorDriver.PlayHit();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EnterGroggyRpc()
        {
            Playback.Cancel();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HitReactRpc()
        {
            AnimatorDriver.PlayHit();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BackAttackKillRpc(NetworkObjectReference AttackerRef)
        {
            Transform AttackerTransform = AttackerRef.TryGet(out NetworkObject AttackerObject) ? AttackerObject.transform : null;
            for (int I = 0; I < BackAttackKillPresenters.Count; I++)
            {
                BackAttackKillPresenters[I].PlayBackAttackKill(transform, AttackerTransform);
            }
        }

        private void OnFullHealRequested()
        {
            Health.Value = Config.MaxHealth;
        }

        private int LastBowCycle;

        public void ServerResolveIncomingAttack(NetworkPlayer Victim, in FIncomingAttackReportMessage Msg)
        {
            if (!IsServer || Victim == null || (AttackPause != null && AttackPause.bAttacksPaused))
            {
                return;
            }

            ulong Key = ((ulong)Victim.OwnerClientId << 32) | Msg.AttackInstanceId;
            if (!ProcessedIncoming.Add(Key))
            {
                return;
            }

            if (!RecentAttacks.TryGetValue(Msg.AttackInstanceId, out FRecentAttack Recent))
            {
                return;
            }

            int AttackIndex = Recent.AttackIndex;
            FEnemyAttackDefinition Attack = Config.GetAttack(AttackIndex);
            Attack.DecodeInstance((int)(Msg.AttackInstanceId - Recent.FirstInstanceId), out int HitIndex, out int Part);
            EIncomingAttackResult Result = (EIncomingAttackResult)Msg.Result;
            bool bFirstContactBlock = false;
            if (Result == EIncomingAttackResult.Guarded && !Attack.bGuardable)
            {
                ulong GroupKey = ((ulong)Victim.OwnerClientId << 32) | Recent.FirstInstanceId;
                bFirstContactBlock = Attack.bGuardBlocksFirstContact && ServerGuardBlockedGroups.Add(GroupKey);
            }

            if ((Result == EIncomingAttackResult.Parried && !Attack.IsHitParryable(HitIndex)) || (Result == EIncomingAttackResult.Guarded && !Attack.bGuardable && !bFirstContactBlock))
            {
                Result = EIncomingAttackResult.Hit;
            }

            if (Attack.bIsRanged && !Attack.bPierce)
            {
                ServerEndProjectile(Msg.AttackInstanceId, Result == EIncomingAttackResult.Hit ? Victim.NetworkObject : default(NetworkObjectReference));
            }

            if (bFirstContactBlock)
            {
                return;
            }

            float AttackDamage = Attack.GetPartDamage(Part) * (Config.bUsesBossRules && !Attack.bIgnoresPhasePower ? BossRules.GetAttackPowerMultiplier(Brain.Boss, Config.Boss) : 1f) * TutorialDamageScale;

            switch (Result)
            {
                case EIncomingAttackResult.Hit:
                    Victim.ServerApplyDamage(ParryRules.ResolveIncomingDamage(Result, AttackDamage), this);
                    break;
                case EIncomingAttackResult.Guarded:
                    FPlayerCombatConfig VictimConfig = Victim.CombatController != null ? Victim.CombatController.CombatConfig : null;
                    if (VictimConfig != null)
                    {
                        Victim.ServerApplyDamage(GuardReleaseRules.ResolveGuardedDamage(Attack.GuardBreakStun, AttackDamage, Attack.StaminaDamage, Msg.GuardStamina, VictimConfig.GuardStaminaPerDamage, out _), this);
                    }
                    break;
                case EIncomingAttackResult.Parried:
                    if (State == EEnemyState.Normal && !Attack.bIsRanged && Config.ParriedStaggerDuration > 0f && !Config.IsSpiritAttack(AttackIndex))
                    {
                        Brain.Stagger(Time.time, Config.ParriedStaggerDuration);
                        StaggerRpc();
                    }
                    break;
                case EIncomingAttackResult.Dodged:
                    break;
            }
        }

        private readonly struct FRecentAttack
        {
            public readonly int AttackIndex;
            public readonly uint FirstInstanceId;

            public FRecentAttack(int InAttackIndex, uint InFirstInstanceId)
            {
                AttackIndex = InAttackIndex;
                FirstInstanceId = InFirstInstanceId;
            }
        }

        private void RememberAttack(uint InstanceId, int AttackIndex, uint FirstInstanceId)
        {
            if (RecentAttackOrder.Count >= RecentAttackCapacity)
            {
                RecentAttacks.Remove(RecentAttackOrder.Dequeue());
            }

            RecentAttacks[InstanceId] = new FRecentAttack(AttackIndex, FirstInstanceId);
            RecentAttackOrder.Enqueue(InstanceId);
        }
    }
}
