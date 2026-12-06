using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // Local / partner player lookup. The partner's HP is not on the HUD (spec 8-6); only the head nameplate and the down notice use it.
    public sealed partial class CombatHud
    {
        private NetworkPlayer Local;
        private NetworkPlayer Partner;
        private NetworkVariable<FixedString64Bytes> SubscribedPartnerNickname;

        private void ClearBindings()
        {
            Local = null;
            if (Partner != null || SubscribedPartnerNickname != null)
            {
                Partner = null;
                UnsubscribeNickname();
            }
        }

        private void BindPlayers(NetworkSpawnManager SpawnManager)
        {
            if (!IsValidLocal(Local))
            {
                NetworkPlayer NewLocal = FindLocalPlayer(SpawnManager);
                if (NewLocal != Local)
                {
                    Local = NewLocal;
                    if (Local != null)
                    {
                        Debug.Log($"[{nameof(CombatHud)}] 로컬 플레이어 바인딩: clientId={Local.OwnerClientId}, slot={Local.Slot}, isHost={Local.IsHost}, localClientId={SpawnManager.NetworkManager.LocalClientId}", this);
                    }
                }
            }

            if (Partner != null && !IsValidPartner(Partner, Local))
            {
                Debug.Log($"[{nameof(CombatHud)}] 동료 해제: clientId={Partner.OwnerClientId}, slot={Partner.Slot} (디스폰 또는 소유권 불일치)", this);
                Partner = null;
                UnsubscribeNickname();
            }

            if (Partner == null && Local != null)
            {
                IReadOnlyList<NetworkObject> Players = SpawnManager.PlayerObjects;
                for (int I = 0; I < Players.Count; I++)
                {
                    NetworkObject Candidate = Players[I];
                    if (Candidate != null && Candidate.TryGetComponent(out NetworkPlayer Other) && IsValidPartner(Other, Local))
                    {
                        Partner = Other;
                        bPartnerWasDead = Partner.bIsDead;
                        SubscribeNickname(Partner);
                        Debug.Log($"[{nameof(CombatHud)}] 동료 바인딩: clientId={Partner.OwnerClientId}, slot={Partner.Slot}, nick={Partner.Nickname.Value}", this);
                        break;
                    }
                }
            }
        }

        private static NetworkPlayer FindLocalPlayer(NetworkSpawnManager SpawnManager)
        {
            NetworkObject LocalObject = SpawnManager.GetLocalPlayerObject();
            if (LocalObject != null && LocalObject.IsLocalPlayer && LocalObject.TryGetComponent(out NetworkPlayer FromLookup) && IsValidLocal(FromLookup))
            {
                return FromLookup;
            }

            IReadOnlyList<NetworkObject> Players = SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate.IsLocalPlayer && Candidate.TryGetComponent(out NetworkPlayer Player) && IsValidLocal(Player))
                {
                    return Player;
                }
            }

            return null;
        }

        private static bool IsValidLocal(NetworkPlayer Player)
        {
            return Player != null && Player.IsSpawned && Player.IsOwner;
        }

        private static bool IsValidPartner(NetworkPlayer Player, NetworkPlayer LocalPlayer)
        {
            return Player != null && Player.IsSpawned && !Player.IsOwner && Player != LocalPlayer;
        }

        private void SubscribeNickname(NetworkPlayer Player)
        {
            UnsubscribeNickname();
            SubscribedPartnerNickname = Player.Nickname;
            SubscribedPartnerNickname.OnValueChanged += OnPartnerNicknameChanged;
            PartnerNameplate.SetText(SubscribedPartnerNickname.Value.ToString());
        }

        private void UnsubscribeNickname()
        {
            if (SubscribedPartnerNickname != null)
            {
                SubscribedPartnerNickname.OnValueChanged -= OnPartnerNicknameChanged;
                SubscribedPartnerNickname = null;
            }
        }

        private void OnPartnerNicknameChanged(FixedString64Bytes Previous, FixedString64Bytes Current)
        {
            PartnerNameplate?.SetText(Current.ToString());
        }
    }
}
