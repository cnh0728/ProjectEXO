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
        private void ServerApplyMobHitResult(NetworkPlayer Attacker, in FMobHitResult MobHit)
        {
            ServerMarkDetected(Attacker);
            if (MobHit.bHealFull)
            {
                Health.Value = Config.MaxHealth;
                Brain.SetRangedChaseTarget(Attacker.transform);
            }

            if (MobHit.Reaction == EMobHitReaction.Hitstun || MobHit.Reaction == EMobHitReaction.GuardBreak)
            {
                HitReactRpc();
            }
        }

        public void ServerApplyMeleeHit(NetworkPlayer Attacker, in FMeleeHitReportMessage Msg)
        {
            if (!IsServer || State == EEnemyState.Dead || Attacker == null || Attacker.CombatController == null || Rules == null)
            {
                return;
            }

            ulong AttackerId = Attacker.OwnerClientId;
            ulong Key = (AttackerId << 32) | Msg.AttackInstanceId;
            if (!ProcessedMeleeHits.Add(Key))
            {
                return;
            }

            if (bBossInvulnerable)
            {
                return;
            }

            FPlayerCombatConfig AttackerConfig = Attacker.CombatController.CombatConfig;
            FCoopRuleConfig RuleCfg = Config.Rules;
            EPlayerSkill Skill = (EPlayerSkill)Msg.Skill;
            float Now = Time.time;
            EPlayerSkill RuleSkill = Msg.bEmpowered ? EPlayerSkill.Counter : Skill;

            ItemStatSheet AttackerItems = Attacker.CombatController.ItemStats;
            float Multiplier = ResolveMotionMultiplier(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, Msg.bMarkCondition, Msg.ChargePercent)
                               * (Msg.bEmpowered ? AttackerConfig.CounterMultiplier : 1f);
            Multiplier += ResolveItemMotionBonus(AttackerItems, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, Msg.ChargePercent) * (Msg.bEmpowered ? AttackerConfig.CounterMultiplier : 1f);
            Vector3 ToAttacker = Attacker.transform.position - transform.position;
            LastBackAttack = Skill == EPlayerSkill.HeavyAttack
                             && DamageFormula.IsBackAttack(transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z, AttackerConfig.BackAttackArcDegrees);
            if (LastBackAttack)
            {
                Multiplier *= Config.bUsesMobRules && Config.Mob.BackAttackMultiplier > 0f ? Config.Mob.BackAttackMultiplier : AttackerConfig.BackAttackMultiplier;
            }

            float OwnSkillBonus = Attacker.GetSkillDamageMultiplier(Skill) - 1f;
            float BonusRateSum = Msg.bEmpowered ? Mathf.Max(OwnSkillBonus, Attacker.GetSkillDamageMultiplier(EPlayerSkill.Counter) - 1f) : OwnSkillBonus;
            float StateMultiplier = CoopMarkRules.GetStateMultiplier(Rules, RuleCfg);
            if (Rules.State == EEnemyState.Groggy && Rules.bHasGroggyCompleter && Rules.GroggyCompleterId == AttackerId)
            {
                StateMultiplier = ItemStatApplier.ApplyDelta(StateMultiplier, EItemStatField.GroggyStateMultiplier, AttackerItems.GetOwnGroggy(EItemStatField.GroggyStateMultiplier), ItemRules);
            }
            FMobHitResult MobHit = new FMobHitResult(1f, EMobHitReaction.None);
            if (Config.bUsesMobRules)
            {
                MobHit = MobRules.OnHit(Brain.Mob, Config.Mob, new FMobHit(Skill, new Vector2(ToAttacker.x, ToAttacker.z).magnitude, Playback.bIsPlaying), Now);
                StateMultiplier *= MobHit.DamageMultiplier;
            }

            LastWeakPointHit = Skill == EPlayerSkill.Ranged && ServerIsWeakPointHit(Msg.Point, AttackerItems);
            if (LastWeakPointHit)
            {
                Multiplier *= ItemStatApplier.Apply(Config.WeakPoint.DamageMultiplier, EItemStatField.WeakPointDamageMultiplier, AttackerItems, ItemRules);
            }

            float Damage = DamageFormula.ComputeHpDamage(AttackerConfig.AttackPower, Multiplier, BonusRateSum, StateMultiplier);

            bool bMarkCondition = Msg.bMarkCondition || Msg.bEmpowered;
            if (Skill == EPlayerSkill.Ranged)
            {
                Embers.RegisterRangedHit(AttackerId, AttackerConfig.AttackPower, OwnSkillBonus, Now, RuleCfg);
            }

            bool bQualifiesForMark = Skill == EPlayerSkill.HeavyAttack ? LastBackAttack
                : Skill == EPlayerSkill.Ranged ? LastWeakPointHit
                : Msg.bMarkCondition;
            bQualifiesForMark |= Msg.bEmpowered;

            LastDamageApplied = Damage;
            ServerLastAttacker = Attacker;
            ServerApplyHpDamage(Damage, AttackerId);
            if (State == EEnemyState.Dead)
            {
                ServerSendHitPoint(in Msg, false);
                if (LastBackAttack)
                {
                    BackAttackKillRpc(Attacker.NetworkObject);
                }

                return;
            }

            if (LastWeakPointHit)
            {
                ServerPickWeakPoint(WeakPointBone.Value);
            }

            if (Config.bUsesMobRules)
            {
                ServerApplyMobHitResult(Attacker, in MobHit);
            }

            FHitImpact Impact = ResolveHitImpact(AttackerConfig, Attacker.CurrentWeaponDefinition, Skill, Msg.ComboIndex, bMarkCondition, Msg.ChargePercent);
            LastImpactApplied = Impact;
            if (Impact.Knockback > 0f && !Config.bKnockbackImmune)
            {
                Brain.ApplyKnockback(transform.position - Attacker.transform.position, Impact.Knockback, Now);
            }

            if (Config.bUsesBossRules && State == EEnemyState.Normal)
            {
                BossRules.NotifyHit(Brain.Boss, Config.Boss, AttackerId, transform.forward.x, transform.forward.z, ToAttacker.x, ToAttacker.z);
            }

            if (Config.bUsesMobRules)
            {
                ServerSendHitPoint(in Msg, false);
                return;
            }

            if (CoopMarkRules.ApplyGroggyDamage(Rules, Impact.GroggyDamage, RuleCfg, Now))
            {
                Posture.Value = Rules.Posture;
                MarkOwner.Value = NoMarkOwner;
                ServerEnterGroggy();
                LastMarkOutcome = EMarkOutcome.IgnoredGroggy;
                ServerSendHitPoint(in Msg, false);
                return;
            }

            Posture.Value = Rules.Posture;

            FQualifiedHit Hit = new FQualifiedHit(AttackerId, RuleSkill, bQualifiesForMark, Attacker.IsPrimarySkill(RuleSkill));
            FMarkTuning Tuning = BuildMarkTuning(Attacker, AttackerItems, RuleSkill, Hit.bPrimarySkill, RuleCfg);
            FMarkResult Result = CoopMarkRules.ProcessHit(Rules, SharedMarkCooldowns, in Hit, RuleCfg, in Tuning, Now);
            LastMarkOutcome = Result.Outcome;

            switch (Result.Outcome)
            {
                case EMarkOutcome.MarkPlaced:
                case EMarkOutcome.MarkRefreshed:
                    MarkExpireServerTime.Value = NetworkManager.ServerTime.TimeAsFloat + Rules.MarkDuration;
                    MarkOwner.Value = (long)AttackerId;
                    MarkSparkRpc(Msg.Point, Attacker.NetworkObject);
                    break;
                case EMarkOutcome.CoopCompleted:
                    MarkOwner.Value = NoMarkOwner;
                    Posture.Value = Rules.Posture;
                    CoopCompletedRpc();
                    MarkSparkRpc(Msg.Point, Attacker.NetworkObject);
                    if (Result.bEnteredGroggy)
                    {
                        ServerEnterGroggy();
                    }
                    break;
            }

            ServerApplyBossHitReaction(AttackerId, Skill, Now);
            ServerSendHitPoint(in Msg, Result.Outcome == EMarkOutcome.CoopCompleted);
        }

        private void ServerTickWeakPoint()
        {
            if (WeakPointView == null || Config.bUsesMobRules || !Config.WeakPoint.bEnabled)
            {
                return;
            }

            FWeakPointConfig WeakCfg = Config.WeakPoint;
            bool bRunning = WeakPointRules.IsShownInState(State) && !bBossInvulnerable && ServerAnyPlayerHoldsBow();
            if (!WeakPointRules.AdvanceCycle(ref WeakPointCycleElapsed, Time.deltaTime, bRunning, WeakCfg.CycleSeconds, WeakCfg.ActiveSeconds))
            {
                if (WeakPointBone.Value != WeakPointRules.None)
                {
                    LastClosedWeakPointBone = WeakPointBone.Value;
                    LastWeakPointCloseTime = Time.time;
                    WeakPointBone.Value = WeakPointRules.None;
                }

                return;
            }

            if (WeakPointBone.Value == WeakPointRules.None)
            {
                ServerPickWeakPoint(WeakPointRules.None);
            }
        }

        private bool ServerAnyPlayerHoldsBow()
        {
            CollectAlivePlayers();
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                if (HoldsBow(PlayerCache[I]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HoldsBow(NetworkPlayer Player)
        {
            WeaponDefinition Weapon = Player != null ? Player.CurrentWeaponDefinition : null;
            return Weapon != null && Weapon.Type == EWeaponType.Ranged;
        }

        private bool LocalPlayerHoldsBow()
        {
            NetworkObject LocalObject = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (LocalObject == null)
            {
                LocalPlayer = null;
                return false;
            }

            if (LocalPlayer == null || LocalPlayer.NetworkObject != LocalObject)
            {
                LocalObject.TryGetComponent(out LocalPlayer);
            }

            return HoldsBow(LocalPlayer) && !LocalPlayer.bIsDead;
        }

        private void ServerPickWeakPoint(int PreviousBone)
        {
            if (WeakPointView == null)
            {
                return;
            }

            int Slot = WeakPointRules.PickNext(WeakPointView.AvailableCount, WeakPointView.FindAvailableSlot(PreviousBone), Random.value);
            WeakPointBone.Value = (sbyte)WeakPointView.GetAvailableBoneIndex(Slot);
        }

        private bool ServerIsWeakPointHit(Vector3 Point, ItemStatSheet AttackerItems)
        {
            int Bone = WeakPointBone.Value;
            if (WeakPointView == null)
            {
                return false;
            }

            FWeakPointConfig WeakCfg = Config.WeakPoint;
            if (Bone == WeakPointRules.None)
            {
                float Extension = Mathf.Min(AttackerItems.Get(EItemStatField.WeakPointActiveSeconds), Mathf.Max(0f, WeakCfg.CycleSeconds - WeakCfg.ActiveSeconds));
                if (Extension <= 0f || LastClosedWeakPointBone == WeakPointRules.None || Time.time > LastWeakPointCloseTime + Extension)
                {
                    return false;
                }

                Bone = LastClosedWeakPointBone;
            }

            float Radius = ItemStatApplier.Apply(WeakCfg.HitRadius, EItemStatField.WeakPointHitRadius, AttackerItems, ItemRules);
            return WeakPointView.IsWithin(Bone, Point, Radius + WeakCfg.HostTolerance);
        }

        private void OnWeakPointBoneChanged(sbyte Previous, sbyte Current)
        {
            if (WeakPointView != null)
            {
                WeakPointView.SetActive(Current);
            }
        }

        private void ServerApplyHpDamage(float Damage, ulong? AttackerId = null)
        {
            if (Damage <= 0f || State == EEnemyState.Dead || bBossInvulnerable)
            {
                return;
            }

            if (Config.bUsesBossRules && AttackerId.HasValue)
            {
                BossRules.AddDamage(Brain.Boss, AttackerId.Value, Damage);
            }

            Health.Value = ApplyTutorialHealthFloor(Health.Value, Damage);
            if (Health.Value <= 0f)
            {
                ServerDie();
            }
        }

        private void ServerEnterGroggy()
        {
            StateValue.Value = (byte)EEnemyState.Groggy;
            Brain.SetState(EEnemyState.Groggy);
            EnterGroggyRpc();
        }

        private static float ResolveMotionMultiplier(FPlayerCombatConfig Cfg, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent)
        {
            if (Weapon != null && Weapon.TryResolveMotionMultiplier(Skill, ComboIndex, bMarkCondition, ChargePercent, out float Multiplier))
            {
                return Multiplier;
            }

            switch (Skill)
            {
                case EPlayerSkill.Counter: return Cfg.CounterMultiplier;
                case EPlayerSkill.DodgeAttack: return Cfg.DodgeAttackMultiplier;
            }

            return 1f;
        }

        private static FHitImpact ResolveHitImpact(FPlayerCombatConfig Cfg, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent)
        {
            if (Weapon != null && Weapon.TryResolveHitImpact(Skill, ComboIndex, bMarkCondition, ChargePercent, out FHitImpact Impact))
            {
                return Impact;
            }

            switch (Skill)
            {
                case EPlayerSkill.DodgeAttack: return Cfg.DodgeAttackImpact;
            }

            return FHitImpact.None;
        }
    }
}
