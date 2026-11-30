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
        private void OnAttackHit(FAttackHitEvent Hit)
        {
            if (Hit.Target == null || !Hit.Target.Owner.TryGetComponent(out NetworkObject TargetObject))
            {
                return;
            }

            ReportMeleeHitRpc(new FMeleeHitReportMessage
            {
                TargetNetworkObjectId = TargetObject.NetworkObjectId,
                AttackInstanceId = Hit.AttackInstanceId,
                Skill = (byte)Hit.Skill,
                ComboIndex = Hit.ComboIndex,
                bMarkCondition = Hit.bMarkCondition,
                ChargePercent = Hit.ChargePercent,
                Point = Hit.Point,
                bEmpowered = Hit.bEmpowered
            });
        }

        private void OnIncomingAttackJudged(FIncomingAttackJudgement Judgement)
        {
            Transform Attacker = Judgement.AttackerRoot;
            // 넋 소환체는 네트워크 오브젝트가 아니라 소환한 보스가 판정을 받는다
            if (Attacker != null && Attacker.TryGetComponent(out BossSpirit Spirit))
            {
                Attacker = Spirit.ReportOwner;
            }

            if (Attacker == null || !Attacker.TryGetComponent(out NetworkObject AttackerObject))
            {
                return;
            }

            ReportIncomingAttackRpc(new FIncomingAttackReportMessage
            {
                AttackerNetworkObjectId = AttackerObject.NetworkObjectId,
                AttackInstanceId = Judgement.AttackInstanceId,
                Result = (byte)Judgement.Result,
                bPreciseDodge = Judgement.bPreciseDodge,
                GuardStamina = Judgement.GuardStamina
            });
        }

        private void OnProjectileFired(FProjectileLaunch Launch)
        {
            FireProjectileRpc(new FProjectileLaunchMessage
            {
                AttackInstanceId = Launch.AttackInstanceId,
                Origin = Launch.Origin,
                Velocity = Launch.Velocity
            });
        }

        [Rpc(SendTo.Server)]
        private void ReportMeleeHitRpc(FMeleeHitReportMessage Msg)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.TargetNetworkObjectId, out NetworkObject Target)
                && Target.TryGetComponent(out NetworkEnemy Enemy))
            {
                Enemy.ServerApplyMeleeHit(this, in Msg);
            }
        }

        [Rpc(SendTo.Server)]
        private void ReportIncomingAttackRpc(FIncomingAttackReportMessage Msg)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.AttackerNetworkObjectId, out NetworkObject Attacker)
                && Attacker.TryGetComponent(out NetworkEnemy Enemy))
            {
                Enemy.ServerResolveIncomingAttack(this, in Msg);
            }
        }

        [Rpc(SendTo.NotMe)]
        private void FireProjectileRpc(FProjectileLaunchMessage Msg)
        {
            Combat.SpawnCosmeticProjectile(Msg.Origin, Msg.Velocity);
        }
    }
}
