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
        Stunned = 7,

        // [2026-11-16 추가] DEC-066 5-B단계 (개발자 승인): 보스 페이즈 전환 연출 중 (무적, 행동 없음). 표시·동기화용이며 전이는 BossRules.TickPhase가 정한다.
        // 기존 값(0~7)은 그대로다.
        PhaseChange = 8,

        // [2026-11-16 추가] DEC-066 6-A단계 (개발자 승인): 보스 전투 전 대기 (기획안 5-3 N01 — 전투 구역에 첫 플레이어가 들어오기 전). 행동 없음·피해 없음.
        PreFight = 9,

        // [2026-11-18 추가] DEC-071 (개발자 승인): 보스전 진입 컷씬 중 (전투 구역 진입 → 컷씬 → 전투). 행동 없음·피해 없음·구역 잠금.
        // 표시·동기화용이며 시작·끝은 BossIntroRules가 정한다. 기존 값(0~9)은 그대로다.
        Intro = 10
    }
}
