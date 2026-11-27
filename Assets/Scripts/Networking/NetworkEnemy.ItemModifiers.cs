using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private readonly List<float> NoPrimaryBuffer = new List<float>(4);
        private sbyte LastClosedWeakPointBone = WeakPointRules.None;
        private float LastWeakPointCloseTime = float.NegativeInfinity;

        private ItemProgressionData ItemRules
        {
            get
            {
                PartyInventory Inventory = PartyInventory.Instance;
                return Inventory != null ? Inventory.Progression : null;
            }
        }

        private float ResolveItemMotionBonus(ItemStatSheet Items, WeaponDefinition Weapon, EPlayerSkill Skill, byte ComboIndex, byte ChargePercent)
        {
            if (Items == null)
            {
                return 0f;
            }

            if (Skill == EPlayerSkill.LightAttack && Weapon is MeleeWeaponDefinition Melee)
            {
                float[] Multipliers = Melee.MeleeConfig.LightMultipliers;
                if (Multipliers == null || Multipliers.Length == 0 || ComboIndex < Multipliers.Length)
                {
                    return 0f;
                }

                float Base = Multipliers[Multipliers.Length - 1];
                return ItemStatApplier.Apply(Base, EItemStatField.LightFinisherMultiplier, Items, ItemRules) - Base;
            }

            if (Skill == EPlayerSkill.Ranged && Weapon is RangedWeaponDefinition Ranged)
            {
                FRangedWeaponConfig Cfg = Ranged.RangedConfig;
                float NewMax = Mathf.Max(Cfg.MinMultiplier, ItemStatApplier.Apply(Cfg.MaxMultiplier, EItemStatField.BowMaxMultiplier, Items, ItemRules));
                return (NewMax - Cfg.MaxMultiplier) * Mathf.Clamp01(ChargePercent / 100f);
            }

            return 0f;
        }

        private FMarkTuning BuildMarkTuning(NetworkPlayer Attacker, ItemStatSheet Items, EPlayerSkill RuleSkill, bool bPrimarySkill, FCoopRuleConfig RuleCfg)
        {
            FMarkTuning Tuning = FMarkTuning.From(RuleCfg);
            ItemProgressionData Bounds = ItemRules;
            Tuning.MarkCooldown = Mathf.Max(0f, ItemStatApplier.ApplyDelta(RuleCfg.MarkCooldown, EItemStatField.MarkCooldown, Items.GetOwnMark(EItemStatField.MarkCooldown), Bounds));
            Tuning.MarkDuration = Mathf.Max(0f, ItemStatApplier.ApplyDelta(RuleCfg.MarkDuration, EItemStatField.MarkDuration, Items.GetOwnMark(EItemStatField.MarkDuration), Bounds));
            Tuning.GroggyDuration = Mathf.Max(0f, ItemStatApplier.ApplyDelta(RuleCfg.GroggyDuration, EItemStatField.GroggyDuration, Items.GetOwnGroggy(EItemStatField.GroggyDuration), Bounds));

            if (Rules.bHasMark && Rules.MarkOwnerId != Attacker.OwnerClientId && !Rules.bMarkByPrimarySkill && !bPrimarySkill)
            {
                NoPrimaryBuffer.Clear();
                Items.CollectNoPrimary(RuleSkill, NoPrimaryBuffer);
                NetworkPlayer Initiator = FindPlayerByClientId(Rules.MarkOwnerId);
                if (Initiator != null && Initiator.CombatController != null)
                {
                    Initiator.CombatController.ItemStats.CollectNoPrimary(Rules.MarkSkill, NoPrimaryBuffer);
                }

                Tuning.NoPrimaryPostureBonus = NoPrimaryBuffer.Count > 0 ? ItemStatRules.StackSum(NoPrimaryBuffer, Bounds != null ? Bounds.Rates : null) : 0f;
            }

            return Tuning;
        }

        private NetworkPlayer FindPlayerByClientId(ulong ClientId)
        {
            if (NetworkManager == null || !NetworkManager.ConnectedClients.TryGetValue(ClientId, out NetworkClient Client) || Client.PlayerObject == null)
            {
                return null;
            }

            return Client.PlayerObject.TryGetComponent(out NetworkPlayer Player) ? Player : null;
        }
    }
}
