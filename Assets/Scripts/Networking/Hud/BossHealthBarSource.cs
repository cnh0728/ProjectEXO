using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkEnemy))]
    public sealed class BossHealthBarSource : NetworkBehaviour
    {
        private static readonly Dictionary<GameObject, BossHealthBar> Views = new Dictionary<GameObject, BossHealthBar>(2);

        [SerializeField] private BossHealthBarData Data;
        [SerializeField] private NetworkEnemy Enemy;

        private EnemyAttackPlayback Playback;
        private BossHealthBar View;
        private bool bPendingSync;

        public BossHealthBarData BarData => Data;
        public BossHealthBar ActiveView => View != null && View.Owner == (object)this ? View : null;

        private void Reset()
        {
            Enemy = GetComponent<NetworkEnemy>();
        }

        private void Awake()
        {
            if (Enemy == null)
            {
                Enemy = GetComponent<NetworkEnemy>();
            }

            Playback = GetComponent<EnemyAttackPlayback>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (Data == null)
            {
                Debug.LogError("[BossHealthBarSource] BossHealthBarData가 비어 있어 보스 체력바를 띄우지 않는다.", this);
                return;
            }

            Enemy.Health.OnValueChanged += OnHealthChanged;
            Enemy.StateValue.OnValueChanged += OnStateChanged;
            Enemy.Posture.OnValueChanged += OnPostureChanged;
            if (Playback != null) Playback.PhaseChanged += OnAttackPhaseChanged;
            bPendingSync = true;
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            Unsubscribe();
        }

        public override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }

        private void Update()
        {
            if (bPendingSync)
            {
                bPendingSync = false;
                SyncState(Enemy.State);
            }

            enabled = false;
        }

        private void OnHealthChanged(float Previous, float Current)
        {
            BossHealthBar Bar = ActiveView;
            if (Bar != null)
            {
                Bar.SetHealth(Current);
            }
            else if (!bPendingSync && IsCombatState(Enemy.State))
            {
                ShowBar();
            }
        }

        // PlayAttackRpc가 모든 피어에서 재생을 시작하므로 방울용 통신을 따로 보내지 않는다
        private void OnAttackPhaseChanged(EEnemyAttackPhase Phase)
        {
            if (Phase != EEnemyAttackPhase.Windup || !Playback.CurrentAttack.bDealsDamage)
            {
                return;
            }

            BossHealthBar Bar = ActiveView;
            if (Bar != null)
            {
                Bar.RingForAttack();
            }
        }

        private void OnPostureChanged(float Previous, float Current)
        {
            BossHealthBar Bar = ActiveView;
            if (Bar != null)
            {
                PushPosture(Bar);
            }
        }

        private void PushPosture(BossHealthBar Bar)
        {
            FEnemyCombatConfig Config = Enemy.Config;
            float Max = Config != null && Config.bUsesPosture ? Config.MaxPosture : 0f;
            // shortcut: base groggy length from config; item bonuses that stretch it are not synced, so the refill can end a little early.
            float GroggySeconds = Config != null ? Config.Rules.GroggyDuration : 0f;
            Bar.SetPosture(Enemy.Posture.Value, Max, Enemy.State == EEnemyState.Groggy, GroggySeconds);
        }

        private void OnStateChanged(byte Previous, byte Current)
        {
            if (bPendingSync)
            {
                return;
            }

            SyncState((EEnemyState)Current);
        }

        private void SyncState(EEnemyState State)
        {
            if (IsCombatState(State))
            {
                ShowBar();
                return;
            }

            BossHealthBar Bar = ActiveView;
            if (Bar == null)
            {
                return;
            }

            if (State == EEnemyState.Dead)
            {
                Bar.SetHealth(Enemy.Health.Value);
                Bar.PlayDeath();
            }
            else
            {
                Bar.ResetToFull();
                Bar.Release(this);
            }
        }

        private void ShowBar()
        {
            BossHealthBar Bar = ActiveView;
            if (Bar != null && Bar.bIsShowing && !Bar.bIsDying)
            {
                Bar.SetHealth(Enemy.Health.Value);
                PushPosture(Bar);
                return;
            }

            Bar = GetOrCreateView(Data.ViewPrefab);
            if (Bar == null)
            {
                return;
            }

            View = Bar;
            Bar.Claim(this);
            FEnemyCombatConfig Config = Enemy.Config;
            Bar.Init(Data, Config != null ? Config.MaxHealth : 1f);
            PushPosture(Bar);
            Bar.ShowAppear(Enemy.Health.Value);
        }

        private void Unsubscribe()
        {
            if (Enemy != null)
            {
                Enemy.Health.OnValueChanged -= OnHealthChanged;
                Enemy.StateValue.OnValueChanged -= OnStateChanged;
                Enemy.Posture.OnValueChanged -= OnPostureChanged;
            }

            if (Playback != null) Playback.PhaseChanged -= OnAttackPhaseChanged;

            bPendingSync = false;
            if (View != null)
            {
                View.Release(this);
            }
        }

        public static bool IsCombatState(EEnemyState State)
        {
            return State != EEnemyState.PreFight && State != EEnemyState.Intro && State != EEnemyState.Dead;
        }

        private static BossHealthBar GetOrCreateView(GameObject Prefab)
        {
            if (Prefab == null)
            {
                Debug.LogError("[BossHealthBarSource] BossHealthBarData.ViewPrefab이 비어 있다.");
                return null;
            }

            if (Views.TryGetValue(Prefab, out BossHealthBar Existing) && Existing != null)
            {
                return Existing;
            }

            GameObject Instance = Instantiate(Prefab);
            Instance.name = Prefab.name;
            DontDestroyOnLoad(Instance);
            BossHealthBar Bar = Instance.GetComponent<BossHealthBar>();
            if (Bar == null)
            {
                Debug.LogError($"[BossHealthBarSource] {Prefab.name} 루트에 BossHealthBar 컴포넌트가 없다.", Prefab);
                Destroy(Instance);
                return null;
            }

            Views[Prefab] = Bar;
            return Bar;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Views.Clear();
        }
    }
}
