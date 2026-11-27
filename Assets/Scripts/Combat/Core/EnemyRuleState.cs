namespace ProjectEXO.Combat.Core
{
    public sealed class EnemyRuleState
    {
        public bool bUsesPosture { get; private set; }
        public float MaxPosture { get; private set; }
        public float Posture { get; internal set; }
        public EEnemyState State { get; internal set; }
        public float GroggyUntil { get; internal set; }

        public bool bHasMark { get; private set; }
        public ulong MarkOwnerId { get; private set; }
        public bool bMarkByPrimarySkill { get; private set; }
        public float MarkPlacedTime { get; private set; }
        public float MarkDuration { get; private set; }
        public EPlayerSkill MarkSkill { get; private set; }
        public bool bHasGroggyCompleter { get; private set; }
        public ulong GroggyCompleterId { get; private set; }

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

        internal void PlaceMark(ulong OwnerId, bool bByPrimarySkill, EPlayerSkill Skill, float Duration, float Time)
        {
            MarkSkill = Skill;
            MarkDuration = Duration;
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
            MarkDuration = 0f;
            MarkSkill = EPlayerSkill.None;
        }

        internal void SetGroggyCompleter(ulong? CompleterId)
        {
            bHasGroggyCompleter = CompleterId.HasValue;
            GroggyCompleterId = CompleterId ?? 0;
        }
    }
}
