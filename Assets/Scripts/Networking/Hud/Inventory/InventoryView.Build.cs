using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    public sealed partial class InventoryView
    {
        private RectTransform ScreenRoot;
        private Image Background;
        private RectTransform StatusBlock;
        private RectTransform CenterBlock;
        private RectTransform InfoBlock;
        private SajuSummaryWidget Summary;
        private TextMeshProUGUI HealthValue;
        private TextMeshProUGUI PrimaryValue;
        private ProjectEXO.Combat.Core.EFiveElement? ShownPrimary;
        private UiConfirmPopup DropPopup;

        private struct FCellView
        {
            public RectTransform Root;
            public Image Frame;
            public Image Icon;
            public TextMeshProUGUI Count;
            public GameObject Mark;
        }

        private void Build()
        {
            ScreenRoot = HudWidgets.CreateStretchRect(transform, "InventoryScreen");
            ScreenGroup = ScreenRoot.gameObject.AddComponent<CanvasGroup>();
            Background = HudWidgets.AddImage(HudWidgets.CreateStretchRect(ScreenRoot, "Background"), Data.BackgroundColor);
            Background.sprite = Data.BackgroundSprite;
            Background.raycastTarget = true;

            StatusBlock = HudWidgets.CreateStretchRect(ScreenRoot, "Status");
            Summary = new SajuSummaryWidget(StatusBlock, Data.StatusLayout, Data.StatusStyle, SajuUi, TitleFont != null ? TitleFont : Font, false, 0f);
            BindSummaryPointers();
            SetText(Label(StatusBlock, "HealthLabel", Data.HealthLabelPosition, Data.HealthTextSize, Data.HealthFontSize, Data.BodyColor, TextAlignmentOptions.MidlineLeft, Font), Data.HealthLabel);
            HealthValue = Label(StatusBlock, "HealthValue", Data.HealthValuePosition, Data.HealthTextSize, Data.HealthFontSize, Data.BodyColor, TextAlignmentOptions.MidlineLeft, Font);
            BuildPrimaryLabel();

            CenterBlock = HudWidgets.CreateStretchRect(ScreenRoot, "Center");
            BuildWeaponCells();
            BuildStorage();

            InfoBlock = HudWidgets.CreateStretchRect(ScreenRoot, "Info");
            BuildInfo();
            BuildNotice();

            RectTransform Back = UiWidgets.CreateKeyHint(ScreenRoot, "Back", Data.BackKey, Data.BackLabel, new Vector2(1f, 0f), new Vector2(-Data.BackMargin.x, Data.BackMargin.y), true, UiCommon, TitleFont);
            HudWidgets.AddImage(Back, Color.clear).raycastTarget = true;
            Back.gameObject.AddComponent<Button>().onClick.AddListener(OnBackClicked);

            DropPopup = UiConfirmPopup.Create(ScreenRoot, UiCommon, TitleFont);
            ScreenRoot.gameObject.SetActive(false);
        }

        private void BuildPrimaryLabel()
        {
            RectTransform Tag = HudWidgets.CreateTopLeftRect(StatusBlock, "PrimaryTag", new Vector2(Data.PrimaryLabelPosition.x, -Data.PrimaryLabelPosition.y), Data.PrimaryTagSize);
            Image Outline = HudWidgets.AddImage(Tag, Data.PrimaryTagColor);
            Outline.sprite = Data.PrimaryTagSprite;
            if (Outline.sprite != null) Outline.type = Image.Type.Sliced;
            TextMeshProUGUI TagText = HudWidgets.CreateLabel(Tag, "Text", Data.PrimaryTagFontSize, Data.PrimaryTagColor, TextAlignmentOptions.Center, 0f);
            SetFont(TagText, Font);
            if (TagText != null) TagText.text = Data.PrimaryLabel;

            Vector2 ValuePosition = Data.PrimaryLabelPosition + new Vector2(Data.PrimaryTagSize.x + Data.PrimaryValueGap, 0f);
            PrimaryValue = Label(StatusBlock, "PrimaryValue", ValuePosition, new Vector2(Data.PrimaryValueWidth, Data.PrimaryTagSize.y), Data.HealthFontSize, Data.BodyColor, TextAlignmentOptions.MidlineLeft, Font);
        }

        private FCellView CreateCell(RectTransform Parent, string Name, Vector2 TopLeft, float Size, int Index, bool bWithMark)
        {
            FSajuSummaryStyle Style = Data.StatusStyle;
            RectTransform Root = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(TopLeft.x, -TopLeft.y), new Vector2(Size, Size));
            HudWidgets.AddImage(Root, Style.CellBackColor).raycastTarget = true;
            Image Frame = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Frame"), Style.CellFrameColor);
            Frame.sprite = Style.CellSprite;
            if (Frame.sprite != null) Frame.type = Image.Type.Sliced;
            RectTransform IconRect = HudWidgets.CreateStretchRect(Root, "Icon");
            IconRect.offsetMin = new Vector2(Size * 0.12f, Size * 0.12f);
            IconRect.offsetMax = -IconRect.offsetMin;
            Image Icon = HudWidgets.AddImage(IconRect, Color.white);
            Icon.preserveAspect = true;
            Icon.enabled = false;
            TextMeshProUGUI Count = HudWidgets.CreateLabel(Root, "Count", Data.CountFontSize, Data.BodyColor, TextAlignmentOptions.BottomRight, 6f);
            SetFont(Count, Font);

            GameObject Mark = null;
            if (bWithMark)
            {
                RectTransform MarkRect = HudWidgets.CreateRect(Root, "Equipped", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -2f), Data.EquippedMarkSize);
                HudWidgets.AddImage(MarkRect, Data.EquippedMarkColor);
                TextMeshProUGUI MarkText = HudWidgets.CreateLabel(MarkRect, "Text", Data.EquippedMarkFontSize, Data.EquippedMarkTextColor, TextAlignmentOptions.Center, 0f);
                SetFont(MarkText, TitleFont);
                if (MarkText != null) MarkText.text = Data.EquippedMark;
                Mark = MarkRect.gameObject;
                Mark.SetActive(false);
            }

            UiPointerTarget Pointer = Root.gameObject.AddComponent<UiPointerTarget>();
            Pointer.Index = Index;
            return new FCellView { Root = Root, Frame = Frame, Icon = Icon, Count = Count, Mark = Mark };
        }

        private TextMeshProUGUI Label(RectTransform Parent, string Name, Vector2 TopLeft, Vector2 Size, float FontSize, Color Tint, TextAlignmentOptions Align, TMP_FontAsset LabelFont)
        {
            RectTransform Rect = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(TopLeft.x, -TopLeft.y), Size);
            TextMeshProUGUI Result = HudWidgets.AddText(Rect, FontSize, Tint, Align, 0f);
            SetFont(Result, LabelFont);
            return Result;
        }

        private static void SetFont(TextMeshProUGUI Target, TMP_FontAsset LabelFont)
        {
            if (Target != null && LabelFont != null) Target.font = LabelFont;
        }

        private static void SetText(TextMeshProUGUI Target, string Value)
        {
            if (Target != null && Target.text != Value) Target.text = Value;
        }
    }
}
