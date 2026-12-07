using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Networking.Hud
{
    // Applies UiKeyRouting decisions to the local windows. The rule itself lives in Combat.Core so it can be tested without scenes.
    public static class UiKeyRouter
    {
        public static FUiFocusState CurrentState()
        {
            GameMenuView Menu = GameMenuView.Current;
            return new FUiFocusState
            {
                bPopupOpen = LocalUiFocus.bPopupOpen,
                bModalOpen = LocalUiFocus.bModalOpen,
                bInventoryOpen = LocalUiFocus.bInventoryOpen,
                bItemDragging = LocalUiFocus.bItemDragging,
                bMenuOpen = LocalUiFocus.bMenuOpen,
                bStatusOpen = Menu != null && Menu.bStatusOpen,
                bDowned = NetworkPlayer.Local != null && NetworkPlayer.Local.bIsDead,
            };
        }

        public static EUiKeyAction ResolveEsc()
        {
            FUiFocusState State = CurrentState();
            return UiKeyRouting.ResolveEsc(in State);
        }

        public static EUiKeyAction ResolveTab()
        {
            FUiFocusState State = CurrentState();
            return UiKeyRouting.ResolveTab(in State);
        }

        public static void Apply(EUiKeyAction Action)
        {
            switch (Action)
            {
                case EUiKeyAction.ClosePopup:
                    if (UiConfirmPopup.Current != null) UiConfirmPopup.Current.Cancel();
                    else LocalUiFocus.SetPopupOpen(false);
                    break;
                case EUiKeyAction.CancelItemDrag:
                    LocalUiFocus.RequestCancelItemDrag();
                    break;
                case EUiKeyAction.CloseInventory:
                    LocalUiFocus.SetInventoryOpen(false);
                    break;
                case EUiKeyAction.CloseStatus:
                    LocalUiFocus.SetMenuOpen(false);
                    break;
                case EUiKeyAction.CloseMenu:
                    LocalUiFocus.SetMenuOpen(false);
                    break;
                case EUiKeyAction.OpenMenu:
                    // Scenes without an Esc menu ignore the key.
                    if (GameMenuView.bExists) LocalUiFocus.SetMenuOpen(true);
                    break;
                case EUiKeyAction.OpenInventory:
                    LocalUiFocus.SetInventoryOpen(true);
                    break;
                case EUiKeyAction.MenuToInventory:
                    // Open first so the saved cursor state survives the hand-over (LocalUiFocus.UpdateCursor).
                    LocalUiFocus.SetInventoryOpen(true);
                    LocalUiFocus.SetMenuOpen(false);
                    break;
            }
        }
    }
}
