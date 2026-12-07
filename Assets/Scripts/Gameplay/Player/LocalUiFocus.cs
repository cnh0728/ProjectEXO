using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // Local-only UI open state (inventory, Esc menu, tutorial modal): never synced and never touches Time.timeScale, so the partner keeps playing.
    public static class LocalUiFocus
    {
        private static CursorLockMode PreviousLockState = CursorLockMode.None;
        private static bool bPreviousCursorVisible = true;
        private static int MenuClosedFrame = -1;
        private static int ModalClosedFrame = -1;
        private static int PopupClosedFrame = -1;

        public static bool bInventoryOpen { get; private set; }
        public static bool bMenuOpen { get; private set; }
        public static bool bModalOpen { get; private set; }
        public static bool bPopupOpen { get; private set; }
        // Separate from the tutorial modal so closing one never clears the other's flag.
        public static bool bDeathScreenOpen { get; private set; }
        public static bool bAnyPanelOpen => bInventoryOpen || bMenuOpen || bModalOpen || bPopupOpen || bDeathScreenOpen;
        // UI 명세서 3-1: windows (menu, inventory, status) leave the character playable; only these stop play input.
        public static bool bBlocksPlay => bModalOpen || bPopupOpen || bDeathScreenOpen;
        public static bool bWindowOpen => bInventoryOpen || bMenuOpen;
        // A window in combat or mid-attack hides the cursor so the mouse drives the camera again (UI 명세서 10-4 INV_E01).
        public static bool bCursorSuppressed { get; private set; }

        // Lets the bootstrap's own Esc cursor release skip the frame a panel consumed the key.
        public static int InventoryClosedFrame { get; private set; } = -1;

        public static bool bInventoryClosedThisFrame => InventoryClosedFrame == Time.frameCount;
        public static bool bMenuClosedThisFrame => MenuClosedFrame == Time.frameCount;
        // The key or click that closed the modal must not also reach combat input on the same frame.
        public static bool bModalClosedThisFrame => ModalClosedFrame == Time.frameCount;
        public static bool bPopupClosedThisFrame => PopupClosedFrame == Time.frameCount;
        public static bool bPanelOpenOrClosedThisFrame => bAnyPanelOpen || bInventoryClosedThisFrame || bMenuClosedThisFrame || bModalClosedThisFrame || bPopupClosedThisFrame;

        public static event Action<bool> InventoryOpenChanged;
        public static event Action<bool> MenuOpenChanged;
        // Popups listen to this to close themselves; the tutorial modal is left alone so its step is not lost.
        public static event Action CloseAllRequested;

        // While dragging, Esc cancels the drag instead of closing the inventory.
        public static bool bItemDragging { get; private set; }

        public static event Action ItemDragCancelRequested;

        public static void SetItemDragging(bool bDragging)
        {
            bItemDragging = bDragging;
        }

        public static void RequestCancelItemDrag()
        {
            ItemDragCancelRequested?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bItemDragging = false;
            ItemDragCancelRequested = null;
            // 도메인 리로드를 끈 에디터 설정에서도 이전 플레이의 열림 상태가 남지 않게 한다
            bInventoryOpen = false;
            bMenuOpen = false;
            bModalOpen = false;
            bPopupOpen = false;
            bDeathScreenOpen = false;
            bCursorSuppressed = false;
            InventoryClosedFrame = -1;
            PopupClosedFrame = -1;
            MenuClosedFrame = -1;
            ModalClosedFrame = -1;
            InventoryOpenChanged = null;
            MenuOpenChanged = null;
            CloseAllRequested = null;
        }

        // UI 명세서 3-6: the local player's death closes every window and popup.
        public static void CloseAll()
        {
            CloseAllRequested?.Invoke();
            SetPopupOpen(false);
            SetInventoryOpen(false);
            SetMenuOpen(false);
        }

        public static void ToggleInventory()
        {
            SetInventoryOpen(!bInventoryOpen);
        }

        public static void SetInventoryOpen(bool bOpen)
        {
            if (bInventoryOpen == bOpen)
            {
                return;
            }

            bool bWasAnyOpen = bAnyPanelOpen;
            bInventoryOpen = bOpen;
            if (!bOpen) InventoryClosedFrame = Time.frameCount;
            UpdateCursor(bWasAnyOpen, false);
            InventoryOpenChanged?.Invoke(bOpen);
        }

        public static void SetMenuOpen(bool bOpen)
        {
            if (bMenuOpen == bOpen)
            {
                return;
            }

            bool bWasAnyOpen = bAnyPanelOpen;
            bMenuOpen = bOpen;
            if (!bOpen) MenuClosedFrame = Time.frameCount;
            UpdateCursor(bWasAnyOpen, true);
            MenuOpenChanged?.Invoke(bOpen);
        }

        public static void SetModalOpen(bool bOpen)
        {
            if (bModalOpen == bOpen)
            {
                return;
            }

            bool bWasAnyOpen = bAnyPanelOpen;
            bModalOpen = bOpen;
            if (!bOpen) ModalClosedFrame = Time.frameCount;
            UpdateCursor(bWasAnyOpen, false);
        }

        public static void SetDeathScreenOpen(bool bOpen)
        {
            if (bDeathScreenOpen == bOpen)
            {
                return;
            }

            bool bWasAnyOpen = bAnyPanelOpen;
            bDeathScreenOpen = bOpen;
            UpdateCursor(bWasAnyOpen, false);
        }

        public static void SetPopupOpen(bool bOpen)
        {
            if (bPopupOpen == bOpen)
            {
                return;
            }

            bool bWasAnyOpen = bAnyPanelOpen;
            bPopupOpen = bOpen;
            if (!bOpen) PopupClosedFrame = Time.frameCount;
            UpdateCursor(bWasAnyOpen, false);
        }

        public static void SetCursorSuppressed(bool bSuppressed)
        {
            if (bCursorSuppressed == bSuppressed)
            {
                return;
            }

            bCursorSuppressed = bSuppressed;
            if (bAnyPanelOpen) ApplyOpenCursor();
        }

        private static void ApplyOpenCursor()
        {
            // Only windows may hide the cursor; popups, the tutorial modal and the death screen always need it.
            bool bHide = bCursorSuppressed && !bBlocksPlay;
            Cursor.lockState = bHide ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !bHide;
        }

        // The cursor is saved when the first panel opens and restored when the last one closes, so menu → inventory keeps one saved state.
        private static void UpdateCursor(bool bWasAnyOpen, bool bMenu)
        {
            if (bAnyPanelOpen == bWasAnyOpen)
            {
                if (bAnyPanelOpen) ApplyOpenCursor();
                return;
            }

            if (bAnyPanelOpen)
            {
                // The flow controller may have unlocked the cursor on this same Esc press before the menu opened; leaving the menu returns to play.
                PreviousLockState = bMenu ? CursorLockMode.Locked : Cursor.lockState;
                bPreviousCursorVisible = bMenu ? false : Cursor.visible;
                ApplyOpenCursor();
                return;
            }

            bCursorSuppressed = false;

            // 열기 전에 잠겨 있었을 때만 다시 잠근다. 이미 풀려 있었다면(Esc로 풀어 둔 상태 등) 그 정책을 덮어쓰지 않는다
            if (PreviousLockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = bPreviousCursorVisible;
            }
        }
    }
}
