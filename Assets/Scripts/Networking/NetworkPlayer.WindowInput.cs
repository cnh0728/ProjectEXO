using ProjectEXO.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectEXO.Networking
{
    // UI 명세서 3-1·10-1: windows stay open while the character plays; a click on window UI goes to the window, anywhere else to combat.
    public sealed partial class NetworkPlayer
    {
        private bool bClickStartedOnWindow;

        public bool bIsAttackingLocally => Combat != null && Combat.bIsAttacking;

        private void TickWindowKeys()
        {
            if (InputReader.bMenuPressed || InputReader.bInventoryClosePressed)
            {
                Hud.UiKeyRouter.Apply(Hud.UiKeyRouter.ResolveEsc());
            }
            else if (InputReader.bInventoryPressed)
            {
                Hud.UiKeyRouter.Apply(Hud.UiKeyRouter.ResolveTab());
            }
        }

        private void FilterWindowClicks(ref FCombatInput Input)
        {
            if (!LocalUiFocus.bWindowOpen || !Cursor.visible)
            {
                bClickStartedOnWindow = false;
                return;
            }

            bool bPressed = Input.bAttack || Input.bParry;
            bool bHeld = bPressed || Input.bAttackHeld || Input.bGuardHeld;
            if (bPressed) bClickStartedOnWindow = IsPointerOverWindow();
            if (!bClickStartedOnWindow) return;

            // A press that began on the window stays the window's until the button is let go, so dragging off a cell never starts a charge.
            Input.bAttack = false;
            Input.bAttackHeld = false;
            Input.bAttackReleased = false;
            Input.bParry = false;
            Input.bGuardHeld = false;
            if (!bHeld) bClickStartedOnWindow = false;
        }

        private static bool IsPointerOverWindow()
        {
            EventSystem Events = EventSystem.current;
            return Events != null && Events.IsPointerOverGameObject();
        }
    }
}
