namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 연출 큐 — 조건이 유지되는 동안 켜져 있는 연출의 조건 이름 (가면·조명·그로기 표시 등).
    /// 켜고 끄는 조건은 EnemyCueRules.IsSustainActive 한 곳에 있다. 값은 에셋에 저장되므로 끝에 추가한다.
    /// </summary>
    public enum EEnemySustain : byte
    {
        None = 0,

        /// <summary>보스 전투 전 대기 중.</summary>
        PreFight = 1,
        /// <summary>전투 중 (전투 전 대기·사망·일반몹의 정찰/감지/절이 아닌 모든 상태).</summary>
        Engaged = 2,
        Groggy = 3,
        /// <summary>페이즈 전환 연출 중 (무적).</summary>
        PhaseChange = 4,
        /// <summary>페이즈 전환을 한 번이라도 마친 뒤의 전투 중 (재도전으로 대기 상태에 돌아가면 꺼진다).</summary>
        Enraged = 5
    }
}
