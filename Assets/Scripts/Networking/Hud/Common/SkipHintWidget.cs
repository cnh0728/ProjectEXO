using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // One skip hint for every skippable screen (intro dialogue, sozi ritual, boss cutscenes): spot, key and wording all come from DA_IntroUi.
    public sealed class SkipHintWidget
    {
        private readonly GameObject Normal;
        private readonly GameObject Waiting;

        public SkipHintWidget(RectTransform Root, IntroUiData Data, UiCommonData Common, TMP_FontAsset Font)
        {
            RectTransform HintBox = PlaceTopLeft(HudWidgets.CreateStretchRect(Root, "SkipHintBox"), Data.SkipHintRect);
            Normal = HintBox.gameObject;
            if (Common != null)
            {
                UiWidgets.CreateKeyHint(HintBox, "SkipHint", Data.SkipKey, Data.SkipText, new Vector2(0f, 0.5f), Vector2.zero, false, Common, Font);
                RectTransform WaitBox = PlaceTopLeft(HudWidgets.CreateStretchRect(Root, "SkipWaitingHintBox"), Data.SkipHintRect);
                UiWidgets.CreateKeyHint(WaitBox, "SkipWaitingHint", Data.SkipKey, Data.SkipWaitingText, new Vector2(1f, 0.5f), Vector2.zero, true, Common, Font);
                Waiting = WaitBox.gameObject;
            }

            Hide();
        }

        public void Show(bool bWaitingForPartner)
        {
            Normal.SetActive(!bWaitingForPartner || Waiting == null);
            if (Waiting != null) Waiting.SetActive(bWaitingForPartner);
        }

        public void Hide()
        {
            Normal.SetActive(false);
            if (Waiting != null) Waiting.SetActive(false);
        }

        // Specs are in 1920×1080 top-left coordinates, the same as the UI spec drawings.
        private static RectTransform PlaceTopLeft(RectTransform Rect, Rect Spec)
        {
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(Spec.x, -Spec.y);
            Rect.sizeDelta = Spec.size;
            return Rect;
        }
    }
}
