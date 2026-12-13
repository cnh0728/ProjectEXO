namespace ProjectEXO.Combat.Core
{
    // 값은 에셋에 저장되므로 새 값은 끝에 추가한다. 켜고 끄는 조건은 EnemyCueRules.IsSustainActive 한 곳에 있다.
    public enum EEnemySustain : byte
    {
        None = 0,
        PreFight = 1,
        Engaged = 2,
        Groggy = 3,
        PhaseChange = 4,
        Enraged = 5,
        Intro = 6,
        PreFightOnly = 7,
        PhaseTwoLook = 8,
        IntroAndEngaged = 9
    }
}
