namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 적 하나의 규칙 상태 (호스트 소유, Combat_Player.md §2·§4·§11-3·§11-4).
    /// 표식은 적당 슬롯 1개: 소유자와 새긴 시각만 가진다. 쿨타임은 플레이어별이라 <see cref="MarkCooldownTracker"/>가 따로 가진다.
    /// 전이는 <see cref="CoopMarkRules"/>만 수행한다.
    /// </summary>
    public sealed class EnemyRuleState
    {
        /// <summary>미니·최종 보스 true, 일반 잡몹 false (§2: 잡몹은 태세 게이지 없음).</summary>
        public bool bUsesPosture { get; private set; }
        public float MaxPosture { get; private set; }
        public float Posture { get; internal set; }
        public EEnemyState State { get; internal set; }
        public float GroggyUntil { get; internal set; }

        public bool bHasMark { get; private set; }
        public ulong MarkOwnerId { get; private set; }
        public bool bMarkByPrimarySkill { get; private set; }
        public float MarkPlacedTime { get; private set; }

        public EnemyRuleState(float InMaxPosture, bool bInUsesPosture)
        {
            Reset(InMaxPosture, bInUsesPosture);
        }

        public void Reset(float InMaxPosture, bool bInUsesPosture)
        {
            bUsesPosture = bInUsesPosture;
            MaxPosture = InMaxPosture < 0f ? 0f : InMaxPosture;
            Posture = MaxPosture;
            State = EEnemyState.Normal;
            GroggyUntil = 0f;
            ClearMark();
        }

        internal void PlaceMark(ulong OwnerId, bool bByPrimarySkill, float Time)
        {
            bHasMark = true;
            MarkOwnerId = OwnerId;
            bMarkByPrimarySkill = bByPrimarySkill;
            MarkPlacedTime = Time;
        }

        internal void ClearMark()
        {
            bHasMark = false;
            MarkOwnerId = 0;
            bMarkByPrimarySkill = false;
            MarkPlacedTime = 0f;
        }
    }
}
