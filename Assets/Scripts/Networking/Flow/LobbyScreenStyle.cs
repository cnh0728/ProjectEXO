using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using ProjectEXO.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Rebuilds the scene-built lobby column at runtime into a name field plus two side-by-side choices (host / join), DEC-189.
    public sealed class LobbyScreenStyle
    {
        private readonly LobbyUiData Data;
        private readonly UiCommonData Common;
        private readonly TMP_FontAsset Font;
        private readonly TMP_InputField Nickname;
        private readonly GameObject NameLabel;
        private readonly GameObject Choices;
        private readonly TMP_InputField JoinCode;
        private readonly Button Host;
        private readonly Button Join;
        private readonly Button Start;
        private readonly TMP_Text CodeLabel;
        private readonly RectTransform CodeRow;
        private readonly List<TMP_Text> CodeCells = new List<TMP_Text>();
        private readonly TMP_Text Status;
        private readonly TMP_Text PartnerSaju;
        private bool bInteractable = true;

        public Button SajuButton { get; }

        public LobbyScreenStyle(LobbyUiData InData, UiCommonData InCommon, TMP_FontAsset InFont, Button InHost, Button InJoin, Button InStart, Button Leave,
            TMP_InputField InNickname, TMP_InputField InJoinCode, TMP_Text InCodeLabel, TMP_Text InStatus)
        {
            Data = InData;
            Common = InCommon;
            Font = InFont;
            Host = InHost;
            Join = InJoin;
            Start = InStart;
            Nickname = InNickname;
            JoinCode = InJoinCode;
            CodeLabel = InCodeLabel;
            Status = InStatus;

            Transform Column = Host.transform.parent;
            FlowUiParts.PrepareColumn(Column, Data.ColumnWidth);
            BuildHeading(Column);

            int ChoiceIndex = Host.transform.GetSiblingIndex();
            if (Nickname != null && Nickname.transform.parent == Column)
            {
                TMP_Text Label = FlowUiParts.ColumnText(Column, "NameLabel", Data.NameLabel, Data.LabelFontSize, Data.LabelColor, Font);
                NameLabel = Label != null ? Label.gameObject : null;
                if (NameLabel != null) NameLabel.transform.SetSiblingIndex(Nickname.transform.GetSiblingIndex());
                FlowUiParts.UnderlineInput(Nickname, Data, Font, Data.NamePlaceholder, Data.NameFieldWidth);
                ChoiceIndex = Nickname.transform.GetSiblingIndex() + 1;
            }

            RectTransform ChoiceRoot = FlowUiParts.Rect(Column, "Choices", Data.ChoiceSize, Vector2.zero);
            FlowUiParts.Layout(ChoiceRoot, Data.ChoiceSize.x, Data.ChoiceSize.y);
            ChoiceRoot.SetSiblingIndex(ChoiceIndex);
            Choices = ChoiceRoot.gameObject;
            BuildChoice(ChoiceRoot, -Data.ChoiceOffset, "Host", Data.HostMark, Data.HostDesc, Host, Data.HostLabel, null);
            BuildChoice(ChoiceRoot, Data.ChoiceOffset, "Join", Data.JoinMark, Data.JoinDesc, Join, Data.JoinLabel, JoinCode);
            BuildDivider(ChoiceRoot);

            if (JoinCode != null)
            {
                JoinCode.onValidateInput = (Text, Index, Letter) => Letter < 128 && char.IsLetterOrDigit(Letter) ? char.ToUpperInvariant(Letter) : '\0';
                JoinCode.onValueChanged.AddListener(_ => RefreshJoin());
            }

            FlowUiParts.StyleText(CodeLabel, null, Data.LabelFontSize, Data.LabelColor, Font);
            CodeRow = FlowUiParts.Rect(Column, "CodeCells", Data.CodeCellSize, Vector2.zero);
            FlowUiParts.Layout(CodeRow, Data.ColumnWidth, Data.CodeCellSize.y);
            CodeRow.SetSiblingIndex(CodeLabel.transform.GetSiblingIndex() + 1);
            CodeRow.gameObject.SetActive(false);

            FlowUiParts.StyleText(Status, null, Data.StatusFontSize, Data.StatusColor, Font);
            PartnerSaju = FlowUiParts.ColumnText(Column, "PartnerSaju", string.Empty, Data.PartnerSajuFontSize, Data.StatusColor, Font);
            if (PartnerSaju != null)
            {
                PartnerSaju.richText = true;
                PartnerSaju.transform.SetSiblingIndex(Status.transform.GetSiblingIndex() + 1);
                PartnerSaju.gameObject.SetActive(false);
            }

            SajuButton = CreateTextButton(Column, "SajuButton", Data.SajuWriteLabel);
            SajuButton.transform.SetSiblingIndex((PartnerSaju != null ? PartnerSaju.transform : Status.transform).GetSiblingIndex() + 1);
            SajuButton.gameObject.SetActive(false);
            FlowUiParts.BrushButton(Start, Common, Font, Data.StartLabel);

            RectTransform Gap = FlowUiParts.Rect(Column, "LeaveGap", new Vector2(Data.ColumnWidth, Data.LeaveGap), Vector2.zero);
            FlowUiParts.Layout(Gap, Data.ColumnWidth, Data.LeaveGap);
            Gap.SetSiblingIndex(Leave.transform.GetSiblingIndex());
            FlowUiParts.TextButton(Leave, Font, Data.LeaveLabel, Data.LeaveFontSize, Data.LeaveColor, Data.LeaveHoverColor, Data.InputLineColor);
        }

        public void SetSession(bool bInSession, bool bIsHost, string Code, bool bInInteractable)
        {
            bInteractable = bInInteractable;
            Choices.SetActive(!bInSession);
            if (NameLabel != null) NameLabel.SetActive(Nickname != null && Nickname.gameObject.activeSelf);
            // An empty status line would still take a row and leave a hole above the leave link.
            Status.gameObject.SetActive(!string.IsNullOrEmpty(Status.text));
            UiWidgets.SetButtonInteractable(Host, Host.interactable, Common);
            UiWidgets.SetButtonInteractable(Start, Start.interactable, Common);
            RefreshJoin();

            CodeLabel.text = bInSession ? Data.CodeLabel + (bIsHost ? Data.HostCodeHint : string.Empty) : string.Empty;
            CodeRow.gameObject.SetActive(bInSession && !string.IsNullOrEmpty(Code));
            if (!CodeRow.gameObject.activeSelf) return;

            while (CodeCells.Count < Code.Length) CodeCells.Add(Cell(CodeCells.Count));
            float Step = Data.CodeCellSize.x + Data.CodeCellGap;
            float First = -(Code.Length - 1) * Step * 0.5f;
            for (int I = 0; I < CodeCells.Count; I++)
            {
                bool bUsed = I < Code.Length;
                Transform Box = CodeCells[I].transform.parent;
                Box.gameObject.SetActive(bUsed);
                if (!bUsed) continue;
                ((RectTransform)Box).anchoredPosition = new Vector2(First + I * Step, 0f);
                CodeCells[I].text = Code[I].ToString();
            }
        }

        public void SetSaju(string PartnerLine, string ButtonLabel, bool bShowButton)
        {
            if (PartnerSaju != null)
            {
                PartnerSaju.text = PartnerLine ?? string.Empty;
                PartnerSaju.gameObject.SetActive(!string.IsNullOrEmpty(PartnerSaju.text));
            }

            SajuButton.gameObject.SetActive(bShowButton);
            if (!bShowButton) return;
            TMP_Text Label = SajuButton.GetComponentInChildren<TMP_Text>(true);
            if (Label == null || Label.text == ButtonLabel) return;
            FlowUiParts.TextButton(SajuButton, Font, ButtonLabel, Data.LeaveFontSize, Data.LeaveColor, Data.LeaveHoverColor, Data.InputLineColor);
        }

        public static string StatusText(LobbyUiData Data, ESessionState State, string Error, bool bCanStart, int Connected, int Needed)
        {
            return State switch
            {
                ESessionState.Failed => string.Format(Data.FailedFormat, Error),
                ESessionState.Creating => Data.CreatingStatus,
                ESessionState.Joining => Data.JoiningStatus,
                ESessionState.Hosting => bCanStart ? Data.ReadyStatus : string.Format(Data.WaitingFormat, Connected, Needed),
                ESessionState.Joined => Data.JoinedStatus,
                _ => string.Empty
            };
        }

        private void RefreshJoin()
        {
            bool bHasCode = JoinCode == null || !string.IsNullOrWhiteSpace(JoinCode.text);
            UiWidgets.SetButtonInteractable(Join, bInteractable && bHasCode, Common);
        }

        private void BuildHeading(Transform Column)
        {
            Transform Title = Column.Find("Title");
            if (Title == null) return;
            int TitleIndex = Title.GetSiblingIndex();
            TMP_Text Eyebrow = FlowUiParts.ColumnText(Column, "Eyebrow", Data.Eyebrow, Data.EyebrowFontSize, Data.EyebrowColor, Font);
            if (Eyebrow != null) Eyebrow.transform.SetSiblingIndex(TitleIndex);
            FlowUiParts.StyleText(Title.GetComponent<TMP_Text>(), Data.Title, Data.TitleFontSize, Data.TitleColor, Font);
            FlowUiParts.Ornament(Column, Data).SetSiblingIndex(Title.GetSiblingIndex() + 1);
        }

        private void BuildChoice(RectTransform Root, float X, string Name, string Mark, string Desc, Button Action, string Label, TMP_InputField Field)
        {
            float Top = Data.ChoiceSize.y * 0.5f;
            float Width = Data.ChoiceOffset * 1.6f;
            float MarkY = Top - Data.MarkFontSize * 0.7f;
            float DescY = MarkY - Data.MarkFontSize * 0.7f - Data.DescFontSize * 1.5f;
            float ButtonY = -Top + Common.ButtonSize.y * 0.5f;
            FlowUiParts.Text(Root, Name + "Mark", Mark, Data.MarkFontSize, Data.MarkColor, Font, new Vector2(Width, Data.MarkFontSize * 1.4f), new Vector2(X, MarkY));
            FlowUiParts.Text(Root, Name + "Desc", Desc, Data.DescFontSize, Data.DescColor, Font, new Vector2(Width, Data.DescFontSize * 3f), new Vector2(X, DescY));

            Action.transform.SetParent(Root, false);
            FlowUiParts.BrushButton(Action, Common, Font, Label);
            FlowUiParts.PlaceCentered((RectTransform)Action.transform, Common.ButtonSize, new Vector2(X, ButtonY));

            if (Field == null) return;
            Field.transform.SetParent(Root, false);
            FlowUiParts.UnderlineInput(Field, Data, Font, Data.JoinPlaceholder, Data.CodeFieldWidth);
            if (Field.textComponent != null) Field.textComponent.characterSpacing = Data.CodeCharacterSpacing;
            // The blanks must line up with the letters that replace them, so they share size and spacing.
            if (Field.placeholder is TMP_Text Blanks)
            {
                Blanks.characterSpacing = Data.CodeCharacterSpacing;
                Blanks.fontSize = Data.InputFontSize;
            }
            float FieldHeight = Data.InputFontSize * 1.8f;
            FlowUiParts.PlaceCentered((RectTransform)Field.transform, new Vector2(Data.CodeFieldWidth, FieldHeight),
                new Vector2(X, ButtonY + Common.ButtonSize.y * 0.5f + 14f + FieldHeight * 0.5f));
        }

        private void BuildDivider(RectTransform Root)
        {
            float Half = Data.ChoiceSize.y * 0.5f;
            float Gap = Data.DescFontSize * 1.2f;
            float Length = Half - Gap - 10f;
            HudWidgets.AddImage(FlowUiParts.Rect(Root, "DividerTop", new Vector2(1f, Length), new Vector2(0f, Gap + Length * 0.5f)), Data.ChoiceDividerColor);
            HudWidgets.AddImage(FlowUiParts.Rect(Root, "DividerBottom", new Vector2(1f, Length), new Vector2(0f, -Gap - Length * 0.5f)), Data.ChoiceDividerColor);
            FlowUiParts.Text(Root, "Or", Data.OrMark, Data.DescFontSize * 0.9f, Data.MarkColor, Font, new Vector2(Gap * 2f, Gap * 2f), Vector2.zero);
        }

        // Built here instead of in the scene so LV_MainMenu stays untouched (DEC-192).
        private Button CreateTextButton(Transform Column, string Name, string Label)
        {
            RectTransform Root = FlowUiParts.Rect(Column, Name, new Vector2(Data.ColumnWidth, Data.LeaveFontSize * 1.8f), Vector2.zero);
            Root.gameObject.AddComponent<LayoutElement>();
            Image Hit = Root.gameObject.AddComponent<Image>();
            Hit.color = Color.clear;
            Button Result = Root.gameObject.AddComponent<Button>();
            Result.targetGraphic = Hit;
            HudWidgets.CreateLabel(Root, "Label", Data.LeaveFontSize, Color.white, TextAlignmentOptions.Center, 0f);
            FlowUiParts.TextButton(Result, Font, Label, Data.LeaveFontSize, Data.LeaveColor, Data.LeaveHoverColor, Data.InputLineColor);
            return Result;
        }

        private TMP_Text Cell(int Index)
        {
            RectTransform Box = FlowUiParts.Rect(CodeRow, "Cell" + Index, Data.CodeCellSize, Vector2.zero);
            RectTransform Back = HudWidgets.CreateStretchRect(Box, "Back");
            Back.offsetMin = new Vector2(3f, 3f);
            Back.offsetMax = new Vector2(-3f, -3f);
            HudWidgets.AddImage(Back, Data.CodeCellBackColor);
            Image Frame = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Box, "Frame"), Data.CodeCellFrameColor);
            Frame.sprite = Data.CodeCellSprite;
            Frame.type = Data.CodeCellSprite != null && Data.CodeCellSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            TMP_Text Glyph = HudWidgets.CreateLabel(Box, "Glyph", Data.CodeFontSize, Data.CodeColor, TextAlignmentOptions.Center, 0f);
            if (Glyph != null && Font != null) Glyph.font = Font;
            return Glyph;
        }
    }
}
