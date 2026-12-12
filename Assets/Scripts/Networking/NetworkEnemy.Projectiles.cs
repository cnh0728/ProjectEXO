using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 발사(언제·어디서·어느 쪽으로)는 호스트만 정하고, 날아가는 것은 각 피어가 계산한다 (DEC-134).
    // 맞는 판정은 맞는 사람 화면에서 한다 — 각 피어의 투사체는 자기 플레이어만 친다.
    public sealed partial class NetworkEnemy
    {
        private readonly Dictionary<uint, Projectile> LocalProjectiles = new Dictionary<uint, Projectile>(8);

        private void ServerOnProjectileRequested(FEnemyProjectileRequest Request)
        {
            if (!RecentAttacks.TryGetValue(Request.InstanceId, out FRecentAttack Recent))
            {
                return;
            }

            FEnemyProjectileFireMessage Msg = new FEnemyProjectileFireMessage
            {
                InstanceId = Request.InstanceId,
                AttackIndex = (byte)Recent.AttackIndex,
                HitIndex = (byte)Request.Hit,
                Origin = Request.Origin,
                Velocity = Request.Velocity,
                FireServerTime = NetworkManager.ServerTime.Time - Request.Late,
            };

            Transform Target = ServerCurrentTarget;
            if (Target != null)
            {
                Vector3 To = Target.position - transform.position;
                Msg.TargetDistance = new Vector2(To.x, To.z).magnitude;
                if (Target.TryGetComponent(out NetworkObject TargetObject))
                {
                    Msg.bHasTarget = true;
                    Msg.TargetObjectId = TargetObject.NetworkObjectId;
                }
            }

            FireProjectileRpc(Msg);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FireProjectileRpc(FEnemyProjectileFireMessage Msg)
        {
            FEnemyAttackDefinition Attack = Config.GetAttack(Msg.AttackIndex);
            if (Attack == null || Attack.ProjectilePrefab == null || !Attack.ProjectilePrefab.TryGetComponent(out Projectile Prefab))
            {
                Debug.LogError($"[NetworkEnemy] {name} 행동 {Msg.AttackIndex}에 Projectile 프리팹이 없어 쏘지 못합니다.", this);
                return;
            }

            Projectile Shot = Instantiate(Prefab);
            Shot.Launch(Msg.Origin, Msg.Velocity, Attack.ProjectileGravity, Attack.ProjectileRadius, Attack.ProjectileLifetime,
                ECombatTeam.Enemy, transform, Msg.InstanceId, 0, true);
            Shot.ConfigureStrike(Attack.IsHitParryable(Msg.HitIndex), Msg.HitIndex == Attack.Hits - 1 ? Attack.Knockback : 0f, Attack.Damage, Attack.bGuardable, Attack.StaminaDamage, Attack.bPierce);
            Shot.SetStrikeFilter(IsLocalPlayerHurtbox);
            Shot.SetTargetDistance(Msg.TargetDistance);
            if (Msg.bHasTarget && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.TargetObjectId, out NetworkObject TargetObject))
            {
                Shot.SetTarget(TargetObject.transform);
            }

            uint Id = Msg.InstanceId;
            LocalProjectiles[Id] = Shot;
            Shot.Ended += Ended => LocalProjectiles.Remove(Id);
            Shot.Advance(EstimateLateSeconds(Msg.FireServerTime));
        }

        // 맞은 사람이 판정했으니 다른 화면에 남은 같은 투사체도 끝낸다 (관통은 계속 난다)
        private void ServerEndProjectile(uint InstanceId, NetworkObjectReference StuckIn)
        {
            EndProjectileRpc(InstanceId, StuckIn);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EndProjectileRpc(uint InstanceId, NetworkObjectReference StuckIn)
        {
            if (LocalProjectiles.TryGetValue(InstanceId, out Projectile Shot) && Shot != null)
            {
                if (StuckIn.TryGet(out NetworkObject Victim)) Shot.StickTo(Victim.transform);
                else Shot.ForceEnd();
            }
        }

        // 클라이언트 LocalTime은 실제 서버 시각보다 LocalBufferSec만큼 앞선다 (NGO NetworkTimeSystem.Sync). 호스트는 0.
        private float EstimateLateSeconds(double FireServerTime)
        {
            double ServerNow = NetworkManager.LocalTime.Time - NetworkManager.NetworkTimeSystem.LocalBufferSec;
            return (float)Math.Max(0d, ServerNow - FireServerTime);
        }

        private static bool IsLocalPlayerHurtbox(Hurtbox Target)
        {
            return !Target.Owner.TryGetComponent(out NetworkPlayer Player) || Player.IsOwner;
        }
    }
}
