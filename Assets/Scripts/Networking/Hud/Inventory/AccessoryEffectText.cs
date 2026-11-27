using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Networking
{
    public static class AccessoryEffectText
    {
        private static readonly List<FItemModifierSet> Buffer = new List<FItemModifierSet>(6);
        private static readonly StringBuilder Text = new StringBuilder(256);
        private static readonly List<float> GroupValues = new List<float>(5);
        private static readonly EPlayerSkill[] ElementSkills = { EPlayerSkill.None, EPlayerSkill.LightAttack, EPlayerSkill.HeavyAttack, EPlayerSkill.Ranged, EPlayerSkill.Counter, EPlayerSkill.DodgeAttack };

        public static string Describe(ItemData Item, NetworkPlayer Player, InventoryUiStrings Strings)
        {
            Text.Clear();
            if (Item == null || Player == null || Strings == null)
            {
                return string.Empty;
            }

            WeaponDefinition Weapon = Player.CurrentWeaponDefinition;
            EWeaponType WeaponType = Weapon != null ? Weapon.Type : EWeaponType.Melee;
            FItemModifierSet Candidate = Item.ToModifierSet();
            if (!ItemStatRules.IsActive(Candidate, WeaponType))
            {
                Text.Append(Strings.WeaponOffDetail).Append('\n');
            }

            float Rate = PreviewRate(Player, Candidate, WeaponType);
            AppendModifiers(Item, Item.Effects, Rate, Player, Strings, string.Empty);
            AppendModifiers(Item, Item.Costs, Rate, Player, Strings, Strings.CostPrefix);
            if (Item.Effects.Length > 0 && Item.Effects[0].Condition == EItemCondition.NoPrimaryLink)
            {
                Text.Append(Strings.NoPrimaryConditionNote);
                if (Player.IsPrimarySkill(Item.Effects[0].ConditionSkill))
                {
                    Text.Append('\n').AppendFormat(Strings.NoPrimaryInactiveFormat, Strings.SkillName(Item.Effects[0].ConditionSkill));
                }

                if (IsNextStackWasted(Item.Effects[0], Player))
                {
                    Text.Append('\n').Append(Strings.NextStackHint);
                }
            }

            return Text.ToString().TrimEnd('\n');
        }

        public static bool TryGetQiPreview(ItemData Item, NetworkPlayer Player, out FFiveElementValues Before, out FFiveElementValues After)
        {
            Before = default;
            After = default;
            if (Item == null || Player == null || Player.CombatController == null)
            {
                return false;
            }

            Before = Player.CombatController.ItemStats.QiLetters;
            After = Before;
            WeaponDefinition Weapon = Player.CurrentWeaponDefinition;
            EWeaponType WeaponType = Weapon != null ? Weapon.Type : EWeaponType.Melee;
            float Rate = PreviewRate(Player, Item.ToModifierSet(), WeaponType);
            bool bChanges = false;
            for (int I = 0; I < Item.Effects.Length; I++)
            {
                if (Item.Effects[I].Field == EItemStatField.SajuQi)
                {
                    After.Add(Item.Element, Item.Effects[I].Value * Rate);
                    bChanges |= Rate > 0f;
                }
            }

            return bChanges;
        }

        private static bool IsNextStackWasted(in FItemModifier Effect, NetworkPlayer Player)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            ItemProgressionData Rules = Inventory != null ? Inventory.Progression : null;
            GroupValues.Clear();
            for (int I = 0; I < Player.AccessoryCount; I++)
            {
                if (Inventory == null || !Inventory.TryGetItem(Player.GetAccessoryAt(I), out ItemData Equipped))
                {
                    continue;
                }

                for (int E = 0; E < Equipped.Effects.Length; E++)
                {
                    FItemModifier Other = Equipped.Effects[E];
                    if (Other.Field == Effect.Field && Other.Condition == Effect.Condition && Other.ConditionSkill == Effect.ConditionSkill)
                    {
                        GroupValues.Add(Other.Value);
                    }
                }
            }

            EnemyCombatData Reference = Rules != null ? Rules.StackHintReference : null;
            if (Reference == null)
            {
                return GroupValues.Count == 1;
            }

            return PostureLinkRules.IsAddedStackWasted(Reference.Config.MaxPosture, Reference.Config.Rules.PostureDamageNoPrimary, GroupValues, Effect.Value, Rules.Rates);
        }

        private static float PreviewRate(NetworkPlayer Player, in FItemModifierSet Candidate, EWeaponType Weapon)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            ItemProgressionData Rules = Inventory != null ? Inventory.Progression : null;
            Buffer.Clear();
            for (int I = 0; I < Player.AccessoryCount; I++)
            {
                Buffer.Add(Inventory != null && Inventory.TryGetItem(Player.GetAccessoryAt(I), out ItemData Equipped) ? Equipped.ToModifierSet() : default);
            }

            Buffer.Add(Candidate);
            return ItemStatRules.GetRate(Rules != null ? Rules.Rates : null, ItemStatRules.ComputeRank(Buffer, Buffer.Count - 1, Weapon));
        }

        private static void AppendModifiers(ItemData Item, FItemModifier[] Modifiers, float Rate, NetworkPlayer Player, InventoryUiStrings Strings, string Prefix)
        {
            if (Modifiers == null)
            {
                return;
            }

            for (int I = 0; I < Modifiers.Length; I++)
            {
                FItemModifier Mod = Modifiers[I];
                float Delta = Mod.Value * Rate;
                Text.Append(Prefix);
                if (Mod.Field == EItemStatField.SajuQi)
                {
                    AppendQi(Item.Element, Delta, Player, Strings);
                }
                else if (TryGetPlayerValue(Player, Mod.Field, out float Current))
                {
                    Text.AppendFormat(Strings.StatPreviewFormat, Strings.FieldName(Mod.Field), Format(Current), Format(Current + Delta));
                }
                else
                {
                    Text.AppendFormat(Strings.StatDeltaFormat, Strings.FieldName(Mod.Field), (Delta >= 0f ? "+" : string.Empty) + Format(Delta));
                }

                Text.Append('\n');
            }
        }

        private static void AppendQi(EFiveElement Element, float Delta, NetworkPlayer Player, InventoryUiStrings Strings)
        {
            FFiveElementValues Before = Player.CombatController.ItemStats.QiLetters;
            FFiveElementValues After = Before;
            After.Add(Element, Delta);
            EFiveElement Overcome = SajuStatCalculator.GetOvercome(Element);
            AppendSkill(ElementSkills[(int)Element], Before, After, Player, Strings);
            Text.Append("   ");
            AppendSkill(ElementSkills[(int)Overcome], Before, After, Player, Strings);
        }

        private static void AppendSkill(EPlayerSkill Skill, in FFiveElementValues Before, in FFiveElementValues After, NetworkPlayer Player, InventoryUiStrings Strings)
        {
            string Name = Strings.SkillNames != null && (int)Skill < Strings.SkillNames.Length ? Strings.SkillNames[(int)Skill] : Skill.ToString();
            Text.AppendFormat(Strings.StatPreviewFormat, Name, Player.GetSkillDamageMultiplierWith(Skill, Before).ToString("0.00"), Player.GetSkillDamageMultiplierWith(Skill, After).ToString("0.00"));
        }

        private static bool TryGetPlayerValue(NetworkPlayer Player, EItemStatField Field, out float Value)
        {
            FPlayerCombatConfig Cfg = Player.CombatController != null ? Player.CombatController.CombatConfig : null;
            Value = 0f;
            if (Cfg == null)
            {
                return false;
            }

            switch (Field)
            {
                case EItemStatField.MaxHealth: Value = Cfg.MaxHealth; return true;
                case EItemStatField.MaxStamina: Value = Cfg.MaxStamina; return true;
                case EItemStatField.StaminaRegenDelay: Value = Cfg.StaminaRegenDelay; return true;
                case EItemStatField.StaminaRegenPerSecond: Value = Cfg.StaminaRegenPerSecond; return true;
                case EItemStatField.ParryWindow: Value = Cfg.ParryWindow; return true;
                case EItemStatField.ParryStaminaCost: Value = Cfg.ParryStaminaCost; return true;
                case EItemStatField.CounterMultiplier: Value = Cfg.CounterMultiplier; return true;
                case EItemStatField.PreciseDodgeWindow: Value = Cfg.PreciseDodgeWindow; return true;
                case EItemStatField.DodgeStaminaCost: Value = Cfg.DodgeStaminaCost; return true;
                case EItemStatField.DodgeAttackMultiplier: Value = Cfg.DodgeAttackMultiplier; return true;
                case EItemStatField.BackAttackArcDegrees: Value = Cfg.BackAttackArcDegrees; return true;
                case EItemStatField.BackAttackMultiplier: Value = Cfg.BackAttackMultiplier; return true;
                default: return false;
            }
        }

        private static string Format(float Value)
        {
            return Value == (int)Value ? ((int)Value).ToString() : Value.ToString("0.##");
        }
    }
}
