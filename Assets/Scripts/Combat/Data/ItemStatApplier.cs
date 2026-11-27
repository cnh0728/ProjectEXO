using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public static class ItemStatApplier
    {
        public static void ApplyToPlayer(FPlayerCombatConfig Base, ItemStatSheet Sheet, ItemProgressionData Rules, FPlayerCombatConfig Target)
        {
            Target.MaxHealth = Apply(Base.MaxHealth, EItemStatField.MaxHealth, Sheet, Rules);
            Target.MaxStamina = Apply(Base.MaxStamina, EItemStatField.MaxStamina, Sheet, Rules);
            Target.StaminaRegenDelay = Apply(Base.StaminaRegenDelay, EItemStatField.StaminaRegenDelay, Sheet, Rules);
            Target.StaminaRegenPerSecond = Apply(Base.StaminaRegenPerSecond, EItemStatField.StaminaRegenPerSecond, Sheet, Rules);
            Target.ParryWindow = Apply(Base.ParryWindow, EItemStatField.ParryWindow, Sheet, Rules);
            Target.ParryStaminaCost = Apply(Base.ParryStaminaCost, EItemStatField.ParryStaminaCost, Sheet, Rules);
            Target.CounterMultiplier = Apply(Base.CounterMultiplier, EItemStatField.CounterMultiplier, Sheet, Rules);
            Target.DodgeStaminaCost = Apply(Base.DodgeStaminaCost, EItemStatField.DodgeStaminaCost, Sheet, Rules);
            Target.PreciseDodgeWindow = Mathf.Min(Apply(Base.PreciseDodgeWindow, EItemStatField.PreciseDodgeWindow, Sheet, Rules), Base.DodgeInvulnerableEnd);
            Target.DodgeAttackMultiplier = Apply(Base.DodgeAttackMultiplier, EItemStatField.DodgeAttackMultiplier, Sheet, Rules);
            Target.BackAttackArcDegrees = Apply(Base.BackAttackArcDegrees, EItemStatField.BackAttackArcDegrees, Sheet, Rules);
            Target.BackAttackMultiplier = Apply(Base.BackAttackMultiplier, EItemStatField.BackAttackMultiplier, Sheet, Rules);
        }

        public static float Apply(float BaseValue, EItemStatField Field, ItemStatSheet Sheet, ItemProgressionData Rules)
        {
            float Delta = Sheet != null ? Sheet.Get(Field) : 0f;
            if (Delta == 0f)
            {
                return BaseValue;
            }

            float Value = BaseValue + Delta;
            return Rules != null ? Rules.Clamp(Field, Value) : Value;
        }

        public static float ApplyDelta(float BaseValue, EItemStatField Field, float Delta, ItemProgressionData Rules)
        {
            if (Delta == 0f)
            {
                return BaseValue;
            }

            float Value = BaseValue + Delta;
            return Rules != null ? Rules.Clamp(Field, Value) : Value;
        }
    }
}
