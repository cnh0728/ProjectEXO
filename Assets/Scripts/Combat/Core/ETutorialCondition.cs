namespace ProjectEXO.Combat.Core
{
    public enum ETutorialCondition : byte
    {
        None = 0,
        Crouch = 4,
        LightComboHit = 6,
        ChargedHeavyHit = 7,
        Guard = 8,
        Parry = 9,
        CounterHit = 10,
        PerfectDodge = 11,
        PerfectDodgeAttackHit = 12,
        ItemPickup = 13,
        CoverReached = 16,
        BellRung = 17,
        LureArrived = 18,
        BackAttackHit = 19,
        WeakPointHit = 20,
        PartnerReady = 21,
        TutorialMobKilled = 22,
        InventoryOpened = 23,
        AccessoryEquipped = 24,
        WeaponEquipped = 25,
        InventoryClosed = 26,
        MenuOpened = 27,
        StatusOpened = 28,
        StatusClosed = 29,
        DoorOpened = 30,
        HealthShown = 31,
        StaminaSpent = 32,
        LockOn = 33,
        Jumped = 34
    }
}
