using ProjectEXO.Combat.Data;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        // 보스 격파 화면(UI 명세서 14장)이 듣는다. bool = 처치 컷신이 재생됐는지 (컷신이 끝난 뒤 띄운다).
        public static event System.Action<NetworkEnemy, bool> ClientDied;

        [Rpc(SendTo.ClientsAndHost)]
        private void DeathRpc(bool bHasKiller, NetworkObjectReference KillerRef)
        {
            Playback.Cancel();
            NetworkPlayer Killer = bHasKiller && KillerRef.TryGet(out NetworkObject KillerObject) ? KillerObject.GetComponent<NetworkPlayer>() : null;
            bool bFinisher = TryPlayKillFinisher(Killer);
            if (!bFinisher)
            {
                AnimatorDriver.PlayDeath();
            }

            ClientDied?.Invoke(this, bFinisher);
        }

        private bool TryPlayKillFinisher(NetworkPlayer Killer)
        {
            if (KillFinisherPresenters.Count == 0)
            {
                return false;
            }

            NetworkFinisherActor Actor = NetworkFinisherActor.TryCreate(Killer);
            bool bHandled = false;
            for (int I = 0; I < KillFinisherPresenters.Count; I++)
            {
                bHandled |= KillFinisherPresenters[I].TryPlayFinisher(Actor);
            }

            return bHandled;
        }

        private float DeathTime;
        private bool bCorpseHidden;

        private void ServerTickMobCorpse(float Now)
        {
            FMobRuleConfig Mob = Config.Mob;
            float GoneAt = DeathTime + Mob.CorpseSeconds + Mob.DissolveSeconds;
            if (!bCorpseHidden && Now >= GoneAt)
            {
                bCorpseHidden = true;
                SetCorpseVisibleRpc(false);
            }

            if (bTutorialGone || Now < GoneAt + Mob.RespawnDelay)
            {
                return;
            }

            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && Brain.PlanarDistanceToPatrolPath(PlayerObject.transform.position) < Mob.RespawnClearDistance)
                {
                    return;
                }
            }

            ServerResetState();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SetCorpseVisibleRpc(bool bVisible)
        {
            GetComponentsInChildren(true, RendererCache);
            for (int I = 0; I < RendererCache.Count; I++)
            {
                RendererCache[I].enabled = bVisible;
            }
        }

        private readonly List<Renderer> RendererCache = new List<Renderer>(8);

        private void ServerDie()
        {
            CoopMarkRules.ApplyDeath(Rules);
            Embers.Reset();
            MarkOwner.Value = NoMarkOwner;
            StateValue.Value = (byte)EEnemyState.Dead;
            Brain.SetState(EEnemyState.Dead);
            ServerDismissSpirits();
            DeathTime = Time.time;
            bool bHasKiller = ServerLastAttacker != null && ServerLastAttacker.IsSpawned;
            DeathRpc(bHasKiller, bHasKiller ? new NetworkObjectReference(ServerLastAttacker.NetworkObject) : default);

            if (CheckpointIndexOnDeath >= 0 && PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerActivateCheckpoint(CheckpointIndexOnDeath);
            }

            ServerOnTutorialMobDied();
            PartyInventory.Instance?.ServerOnEnemyKilled(this);
            ServerAfterTutorialDeathDrop();
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        public void RequestResetRpc()
        {
            ServerResetState();
        }

        public void ServerResetForCheckpoint()
        {
            if (!IsServer || Rules == null) return;
            if (State == EEnemyState.Dead && Config.bUsesBossRules && Config.Boss.bNoRespawnAfterKill) return;
            if (bTutorialGone) return;
            ServerResetState();
            bEngageNeedsClear = Config.bUsesBossRules && Config.Boss.bWaitsForEngage;
        }

        public void ServerDebugKill(NetworkPlayer Killer)
        {
            if (!IsServer || State == EEnemyState.Dead)
            {
                return;
            }

            ServerLastAttacker = Killer;
            Health.Value = 0f;
            ServerDie();
        }

        public void ServerDebugDamage(float MaxHealthFraction, NetworkPlayer Attacker)
        {
            if (!IsServer || State == EEnemyState.Dead || Config == null)
            {
                return;
            }

            ServerLastAttacker = Attacker;
            ServerApplyHpDamage(Config.MaxHealth * MaxHealthFraction);
        }

        private void ServerResetState()
        {
            ServerLastAttacker = null;
            if (Config.bUsesMobRules)
            {
                Vector3 Start = Brain.PatrolStart;
                if (Controller != null)
                {
                    Controller.enabled = false;
                }

                if (TryGetComponent(out NetworkTransform NetTransform))
                {
                    NetTransform.Teleport(Start, transform.rotation, transform.localScale);
                }
                else
                {
                    transform.position = Start;
                }

                LastBowCycle = Config.Mob.BowPeriod > 0f ? (int)(Time.time / Config.Mob.BowPeriod) : 0;
                if (bCorpseHidden)
                {
                    bCorpseHidden = false;
                    SetCorpseVisibleRpc(true);
                }
            }

            if (Config.bUsesBossRules && Config.Boss.bWaitsForEngage)
            {
                if (Controller != null)
                {
                    Controller.enabled = false;
                }

                if (TryGetComponent(out NetworkTransform BossNetTransform))
                {
                    BossNetTransform.Teleport(Brain.PatrolStart, BossSpawnRotation, transform.localScale);
                }
                else
                {
                    transform.SetPositionAndRotation(Brain.PatrolStart, BossSpawnRotation);
                }
            }

            Rules.Reset(Config.MaxPosture, Config.bUsesPosture);
            Embers.Reset();
            if (!Config.bUsesMobRules)
                SharedMarkCooldowns.Clear();
            Health.Value = Config.MaxHealth;
            Posture.Value = Rules.Posture;
            StateValue.Value = (byte)ServerInitialState;
            MarkOwner.Value = NoMarkOwner;
            WeakPointBone.Value = WeakPointRules.None;
            WeakPointCycleElapsed = 0f;
            Brain.SetState(EEnemyState.Normal);
            Brain.ResetBoss();
            ServerDismissSpirits();
            BossHitReactions.Reset();
            BossIntroRules.Cancel(IntroState);
            ClearIntroSkipVotes();
            ServerResetPhaseStage();
            BossTarget = null;
            ProcessedMeleeHits.Clear();
            ProcessedIncoming.Clear();
            ServerGuardBlockedGroups.Clear();
            ResetVisualsRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ResetVisualsRpc()
        {
            Playback.Cancel();
            if (Controller != null)
            {
                Controller.enabled = true;
            }

            ApplyStateVisuals(EEnemyState.Normal);
            if (!IsServer && Config.bUsesBossRules)
            {
                ClientEnteredPhases = 0;
                Brain.SetArenaStage(0);
            }
            ApplyArenaLock(State);
            AnimatorDriver.PlayHit();
            if (Feedback != null) Feedback.NotifyReset();
        }
    }
}
