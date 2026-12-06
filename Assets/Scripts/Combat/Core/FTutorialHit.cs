namespace ProjectEXO.Combat.Core
{
    public struct FTutorialHit
    {
        public EPlayerSkill Skill;
        public int ComboIndex;
        public int PreviousComboIndex;
        public bool bMarkCondition;
        public byte ChargePercent;
        public bool bEmpowered;
        public bool bOnTutorialMob;
        public bool bBackAttack;
        public bool bWeakPoint;
    }
}
