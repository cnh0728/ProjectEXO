using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 줍기 안내 [HUD_E10]: 가장 가까운 주울 수 있는 아이템 위에 [E] 줍기.
    internal sealed class HudPickupPrompt
    {
        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly HudData Data;
        private bool bVisible = true;

        public bool bIsVisible => bVisible;

        public HudPickupPrompt(RectTransform InCanvasRect, HudData InData, UiCommonData Common, TMP_FontAsset Font)
        {
            CanvasRect = InCanvasRect;
            Data = InData;
            Vector2 Center = new Vector2(0.5f, 0.5f);
            Root = HudWidgets.CreateRect(InCanvasRect, "PickupPrompt", Center, Center, new Vector2(0.5f, 0f), Vector2.zero, Data.PickupSize);
            HudWidgets.AddImage(Root, Data.PickupBackColor);

            float Inset = (Data.PickupSize.y - Common.KeySize) * 0.5f;
            Vector2 Left = new Vector2(0f, 0.5f);
            RectTransform KeyRect = HudWidgets.CreateRect(Root, "Key", Left, Left, Left, new Vector2(Inset, 0f), new Vector2(Common.KeySize, Common.KeySize));
            Image Key = HudWidgets.AddImage(KeyRect, Common.KeyColor);
            if (Common.KeySprite != null)
            {
                Key.sprite = Common.KeySprite;
                Key.type = Common.KeySprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }

            SetText(HudWidgets.CreateLabel(KeyRect, "Text", Common.KeyFontSize, Common.KeyTextColor, TextAlignmentOptions.Center, 0f), Data.PickupKey, Font);

            float LabelLeft = Inset + Common.KeySize;
            RectTransform LabelRect = HudWidgets.CreateStretchRect(Root, "Label");
            LabelRect.offsetMin = new Vector2(LabelLeft, 0f);
            SetText(HudWidgets.AddText(LabelRect, Common.HintFontSize, Common.HintTextColor, TextAlignmentOptions.Center, 0f), Data.PickupLabel, Font);

            SetVisible(false);
        }

        public void Tick(Camera ViewCamera, Transform Target)
        {
            if (ViewCamera == null || Target == null)
            {
                SetVisible(false);
                return;
            }

            Vector3 ScreenPoint = ViewCamera.WorldToScreenPoint(Target.position + Vector3.up * Data.PickupHeightOffset);
            if (ScreenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
            {
                SetVisible(false);
                return;
            }

            Root.anchoredPosition = LocalPoint;
            SetVisible(true);
        }

        public void SetVisible(bool bInVisible)
        {
            if (bVisible == bInVisible) return;
            bVisible = bInVisible;
            Root.gameObject.SetActive(bInVisible);
        }

        private static void SetText(TextMeshProUGUI Label, string Value, TMP_FontAsset Font)
        {
            if (Label == null) return;
            Label.text = Value;
            if (Font != null) Label.font = Font;
        }
    }
}
