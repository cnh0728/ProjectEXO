using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    internal sealed class BossGuideWindow
    {
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private const float TitleLineHeight = 1.25f;

        private readonly TutorialQuestData Data;
        private readonly Canvas Canvas;
        private readonly TextMeshProUGUI Title;
        private readonly TextMeshProUGUI Category;
        private readonly Image Picture;
        private readonly RectTransform DotRow;
        private readonly TextMeshProUGUI Body;
        private readonly Button Previous;
        private readonly Button Next;
        private readonly Button Confirm;
        private readonly List<Image> Dots = new List<Image>();

        public bool bVisible
        {
            get => Canvas.enabled;
            set => Canvas.enabled = value;
        }

        public BossGuideWindow(Transform Parent, TutorialQuestData InData, TMP_FontAsset TitleFont, TMP_FontAsset BodyFont, Action OnPrevious, Action OnNext, Action OnConfirm)
        {
            Data = InData;
            Canvas = HudWidgets.CreateOverlayCanvas(Parent, "BossGuideCanvas", new Vector2(1920f, 1080f), Data.ModalSortingOrder);
            Canvas.gameObject.AddComponent<GraphicRaycaster>();
            RectTransform CanvasRect = (RectTransform)Canvas.transform;
            HudWidgets.AddImage(HudWidgets.CreateStretchRect(CanvasRect, "Dim"), Data.ModalDimColor).raycastTarget = true;

            RectTransform Window = HudWidgets.CreateRect(CanvasRect, "Window", Center, Center, Center, Vector2.zero, Data.ModalWindowSize);
            Image Back = HudWidgets.AddImage(Window, Data.ModalWindowSprite != null ? Color.white : Data.ModalColor);
            Back.sprite = Data.ModalWindowSprite;
            Back.raycastTarget = true;

            float Y = Data.ModalTopPadding;
            float TitleHeight = Data.ModalTitleFontSize * TitleLineHeight;
            Title = AddText(AddRow(Window, "Title", ref Y, new Vector2(Data.ModalTextWidth, TitleHeight)), TitleFont, Data.ModalTitleFontSize, Data.ModalTitleColor);

            RectTransform Tag = AddRow(Window, "Category", ref Y, Data.ModalTagSize);
            HudWidgets.AddImage(Tag, Color.white).sprite = Data.ModalTagSprite;
            Category = AddText(HudWidgets.CreateStretchRect(Tag, "Text"), TitleFont, Data.ModalTagFontSize, Data.ModalTitleColor);

            float FrameTop = Y;
            Vector2 FrameSize = Data.ModalImageSize + Vector2.one * (Data.ModalFrameThickness * 2f);
            RectTransform Frame = AddRow(Window, "Picture", ref Y, FrameSize);
            Picture = HudWidgets.AddImage(HudWidgets.CreateRect(Frame, "Image", Center, Center, Center, Vector2.zero, Data.ModalImageSize), Color.white);
            Picture.preserveAspect = true;
            Image FrameImage = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Frame, "Frame"), Color.white);
            FrameImage.sprite = Data.ModalFrameSprite;
            FrameImage.type = Image.Type.Sliced;
            FrameImage.enabled = Data.ModalFrameSprite != null;

            DotRow = AddRow(Window, "Dots", ref Y, new Vector2(FrameSize.x, Data.DotSize));
            Body = AddText(AddRow(Window, "Body", ref Y, new Vector2(Data.ModalTextWidth, Data.ModalBodyHeight)), BodyFont, Data.ModalBodyFontSize, Data.ModalBodyColor);
            if (Data.bBoldBody) Body.fontStyle = FontStyles.Bold;
            Body.lineSpacing = Data.ModalBodyLineSpacing;

            Confirm = UiWidgets.CreateButton01(Window, "Confirm", Data.ModalConfirmLabel, Data.UiCommon, TitleFont);
            Confirm.GetComponentInChildren<TextMeshProUGUI>(true).fontSize = Data.ModalButtonFontSize;
            RectTransform ButtonRect = (RectTransform)Confirm.transform;
            ButtonRect.anchorMin = ButtonRect.anchorMax = ButtonRect.pivot = TopCenter;
            ButtonRect.anchoredPosition = new Vector2(0f, -Y);
            ButtonRect.sizeDelta = Data.ModalButtonSize;
            BindButton(Confirm, OnConfirm);

            float ArrowY = FrameTop + FrameSize.y * 0.5f;
            Previous = CreateArrow(Window, "Previous", -1f, ArrowY, Data.ModalPreviousKey, BodyFont, OnPrevious);
            Next = CreateArrow(Window, "Next", 1f, ArrowY, Data.ModalNextKey, BodyFont, OnNext);
            Canvas.enabled = false;
        }

        public void Show(BossGuideData Guide, int PageIndex)
        {
            FBossGuidePage Page = Guide.Pages[PageIndex];
            bool bLast = PageIndex == Guide.Pages.Length - 1;
            Title.text = Guide.Title;
            Category.text = Page.Category;
            Body.text = Page.Body;
            Picture.sprite = Page.Image;
            Picture.enabled = Page.Image != null;
            Previous.interactable = PageIndex > 0;
            Next.interactable = !bLast;
            UiWidgets.SetButtonLabel(Confirm, bLast ? Data.ModalConfirmLabel : Data.ModalNextLabel);
            ShowDots(Guide.Pages.Length, PageIndex);
        }

        private void ShowDots(int Count, int Current)
        {
            float Step = Data.DotSize + Data.ModalDotGap;
            while (Dots.Count < Count)
            {
                Dots.Add(HudWidgets.AddImage(HudWidgets.CreateRect(DotRow, "Dot", Center, Center, Center, Vector2.zero, Vector2.one * Data.DotSize), Color.white));
            }

            for (int I = 0; I < Dots.Count; I++)
            {
                Dots[I].enabled = I < Count;
                Dots[I].sprite = I == Current ? Data.DotFilled : Data.DotEmpty;
                Dots[I].rectTransform.anchoredPosition = new Vector2((I - (Count - 1) * 0.5f) * Step, 0f);
            }
        }

        private Button CreateArrow(RectTransform Window, string Name, float Side, float Top, string Key, TMP_FontAsset KeyFont, Action OnClick)
        {
            RectTransform Rect = HudWidgets.CreateRect(Window, Name, TopCenter, TopCenter, Center, new Vector2(Side * Data.ModalArrowOffset, -Top), Data.ModalArrowSize);
            Image Arrow = HudWidgets.AddImage(Rect, Color.white);
            Arrow.sprite = Data.ModalArrowSprite;
            Arrow.raycastTarget = true;
            Rect.localScale = new Vector3(Side, 1f, 1f);

            Button Result = Rect.gameObject.AddComponent<Button>();
            Result.targetGraphic = Arrow;
            ColorBlock Colors = Result.colors;
            Colors.normalColor = Data.ModalArrowColor;
            Colors.highlightedColor = Colors.pressedColor = Colors.selectedColor = Data.ModalArrowHoverColor;
            Colors.disabledColor = Data.ModalArrowDisabledColor;
            Colors.fadeDuration = Data.UiCommon.ButtonFadeSeconds;
            Result.colors = Colors;
            BindButton(Result, OnClick);

            float KeyTop = Top + Data.ModalArrowSize.y * 0.5f + Data.ModalGap + Data.ModalKeySize * 0.5f;
            RectTransform KeyRect = HudWidgets.CreateRect(Window, Name + "Key", TopCenter, TopCenter, Center, new Vector2(Side * Data.ModalArrowOffset, -KeyTop), Vector2.one * Data.ModalKeySize);
            TextMeshProUGUI KeyText = UiWidgets.AddKeyFace(KeyRect, Data.ModalKeySize * 0.5f, Data.UiCommon, KeyFont);
            if (KeyText != null)
            {
                KeyText.text = Key;
                KeyText.fontStyle = FontStyles.Bold;
            }

            return Result;
        }

        // A selected button would also receive Enter/Space from the EventSystem and turn two pages at once.
        private static void BindButton(Button Target, Action OnClick)
        {
            Navigation Mode = Target.navigation;
            Mode.mode = Navigation.Mode.None;
            Target.navigation = Mode;
            Target.onClick.AddListener(() => OnClick());
        }

        private RectTransform AddRow(RectTransform Window, string Name, ref float Y, Vector2 Size)
        {
            RectTransform Rect = HudWidgets.CreateRect(Window, Name, TopCenter, TopCenter, TopCenter, new Vector2(0f, -Y), Size);
            Y += Size.y + Data.ModalGap;
            return Rect;
        }

        private static TextMeshProUGUI AddText(RectTransform Rect, TMP_FontAsset TextFont, float Size, Color Color)
        {
            TextMeshProUGUI Result = HudWidgets.AddText(Rect, Size, Color, TextAlignmentOptions.Center, 0f);
            if (TextFont != null) Result.font = TextFont;
            return Result;
        }
    }
}
