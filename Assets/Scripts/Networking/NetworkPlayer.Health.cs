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
        // Source = 피해를 준 적. 사망 화면 "[적 이름]에게"에 쓴다 (12-4).
        public void ServerApplyDamage(float Damage, NetworkBehaviour Source = null)
        {
            if (!IsServer || Damage <= 0f)
            {
                return;
            }

            if (GameplayInputLock.bLocked)
            {
                return;
            }

            float Next = Mathf.Max(0f, Health.Value - Damage);
            if (Next <= 0f && Health.Value > 0f)
            {
                LastAttacker.Value = Source != null && Source.IsSpawned ? new NetworkObjectReference(Source.NetworkObject) : default;
            }

            Health.Value = Next;
        }

        public void ServerRespawnAt(Vector3 Position)
        {
            if (!IsServer) return;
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

        // 체력은 그대로 둔다: 쓰러진 플레이어는 쓰러진 채 옮긴다.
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

            if (Previous > 0f && Current <= 0f)
            {
                LocalDownTime = Time.unscaledTime;
            }

            if (Previous <= 0f && Current > 0f && Combat.bIsDead)
            {
                Combat.ResetForRespawn(Time.time);
                TeleportLocal(RespawnPosition.Value);
                RestoreCameraToSelf();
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
