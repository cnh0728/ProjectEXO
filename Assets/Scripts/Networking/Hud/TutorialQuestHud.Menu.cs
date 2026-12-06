using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Networking.Hud
{
    // TUT05 (DEC-145): steps judged from the local Esc menu state; while the menu is open the guide sits next to the button or column it points at.
    public sealed partial class TutorialQuestHud
    {
        private void TickMenuSteps()
        {
            GameMenuView Menu = GameMenuView.Current;
            switch (Tracker.CurrentCondition)
            {
                case ETutorialCondition.InventoryClosed:
                    if (!LocalUiFocus.bInventoryOpen) Report(ETutorialCondition.InventoryClosed);
                    break;
                case ETutorialCondition.MenuOpened:
                    if (LocalUiFocus.bMenuOpen) Report(ETutorialCondition.MenuOpened);
                    break;
                case ETutorialCondition.StatusOpened:
                    if (Menu != null && Menu.bStatusOpen) Report(ETutorialCondition.StatusOpened);
                    break;
                case ETutorialCondition.StatusClosed:
                    if (Menu == null || !Menu.bStatusOpen) Report(ETutorialCondition.StatusClosed);
                    break;
            }
        }

        private void ShowMenuBubble(FTutorialStep Step)
        {
            GameMenuView Menu = GameMenuView.Current;
            string Key = Step.Keys != null && Step.Keys.Length > 0 ? Step.Keys[0] : null;
            if (Menu != null && Step.Condition == ETutorialCondition.StatusOpened && !Menu.bStatusOpen)
            {
                Bubble.Show(Key, Step.Description, Menu.StatusButtonRect, ETutorialBubblePlacement.Right);
            }
            else if (Menu != null && Step.Condition == ETutorialCondition.StatusClosed && Menu.bStatusOpen)
            {
                Bubble.Show(Key, Step.Description, Menu.PartnerColumnRect, ETutorialBubblePlacement.BottomCenter);
            }
            else
            {
                Bubble.Hide();
            }
        }
    }
}
