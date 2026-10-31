namespace ProjectEXO.Combat.Core
{
    /// <summary>적 상태 (Combat_Player.md §2). 호스트가 소유하고 전이한다.</summary>
    public enum EEnemyState : byte
    {
        Normal = 0,
        Groggy = 1,
        Dead = 2
    }
}
