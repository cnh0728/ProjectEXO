using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking
{
    [DisallowMultipleComponent]
    public sealed class BossAttackPauseCheat : NetworkBehaviour
    {
        [Tooltip("협동공격 모드 토글 키 (에디터·개발 빌드 전용). 어느 클라이언트에서 눌러도 호스트가 상태를 바꿔 모두에게 전파한다.")]
        [SerializeField] private Key ToggleKey = Key.F3;
        [Tooltip("정지 중 맞았을 때 피격 동작을 보여 주려고 애니메이션을 잠깐 다시 재생하는 시간(초). 0이면 맞아도 굳은 자세 그대로.")]
        [SerializeField, Min(0f)] private float HitPlaySeconds = 0.7f;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private NetworkEnemy Enemy;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private BossTwitch Twitch;

        private readonly NetworkVariable<bool> Paused = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private bool bCounted;
        private bool bFrozen;
        private float SavedAnimatorSpeed = 1f;
        private bool bSavedTwitchEnabled;
        private float HitPlayUntil = -1f;

        public bool bIsFrozen => bFrozen;

        private static int PausedCount;

        public static event Action AnyStateChanged;

        public static bool bAnyPaused => bCheatAvailable && PausedCount > 0;

        public bool bAttacksPaused => bCheatAvailable && IsSpawned && Paused.Value;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const bool bCheatAvailable = true;
#else
        private const bool bCheatAvailable = false;
#endif

        private void Reset()
        {
            Playback = GetComponent<EnemyAttackPlayback>();
            Enemy = GetComponent<NetworkEnemy>();
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            Twitch = GetComponentInChildren<BossTwitch>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (Enemy == null) Enemy = GetComponent<NetworkEnemy>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            Paused.OnValueChanged += OnPausedChanged;
            if (Enemy != null) Enemy.Health.OnValueChanged += OnHealthChanged;
            ApplyCount(Paused.Value);
        }

        public override void OnNetworkDespawn()
        {
            Paused.OnValueChanged -= OnPausedChanged;
            if (Enemy != null) Enemy.Health.OnValueChanged -= OnHealthChanged;
            SetFrozen(false);
            ApplyCount(false);
        }

        private void OnHealthChanged(float Previous, float Current)
        {
            if (Current < Previous)
            {
                HitPlayUntil = Time.time + HitPlaySeconds;
            }
        }

        public static bool ShouldFreeze(bool bPaused, EEnemyState State, bool bCutsceneLocked, float Now, float HitPlayUntil)
        {
            return bPaused && State == EEnemyState.Normal && !bCutsceneLocked && Now >= HitPlayUntil;
        }

        private void SetFrozen(bool bFreeze)
        {
            Animator Body = AnimatorDriver != null ? AnimatorDriver.Animator : null;
            if (bFreeze == bFrozen || Body == null)
            {
                return;
            }

            bFrozen = bFreeze;
            if (bFreeze)
            {
                SavedAnimatorSpeed = Body.speed;
                Body.speed = 0f;
                if (Twitch != null)
                {
                    bSavedTwitchEnabled = Twitch.enabled;
                    Twitch.enabled = false;
                }

                return;
            }

            Body.speed = SavedAnimatorSpeed;
            if (Twitch != null)
            {
                Twitch.enabled = bSavedTwitchEnabled;
            }
        }

        private void OnPausedChanged(bool Previous, bool Current)
        {
            if (Current && bCheatAvailable && Playback != null)
            {
                Playback.Cancel();
            }

            ApplyCount(Current);
        }

        private void ApplyCount(bool bPaused)
        {
            bool bShouldCount = bPaused && bCheatAvailable;
            if (bShouldCount == bCounted)
            {
                return;
            }

            bCounted = bShouldCount;
            PausedCount = Mathf.Max(0, PausedCount + (bShouldCount ? 1 : -1));
            AnyStateChanged?.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            if (!IsSpawned || ToggleKey == Key.None)
            {
                return;
            }

            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard[ToggleKey].wasPressedThisFrame)
            {
                ToggleRpc();
            }

            EEnemyState State = Enemy != null ? Enemy.State : EEnemyState.Dead;
            SetFrozen(ShouldFreeze(bAttacksPaused, State, GameplayInputLock.bLocked, Time.time, HitPlayUntil));
        }
#endif

        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void ToggleRpc()
        {
            if (!bCheatAvailable)
            {
                return;
            }

            Paused.Value = !Paused.Value;
            Debug.Log($"[BossAttackPauseCheat] {name} 협동공격 모드 {(Paused.Value ? "ON" : "OFF")}", this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PausedCount = 0;
            AnyStateChanged = null;
        }
    }
}
