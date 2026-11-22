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
    public sealed class NetworkEnemy : NetworkBehaviour
    {
        private const int RecentAttackCapacity = 16;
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
        private readonly Dictionary<uint, int> RecentAttacks = new Dictionary<uint, int>(RecentAttackCapacity);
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
            ApplyStateVisuals((EEnemyState)StateValue.Value);

            TryGetComponent(out Feedback);
            TryGetComponent(out AttackPause);
            Health.OnValueChanged += OnHealthChangedForFeedback;
            if (TryGetComponent(out Intro)) Intro.SkipRequested += OnIntroSkipRequestedLocally;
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
                Intro.SetRunning(false);
            }
            ApplyArenaLock(EEnemyState.Dead);
            if (IsServer && Brain != null)
            {
                Brain.AttackRequested -= OnAttackRequested;
                Brain.FullHealRequested -= OnFullHealRequested;
                Brain.BossPhaseChanged -= OnBossPhaseChanged;
            }
        }

        private void OnBossPhaseChanged(EBossPhaseEvent PhaseEvent)
        {
            if (PhaseEvent == EBossPhaseEvent.TransitionStarted)
            {
                StateValue.Value = (byte)EEnemyState.PhaseChange;
            }
            else if (PhaseEvent == EBossPhaseEvent.TransitionEnded && State == EEnemyState.PhaseChange)
            {
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private bool bBossInvulnerable => Config.bUsesBossRules && (Brain.Boss.bPhaseTransitioning || BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss));

        private EEnemyState ServerInitialState => Config.bUsesBossRules && Config.Boss.bWaitsForEngage ? EEnemyState.PreFight : EEnemyState.Normal;

        private bool bWarnedMissingArena;
        private Quaternion BossSpawnRotation = Quaternion.identity;

        private void ServerTickBossPreFight(bool bSessionStarted)
        {
            if (IntroState.bRunning)
            {
                ServerTickIntroTurn();
                bool bSkip = bIntroSkipRequested;
                bIntroSkipRequested = false;
                if (BossIntroRules.Tick(IntroState, Intro != null ? Intro.Config : null, Time.time, bSkip) && BossRules.Engage(Brain.Boss))
                {
                    StateValue.Value = (byte)EEnemyState.Normal;
                }

                return;
            }

            if (State != EEnemyState.PreFight)
            {
                StateValue.Value = (byte)EEnemyState.PreFight;
            }

            if (!bSessionStarted)
            {
                return;
            }

            BossArena Arena = Brain.BossArena;
            bool bUsesRadius = Config.Boss.EngageRadius > 0f;
            bool bEntered = Arena == null && !bUsesRadius;
            if (Arena == null && !bWarnedMissingArena)
            {
                bWarnedMissingArena = true;
                Debug.LogError($"[NetworkEnemy] {name}: 전투 전 대기를 쓰는 보스인데 EnemyBrain.Arena(전투 구역)가 비어 있어 바로 전투를 시작합니다.", this);
            }

            Vector3 TriggerDirection = Vector3.zero;
            if (Arena != null || bUsesRadius)
            {
                CollectAlivePlayers();
                for (int I = 0; I < PlayerCache.Count && !bEntered; I++)
                {
                    Vector3 PlayerPosition = PlayerCache[I].transform.position;
                    Vector3 ToPlayer = PlayerPosition - transform.position;
                    ToPlayer.y = 0f;
                    bEntered = BossRules.IsEngageConditionMet(Config.Boss, Arena != null && Arena.Contains(PlayerPosition), ToPlayer.magnitude);
                    if (bEntered) TriggerDirection = ToPlayer;
                }
            }

            if (!bEntered)
            {
                return;
            }

            if (Intro != null && Intro.Config != null && BossIntroRules.TryBegin(IntroState, Intro.Config, Time.time))
            {
                bIntroSkipRequested = false;
                IntroTurnFrom = transform.rotation;
                IntroTurnTo = TriggerDirection.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(TriggerDirection.normalized, Vector3.up) : transform.rotation;
                StateValue.Value = (byte)EEnemyState.Intro;
                return;
            }

            if (BossRules.Engage(Brain.Boss))
            {
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private BossIntroPlayer Intro;
        private readonly BossIntroState IntroState = new BossIntroState();
        private bool bIntroSkipRequested;
        private Quaternion IntroTurnFrom = Quaternion.identity;
        private Quaternion IntroTurnTo = Quaternion.identity;

        private void ServerTickIntroTurn()
        {
            float TurnSeconds = Intro != null && Intro.IntroData != null && Intro.IntroData.Presentation != null ? Intro.IntroData.Presentation.BossTurnSeconds : 0f;
            float Since = BossIntroRules.GetSinceBegin(IntroState, Time.time);
            if (TurnSeconds <= 0f || Since > TurnSeconds + Time.deltaTime)
            {
                return;
            }

            transform.rotation = Quaternion.Slerp(IntroTurnFrom, IntroTurnTo, BossIntroShotRules.EaseInOut(Since / TurnSeconds));
        }

        private void OnIntroSkipRequestedLocally()
        {
            if (IsSpawned && State == EEnemyState.Intro)
            {
                RequestSkipIntroRpc();
            }
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void RequestSkipIntroRpc()
        {
            if (IntroState.bRunning)
            {
                bIntroSkipRequested = true;
            }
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

                if (Config.bUsesMobRules && Config.Mob.BowPeriod > 0f)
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

                bool bAttacksPaused = AttackPause != null && AttackPause.bAttacksPaused;
                Transform Target = !bCanAct || bAttacksPaused ? null : Config.bUsesBossRules ? ServerSelectBossTarget() : FindNearestAlivePlayer();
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
                ServerApplyHpDamage(TickDamage);
            }
        }

        private void OnAttackRequested(int AttackIndex)
        {
            uint InstanceId = NextInstanceId;
            int Hits = Config.GetAttack(AttackIndex)?.Hits ?? 1;
            for (int I = 0; I < Hits; I++)
            {
                RememberAttack(NextInstanceId++, AttackIndex);
            }
            PlayAttackRpc(AttackIndex, InstanceId);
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
        private void DeathRpc(bool bHasKiller, NetworkObjectReference KillerRef)
        {
            Playback.Cancel();
            NetworkPlayer Killer = bHasKiller && KillerRef.TryGet(out NetworkObject KillerObject) ? KillerObject.GetComponent<NetworkPlayer>() : null;
            if (!TryPlayKillFinisher(Killer))
            {
                AnimatorDriver.PlayDeath();
            }
        }

        private bool TryPlayKillFinisher(NetworkPlayer Killer)
        {
            if (KillFinisherPresenters.Count == 0)
            {
                return false;
            }

            NetworkFinisherActor Actor = NetworkFinisherActor.TryCreate(Killer);
            bool bHandled = false;
            for (int I = 0; I < KillFinisherPresenters.Count; I++)
            {
                bHandled |= KillFinisherPresenters[I].TryPlayFinisher(Actor);
            }

            return bHandled;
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
        private float DeathTime;
        private bool bCorpseHidden;

        private void ServerTickMobCorpse(float Now)
        {
            FMobRuleConfig Mob = Config.Mob;
            float GoneAt = DeathTime + Mob.CorpseSeconds + Mob.DissolveSeconds;
            if (!bCorpseHidden && Now >= GoneAt)
            {
                bCorpseHidden = true;
                SetCorpseVisibleRpc(false);
            }

            if (Now < GoneAt + Mob.RespawnDelay)
            {
                return;
            }

            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && Brain.PlanarDistanceToPatrolPath(PlayerObject.transform.position) < Mob.RespawnClearDistance)
                {
                    return;
                }
            }

            ServerResetState();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SetCorpseVisibleRpc(bool bVisible)
        {
            GetComponentsInChildren(true, RendererCache);
            for (int I = 0; I < RendererCache.Count; I++)
            {
                RendererCache[I].enabled = bVisible;
            }
        }

        private readonly List<Renderer> RendererCache = new List<Renderer>(8);

        private void ServerApplyMobHitResult(NetworkPlayer Attacker, in FMobHitResult MobHit)
        {
            if (MobHit.bHealFull)
            {
                Health.Value = Config.MaxHealth;
                Brain.SetRangedChaseTarget(Attacker.transform);
            }

            if (MobHit.Reaction == EMobHitReaction.Hitstun || MobHit.Reaction == EMobHitReaction.GuardBreak)
            {
                HitReactRpc();
            }
        }

        public void ServerApplyMeleeHit(NetworkPlayer Attacker, in FMeleeHitReportMessage Msg)
        {
            if (!IsServer || State == EEnemyState.Dead || Attacker == null || Attacker.CombatController == null || Rules == null)
            {
                return;
            }

            ulong AttackerId = Attacker.OwnerClientId;
            ulong Key = (AttackerId << 32) | Msg.AttackInstanceId;
            if (!ProcessedMeleeHits.Add(Key))
            {
                return;
            }

            if (bBossInvulnerable)
            {
                return;
            }

            FPlayerCombatConfig AttackerConfig = Attacker.CombatController.CombatConfig;
            FCoopRuleConfig RuleCfg = Config.Rules;
            EPlayerSkill Skill = (EPlayerSkill)Msg.Skill;
            EFiveElement Element = Attacker.Element;
            float Now = Time.time;
            EPlayerSkill RuleSkill = Msg.bEmpowered ? EPlayerSkill.Counter : Skill;

            float Multiplier = ResolveMotionMultiplier(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, Msg.bMarkCondition, Msg.ChargePercent)
                               * (Msg.bEmpowered ? AttackerConfig.CounterMultiplier : 1f);
            Vector3 ToAttacker = Attacker.transform.position - transform.position;
            LastBackAttack = Skill == EPlayerSkill.HeavyAttack
                             && DamageFormula.IsBackAttack(transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z, AttackerConfig.BackAttackArcDegrees);
            if (LastBackAttack)
            {
                Multiplier *= Config.bUsesMobRules && Config.Mob.BackAttackMultiplier > 0f ? Config.Mob.BackAttackMultiplier : AttackerConfig.BackAttackMultiplier;
            }

            float OwnSkillBonus = Attacker.GetSkillDamageMultiplier(Skill) - 1f;
            float BonusRateSum = Msg.bEmpowered ? Mathf.Max(OwnSkillBonus, Attacker.GetSkillDamageMultiplier(EPlayerSkill.Counter) - 1f) : OwnSkillBonus;
            float StateMultiplier = CoopMarkRules.GetStateMultiplier(Rules, RuleCfg);
            FMobHitResult MobHit = new FMobHitResult(1f, EMobHitReaction.None);
            if (Config.bUsesMobRules)
            {
                MobHit = MobRules.OnHit(Brain.Mob, Config.Mob, new FMobHit(Skill, new Vector2(ToAttacker.x, ToAttacker.z).magnitude, Playback.bIsPlaying), Now);
                StateMultiplier *= MobHit.DamageMultiplier;
            }

            LastWeakPointHit = Skill == EPlayerSkill.Ranged && ServerIsWeakPointHit(Msg.Point);
            if (LastWeakPointHit)
            {
                Multiplier *= Config.WeakPoint.DamageMultiplier;
            }

            float Damage = DamageFormula.ComputeHpDamage(AttackerConfig.AttackPower, Multiplier, BonusRateSum, StateMultiplier);

            bool bMarkCondition = Msg.bMarkCondition || Msg.bEmpowered;
            if (Skill == EPlayerSkill.Ranged)
            {
                Embers.RegisterRangedHit(AttackerId, AttackerConfig.AttackPower, OwnSkillBonus, Now, RuleCfg);
            }

            bool bQualifiesForMark = Skill == EPlayerSkill.HeavyAttack ? LastBackAttack
                : Skill == EPlayerSkill.Ranged ? LastWeakPointHit
                : Msg.bMarkCondition;
            bQualifiesForMark |= Msg.bEmpowered;

            LastDamageApplied = Damage;
            ServerLastAttacker = Attacker;
            ServerApplyHpDamage(Damage);
            if (State == EEnemyState.Dead)
            {
                ServerSendHitPoint(in Msg, false);
                if (LastBackAttack)
                {
                    BackAttackKillRpc(Attacker.NetworkObject);
                }

                return;
            }

            if (LastWeakPointHit)
            {
                ServerPickWeakPoint(WeakPointBone.Value);
            }

            if (Config.bUsesMobRules)
            {
                ServerApplyMobHitResult(Attacker, in MobHit);
            }

            FHitImpact Impact = ResolveHitImpact(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, bMarkCondition, Msg.ChargePercent);
            LastImpactApplied = Impact;
            if (Impact.Knockback > 0f && !Config.bKnockbackImmune)
            {
                Brain.ApplyKnockback(transform.position - Attacker.transform.position, Impact.Knockback, Now);
            }

            if (Config.bUsesBossRules && State == EEnemyState.Normal)
            {
                BossRules.NotifyHit(Brain.Boss, Config.Boss, AttackerId, transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z);
            }

            if (Config.bUsesMobRules)
            {
                ServerSendHitPoint(in Msg, false);
                return;
            }

            if (CoopMarkRules.ApplyGroggyDamage(Rules, Impact.GroggyDamage, RuleCfg, Now))
            {
                Posture.Value = Rules.Posture;
                MarkOwner.Value = NoMarkOwner;
                ServerEnterGroggy();
                LastMarkOutcome = EMarkOutcome.IgnoredGroggy;
                ServerSendHitPoint(in Msg, false);
                return;
            }

            Posture.Value = Rules.Posture;

            FQualifiedHit Hit = new FQualifiedHit(AttackerId, RuleSkill, bQualifiesForMark, SajuRules.IsPrimarySkill(Element, RuleSkill));
            FMarkResult Result = CoopMarkRules.ProcessHit(Rules, SharedMarkCooldowns, in Hit, RuleCfg, Now);
            LastMarkOutcome = Result.Outcome;

            switch (Result.Outcome)
            {
                case EMarkOutcome.MarkPlaced:
                case EMarkOutcome.MarkRefreshed:
                    MarkExpireServerTime.Value = NetworkManager.ServerTime.TimeAsFloat + RuleCfg.MarkDuration;
                    MarkOwner.Value = (long)AttackerId;
                    break;
                case EMarkOutcome.CoopCompleted:
                    MarkOwner.Value = NoMarkOwner;
                    Posture.Value = Rules.Posture;
                    if (Result.bEnteredGroggy)
                    {
                        ServerEnterGroggy();
                    }
                    break;
            }

            ServerSendHitPoint(in Msg, Result.Outcome == EMarkOutcome.CoopCompleted);
        }

        private void ServerTickWeakPoint()
        {
            if (WeakPointView == null || Config.bUsesMobRules || !Config.WeakPoint.bEnabled)
            {
                return;
            }

            FWeakPointConfig WeakCfg = Config.WeakPoint;
            bool bRunning = WeakPointRules.IsShownInState(State) && !bBossInvulnerable && ServerAnyPlayerHoldsBow();
            if (!WeakPointRules.AdvanceCycle(ref WeakPointCycleElapsed, Time.deltaTime, bRunning, WeakCfg.CycleSeconds, WeakCfg.ActiveSeconds))
            {
                if (WeakPointBone.Value != WeakPointRules.None)
                {
                    WeakPointBone.Value = WeakPointRules.None;
                }

                return;
            }

            if (WeakPointBone.Value == WeakPointRules.None)
            {
                ServerPickWeakPoint(WeakPointRules.None);
            }
        }

        private bool ServerAnyPlayerHoldsBow()
        {
            CollectAlivePlayers();
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                if (HoldsBow(PlayerCache[I]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HoldsBow(NetworkPlayer Player)
        {
            WeaponDefinition Weapon = Player != null ? Player.CurrentWeaponDefinition : null;
            return Weapon != null && Weapon.Type == EWeaponType.Ranged;
        }

        private bool LocalPlayerHoldsBow()
        {
            NetworkObject LocalObject = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (LocalObject == null)
            {
                LocalPlayer = null;
                return false;
            }

            if (LocalPlayer == null || LocalPlayer.NetworkObject != LocalObject)
            {
                LocalObject.TryGetComponent(out LocalPlayer);
            }

            return HoldsBow(LocalPlayer) && !LocalPlayer.bIsDead;
        }

        private void ServerPickWeakPoint(int PreviousBone)
        {
            if (WeakPointView == null)
            {
                return;
            }

            int Slot = WeakPointRules.PickNext(WeakPointView.AvailableCount, WeakPointView.FindAvailableSlot(PreviousBone), Random.value);
            WeakPointBone.Value = (sbyte)WeakPointView.GetAvailableBoneIndex(Slot);
        }

        private bool ServerIsWeakPointHit(Vector3 Point)
        {
            int Bone = WeakPointBone.Value;
            if (WeakPointView == null || Bone == WeakPointRules.None)
            {
                return false;
            }

            FWeakPointConfig WeakCfg = Config.WeakPoint;
            return WeakPointView.IsWithin(Bone, Point, WeakCfg.HitRadius + WeakCfg.HostTolerance);
        }

        private void OnWeakPointBoneChanged(sbyte Previous, sbyte Current)
        {
            if (WeakPointView != null)
            {
                WeakPointView.SetActive(Current);
            }
        }

        private void ServerApplyHpDamage(float Damage)
        {
            if (Damage <= 0f || State == EEnemyState.Dead || bBossInvulnerable)
            {
                return;
            }

            Health.Value = Mathf.Max(0f, Health.Value - Damage);
            if (Health.Value <= 0f)
            {
                ServerDie();
            }
        }

        private void ServerEnterGroggy()
        {
            StateValue.Value = (byte)EEnemyState.Groggy;
            Brain.SetState(EEnemyState.Groggy);
            EnterGroggyRpc();
        }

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

            if (!RecentAttacks.TryGetValue(Msg.AttackInstanceId, out int AttackIndex))
            {
                return;
            }

            FEnemyAttackDefinition Attack = Config.GetAttack(AttackIndex);
            EIncomingAttackResult Result = (EIncomingAttackResult)Msg.Result;
            if ((Result == EIncomingAttackResult.Parried && !Attack.bParryable) || (Result == EIncomingAttackResult.Guarded && !Attack.bGuardable))
            {
                Result = EIncomingAttackResult.Hit;
            }

            float AttackDamage = Attack.Damage * (Config.bUsesBossRules ? BossRules.GetAttackPowerMultiplier(Brain.Boss, Config.Boss) : 1f);

            switch (Result)
            {
                case EIncomingAttackResult.Hit:
                    Victim.ServerApplyDamage(ParryRules.ResolveIncomingDamage(Result, AttackDamage));
                    break;
                case EIncomingAttackResult.Guarded:
                    FPlayerCombatConfig VictimConfig = Victim.CombatController != null ? Victim.CombatController.CombatConfig : null;
                    if (VictimConfig != null)
                    {
                        Victim.ServerApplyDamage(ParryRules.ResolveGuard(AttackDamage, Attack.StaminaDamage, Msg.GuardStamina, VictimConfig.GuardStaminaPerDamage, out _));
                    }
                    break;
                case EIncomingAttackResult.Parried:
                    if (State == EEnemyState.Normal && !Attack.bIsRanged && Config.ParriedStaggerDuration > 0f)
                    {
                        Brain.Stagger(Time.time, Config.ParriedStaggerDuration);
                        StaggerRpc();
                    }
                    break;
                case EIncomingAttackResult.Dodged:
                    break;
            }
        }

        private void ServerDie()
        {
            CoopMarkRules.ApplyDeath(Rules);
            Embers.Reset();
            MarkOwner.Value = NoMarkOwner;
            StateValue.Value = (byte)EEnemyState.Dead;
            Brain.SetState(EEnemyState.Dead);
            DeathTime = Time.time;
            bool bHasKiller = ServerLastAttacker != null && ServerLastAttacker.IsSpawned;
            DeathRpc(bHasKiller, bHasKiller ? new NetworkObjectReference(ServerLastAttacker.NetworkObject) : default);

            if (CheckpointIndexOnDeath >= 0 && PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerActivateCheckpoint(CheckpointIndexOnDeath);
            }
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        public void RequestResetRpc()
        {
            ServerResetState();
        }

        public void ServerResetForCheckpoint()
        {
            if (!IsServer || Rules == null) return;
            if (State == EEnemyState.Dead && Config.bUsesBossRules && Config.Boss.bNoRespawnAfterKill) return;
            ServerResetState();
        }

        public void ServerDebugKill(NetworkPlayer Killer)
        {
            if (!IsServer || State == EEnemyState.Dead)
            {
                return;
            }

            ServerLastAttacker = Killer;
            Health.Value = 0f;
            ServerDie();
        }

        public void ServerDebugDamage(float MaxHealthFraction, NetworkPlayer Attacker)
        {
            if (!IsServer || State == EEnemyState.Dead || Config == null)
            {
                return;
            }

            ServerLastAttacker = Attacker;
            ServerApplyHpDamage(Config.MaxHealth * MaxHealthFraction);
        }

        private void ServerResetState()
        {
            ServerLastAttacker = null;
            if (Config.bUsesMobRules)
            {
                Vector3 Start = Brain.PatrolStart;
                if (Controller != null)
                {
                    Controller.enabled = false;
                }

                if (TryGetComponent(out NetworkTransform NetTransform))
                {
                    NetTransform.Teleport(Start, transform.rotation, transform.localScale);
                }
                else
                {
                    transform.position = Start;
                }

                LastBowCycle = Config.Mob.BowPeriod > 0f ? (int)(Time.time / Config.Mob.BowPeriod) : 0;
                if (bCorpseHidden)
                {
                    bCorpseHidden = false;
                    SetCorpseVisibleRpc(true);
                }
            }

            if (Config.bUsesBossRules && Config.Boss.bWaitsForEngage)
            {
                if (Controller != null)
                {
                    Controller.enabled = false;
                }

                if (TryGetComponent(out NetworkTransform BossNetTransform))
                {
                    BossNetTransform.Teleport(Brain.PatrolStart, BossSpawnRotation, transform.localScale);
                }
                else
                {
                    transform.SetPositionAndRotation(Brain.PatrolStart, BossSpawnRotation);
                }
            }

            Rules.Reset(Config.MaxPosture, Config.bUsesPosture);
            Embers.Reset();
            if (!Config.bUsesMobRules)
                SharedMarkCooldowns.Clear();
            Health.Value = Config.MaxHealth;
            Posture.Value = Rules.Posture;
            StateValue.Value = (byte)ServerInitialState;
            MarkOwner.Value = NoMarkOwner;
            WeakPointBone.Value = WeakPointRules.None;
            WeakPointCycleElapsed = 0f;
            Brain.SetState(EEnemyState.Normal);
            Brain.ResetBoss();
            BossIntroRules.Cancel(IntroState);
            bIntroSkipRequested = false;
            BossTarget = null;
            ProcessedMeleeHits.Clear();
            ProcessedIncoming.Clear();
            ResetVisualsRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ResetVisualsRpc()
        {
            Playback.Cancel();
            if (Controller != null)
            {
                Controller.enabled = true;
            }

            ApplyStateVisuals(EEnemyState.Normal);
            AnimatorDriver.PlayHit();
            if (Feedback != null) Feedback.NotifyReset();
        }

        private static float ResolveMotionMultiplier(FPlayerCombatConfig Cfg, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent)
        {
            if (Weapon != null && Weapon.TryResolveMotionMultiplier(Skill, ComboIndex, bMarkCondition, ChargePercent, out float Multiplier))
            {
                return Multiplier;
            }

            switch (Skill)
            {
                case EPlayerSkill.Counter: return Cfg.CounterMultiplier;
                case EPlayerSkill.DodgeAttack: return Cfg.DodgeAttackMultiplier;
            }

            return 1f;
        }

        private static FHitImpact ResolveHitImpact(FPlayerCombatConfig Cfg, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent)
        {
            if (Weapon != null && Weapon.TryResolveHitImpact(Skill, ComboIndex, bMarkCondition, ChargePercent, out FHitImpact Impact))
            {
                return Impact;
            }

            switch (Skill)
            {
                case EPlayerSkill.DodgeAttack: return Cfg.DodgeAttackImpact;
            }

            return FHitImpact.None;
        }

        private void RememberAttack(uint InstanceId, int AttackIndex)
        {
            if (RecentAttackOrder.Count >= RecentAttackCapacity)
            {
                RecentAttacks.Remove(RecentAttackOrder.Dequeue());
            }

            RecentAttacks[InstanceId] = AttackIndex;
            RecentAttackOrder.Enqueue(InstanceId);
        }

        private readonly List<FBossTargetCandidate> BossCandidates = new List<FBossTargetCandidate>(2);
        private NetworkPlayer BossTarget;

        private Transform ServerSelectBossTarget()
        {
            if (BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss))
            {
                BossTarget = null;
                return null;
            }

            if (Playback.bIsPlaying && BossTarget != null)
            {
                return BossTarget.transform;
            }

            CollectAlivePlayers();
            BossCandidates.Clear();
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                Vector3 PlayerPosition = PlayerCache[I].transform.position;
                Vector3 To = PlayerPosition - transform.position;
                bool bOnStage = Brain.BossArena != null && Brain.BossArena.ContainsStage(PlayerPosition);
                BossCandidates.Add(new FBossTargetCandidate(PlayerCache[I].OwnerClientId, new Vector2(To.x, To.z).magnitude, bOnStage));
            }

            BossTarget = null;
            if (BossRules.SelectTarget(Brain.Boss, Config.Boss, BossCandidates, out ulong TargetId))
            {
                for (int I = 0; I < PlayerCache.Count; I++)
                {
                    if (PlayerCache[I].OwnerClientId == TargetId)
                    {
                        BossTarget = PlayerCache[I];
                        break;
                    }
                }
            }

            return BossTarget != null ? BossTarget.transform : null;
        }

        private void CollectAlivePlayers()
        {
            PlayerCache.Clear();
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && PlayerObject.TryGetComponent(out NetworkPlayer Player) && !Player.bIsDead)
                {
                    PlayerCache.Add(Player);
                }
            }
        }

        private Transform FindNearestAlivePlayer()
        {
            CollectAlivePlayers();

            bool bPreferVisible = Config != null && Config.bUsesMobRules;
            Transform Best = null;
            Transform BestVisible = null;
            float BestSqr = float.MaxValue;
            float BestVisibleSqr = float.MaxValue;
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                Transform Candidate = PlayerCache[I].transform;
                float Sqr = (Candidate.position - transform.position).sqrMagnitude;
                if (Sqr < BestSqr)
                {
                    BestSqr = Sqr;
                    Best = Candidate;
                }

                if (bPreferVisible && Sqr < BestVisibleSqr && Brain.CanSee(Candidate))
                {
                    BestVisibleSqr = Sqr;
                    BestVisible = Candidate;
                }
            }

            return BestVisible != null ? BestVisible : Best;
        }

        private void OnStateChanged(byte Previous, byte Current)
        {
            ApplyStateVisuals((EEnemyState)Current);
            ApplyArenaLock((EEnemyState)Current);
            ApplyStatePresentation((EEnemyState)Current);
            if (Feedback != null) Feedback.NotifyStateChanged((EEnemyState)Previous, (EEnemyState)Current);
        }

        private EnemyFeedbackPlayer Feedback;

        private void ApplyStatePresentation(EEnemyState NewState)
        {
            if (AnimatorDriver != null) AnimatorDriver.SetPreFight(NewState == EEnemyState.PreFight);
            if (Intro != null) Intro.SetRunning(NewState == EEnemyState.Intro);
        }

        private void OnHealthChangedForFeedback(float Previous, float Current)
        {
            if (Feedback != null && Current < Previous)
            {
                Feedback.NotifyHit();
            }
        }

        private void ServerSendHitPoint(in FMeleeHitReportMessage Msg, bool bCoopCompleted)
        {
            if (Feedback == null || !Feedback.WantsHitPoint((EPlayerSkill)Msg.Skill == EPlayerSkill.Ranged, Msg.Point))
            {
                return;
            }

            HitPointRpc(new FEnemyHitPointMessage { Point = Msg.Point, bCoopCompleted = bCoopCompleted });
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HitPointRpc(FEnemyHitPointMessage Msg)
        {
            if (Feedback != null)
            {
                Feedback.NotifyConfirmedHit(Msg.Point, Msg.bCoopCompleted);
            }
        }

        private void ApplyStateVisuals(EEnemyState NewState)
        {
            if (LockTarget != null)
            {
                LockTarget.bIsTargetable = NewState != EEnemyState.Dead;
            }

            if (HurtCollider != null)
            {
                HurtCollider.enabled = NewState != EEnemyState.Dead;
            }

            if (Controller != null && NewState == EEnemyState.Dead)
            {
                Controller.enabled = false;
            }

            AnimatorDriver?.SetGroggy(NewState == EEnemyState.Groggy);
        }

        private void ApplyArenaLock(EEnemyState NewState)
        {
            FEnemyCombatConfig Cfg = Config;
            if (Cfg == null || !Cfg.bUsesBossRules || !Cfg.Boss.bLocksPlayersInArena || Brain.BossArena == null)
            {
                return;
            }

            Brain.BossArena.SetPlayersLocked(NewState != EEnemyState.PreFight && NewState != EEnemyState.Dead);
        }
    }
}
