namespace ProjectEXO.Combat.Core
{
    // 직렬화·동기화되는 값이라 기존 번호를 바꾸지 않는다
    public enum EEnemyState : byte
    {
        Normal = 0,
        Groggy = 1,
        Dead = 2,

        // 일반몹(금군). 일반몹의 전투 중 = Normal. 전이는 MobRules만 수행한다.
        Patrol = 3,
        Alert = 4,
        Bowing = 5,
        Guard = 6,
        Stunned = 7,

        // 보스 표시·동기화용 (전이는 BossRules·BossIntroRules)
        PhaseChange = 8,
        PreFight = 9,
        Intro = 10,

        // 일반몹: 방울 소리를 듣고 확인하러 감 (멈춰서 봄 → 걸어감 → 둘러보기)
        Investigate = 11
    }
}
