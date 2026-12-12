using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // One skip hint for every skippable screen (intro dialogue, sozi ritual, boss cutscenes): spot, key and wording all come from DA_IntroUi.
    public sealed class SkipHintWidget
    {
        private static readonly Vector2 SpecSize = new Vector2(1920f, 1080f);

        private readonly GameObject Normal;
        private readonly GameObject Waiting;

        public SkipHintWidget(RectTransform Root, IntroUiData Data, UiCommonData Common, TMP_FontAsset Font)
        {
            RectTransform HintBox = PlaceBottomRight(HudWidgets.CreateStretchRect(Root, "SkipHintBox"), Data.SkipHintRect);
            Normal = HintBox.gameObject;
            if (Common != null)
            {
                UiWidgets.CreateKeyHint(HintBox, "SkipHint", Data.SkipKey, Data.SkipText, new Vector2(0f, 0.5f), Vector2.zero, false, Common, Font);
                RectTransform WaitBox = PlaceBottomRight(HudWidgets.CreateStretchRect(Root, "SkipWaitingHintBox"), Data.SkipHintRect);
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

        // The spec is in 1920×1080 top-left coordinates; pinning it to the bottom-right corner keeps it on screen at other aspect ratios.
        private static RectTransform PlaceBottomRight(RectTransform Rect, Rect Spec)
        {
            Rect.anchorMin = Rect.anchorMax = new Vector2(1f, 0f);
            Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(Spec.x - SpecSize.x, SpecSize.y - Spec.y);
            Rect.sizeDelta = Spec.size;
            return Rect;
        }
    }
}
