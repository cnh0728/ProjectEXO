namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 연출 큐 — 조건이 유지되는 동안 켜져 있는 연출의 조건 이름 (가면·조명·그로기 표시 등).
    /// 켜고 끄는 조건은 EnemyCueRules.IsSustainActive 한 곳에 있다. 값은 에셋에 저장되므로 끝에 추가한다.
    /// </summary>
    public enum EEnemySustain : byte
    {
        None = 0,

        /// <summary>보스 전투 전 대기 중. [2026-11-18 변경] DEC-071: 진입 컷씬 중에도 켜 둔다 (달빛·가면이 컷씬 동안 유지된다).</summary>
        PreFight = 1,
        /// <summary>전투 중 (전투 전 대기·사망·일반몹의 정찰/감지/절이 아닌 모든 상태).</summary>
        Engaged = 2,
        Groggy = 3,
        /// <summary>페이즈 전환 연출 중 (무적).</summary>
        PhaseChange = 4,
        /// <summary>페이즈 전환을 한 번이라도 마친 뒤의 전투 중 (재도전으로 대기 상태에 돌아가면 꺼진다).</summary>
        Enraged = 5,
        /// <summary>[2026-11-18 추가] DEC-071: 보스전 진입 컷씬 중에만.</summary>
        Intro = 6,
        /// <summary>[2026-11-18 추가] DEC-072: 전투 전 대기 중에만 — 진입 컷씬이 시작되면 꺼진다 (컷씬 동안 날리지 않는 꽃잎). PreFight는 컷씬 동안에도 켜져 있다.</summary>
        PreFightOnly = 7
    }
}
