namespace ProjectEXO.Combat.Core
{
    public enum EFeedbackCue : byte
    {
        None = 0,
        Jump = 1,
        ParrySuccess = 2,
        PerfectDodge = 3,
        AttackHit = 4,
        ItemUse = 5,
        BowDraw = 6,
        Footstep = 7,
        FootstepWater = 8,
        WaterSplash = 9,
        WaterWade = 10,
        GuardBlock = 11,
        SwordSwing = 12,
        SwordSwingHeavy = 13,
        HeavyHit = 14,
        GuardBreak = 15,
        BowRelease = 16,
        ArrowImpactBody = 17,
        ArrowImpactWorld = 18,
        Land = 19,
        Revive = 20,
        PlayerHurt = 21,
        EmpoweredHit = 22,
        DodgeAttackHit = 23,
        ComboFinisherHit = 24,
        WeakPointHit = 25
    }
}
