using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    internal enum ETutorialBubblePlacement : byte
    {
        Auto,
        Right,
        BottomCenter
    }

    // In-inventory and in-menu guide (기획 3-2): a bubble next to the thing it points at, drawn above the inventory and menu canvases.
    internal sealed class TutorialBubble
    {
        private const float KeyPadding = 12f;
        private const float KeyGap = 12f;
        private const float ArrowSize = 14f;

        private readonly TutorialQuestData Data;
        private readonly Canvas BubbleCanvas;
        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly RectTransform Arrow;
        private readonly RectTransform KeyBox;
        private readonly TextMeshProUGUI KeyText;
        private readonly TextMeshProUGUI Body;
        private readonly RectTransform Frame;
        private readonly Vector3[] Corners = new Vector3[4];
        private Vector2 Min;
        private Vector2 Max;
        private string ShownKey;
        private string ShownBody;

        public TutorialBubble(Transform Parent, TutorialQuestData InData, TMP_FontAsset Font)
        {
            Data = InData;
            BubbleCanvas = HudWidgets.CreateOverlayCanvas(Parent, "TutorialBubbleCanvas", new Vector2(1920f, 1080f), Data.BubbleSortingOrder);
            CanvasRect = (RectTransform)BubbleCanvas.transform;
            Vector2 Center = new Vector2(0.5f, 0.5f);

            Frame = HudWidgets.CreateRect(CanvasRect, "Highlight", Center, Center, Vector2.zero, Vector2.zero, Vector2.zero);
            AddEdge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f));
            AddEdge("Bottom", Vector2.zero, new Vector2(1f, 0f));
            AddEdge("Left", Vector2.zero, new Vector2(0f, 1f));
            AddEdge("Right", new Vector2(1f, 0f), Vector2.one);

            Root = HudWidgets.CreateRect(CanvasRect, "Bubble", Center, Center, Center, Vector2.zero, new Vector2(Data.BubbleWidth, 80f));
            Arrow = HudWidgets.CreateRect(Root, "Arrow", Center, Center, Center, Vector2.zero, new Vector2(ArrowSize, ArrowSize));
            Arrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
            HudWidgets.AddImage(Arrow, Data.PanelColor);
            HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Background"), Data.PanelColor);

            KeyBox = HudWidgets.CreateTopLeftRect(Root, "Key", Vector2.zero, Vector2.zero);
            HudWidgets.AddImage(KeyBox, Data.KeyBackColor);
            KeyText = HudWidgets.AddText(HudWidgets.CreateStretchRect(KeyBox, "Text"), Data.KeyFontSize, Data.KeyTextColor, TextAlignmentOptions.Center, 0f);
            KeyText.fontStyle = FontStyles.Bold;
            Body = HudWidgets.AddText(HudWidgets.CreateTopLeftRect(Root, "Body", Vector2.zero, Vector2.zero), Data.BodyFontSize, Data.BodyColor, TextAlignmentOptions.MidlineLeft, 0f);
            Body.textWrappingMode = TextWrappingModes.Normal;
            if (Font != null)
            {
                KeyText.font = Font;
                Body.font = Font;
            }

            Hide();
        }

        private void AddEdge(string Name, Vector2 AnchorMin, Vector2 AnchorMax)
        {
            RectTransform Edge = HudWidgets.CreateRect(Frame, Name, AnchorMin, AnchorMax, Vector2.zero, Vector2.zero, Vector2.zero);
            Edge.offsetMin = Vector2.zero;
            Edge.offsetMax = Vector2.zero;
            if (AnchorMin.y == AnchorMax.y) Edge.sizeDelta = new Vector2(0f, Data.HighlightThickness);
            else Edge.sizeDelta = new Vector2(Data.HighlightThickness, 0f);
            Edge.pivot = AnchorMin;
            HudWidgets.AddImage(Edge, Data.HighlightColor);
        }

        public void Hide()
        {
            if (BubbleCanvas.enabled) BubbleCanvas.enabled = false;
        }

        public void Show(string Key, string InBody, RectTransform Target, ETutorialBubblePlacement Placement = ETutorialBubblePlacement.Auto)
        {
            if (Key != ShownKey || InBody != ShownBody)
            {
                ShownKey = Key;
                ShownBody = InBody;
                bool bKey = !string.IsNullOrEmpty(Key);
                KeyBox.gameObject.SetActive(bKey);
                if (bKey) KeyText.text = Key;
                Body.text = InBody;
                Layout(bKey);
            }

            Place(Target, Placement);
            BubbleCanvas.enabled = true;
        }

        private void Layout(bool bKey)
        {
            float Width = Data.BubbleWidth;
            float X = Data.Padding.x;
            if (bKey)
            {
                float KeyWidth = KeyText.GetPreferredValues(KeyText.text).x + KeyPadding * 2f;
                KeyBox.anchoredPosition = new Vector2(X, -Data.Padding.y);
                KeyBox.sizeDelta = new Vector2(KeyWidth, Data.KeyHeight);
                X += KeyWidth + KeyGap;
            }

            float BodyWidth = Width - X - Data.Padding.x;
            float Height = Mathf.Max(bKey ? Data.KeyHeight : 0f, Body.GetPreferredValues(Body.text, BodyWidth, 0f).y);
            Body.rectTransform.anchoredPosition = new Vector2(X, -Data.Padding.y);
            Body.rectTransform.sizeDelta = new Vector2(BodyWidth, Height);
            if (bKey) KeyBox.anchoredPosition = new Vector2(Data.Padding.x, -Data.Padding.y - (Height - Data.KeyHeight) * 0.5f);
            Root.sizeDelta = new Vector2(Width, Height + Data.Padding.y * 2f);
        }

        private void Place(RectTransform Target, ETutorialBubblePlacement Placement)
        {
            Vector2 Half = CanvasRect.rect.size * 0.5f;
            Vector2 Size = Root.sizeDelta;
            bool bTarget = Target != null && TryGetLocalBounds(Target, out Min, out Max);
            Frame.gameObject.SetActive(bTarget);
            if (bTarget)
            {
                float T = Data.HighlightThickness;
                Frame.anchoredPosition = Min - new Vector2(T, T);
                Frame.sizeDelta = Max - Min + new Vector2(T * 2f, T * 2f);
            }

            if (Placement == ETutorialBubblePlacement.BottomCenter)
            {
                Arrow.gameObject.SetActive(false);
                Root.anchoredPosition = new Vector2(0f, -Half.y + Data.BubbleBottomOffset + Size.y * 0.5f);
                return;
            }

            if (!bTarget)
            {
                Arrow.gameObject.SetActive(false);
                Root.anchoredPosition = new Vector2(Half.x - Data.BubbleFallbackOffset.x - Size.x * 0.5f, -Half.y + Data.BubbleFallbackOffset.y + Size.y * 0.5f);
                return;
            }

            float Offset = Data.BubbleGap + ArrowSize * 0.5f;
            Arrow.gameObject.SetActive(true);
            if (Placement == ETutorialBubblePlacement.Right)
            {
                float RightX = Mathf.Min(Max.x + Offset + Size.x * 0.5f, Half.x - Size.x * 0.5f);
                float RightY = Mathf.Clamp((Min.y + Max.y) * 0.5f, -Half.y + Size.y * 0.5f, Half.y - Size.y * 0.5f);
                Root.anchoredPosition = new Vector2(RightX, RightY);
                Arrow.anchoredPosition = new Vector2(-Size.x * 0.5f, Mathf.Clamp((Min.y + Max.y) * 0.5f - RightY, -Size.y * 0.5f + ArrowSize, Size.y * 0.5f - ArrowSize));
                return;
            }

            bool bBelow = Min.y - Offset - Size.y >= -Half.y;
            float CenterX = Mathf.Clamp((Min.x + Max.x) * 0.5f, -Half.x + Size.x * 0.5f, Half.x - Size.x * 0.5f);
            float CenterY = bBelow ? Min.y - Offset - Size.y * 0.5f : Max.y + Offset + Size.y * 0.5f;
            Root.anchoredPosition = new Vector2(CenterX, CenterY);

            float ArrowX = Mathf.Clamp((Min.x + Max.x) * 0.5f - CenterX, -Size.x * 0.5f + ArrowSize, Size.x * 0.5f - ArrowSize);
            Arrow.anchoredPosition = new Vector2(ArrowX, bBelow ? Size.y * 0.5f : -Size.y * 0.5f);
        }

        private bool TryGetLocalBounds(RectTransform Target, out Vector2 OutMin, out Vector2 OutMax)
        {
            OutMin = OutMax = Vector2.zero;
            Canvas Source = Target.GetComponentInParent<Canvas>();
            if (Source == null) return false;
            Camera SourceCamera = Source.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Source.rootCanvas.worldCamera;
            Target.GetWorldCorners(Corners);
            for (int I = 0; I < 4; I++)
            {
                Vector2 Screen = RectTransformUtility.WorldToScreenPoint(SourceCamera, Corners[I]);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, Screen, null, out Vector2 Local)) return false;
                OutMin = I == 0 ? Local : Vector2.Min(OutMin, Local);
                OutMax = I == 0 ? Local : Vector2.Max(OutMax, Local);
            }

            return true;
        }
    }
}
