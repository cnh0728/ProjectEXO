namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 연출 큐 — 한 번 터지는 연출의 시점 이름. 어떤 소리·이펙트를 낼지는 데이터(EnemyFeedbackData)가 정한다.
    /// 값은 에셋에 저장되므로 기존 값을 바꾸지 말고 끝에 추가한다.
    /// </summary>
    public enum EEnemyCue : byte
    {
        None = 0,

        /// <summary>공격 준비 동작 시작.</summary>
        AttackWindup = 1,
        /// <summary>공격 판정 시작 (다단 공격은 첫 타에 한 번).</summary>
        AttackActive = 2,
        /// <summary>공격 판정이 끝나고 빈틈 시작.</summary>
        AttackRecovery = 3,
        /// <summary>HP가 줄었다.</summary>
        Hit = 4,
        /// <summary>전투 전 대기 → 전투 시작.</summary>
        FightStart = 5,
        GroggyEnter = 6,
        GroggyExit = 7,
        PhaseChangeStart = 8,
        PhaseChangeEnd = 9,
        Death = 10,
        /// <summary>[2026-11-18 추가] DEC-071: 전투 전 대기 → 보스전 진입 컷씬 시작. 컷씬이 끝나 전투가 시작될 때는 FightStart.</summary>
        IntroStart = 11,
        /// <summary>[2026-11-18 추가] DEC-074: 진입 컷씬 중 가면을 벗는 순간 (컷씬 박자 데이터가 낸다). 가면 유지 줄이 이 큐로 끝나며 떨어지는 가면을 낸다.</summary>
        IntroUnmask = 12,
        /// <summary>[2026-11-18 추가] DEC-074: 진입 컷씬 중 관절이 꺾이는 순간 — 뼈 소리 자리.</summary>
        IntroJointSnap = 13
    }
}
