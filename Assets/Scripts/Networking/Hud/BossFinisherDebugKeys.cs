using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking
{
    [DisallowMultipleComponent]
    public sealed class BossFinisherDebugKeys : MonoBehaviour
    {
        [Tooltip("사망 연출(먹 번짐·자막)만 바로 띄운다. 타이밍 확인용 (에디터·개발 빌드 전용).")]
        [SerializeField] private Key BannerKey = Key.F2;
        [Tooltip("호스트에서 이 보스를 내 캐릭터가 막타 친 것으로 즉시 처치한다 (에디터·개발 빌드 전용).")]
        [SerializeField] private Key KillKey = Key.F10;
        [Tooltip("호스트에서 보스 HP를 최대 HP의 DamageFraction만큼 깎는다. 체력바 딜레이·흔들림·사망 연출 확인용 (에디터·개발 빌드 전용).")]
        [SerializeField] private Key DamageKey = Key.F1;
        [SerializeField, Range(0.01f, 1f)] private float DamageFraction = 0.1f;
        [SerializeField] private BossFinisherPlayer Finisher;
        [SerializeField] private NetworkEnemy Enemy;

        private void Reset()
        {
            Finisher = GetComponent<BossFinisherPlayer>();
            Enemy = GetComponent<NetworkEnemy>();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard == null)
            {
                return;
            }

            if (BannerKey != Key.None && CurrentKeyboard[BannerKey].wasPressedThisFrame && Finisher != null && Finisher.FinisherData != null)
            {
                VictoryBanner.Play(Finisher.FinisherData.Banner);
            }

            if (KillKey != Key.None && CurrentKeyboard[KillKey].wasPressedThisFrame)
            {
                TryDebugKill();
            }

            if (DamageKey != Key.None && CurrentKeyboard[DamageKey].wasPressedThisFrame)
            {
                TryDebugDamage();
            }
        }

        private void TryDebugDamage()
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Enemy == null || Manager == null || !Manager.IsServer)
            {
                Debug.LogWarning("[BossFinisherDebugKeys] HP 감소 디버그는 호스트에서만 된다.", this);
                return;
            }

            Enemy.ServerDebugDamage(DamageFraction, GetLocalPlayer(Manager));
        }

        private static NetworkPlayer GetLocalPlayer(NetworkManager Manager)
        {
            NetworkObject LocalObject = Manager.LocalClient != null ? Manager.LocalClient.PlayerObject : null;
            return LocalObject != null ? LocalObject.GetComponent<NetworkPlayer>() : null;
        }

        private void TryDebugKill()
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Enemy == null || Manager == null || !Manager.IsServer)
            {
                Debug.LogWarning("[BossFinisherDebugKeys] 막타 디버그 처치는 호스트에서만 된다.", this);
                return;
            }

            Enemy.ServerDebugKill(GetLocalPlayer(Manager));
        }
#endif
    }
}
