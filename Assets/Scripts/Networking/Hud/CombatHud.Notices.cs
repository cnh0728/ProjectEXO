using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Networking.Hud
{
    // Notices (spec 8-4 E09) and the stamina-short blink (E02). Text is built only when an event fires.
    public sealed partial class CombatHud
    {
        private PartyInventory SubscribedInventory;
        private PlayerCombatController SubscribedCombat;
        private bool bPartnerWasDead;

        private void SubscribeNotices()
        {
            NetworkPlayer.LocalItemPickedUp += OnItemPickedUp;
            NetworkPlayer.LocalInventoryFull += OnInventoryFull;
        }

        private void UnsubscribeNotices()
        {
            NetworkPlayer.LocalItemPickedUp -= OnItemPickedUp;
            NetworkPlayer.LocalInventoryFull -= OnInventoryFull;
            SubscribeInventory(null);
            SubscribeCombat(null);
        }

        private void TickNotices()
        {
            SubscribeInventory(PartyInventory.Instance);
            SubscribeCombat(Local != null ? Local.CombatController : null);
            Toasts.Tick(Now);
        }

        private void UpdatePartnerDeath()
        {
            bool bPartnerDead = Partner != null && Partner.bIsDead;
            if (bPartnerDead && !bPartnerWasDead && Local != null && !Local.bIsDead)
            {
                Toasts.Push(Data.AllyDownText, HudToastStack.KindAlert, Now);
            }

            bPartnerWasDead = bPartnerDead;
        }

        private void SubscribeInventory(PartyInventory Target)
        {
            if (SubscribedInventory == Target) return;
            if (SubscribedInventory != null) SubscribedInventory.EquipSlotsIncreased -= OnSlotsIncreased;
            SubscribedInventory = Target;
            if (SubscribedInventory != null) SubscribedInventory.EquipSlotsIncreased += OnSlotsIncreased;
        }

        private void SubscribeCombat(PlayerCombatController Target)
        {
            if (SubscribedCombat == Target) return;
            if (SubscribedCombat != null) SubscribedCombat.StaminaShort -= OnStaminaShort;
            SubscribedCombat = Target;
            if (SubscribedCombat != null) SubscribedCombat.StaminaShort += OnStaminaShort;
        }

        private void OnItemPickedUp(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            // Coins are absorbed by walking over them; a notice per coin pile would flood the stack.
            if (Toasts != null && Inventory != null && Inventory.TryGetItem(ItemId, out ItemData Item) && Item.Kind != EItemKind.Currency)
            {
                Toasts.Push(string.Format(Data.ItemPickupFormat, Item.DisplayName, KoreanParticle.Object(Item.DisplayName)), HudToastStack.KindNormal, Now);
            }
        }

        private void OnInventoryFull()
        {
            Toasts?.Push(Data.InventoryFullText, HudToastStack.KindNormal, Now);
        }

        private void OnSlotsIncreased(int SlotCount)
        {
            Toasts?.Push(string.Format(Data.SlotIncreasedFormat, SlotCount), HudToastStack.KindNormal, Now);
        }

        private void OnStaminaShort()
        {
            StaminaGauge?.Flash(Now);
        }
    }
}
