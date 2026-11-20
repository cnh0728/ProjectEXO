using ProjectEXO.Combat.Data;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// 호스트 소유 적. HP·태세·상태는 NetworkVariable로 호스트만 쓴다 (Networking/README §3 역할 분담).
    /// 공격 결정은 호스트의 <see cref="EnemyBrain"/>, 재생은 모든 피어의 <see cref="EnemyAttackPlayback"/>(RPC 수신 시점부터).
    /// 플레이어 적중 보고와 피격 판정 보고를 받아 피해를 계산·반영하고, 같은 공격 인스턴스의 중복 보고는 한 번만 처리한다.
    /// [2026-10-31 변경] Phase B: 표식·태세·그로기·발화 규칙을 <see cref="CoopMarkRules"/>/<see cref="EmberTracker"/>(Combat.Core, 순수 C#)로 처리한다.
    /// 규칙 상태는 호스트의 <see cref="EnemyRuleState"/>가 들고, 표시용으로 태세·상태·표식 소유자만 NetworkVariable로 내보낸다.
    /// </summary>
    [RequireComponent(typeof(EnemyBrain))]
    [RequireComponent(typeof(EnemyAttackPlayback))]
    [RequireComponent(typeof(EnemyAnimatorDriver))]
    public sealed class NetworkEnemy : NetworkBehaviour
    {
        private const int RecentAttackCapacity = 16;
        public const long NoMarkOwner = -1;

        /// <summary>[2026-10-31 추가] 표식 쿨타임은 플레이어별이라 세션의 모든 적이 공유한다 (호스트 전용, Combat_Player.md §4.4).</summary>
        public static readonly MarkCooldownTracker SharedMarkCooldowns = new MarkCooldownTracker();

        /// <summary>[2026-11-02 추가] HUD 표시 전용 레지스트리 (DEC-021 ⑤). 스폰·디스폰에 맞춰 넣고 빼며, 규칙·판정에는 쓰지 않는다. FindObjectsByType 폴링을 피하기 위함.</summary>
        public static readonly List<NetworkEnemy> Registry = new List<NetworkEnemy>(16);

        [SerializeField] private EnemyBrain Brain;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private NetworkAnimator NetAnimator;
        [SerializeField] private LockOnTarget LockTarget;
        [SerializeField] private Collider HurtCollider;
        [SerializeField] private CharacterController Controller;
        /// <summary>[2026-11-01 추가] 이 적이 죽으면 활성화할 체크포인트 인덱스. 중간보스에 설정, 잡몹은 -1 (DEC-018).</summary>
        [SerializeField] private int CheckpointIndexOnDeath = -1;

        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> Posture = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> StateValue = new NetworkVariable<byte>((byte)EEnemyState.Normal, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>[2026-10-31 추가] 표식 소유 클라이언트 ID (표시용). 없으면 -1.</summary>
        public readonly NetworkVariable<long> MarkOwner = new NetworkVariable<long>(NoMarkOwner, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly HashSet<ulong> ProcessedMeleeHits = new HashSet<ulong>();
        private readonly HashSet<ulong> ProcessedIncoming = new HashSet<ulong>();
        private readonly Dictionary<uint, int> RecentAttacks = new Dictionary<uint, int>(RecentAttackCapacity);
        private readonly Queue<uint> RecentAttackOrder = new Queue<uint>(RecentAttackCapacity);
        private readonly List<NetworkPlayer> PlayerCache = new List<NetworkPlayer>(2);
        private readonly List<IBackAttackKillPresenter> BackAttackKillPresenters = new List<IBackAttackKillPresenter>(1); // [2026-11-14 추가] DEC-064 ⑤

        // [2026-10-31 추가] 호스트 규칙 상태 (Phase B)
        private EnemyRuleState Rules;
        private readonly EmberTracker Embers = new EmberTracker();

        private uint NextInstanceId = 1;

        public FEnemyCombatConfig Config => Brain != null ? Brain.CombatConfig : null;
        public EEnemyState State => (EEnemyState)StateValue.Value;
        /// <summary>디버그 HUD용: 마지막으로 처리한 피해.</summary>
        public float LastDamageApplied { get; private set; }

        /// <summary>[2026-11-13 추가] 마지막 근접 적중이 백어택이었는지 (디버그·스모크 확인용).</summary>
        public bool LastBackAttack { get; private set; }
        /// <summary>디버그 HUD용 (호스트): 마지막 표식 처리 결과.</summary>
        public EMarkOutcome LastMarkOutcome { get; private set; }
        /// <summary>[2026-11-07 추가] 디버그 HUD용 (호스트): 마지막으로 적용한 충격(넉백·그로기 축적량).</summary>
        public FHitImpact LastImpactApplied { get; private set; }
        /// <summary>호스트 전용 규칙 상태 (디버그·테스트). 클라이언트에서는 null.</summary>
        public EnemyRuleState HostRules => Rules;
        public EmberTracker HostEmbers => Embers;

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
            // [2026-11-02 추가] HUD 레지스트리 등록 (표시 전용)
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

            // [2026-11-18 추가] DEC-070: 적 연출 재생기(있는 프리팹만 — 지금은 미니보스 1). 없으면 아래 연출 호출은 전부 건너뛴다. 기존 동기화 값만 쓰고 새 메시지는 없다.
            TryGetComponent(out Feedback);
            Health.OnValueChanged += OnHealthChangedForFeedback;
            // [2026-11-18 추가] DEC-071: 보스전 진입 컷씬 재생기(있는 프리팹만 — 지금은 미니보스 1). 없으면 컷씬 없이 바로 전투를 시작한다.
            if (TryGetComponent(out Intro)) Intro.SkipRequested += OnIntroSkipRequestedLocally;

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
                Brain.FullHealRequested += OnFullHealRequested; // [2026-11-14 추가] DEC-064: 일반몹 전투 이탈 회복
                Brain.BossPhaseChanged += OnBossPhaseChanged; // [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환 상태 동기화
                BossSpawnRotation = transform.rotation; // [2026-11-16 추가] 6-A단계: 재도전 때 돌아갈 방향 (위치는 Brain.PatrolStart = 배치 위치)
                LastBowCycle = Cfg.Mob.BowPeriod > 0f ? (int)(Time.time / Cfg.Mob.BowPeriod) : 0; // 스폰 직후 절하지 않고 다음 회차부터
            }

            ApplyArenaLock(State); // [2026-11-16 추가] 6-B단계: 스폰 시점의 상태로 벽을 맞춘다 (전투 중에 들어온 클라이언트 포함)
            // [2026-11-18 추가] DEC-070: 연출도 스폰 시점의 상태로 맞춘다. 호스트가 초기 상태(전투 전 대기)를 쓴 뒤에 해야 한다 —
            // 그 앞에서 하면 호스트에서 한 프레임 동안 "전투 중" 연출(조명)이 켜졌다 꺼진다 (Play 2026-11-18에서 발견)
            ApplyStatePresentation(State);
            if (Feedback != null) Feedback.SyncState(State);
            GetComponentsInChildren(true, BackAttackKillPresenters); // [2026-11-14 추가] DEC-064 ⑤: 백어택 처치 연출 (모든 피어)
        }

        public override void OnNetworkDespawn()
        {
            Registry.Remove(this); // [2026-11-02 추가] HUD 레지스트리 해제
            StateValue.OnValueChanged -= OnStateChanged;
            Health.OnValueChanged -= OnHealthChangedForFeedback; // [2026-11-18 추가] DEC-070
            if (Intro != null) // [2026-11-18 추가] DEC-071: 컷씬 중에 사라져도 조작 잠금이 남지 않게
            {
                Intro.SkipRequested -= OnIntroSkipRequestedLocally;
                Intro.SetRunning(false);
            }
            ApplyArenaLock(EEnemyState.Dead); // [2026-11-16 추가] 6-B단계: 보스가 사라지면 벽도 푼다 (세션 종료·씬 전환)
            if (IsServer && Brain != null)
            {
                Brain.AttackRequested -= OnAttackRequested;
                Brain.FullHealRequested -= OnFullHealRequested;
                Brain.BossPhaseChanged -= OnBossPhaseChanged;
            }
        }

        /// <summary>
        /// [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환 연출의 시작·종료를 상태 값으로 모든 피어에 알린다 (기획안 5-3 페이즈).
        /// 무적·행동 정지는 <see cref="BossRuleState.bPhaseTransitioning"/>이 기준이고, 이 상태 값은 표시·연출용이다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환 연출 중에는 피해를 받지 않는다 (기획안 5-3 "연출 중 무적").
        /// [2026-11-16 변경] 6-A단계 (개발자 승인): 전투 전 대기 중에도 피해를 받지 않는다 — 전투 구역 밖에서 미리 깎고 시작하는 것을 막는다 (기획에 없는 규칙).
        /// </summary>
        private bool bBossInvulnerable => Config.bUsesBossRules && (Brain.Boss.bPhaseTransitioning || BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss));

        /// <summary>
        /// [2026-11-16 추가] 6-B단계: 스폰·리셋 직후의 상태 값. 전투 전 대기를 쓰는 보스는 처음부터 PreFight로 둔다 —
        /// Normal로 두면 다음 틱에 PreFight로 바뀌기 전까지 한 프레임 동안 전투 중으로 보여 구역 벽이 잠깐 잠긴다. 그 밖의 적은 기존대로 Normal.
        /// </summary>
        private EEnemyState ServerInitialState => Config.bUsesBossRules && Config.Boss.bWaitsForEngage ? EEnemyState.PreFight : EEnemyState.Normal;

        private bool bWarnedMissingArena;
        private Quaternion BossSpawnRotation = Quaternion.identity;

        /// <summary>
        /// [2026-11-16 추가] DEC-066 6-A단계: 전투 전 대기 한 틱 (호스트, 기획안 5-1·5-3 N01). 상태 값을 <see cref="EEnemyState.PreFight"/>로 두고,
        /// 살아 있는 플레이어가 전투 구역(<see cref="BossArena"/>)에 들어오면 전투를 시작한다. 두 명이 같은 틱에 들어와도 시작은 1회.
        /// 구역이 연결되지 않았으면 Error를 한 번 남기고 바로 시작한다 (데이터 누락 시에도 동작은 하게).
        /// </summary>
        private void ServerTickBossPreFight(bool bSessionStarted)
        {
            // [2026-11-18 추가] DEC-071: 진입 컷씬 진행 중 — 시간이 다 되거나 건너뛰기 요청이 오면 전투를 시작한다.
            // 컷씬 동안 보스는 여전히 "전투 전 대기"(BossRuleState.bEngaged = false)라 행동하지 않고 피해도 받지 않는다.
            if (IntroState.bRunning)
            {
                ServerTickIntroTurn(); // [2026-11-18 추가] DEC-074: 발동시킨 플레이어 쪽으로 몸을 돌린다 (보스 전용 — 컷씬 재생기가 있는 보스만 여기에 온다)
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
            // [2026-11-18 변경] DEC-072: 근접 반경을 쓰는 보스는 구역이 없어도 거리로 판정한다 (구역 누락 Error는 그대로 남긴다)
            bool bUsesRadius = Config.Boss.EngageRadius > 0f;
            bool bEntered = Arena == null && !bUsesRadius;
            if (Arena == null && !bWarnedMissingArena)
            {
                bWarnedMissingArena = true;
                Debug.LogError($"[NetworkEnemy] {name}: 전투 전 대기를 쓰는 보스인데 EnemyBrain.Arena(전투 구역)가 비어 있어 바로 전투를 시작합니다.", this);
            }

            Vector3 TriggerDirection = Vector3.zero; // [2026-11-18 추가] DEC-074: 발동시킨 플레이어 쪽 (수평)
            if (Arena != null || bUsesRadius)
            {
                CollectAlivePlayers();
                for (int I = 0; I < PlayerCache.Count && !bEntered; I++)
                {
                    // [2026-11-18 변경] DEC-072: 전투 시작 조건 = 전투 구역 진입 또는(데이터) 보스와의 수평 거리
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

            // [2026-11-18 추가] DEC-071: 첫 진입이면 컷씬부터 (Idle → Triggered → Cutscene → Combat). 컷씬이 없는 보스는 바로 전투.
            // [2026-11-18 변경] DEC-075: 재도전은 데이터의 재시작 단계부터 다시 재생한다 (-1이면 기존처럼 바로 전투)
            if (Intro != null && Intro.Config != null && BossIntroRules.TryBegin(IntroState, Intro.Config, Time.time))
            {
                bIntroSkipRequested = false;
                // [2026-11-18 추가] DEC-074: 컷씬 첫 BossTurnSeconds 동안 발동시킨 플레이어 쪽으로 돈다 — 숄더뷰(플레이어 어깨 너머)에 보스 얼굴이 보이게. 회전은 NetworkTransform이 동기화한다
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

        // [2026-11-18 추가] DEC-071: 보스전 진입 컷씬 (보스 전용 — 재생기가 없는 적은 아래 값들을 쓰지 않는다)
        private BossIntroPlayer Intro;
        private readonly BossIntroState IntroState = new BossIntroState();
        private bool bIntroSkipRequested;
        // [2026-11-18 추가] DEC-074: 컷씬 시작 때 발동시킨 플레이어 쪽으로 돌기 (호스트)
        private Quaternion IntroTurnFrom = Quaternion.identity;
        private Quaternion IntroTurnTo = Quaternion.identity;

        /// <summary>[2026-11-18 추가] DEC-074: 컷씬 시작 후 BossTurnSeconds 동안 느리게 출발해 멈추는 곡선으로 돈다. 0이면 돌지 않는다.</summary>
        private void ServerTickIntroTurn()
        {
            float TurnSeconds = Intro != null && Intro.IntroData != null && Intro.IntroData.Presentation != null ? Intro.IntroData.Presentation.BossTurnSeconds : 0f;
            float Since = BossIntroRules.GetSinceBegin(IntroState, Time.time); // [2026-11-18 변경] DEC-075: 재도전으로 중간부터 시작해도 시작 직후에 돈다
            if (TurnSeconds <= 0f || Since > TurnSeconds + Time.deltaTime)
            {
                return;
            }

            transform.rotation = Quaternion.Slerp(IntroTurnFrom, IntroTurnTo, BossIntroShotRules.EaseInOut(Since / TurnSeconds));
        }

        /// <summary>이 피어의 플레이어가 건너뛰기 키를 눌렀다 → 호스트에 요청한다.</summary>
        private void OnIntroSkipRequestedLocally()
        {
            if (IsSpawned && State == EEnemyState.Intro)
            {
                RequestSkipIntroRpc();
            }
        }

        /// <summary>[2026-11-18 추가] DEC-071: 컷씬 건너뛰기 요청 (누가 눌러도 모두 건너뛴다 — 개발자 결정). 실제로 끝낼지는 호스트의 다음 틱이 정한다 (허용 시각 전이면 무시).</summary>
        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void RequestSkipIntroRpc()
        {
            if (IntroState.bRunning)
            {
                bIntroSkipRequested = true;
            }
        }

        /// <summary>[2026-11-02 추가] 디스폰 없이 파괴되는 경우(씬 언로드 등)에도 레지스트리에 파괴된 참조가 남지 않게 한다.</summary>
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

            if (IsServer && State == EEnemyState.Dead && Config.bUsesMobRules)
            {
                ServerTickMobCorpse(Now); // [2026-11-14 추가] DEC-064 3단계: 시체 → 소멸 → 재생성
            }

            if (IsServer && State != EEnemyState.Dead)
            {
                ServerTickRules(Now);

                // [2026-11-14 추가] DEC-064 3단계: 동시 절. 호스트 시계를 주기로 나눈 회차가 바뀌는 순간 정찰 중인 몹이 함께 절한다 —
                // 주기가 같은 몹은 전부 같은 순간에 시작하므로 전역 타이머 오브젝트가 필요 없다. 클라이언트에는 StateValue(Bowing)로 전달된다.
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
                // [2026-11-16 변경] DEC-066 5-A단계: 보스 규칙을 쓰는 적은 타겟 규칙(무대 타겟 > 등 뒤 피격 > 기본 타겟 + 주기 전환)으로 고른다
                // [2026-11-16 추가] DEC-066 6-A단계: 전투 전 대기 중인 보스는 전투 구역에 첫 플레이어가 들어올 때까지 기다린다
                if (Config.bUsesBossRules && BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss))
                {
                    ServerTickBossPreFight(bCanAct);
                }

                Transform Target = !bCanAct ? null : Config.bUsesBossRules ? ServerSelectBossTarget() : FindNearestAlivePlayer();
                // [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환 기준이 되는 HP 비율 (HP는 호스트 소유)
                Brain.BossHealthRatio = Config.MaxHealth > 0f ? Health.Value / Config.MaxHealth : 0f;
                Brain.Tick(Now, Time.deltaTime, Target);

                // [2026-11-14 추가] DEC-064 2단계: 일반몹 상태(정찰·감지·절·가드·경직·전투)는 MobRules가 정하고 여기서 표시용으로 내보낸다
                if (Config.bUsesMobRules && State != EEnemyState.Dead && StateValue.Value != (byte)Brain.Mob.State)
                {
                    StateValue.Value = (byte)Brain.Mob.State;
                }
            }
        }

        /// <summary>[2026-10-31 추가] 표식 만료·그로기 종료·발화 틱 (호스트, 매 프레임).</summary>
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
                // 그로기 종료: 평상시로, 태세 완전 복구 (Combat_Player.md §2)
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

        // ---- 공격 전파 ----

        private void OnAttackRequested(int AttackIndex)
        {
            // [2026-11-14 변경] DEC-064 2단계: 다단 공격은 타마다 인스턴스 ID가 다르다 (첫 타 = InstanceId, 이후 +1). 타수만큼 예약한다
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
        private void DeathRpc()
        {
            Playback.Cancel();
            AnimatorDriver.PlayDeath();
        }

        /// <summary>
        /// [2026-11-07 추가] DEC-051: 그로기 진입 연출. 진행 중 공격만 끊고 Hit 트리거는 보내지 않는다 —
        /// 그로기 애니메이션은 StateValue → bGroggy 파라미터(AC_Enemy Any State → Groggy 루프 → 해제 시 Locomotion)가 그로기가 풀릴 때까지 재생한다.
        /// 이전에는 StaggerRpc(Hit 트리거)를 함께 보내 Groggy 진입·이탈 때 Hit 전이가 끼어들 수 있었다.
        /// </summary>
        [Rpc(SendTo.ClientsAndHost)]
        private void EnterGroggyRpc()
        {
            Playback.Cancel();
        }

        /// <summary>[2026-11-14 추가] DEC-064: 일반몹 경직·가드 브레이크 피격 동작. 공격은 끊지 않는다 (공격 중 피격은 움찔 — 전용 클립이 없어 지금은 동작 없음).</summary>
        [Rpc(SendTo.ClientsAndHost)]
        private void HitReactRpc()
        {
            AnimatorDriver.PlayHit();
        }

        /// <summary>[2026-11-14 추가] DEC-064 ⑤: 백어택 처치 연출 훅. 프리팹에 붙은 <see cref="IBackAttackKillPresenter"/> 전부를 모든 피어에서 부른다.</summary>
        [Rpc(SendTo.ClientsAndHost)]
        private void BackAttackKillRpc(NetworkObjectReference AttackerRef)
        {
            Transform AttackerTransform = AttackerRef.TryGet(out NetworkObject AttackerObject) ? AttackerObject.transform : null;
            for (int I = 0; I < BackAttackKillPresenters.Count; I++)
            {
                BackAttackKillPresenters[I].PlayBackAttackKill(transform, AttackerTransform);
            }
        }

        // ---- 호스트 처리 ----

        private void OnFullHealRequested()
        {
            Health.Value = Config.MaxHealth;
        }

        // [2026-11-14 추가] DEC-064 3단계: 일반몹 사망 후 처리 (호스트). 같은 NetworkObject를 재사용한다 (디스폰·재스폰 없음).
        private int LastBowCycle;
        private float DeathTime;
        private bool bCorpseHidden;

        /// <summary>
        /// 처치 → 시체 유지 → 디졸브(지금은 전용 이펙트가 없어 디졸브 길이만큼 지난 뒤 숨김) → 대기 → 거리 조건이 맞는 순간 정찰 A 지점에 재생성 (기획안 4-5).
        /// 거리 조건: 접속한 모든 플레이어가 정찰 경로(A~B)에서 RespawnClearDistance 이상 떨어져 있음.
        /// </summary>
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

        /// <summary>시체 숨김/표시 (모든 피어). shortcut: 늦게 접속한 클라이언트는 이미 숨겨진 시체를 재생성 전까지 보게 된다 — 필요해지면 NetworkVariable로 바꾼다.</summary>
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

        /// <summary>[2026-11-14 추가] DEC-064 2단계: 일반몹 피격 결과 반영 — 저격 회복·원거리 추격 대상·피격 동작.</summary>
        private void ServerApplyMobHitResult(NetworkPlayer Attacker, in FMobHitResult MobHit)
        {
            if (MobHit.bHealFull)
            {
                Health.Value = Config.MaxHealth; // 이탈 거리 밖 원거리 피해는 즉시 회복 (기획안 4-6)
                Brain.SetRangedChaseTarget(Attacker.transform);
            }

            if (MobHit.Reaction == EMobHitReaction.Hitstun || MobHit.Reaction == EMobHitReaction.GuardBreak)
            {
                HitReactRpc();
            }
        }

        /// <summary>
        /// 공격자 클라이언트의 적중 보고. 피해·배율·보정·표식 판정은 전부 호스트 데이터로만 한다 (Combat_Player.md §7.1·§4, DamageFormula).
        /// [2026-10-31 변경] 공격자 <see cref="NetworkPlayer"/>에서 설정·장비 정의·오행을 읽고, 규칙 코어(<see cref="CoopMarkRules"/>)로 표식·태세를 처리한다.
        /// 원거리의 표식 조건(발화·갱신)은 클라이언트 보고가 아니라 호스트의 <see cref="EmberTracker"/>가 판정한다.
        /// </summary>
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

            // [2026-11-16 추가] DEC-066 5-B단계: 페이즈 전환 연출 중에는 적중을 통째로 무시한다 (피해·넉백·표식·태세 모두 없음, 기존 연계 표시는 유지)
            if (bBossInvulnerable)
            {
                return;
            }

            FPlayerCombatConfig AttackerConfig = Attacker.CombatController.CombatConfig;
            FCoopRuleConfig RuleCfg = Config.Rules;
            EPlayerSkill Skill = (EPlayerSkill)Msg.Skill;
            EFiveElement Element = Attacker.Element;
            float Now = Time.time;
            // [2026-11-13 추가] 자동 반격 제거 → 패링 강화 공격이 '반격' 역할을 잇는다 (개발자 결정): 표식·주스킬 판정은 반격으로, 동작 배율·충격은 원래 공격 × 반격 배율, 사주 피해 보정은 원래 스킬·반격 중 큰 쪽.
            EPlayerSkill RuleSkill = Msg.bEmpowered ? EPlayerSkill.Counter : Skill;

            float Multiplier = ResolveMotionMultiplier(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, Msg.bMarkCondition, Msg.ChargePercent)
                               * (Msg.bEmpowered ? AttackerConfig.CounterMultiplier : 1f);
            // [2026-11-13 추가] 백어택 (개발자 지시): 등 뒤 강공격은 피해 배수만 높인다. 위치는 호스트가 보는 값(공격자 소유자 동기화 지연만큼 오차).
            Vector3 ToAttacker = Attacker.transform.position - transform.position;
            LastBackAttack = Skill == EPlayerSkill.HeavyAttack
                             && DamageFormula.IsBackAttack(transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z, AttackerConfig.BackAttackArcDegrees);
            if (LastBackAttack)
            {
                // [2026-11-14 변경] DEC-064 ⑤: 일반몹은 적 데이터의 배율(즉사급)을 쓴다. 0 이하면 공격자 수치
                Multiplier *= Config.bUsesMobRules && Config.Mob.BackAttackMultiplier > 0f ? Config.Mob.BackAttackMultiplier : AttackerConfig.BackAttackMultiplier;
            }

            // [2026-11-11 변경] 주스킬 +20% 임시값 → 공격자 명식의 스킬 피해 배율 (기획안 5장, DEC-059 ⑦).
            // 공식의 (1 + 보정 합) 자리에 배율이 그대로 곱해지도록 배율 − 1을 넣는다. 원거리 불씨 틱도 같은 값을 쓴다.
            float OwnSkillBonus = Attacker.GetSkillDamageMultiplier(Skill) - 1f;
            // [2026-11-13 변경] 강화 공격은 원래 스킬·반격 보정 중 큰 쪽 (개발자 결정: 반격 보정이 낮은 명식에서 강화가 손해가 되지 않게, 2026-11-13 스모크 강화 화살 47.8 < 일반 79.3)
            float BonusRateSum = Msg.bEmpowered ? Mathf.Max(OwnSkillBonus, Attacker.GetSkillDamageMultiplier(EPlayerSkill.Counter) - 1f) : OwnSkillBonus;
            float StateMultiplier = CoopMarkRules.GetStateMultiplier(Rules, RuleCfg);
            // [2026-11-14 추가] DEC-064 2단계: 일반몹 피격 규칙 — 절 0.1배, 가드 0/0.3배, 가드 연속 타수·가드 브레이크·경직·전투 진입 전이
            FMobHitResult MobHit = new FMobHitResult(1f, EMobHitReaction.None);
            if (Config.bUsesMobRules)
            {
                MobHit = MobRules.OnHit(Brain.Mob, Config.Mob, new FMobHit(Skill, new Vector2(ToAttacker.x, ToAttacker.z).magnitude, Playback.bIsPlaying), Now);
                StateMultiplier *= MobHit.DamageMultiplier;
            }

            float Damage = DamageFormula.ComputeHpDamage(AttackerConfig.AttackPower, Multiplier, BonusRateSum, StateMultiplier);

            // 원거리: 불씨 누적 → 발화/갱신만 표식 조건 (§4.2). 틱 피해의 보정은 EmberTracker가 한 번만 적용한다 (§7.1).
            bool bMarkCondition = Msg.bMarkCondition;
            if (Skill == EPlayerSkill.Ranged)
            {
                // [2026-11-13 변경] 불씨 틱은 원거리 자체 보정을 쓴다 (강화 화살의 반격 보정이 지속 피해에 번지지 않게)
                EEmberOutcome Ember = Embers.RegisterRangedHit(AttackerId, AttackerConfig.AttackPower, OwnSkillBonus, Now, RuleCfg);
                bMarkCondition = Ember != EEmberOutcome.EmberAdded;
            }

            bMarkCondition |= Msg.bEmpowered; // [2026-11-13 추가] 패링 성공 + 강화 공격 적중 = '반격' 표식 조건

            LastDamageApplied = Damage;
            ServerApplyHpDamage(Damage);
            if (State == EEnemyState.Dead)
            {
                if (LastBackAttack)
                {
                    BackAttackKillRpc(Attacker.NetworkObject); // [2026-11-14 추가] DEC-064 ⑤: 연출 훅
                }

                return;
            }

            if (Config.bUsesMobRules)
            {
                ServerApplyMobHitResult(Attacker, in MobHit);
            }

            // [2026-11-07 추가] DEC-051 (개발자 지시): 모든 공격이 데이터에 적힌 넉백·그로기 축적량을 준다. HP 피해와 별도이며 공격력과 무관하다.
            FHitImpact Impact = ResolveHitImpact(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, bMarkCondition, Msg.ChargePercent);
            LastImpactApplied = Impact;
            // [2026-11-16 변경] DEC-066 (개발자 승인): 넉백을 끈 적(미니보스 1)은 밀리지 않는다
            if (Impact.Knockback > 0f && !Config.bKnockbackImmune)
            {
                Brain.ApplyKnockback(transform.position - Attacker.transform.position, Impact.Knockback, Now);
            }

            // [2026-11-16 추가] DEC-066 5-A단계: 등 뒤에서 맞으면 다음 공격 타겟 = 때린 플레이어 (기획안 5-3 R03). 그로기 중에는 반응하지 않는다
            if (Config.bUsesBossRules && State == EEnemyState.Normal)
            {
                BossRules.NotifyHit(Brain.Boss, Config.Boss, AttackerId, transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z);
            }

            if (Config.bUsesMobRules)
            {
                return; // [2026-11-14 추가] 일반몹은 태세·연계 표시가 없다 (기획안 3-1)
            }

            if (CoopMarkRules.ApplyGroggyDamage(Rules, Impact.GroggyDamage, RuleCfg, Now))
            {
                Posture.Value = Rules.Posture;
                MarkOwner.Value = NoMarkOwner;
                ServerEnterGroggy();
                LastMarkOutcome = EMarkOutcome.IgnoredGroggy;
                return; // 그로기로 들어간 적중은 표식을 새기지도 완성하지도 않는다 (DEC-015 ①과 같은 규칙)
            }

            Posture.Value = Rules.Posture;

            FQualifiedHit Hit = new FQualifiedHit(AttackerId, RuleSkill, bMarkCondition, SajuRules.IsPrimarySkill(Element, RuleSkill));
            FMarkResult Result = CoopMarkRules.ProcessHit(Rules, SharedMarkCooldowns, in Hit, RuleCfg, Now);
            LastMarkOutcome = Result.Outcome;

            switch (Result.Outcome)
            {
                case EMarkOutcome.MarkPlaced:
                case EMarkOutcome.MarkRefreshed:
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
        }

        private void ServerApplyHpDamage(float Damage)
        {
            // [2026-11-16 변경] DEC-066 5-B단계: 전환 연출 중에는 지속 피해(불씨 틱)도 들어가지 않는다 — 연출 중 HP 0이 될 수 없다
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

        /// <summary>[2026-10-31 추가] 그로기 진입: 행동 불가, 진행 중 공격 취소. 규칙 상태는 CoopMarkRules가 이미 바꿨다.</summary>
        private void ServerEnterGroggy()
        {
            StateValue.Value = (byte)EEnemyState.Groggy;
            Brain.SetState(EEnemyState.Groggy);
            EnterGroggyRpc(); // [2026-11-07 변경] DEC-051: Hit 트리거 대신 공격 취소만 — 그로기 클립은 bGroggy가 재생한다
        }

        /// <summary>피해자 클라이언트의 판정 보고. 같은 (피해자, 공격 인스턴스)는 한 번만 처리한다.</summary>
        public void ServerResolveIncomingAttack(NetworkPlayer Victim, in FIncomingAttackReportMessage Msg)
        {
            if (!IsServer || Victim == null)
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
                return; // 너무 늦게 도착한 보고는 폐기 (README §3 "늦은 보고")
            }

            FEnemyAttackDefinition Attack = Config.GetAttack(AttackIndex);
            EIncomingAttackResult Result = (EIncomingAttackResult)Msg.Result;
            // 호스트도 패링 불가를 확인한다 (§11-9). [2026-11-14 변경] DEC-064 ⑥: 가드 불가는 bGuardable로 따로 확인
            if ((Result == EIncomingAttackResult.Parried && !Attack.bParryable) || (Result == EIncomingAttackResult.Guarded && !Attack.bGuardable))
            {
                Result = EIncomingAttackResult.Hit;
            }

            // [2026-11-16 추가] DEC-066 5-B단계: 보스 페이즈의 공격력 배율 (미니보스 1 페이즈 2 = ×1.3). 호스트가 HP 피해에 곱한다.
            // shortcut: 가드로 막았을 때 소유자가 깎는 기력은 배율 전 피해 기준이다 (공격 재생 RPC에 배율을 싣지 않음 — 메시지 형식 변경은 승인 사항)
            float AttackDamage = Attack.Damage * (Config.bUsesBossRules ? BossRules.GetAttackPowerMultiplier(Brain.Boss, Config.Boss) : 1f);

            switch (Result)
            {
                case EIncomingAttackResult.Hit:
                    // [2026-10-31 변경] 피해 무효 규칙은 ParryRules 한 곳에서 (방어력 훅 §11-7)
                    Victim.ServerApplyDamage(ParryRules.ResolveIncomingDamage(Result, AttackDamage));
                    break;
                case EIncomingAttackResult.Guarded:
                    // [2026-11-13 추가] 가드: 피해자가 보고한 막기 직전 기력과 호스트 공격 데이터로, 기력을 넘은 피해만 HP로 (소유자와 같은 식)
                    FPlayerCombatConfig VictimConfig = Victim.CombatController != null ? Victim.CombatController.CombatConfig : null;
                    if (VictimConfig != null)
                    {
                        Victim.ServerApplyDamage(ParryRules.ResolveGuard(AttackDamage, Attack.StaminaDamage, Msg.GuardStamina, VictimConfig.GuardStaminaPerDamage, out _));
                    }
                    break;
                case EIncomingAttackResult.Parried:
                    // [2026-11-13 변경] 원거리 공격은 패링해도 적이 경직되지 않는다 (개발자 지시). 패링한 플레이어의 강화는 그대로.
                    // [2026-11-14 변경] DEC-064 ⑧ (개발자 지시): 경직 시간은 데이터(ParriedStaggerDuration, 기본 0초). 0이면 막힌 타만 무효이고 공격은 계속된다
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
            DeathTime = Time.time; // [2026-11-14 추가] 일반몹 시체·재생성 타이머 기준
            DeathRpc();

            // [2026-11-01 추가] 중간보스 처치 → 체크포인트 활성화 (DEC-018)
            if (CheckpointIndexOnDeath >= 0 && PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerActivateCheckpoint(CheckpointIndexOnDeath);
            }
        }

        /// <summary>스파이크 디버그용 리셋. 어느 클라이언트든 요청할 수 있고 호스트가 HP·태세·표식·쿨타임을 되돌린다.</summary>
        [Rpc(SendTo.Server, RequireOwnership = false)]
        public void RequestResetRpc()
        {
            ServerResetState();
        }

        /// <summary>[2026-11-01 추가] 전멸 후 체크포인트 재시작 때 호스트가 직접 호출하는 리셋 (DEC-018).</summary>
        public void ServerResetForCheckpoint()
        {
            if (!IsServer || Rules == null) return;
            // [2026-11-16 추가] DEC-066 6-B단계: 처치된 보스는 전멸 재시작으로 되살아나지 않는다 (기획안 3장 "보스 리스폰 없음", "처치와 전멸 동시 → 처치 우선").
            // 디버그 리셋(RequestResetRpc)은 그대로 되살린다.
            if (State == EEnemyState.Dead && Config.bUsesBossRules && Config.Boss.bNoRespawnAfterKill) return;
            ServerResetState();
        }

        private void ServerResetState()
        {
            // [2026-11-14 추가] DEC-064 3단계: 일반몹은 리셋·재생성 때 정찰 A 지점으로 돌아가 정찰부터 시작한다 (절 회차는 지금 것으로 맞춰 재생성 직후 절하지 않게)
            if (Config.bUsesMobRules)
            {
                Vector3 Start = Brain.PatrolStart;
                if (Controller != null)
                {
                    Controller.enabled = false; // 켜져 있으면 위치 변경을 덮어쓴다. ResetVisualsRpc가 다시 켠다
                }

                if (TryGetComponent(out NetworkTransform NetTransform))
                {
                    NetTransform.Teleport(Start, transform.rotation, transform.localScale); // 보간 없이 옮긴다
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

            // [2026-11-16 추가] DEC-066 6-A단계: 전투 전 대기를 쓰는 보스는 재도전·리셋 때 배치 위치로 돌아가 대기부터 다시 시작한다 (기획안 5-5 "꽃자리 위로 복귀")
            if (Config.bUsesBossRules && Config.Boss.bWaitsForEngage)
            {
                if (Controller != null)
                {
                    Controller.enabled = false; // 켜져 있으면 위치 변경을 덮어쓴다. ResetVisualsRpc가 다시 켠다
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
            if (!Config.bUsesMobRules) // [2026-11-14 변경] 일반몹 재생성이 플레이어의 표식 쿨타임(보스전)을 지우지 않게
                SharedMarkCooldowns.Clear(); // 디버그 리셋에서는 쿨타임도 지운다 (규칙상 리셋은 쿨타임을 건드리지 않지만 테스트 편의)
            Health.Value = Config.MaxHealth;
            Posture.Value = Rules.Posture;
            StateValue.Value = (byte)ServerInitialState;
            MarkOwner.Value = NoMarkOwner;
            Brain.SetState(EEnemyState.Normal);
            // [2026-11-16 추가] DEC-066 5-A단계: 재도전·리셋은 첫 공격 규칙·타겟·페이즈를 처음으로 (기획안 5-5)
            Brain.ResetBoss();
            BossIntroRules.Cancel(IntroState); // [2026-11-18 추가] DEC-071: 컷씬 중 리셋 — 한 번 봤다는 기록은 남아 다음 진입은 바로 전투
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
            if (Feedback != null) Feedback.NotifyReset(); // [2026-11-18 추가] DEC-070: 재도전 시 페이즈 연출을 처음으로
        }

        /// <summary>
        /// 공격 동작별 기본 배율 (Combat_Player.md §7.1). 값은 호스트가 가진 설정·장비 정의에서만 가져온다.
        /// 무기 무관 스킬(반격·회피공격)은 플레이어 설정, 그 외(일반·강·원거리)는 장비의 <see cref="WeaponDefinition"/>이 답한다 (DEC-014).
        /// </summary>
        private static float ResolveMotionMultiplier(FPlayerCombatConfig Cfg, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent)
        {
            // [2026-11-04 변경] 무기 정의가 먼저 답한다 (DEC-033: 활 반격은 활 데이터의 약한 배율). 무기가 모르는 스킬만 플레이어 설정으로.
            // 근거리 무기는 반격·회피공격에 false를 돌려주므로 검 반격 배율은 이전과 같다.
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

        /// <summary>[2026-11-07 추가] DEC-051: 동작별 충격(넉백·그로기 축적량). 배율과 같은 분담 — 무기 정의가 먼저, 모르는 스킬(반격·회피공격)은 플레이어 수치.</summary>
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

        // [2026-11-16 추가] DEC-066 5-A단계: 보스 타겟 (호스트)
        private readonly List<FBossTargetCandidate> BossCandidates = new List<FBossTargetCandidate>(2);
        private NetworkPlayer BossTarget;

        /// <summary>
        /// [2026-11-16 추가] DEC-066 5-A단계: 보스 타겟 선정 (몬스터 기획안 3-3·5-3). 후보는 접속 중이고 살아 있는 플레이어.
        /// 공격 재생 중에는 다시 고르지 않는다 — 진행 중인 공격은 원래 타겟·방향으로 끝까지 수행한다.
        /// </summary>
        private Transform ServerSelectBossTarget()
        {
            // [2026-11-16 추가] 6-A단계: 전투 전 대기 중에는 타겟을 고르지 않는다 — 기본 타겟은 "전투 시작 시 가장 가까운 플레이어"(기획안 3-3)라
            // 대기 중에 미리 정해 두면 안 된다 (Play 2026-11-16: 재도전 직후 대기 상태에서 기본 타겟이 이미 잡혀 있었다)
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
                // [2026-11-16 변경] 6-B단계: 우선 영역(꽃자리) 위인지 전투 구역이 판정한다 (기획안 5-3 타겟 순위 1). 구역·우선 영역이 없으면 false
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

        /// <summary>접속 중이고 살아 있는 플레이어를 <see cref="PlayerCache"/>에 모은다 (쓰러진·끊긴 플레이어는 타겟 대상이 아니다).</summary>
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
            CollectAlivePlayers(); // [2026-11-16 변경] 보스 타겟 선정과 같이 쓰려고 분리 (동작 동일)

            // [2026-11-17 변경] 개발자 요청: 일반몹은 "보이는 플레이어 중 가장 가까운 쪽"을 고른다 — 가까운 쪽이 벽 뒤고 먼 쪽이 보이면 먼 쪽.
            // 아무도 안 보이면 이전처럼 가장 가까운 플레이어 (추적·이탈 거리 판정이 그대로 유지된다)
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

        // ---- 모든 피어: 상태 연출 ----

        private void OnStateChanged(byte Previous, byte Current)
        {
            ApplyStateVisuals((EEnemyState)Current);
            // [2026-11-16 변경] 6-B단계: 벽 잠금은 ApplyStateVisuals가 아니라 실제 상태 값이 바뀔 때만 맞춘다.
            // ResetVisualsRpc가 ApplyStateVisuals(Normal)을 고정으로 부르기 때문에, 거기에 두면 재도전 직후 대기 중(PreFight)인데도 벽이 다시 잠긴다 (Play 2026-11-16에서 발견)
            ApplyArenaLock((EEnemyState)Current);
            // [2026-11-18 추가] DEC-070: 연출도 같은 이유로 실제 상태 값이 바뀔 때만 맞춘다 (ResetVisualsRpc의 고정 Normal에 묶지 않는다)
            ApplyStatePresentation((EEnemyState)Current);
            if (Feedback != null) Feedback.NotifyStateChanged((EEnemyState)Previous, (EEnemyState)Current);
        }

        // [2026-11-18 추가] DEC-070: 적 연출 재생기 (모든 피어, 없으면 null). 직렬화하지 않고 스폰 때 같은 오브젝트에서 찾는다 — 공용 프리팹(PF_Enemy)을 건드리지 않기 위함.
        private EnemyFeedbackPlayer Feedback;

        /// <summary>[2026-11-18 추가] DEC-070: 전투 전 대기 동작(춤). 컨트롤러에 파라미터가 없는 적은 EnemyAnimatorDriver가 건너뛴다.</summary>
        private void ApplyStatePresentation(EEnemyState NewState)
        {
            if (AnimatorDriver != null) AnimatorDriver.SetPreFight(NewState == EEnemyState.PreFight);
            // [2026-11-18 추가] DEC-071: 상태 값이 컷씬인 동안 각 피어가 자기 화면의 컷씬(조작 잠금·단계 이벤트)을 돌린다
            if (Intro != null) Intro.SetRunning(NewState == EEnemyState.Intro);
        }

        /// <summary>[2026-11-18 추가] DEC-070: HP가 줄면 피격 연출 (HP는 이미 모든 피어에 동기화된다 — 보스는 피격 동작 RPC가 없어 이 값을 쓴다).</summary>
        private void OnHealthChangedForFeedback(float Previous, float Current)
        {
            if (Feedback != null && Current < Previous)
            {
                Feedback.NotifyHit();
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

        /// <summary>
        /// [2026-11-16 추가] DEC-066 6-B단계: 전투 중(전투 전 대기·사망이 아닌 모든 상태)에는 전투 구역이 안에 있는 플레이어를 가둔다 (기획안 5-1).
        /// 상태 값은 모든 피어에 동기화되므로 각 피어가 자기 쪽 구역을 잠근다 — 플레이어 이동은 소유자가 계산하기 때문이다. 추가 메시지는 없다.
        /// </summary>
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
