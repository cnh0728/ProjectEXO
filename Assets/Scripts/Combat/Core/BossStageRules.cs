namespace ProjectEXO.Combat.Core
{
    // 보스 무대 소품(문·조명·왕 자세)이 따르는 전투 단계. 적 상태 값에서 정한다.
    public enum EBossStage : byte
    {
        BeforeFight = 0,
        Fighting = 1,
        Defeated = 2
    }

    public static class BossStageRules
    {
        public static EBossStage GetStage(EEnemyState State)
        {
            switch (State)
            {
                case EEnemyState.PreFight:
                case EEnemyState.Intro:
                    return EBossStage.BeforeFight;
                case EEnemyState.Dead:
                    return EBossStage.Defeated;
                default:
                    return EBossStage.Fighting;
            }
        }

        // 처치 뒤 엔딩 연출 시간이 지났는지. 지연이 0 이하면 바로.
        public static bool IsEndingDue(float DeadSince, float Now, float DelaySeconds)
        {
            return DelaySeconds <= 0f || Now - DeadSince >= DelaySeconds;
        }
    }
}
