using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Save;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        public void ServerApplyDamage(float Damage)
        {
            if (!IsServer || Damage <= 0f)
            {
                return;
            }

            if (GameplayInputLock.bLocked)
            {
                return;
            }

            Health.Value = Mathf.Max(0f, Health.Value - Damage);
        }

        public void RequestRespawn()
        {
            if (IsOwner)
            {
                RequestRespawnRpc();
            }
        }

        [Rpc(SendTo.Server)]
        private void RequestRespawnRpc()
        {
            if (PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerRespawnPlayerAtCheckpoint(this);
                return;
            }

            RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        public void ServerReviveInPlace(float NewHealth)
        {
            if (!IsServer || Health.Value > 0f) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = transform.position;
            Health.Value = Mathf.Max(1f, NewHealth);
        }

        public void ServerRespawnAt(Vector3 Position)
        {
            if (!IsServer) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = Position;
            if (Health.Value > 0f)
            {
                Health.Value = Combat.CombatConfig.MaxHealth;
                TeleportOwnerRpc(Position);
                return;
            }

            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        [Rpc(SendTo.Owner)]
        private void TeleportOwnerRpc(Vector3 Position)
        {
            TeleportLocal(Position);
        }

        // 체력은 그대로 둔다 — 쓰러진 플레이어도 쓰러진 채 옮겨 동료가 살릴 수 있게
        public void ServerTeleportKeepState(Vector3 Position, Quaternion Rotation)
        {
            if (!IsServer) return;
            RespawnPosition.Value = Position;
            TeleportFacingOwnerRpc(Position, Rotation);
        }

        [Rpc(SendTo.Owner)]
        private void TeleportFacingOwnerRpc(Vector3 Position, Quaternion Rotation)
        {
            transform.rotation = Rotation;
            TeleportLocal(Position);
            SnapCameraYaw(Rotation);
        }

        private void TeleportLocal(Vector3 Position)
        {
            Motor.Teleport(Position);
            if (TryGetComponent(out NetworkTransform Transform))
            {
                Transform.Teleport(Position, transform.rotation, transform.localScale);
            }
        }

        private void OnHealthChanged(float Previous, float Current)
        {
            if (!IsOwner)
            {
                return;
            }

            if (HitFeedback != null)
            {
                if (Current < Previous && Previous > 0f)
                {
                    HitFeedback.Play(ComputeHealthRatio(Previous - Current));
                }

                HitFeedback.SetHealthRatio(ComputeHealthRatio(Current));
            }

            if (Previous <= 0f && Current > 0f && Combat.bIsDead)
            {
                Combat.ResetForRespawn(Time.time);
                TeleportLocal(RespawnPosition.Value);
                Feedback?.Play(EFeedbackCue.Revive);
            }

            Combat.SetHealth(Current, Time.time);
        }

        private float ComputeHealthRatio(float Health)
        {
            float MaxHealth = Combat.CombatConfig.MaxHealth;
            return MaxHealth > 0f ? Health / MaxHealth : 0f;
        }
    }
}
