using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectEXO.Networking.Hud
{
    // Hover and left/right click on a code-built cell; uGUI Button has no right click.
    public sealed class UiPointerTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public int Index;
        public Action<int, bool> Hovered;
        public Action<int> LeftClicked;
        public Action<int> RightClicked;

        public void OnPointerEnter(PointerEventData EventData) => Hovered?.Invoke(Index, true);

        public void OnPointerExit(PointerEventData EventData) => Hovered?.Invoke(Index, false);

        public void OnPointerClick(PointerEventData EventData)
        {
            if (EventData.button == PointerEventData.InputButton.Left) LeftClicked?.Invoke(Index);
            else if (EventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(Index);
        }

        private void OnDisable()
        {
            Hovered?.Invoke(Index, false);
        }
    }
}
