using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking.Flow
{
    // Title screen 게임 종료 → 확인 팝업 (UI 명세서 4장 TTL_E05).
    public sealed partial class GameFlowController
    {
        private void OnQuitClicked()
        {
            if (StateValue != EGameFlowState.MainMenu) return;
            if (View.QuitPopup == null)
            {
                Application.Quit();
                return;
            }

            View.QuitPopup.Open(View.QuitConfirmMessage, Application.Quit);
        }

        // Player input is not running on the title screen, so Esc for the popup is read here.
        private void TickQuitPopupKeys()
        {
            if (View.QuitPopup == null || !View.QuitPopup.bIsOpen) return;
            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame) View.QuitPopup.Cancel();
        }
    }
}
