namespace ProjectEXO.Combat.Core
{
    // 미니보스 2 고유 규칙: 뒤·왼쪽·오른쪽이 모두 막히면 물러나기(M01)를 빼고 고른다. 두뇌가 매 틱 TickAttack 전에 채운다.
    public sealed class MiniBoss02AttackRules : BossAttackRules
    {
        public bool bRetreatBlocked;

        protected override bool IsBlocked(IBossAttackOption Option)
        {
            return bRetreatBlocked && Option.Kind == EBossActionKind.Retreat;
        }
    }
}
