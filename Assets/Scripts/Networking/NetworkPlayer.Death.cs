using ProjectEXO.Combat.Core;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 사망·관전·전멸 화면이 읽는 값 (UI 명세서 12·13장, DEC-161).
    public sealed partial class NetworkPlayer
    {
        [Header("관전 (12-5)")]
        [Tooltip("동료 기력은 이 비율 이상 바뀔 때만 보낸다 (0.02 = 2%). 비었을 때·가득 찼을 때는 바로 맞춘다.")]
        [SerializeField, Range(0.005f, 0.2f)] private float StaminaSyncThreshold = 0.02f;

        public readonly NetworkVariable<NetworkObjectReference> LastAttacker = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> StaminaSync = new NetworkVariable<byte>(255, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // 소유자 화면에서 내 HP가 0이 된 시각 (unscaled). 사망 화면은 쓰러지는 동작이 끝난 뒤 뜬다.
        public float LocalDownTime { get; private set; } = float.NegativeInfinity;
        public bool bSpectating { get; private set; }
        public NetworkPlayer SpectateTarget { get; private set; }

        public float HealthRatio => Combat != null && Combat.CombatConfig.MaxHealth > 0f ? Mathf.Clamp01(Health.Value / Combat.CombatConfig.MaxHealth) : 0f;

        public float StaminaRatio
        {
            get
            {
                if (IsOwner && Combat != null && Combat.CombatConfig.MaxStamina > 0f) return Mathf.Clamp01(Combat.Stamina / Combat.CombatConfig.MaxStamina);
                return StaminaSyncRules.Dequantize(StaminaSync.Value);
            }
        }

        private void OwnerTickStaminaSync()
        {
            float Max = Combat.CombatConfig.MaxStamina;
            byte Current = StaminaSyncRules.Quantize(Max > 0f ? Combat.Stamina / Max : 0f);
            if (StaminaSyncRules.ShouldSend(StaminaSync.Value, Current, StaminaSyncThreshold))
            {
                StaminaSync.Value = Current;
            }
        }

        public string ResolveKillerName(string Fallback)
        {
            if (LastAttacker.Value.TryGet(out NetworkObject Attacker) && Attacker.TryGetComponent(out NetworkEnemy Enemy))
            {
                string Name = Enemy.Config != null ? Enemy.Config.DisplayName : null;
                if (!string.IsNullOrEmpty(Name)) return Name;
            }

            return Fallback;
        }

        public void RequestWipeReady()
        {
            if (IsOwner && IsSpawned) RequestWipeReadyRpc();
        }

        [Rpc(SendTo.Server)]
        private void RequestWipeReadyRpc()
        {
            PartyRespawnManager.Instance?.ServerMarkReady(this);
        }

        public void SpectateCamera(NetworkPlayer Target)
        {
            if (!IsOwner || FollowCamera == null || Target == null) return;
            FollowCamera.SetSpectateTarget(Target.transform);
            bSpectating = true;
            SpectateTarget = Target;
        }

        public void RestoreCameraToSelf()
        {
            if (!IsOwner || !bSpectating) return;
            bSpectating = false;
            SpectateTarget = null;
            if (FollowCamera != null) FollowCamera.SetTarget(transform, InputReader);
        }
    }
}
