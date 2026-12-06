using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // TUT04 (DEC-145): steps judged from the local inventory state; while the inventory or menu is open the guide moves into a bubble.
    public sealed partial class TutorialQuestHud
    {
        private TutorialBubble Bubble;
        private InventoryView Inventory;
        private int LastPickedItemId;
        private string HoldText;

        private void InitInventory() => Bubble = new TutorialBubble(transform, Data, BodyFont);

        private void TickInventorySteps()
        {
            switch (Tracker.CurrentCondition)
            {
                case ETutorialCondition.InventoryOpened:
                    if (LocalUiFocus.bInventoryOpen) Report(ETutorialCondition.InventoryOpened);
                    break;
                case ETutorialCondition.AccessoryEquipped:
                    // Equipping then unequipping right away still counts (기획 7-6), so any equipped accessory is enough.
                    if (BoundPlayer.AccessoryCount > 0) Report(ETutorialCondition.AccessoryEquipped);
                    break;
                case ETutorialCondition.WeaponEquipped:
                    if (BoundPlayer.EquippedItemId == Steps[Tracker.StepIndex].EquipItemId) Report(ETutorialCondition.WeaponEquipped);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (Bubble == null) return;
            if (!LocalUiFocus.bAnyPanelOpen || GameplayInputLock.bLocked || BoundPlayer == null || !bStarted)
            {
                Bubble.Hide();
                return;
            }

            if (Tracker.bFinished)
            {
                if (FinishUntil >= 0f) Bubble.Show(null, Data.FinishText, null);
                else Bubble.Hide();
                return;
            }

            if (CompleteUntil >= 0f)
            {
                Bubble.Show(null, HoldText, null);
                return;
            }

            FTutorialStep Step = Steps[Tracker.StepIndex];
            if (LocalUiFocus.bMenuOpen)
            {
                ShowMenuBubble(Step);
                return;
            }

            int ItemId;
            switch (Step.Condition)
            {
                case ETutorialCondition.AccessoryEquipped:
                    ItemId = FindInventory() != null ? Inventory.FindTutorialAccessory(LastPickedItemId) : 0;
                    break;
                case ETutorialCondition.WeaponEquipped:
                    ItemId = Step.EquipItemId;
                    break;
                case ETutorialCondition.InventoryClosed:
                    ItemId = 0;
                    break;
                default:
                    Bubble.Hide();
                    return;
            }

            RectTransform Target = null;
            if (FindInventory() != null && ItemId > 0)
            {
                Target = Inventory.TutorialSelectedItemId == ItemId && Inventory.TutorialActionRect != null ? Inventory.TutorialActionRect : Inventory.FindTutorialItemRect(ItemId);
            }

            if (BoundPlayer.InCombat.Value && ItemId > 0) Bubble.Show(null, Data.InventoryCombatText, Target);
            else Bubble.Show(Step.Keys != null && Step.Keys.Length > 0 ? Step.Keys[0] : null, Step.Description, Target);
        }

        private InventoryView FindInventory()
        {
            if (Inventory == null) Inventory = FindFirstObjectByType<InventoryView>();
            return Inventory;
        }
    }
}
