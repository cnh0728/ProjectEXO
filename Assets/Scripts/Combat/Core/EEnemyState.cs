namespace ProjectEXO.Combat.Core
{
    /// <summary>적 상태 (Combat_Player.md §2). 호스트가 소유하고 전이한다.</summary>
    public enum EEnemyState : byte
    {
        Normal = 0,
        Groggy = 1,
        Dead = 2,

        // [2026-11-14 추가] 일반몹(금군) 상태 (잡몹 기획안 3-2, 개발자 승인). 일반몹의 전투 중 = Normal. 전이는 MobRules만 수행한다.
        // 기존 값(0~2)은 그대로라 보스·저장·동기화에 영향이 없다.
        Patrol = 3,
        Alert = 4,
        Bowing = 5,
        Guard = 6,
        Stunned = 7
    }
}
