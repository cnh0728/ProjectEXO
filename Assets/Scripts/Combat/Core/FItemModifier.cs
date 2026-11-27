using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FItemModifier
    {
        public EItemStatField Field;
        public EModOp Op;
        public float Value;
        public EItemCondition Condition;
        public EPlayerSkill ConditionSkill;

        public FItemModifier(EItemStatField InField, float InValue, EItemCondition InCondition = EItemCondition.Always, EPlayerSkill InConditionSkill = EPlayerSkill.None)
        {
            Field = InField;
            Op = EModOp.Add;
            Value = InValue;
            Condition = InCondition;
            ConditionSkill = InConditionSkill;
        }
    }
}
