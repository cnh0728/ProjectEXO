using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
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

        private BossHealthBar View;
        private PartyRespawnManager SubscribedRespawn;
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
            Bar.SetPosture(Enemy.Posture.Value, Max, Enemy.State == EEnemyState.Groggy);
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

            SubscribeRespawn();
            if (SubscribedRespawn != null && SubscribedRespawn.bIsWipeCountdownRunning)
            {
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

        private void SubscribeRespawn()
        {
            PartyRespawnManager Manager = PartyRespawnManager.Instance;
            if (Manager == SubscribedRespawn)
            {
                return;
            }

            UnsubscribeRespawn();
            SubscribedRespawn = Manager;
            if (SubscribedRespawn != null)
            {
                SubscribedRespawn.WipeRespawnAtServerTime.OnValueChanged += OnWipeCountdownChanged;
            }
        }

        private void OnWipeCountdownChanged(double Previous, double Current)
        {
            BossHealthBar Bar = ActiveView;
            if (Current >= 0.0 && Bar != null && !Bar.bIsDying)
            {
                Bar.Release(this);
            }
        }

        private void Unsubscribe()
        {
            if (Enemy != null)
            {
                Enemy.Health.OnValueChanged -= OnHealthChanged;
                Enemy.StateValue.OnValueChanged -= OnStateChanged;
                Enemy.Posture.OnValueChanged -= OnPostureChanged;
            }

            UnsubscribeRespawn();
            bPendingSync = false;
            if (View != null)
            {
                View.Release(this);
            }
        }

        private void UnsubscribeRespawn()
        {
            if (SubscribedRespawn != null)
            {
                SubscribedRespawn.WipeRespawnAtServerTime.OnValueChanged -= OnWipeCountdownChanged;
                SubscribedRespawn = null;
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
