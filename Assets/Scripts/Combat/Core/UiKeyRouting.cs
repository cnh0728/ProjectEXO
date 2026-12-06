namespace ProjectEXO.Combat.Core
{
    public enum EUiKeyAction
    {
        None,
        ClosePopup,
        CancelItemDrag,
        CloseInventory,
        CloseStatus,
        CloseMenu,
        OpenMenu,
        OpenInventory,
        MenuToInventory,
    }

    public struct FUiFocusState
    {
        public bool bPopupOpen;
        public bool bModalOpen;
        public bool bInventoryOpen;
        public bool bItemDragging;
        public bool bMenuOpen;
        public bool bStatusOpen;
    }

    // UI 명세서 3-6: Esc closes the top window only (popup → inventory → status → menu); only one window stays open at a time.
    public static class UiKeyRouting
    {
        public static EUiKeyAction ResolveEsc(in FUiFocusState State)
        {
            if (State.bPopupOpen) return EUiKeyAction.ClosePopup;
            if (State.bInventoryOpen) return State.bItemDragging ? EUiKeyAction.CancelItemDrag : EUiKeyAction.CloseInventory;
            // The tutorial modal closes only from its own button so a habitual Esc does not skip it.
            if (State.bModalOpen) return EUiKeyAction.None;
            if (State.bStatusOpen) return EUiKeyAction.CloseStatus;
            return State.bMenuOpen ? EUiKeyAction.CloseMenu : EUiKeyAction.OpenMenu;
        }

        public static EUiKeyAction ResolveTab(in FUiFocusState State)
        {
            if (State.bPopupOpen || State.bModalOpen) return EUiKeyAction.None;
            if (State.bInventoryOpen) return State.bItemDragging ? EUiKeyAction.None : EUiKeyAction.CloseInventory;
            return State.bMenuOpen ? EUiKeyAction.MenuToInventory : EUiKeyAction.OpenInventory;
        }
    }
}
