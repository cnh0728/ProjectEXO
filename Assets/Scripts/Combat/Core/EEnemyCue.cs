namespace ProjectEXO.Combat.Core
{
    public enum EEnemyCue : byte
    {
        None = 0,
        AttackWindup = 1,
        AttackActive = 2,
        AttackRecovery = 3,
        Hit = 4,
        FightStart = 5,
        GroggyEnter = 6,
        GroggyExit = 7,
        PhaseChangeStart = 8,
        PhaseChangeEnd = 9,
        Death = 10,
        IntroStart = 11,
        IntroUnmask = 12,
        IntroJointSnap = 13,
        FinisherImpact = 14,
        PlayerHit = 15,
        CoopHit = 16,
        IntroDoorClose = 17,
        IntroLightShift = 18,
        IntroReveal = 19,
        IntroAccent = 20,
        IntroBeat = 21,
        MarkHit = 22
    }
}
