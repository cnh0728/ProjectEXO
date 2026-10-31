namespace ProjectEXO.Combat.Core
{
    /// <summary>적중 판정에서 아군 오인을 거르기 위한 진영. 협동 PvE라 둘뿐이다.</summary>
    public enum ECombatTeam : byte
    {
        Player = 0,
        Enemy = 1
    }
}
