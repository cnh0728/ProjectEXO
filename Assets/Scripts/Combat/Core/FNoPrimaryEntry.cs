namespace ProjectEXO.Combat.Core
{
    public readonly struct FNoPrimaryEntry
    {
        public readonly EPlayerSkill Skill;
        public readonly float Value;

        public FNoPrimaryEntry(EPlayerSkill InSkill, float InValue)
        {
            Skill = InSkill;
            Value = InValue;
        }
    }
}
