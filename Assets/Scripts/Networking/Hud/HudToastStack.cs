using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 알림 [HUD_E09]: 오른쪽 상자 최대 3개, 새 알림은 아래, 3초, 0.2초 페이드. 규칙은 HudToastQueue.
    internal sealed class HudToastStack
    {
        public const int KindNormal = 0;
        public const int KindAlert = 1;

        private sealed class FBox
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public TextMeshProUGUI Label;
            public float Height;
        }

        private readonly HudData Data;
        private readonly HudToastQueue Queue;
        private readonly FBox[] Boxes;
        private readonly float MaxTextHeight;

        public int Count => Queue.Count;
        public FHudToast this[int Index] => Queue[Index];

        public HudToastStack(RectTransform Canvas, HudData InData, TMP_FontAsset Font)
        {
            Data = InData;
            Queue = new HudToastQueue(Data.ToastMaxCount);
            Boxes = new FBox[Queue.Capacity];
            RectTransform Layer = HudWidgets.CreateStretchRect(Canvas, "Toasts");
            for (int I = 0; I < Boxes.Length; I++)
            {
                Boxes[I] = CreateBox(Layer, I, Font);
            }

            MaxTextHeight = MeasureMaxTextHeight();
        }

        public void Push(string Text, int Kind, float Now)
        {
            if (string.IsNullOrEmpty(Text)) return;
            Queue.Push(Text, Kind, Now);
            Relayout();
        }

        public void Clear()
        {
            Queue.Clear();
            Relayout();
        }

        public void Tick(float Now)
        {
            if (Queue.Expire(Now, Data.ToastSeconds))
            {
                Relayout();
            }

            for (int I = 0; I < Queue.Count; I++)
            {
                FHudToast Toast = Queue[I];
                Boxes[I].Group.alpha = HudToastQueue.Alpha(in Toast, Now, Data.ToastSeconds, Data.ToastFadeSeconds);
            }
        }

        // Runs only when the list changes, so the text mesh and preferred height are rebuilt per event, not per frame.
        private void Relayout()
        {
            float Y = -Data.ToastPosition.y;
            for (int I = 0; I < Boxes.Length; I++)
            {
                FBox Box = Boxes[I];
                bool bUsed = I < Queue.Count;
                if (Box.Root.gameObject.activeSelf != bUsed) Box.Root.gameObject.SetActive(bUsed);
                if (!bUsed) continue;

                FHudToast Toast = Queue[I];
                if (Box.Label != null)
                {
                    if (!ReferenceEquals(Box.Label.text, Toast.Text)) Box.Label.text = Toast.Text;
                    Box.Label.color = Toast.Kind == KindAlert ? Data.ToastAlertColor : Data.ToastTextColor;
                    float TextHeight = Mathf.Min(MaxTextHeight, Box.Label.GetPreferredValues(Toast.Text, Data.ToastWidth - Data.ToastPadding.x * 2f, 0f).y);
                    Box.Height = Mathf.Max(Data.ToastMinHeight, TextHeight + Data.ToastPadding.y * 2f);
                }
                else
                {
                    Box.Height = Data.ToastMinHeight;
                }

                Box.Root.anchoredPosition = new Vector2(Data.ToastPosition.x, Y);
                Box.Root.sizeDelta = new Vector2(Data.ToastWidth, Box.Height);
                Y -= Box.Height + Data.ToastGap;
            }
        }

        private FBox CreateBox(RectTransform Layer, int Index, TMP_FontAsset Font)
        {
            Vector2 TopLeft = new Vector2(0f, 1f);
            RectTransform Root = HudWidgets.CreateRect(Layer, "Toast" + Index, TopLeft, TopLeft, TopLeft, Vector2.zero, new Vector2(Data.ToastWidth, Data.ToastMinHeight));
            Image Back = HudWidgets.AddImage(Root, Data.ToastBackColor);
            if (Data.ToastSprite != null)
            {
                Back.sprite = Data.ToastSprite;
                Back.type = Data.ToastSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }

            CanvasGroup Group = Root.gameObject.AddComponent<CanvasGroup>();
            Group.blocksRaycasts = false;
            Group.interactable = false;

            RectTransform LabelRect = HudWidgets.CreateStretchRect(Root, "Text");
            LabelRect.offsetMin = new Vector2(Data.ToastPadding.x, Data.ToastPadding.y);
            LabelRect.offsetMax = new Vector2(-Data.ToastPadding.x, -Data.ToastPadding.y);
            TextMeshProUGUI Label = HudWidgets.AddText(LabelRect, Data.ToastFontSize, Data.ToastTextColor, TextAlignmentOptions.MidlineLeft, 0f);
            if (Label != null)
            {
                if (Font != null) Label.font = Font;
                Label.textWrappingMode = TextWrappingModes.Normal;
                Label.overflowMode = TextOverflowModes.Truncate;
                Label.maxVisibleLines = Data.ToastMaxLines;
            }

            Root.gameObject.SetActive(false);
            return new FBox { Root = Root, Group = Group, Label = Label, Height = Data.ToastMinHeight };
        }

        private float MeasureMaxTextHeight()
        {
            TextMeshProUGUI Probe = Boxes.Length > 0 ? Boxes[0].Label : null;
            if (Probe == null) return Data.ToastMinHeight;
            string Lines = "가";
            for (int I = 1; I < Data.ToastMaxLines; I++) Lines += "\n가";
            return Probe.GetPreferredValues(Lines, 10000f, 0f).y;
        }
    }
}
