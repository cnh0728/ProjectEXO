namespace ProjectEXO.Combat.Core
{
    public static class HudVisibilityRules
    {
        // Mob HP bar only in combat (spec 8-4 E08): hidden while idle, patrolling, investigating, bowing, dead or in a boss pre-fight state.
        public static bool IsMobBarVisible(EEnemyState State)
        {
            return State != EEnemyState.Dead && State != EEnemyState.Patrol && State != EEnemyState.Bowing
                && State != EEnemyState.Investigate && State != EEnemyState.PreFight && State != EEnemyState.Intro;
        }
    }
}
