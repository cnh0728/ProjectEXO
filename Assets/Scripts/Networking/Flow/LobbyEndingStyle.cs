using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Restyles the scene-built panels (backdrops, ending, settings) at runtime so the scene layout and button wiring stay untouched (DEC-189).
    public sealed class LobbyEndingStyle
    {
        private readonly LobbyUiData Data;
        private readonly Image Seal;
        private readonly TMP_Text EndTitle;
        private readonly TMP_Text EndBody;

        public LobbyEndingStyle(LobbyUiData InData, UiCommonData Common, TMP_FontAsset TitleFont, GameObject[] Panels, Image SajuBackdrop,
            Button ReturnButton, Button SettingsClose, GameObject SettingsPanel, TMP_Text EndingText)
        {
            Data = InData;
            foreach (GameObject Panel in Panels) StylePanel(Panel);
            if (SajuBackdrop != null && Data.SajuBackdrop != null)
            {
                SajuBackdrop.sprite = Data.SajuBackdrop;
                SajuBackdrop.type = Image.Type.Simple;
                SajuBackdrop.color = Data.SajuBackdropColor;
            }

            Transform EndColumn = ReturnButton.transform.parent;
            FlowUiParts.PrepareColumn(EndColumn, Data.ColumnWidth);
            Transform OldTitle = EndColumn.Find("Title");
            int EndIndex = OldTitle != null ? OldTitle.GetSiblingIndex() : 0;
            RectTransform SealRect = FlowUiParts.Rect(EndColumn, "Seal", Data.SealSize, Vector2.zero);
            FlowUiParts.Layout(SealRect, Data.SealSize.x, Data.SealSize.y);
            SealRect.SetSiblingIndex(EndIndex);
            Seal = HudWidgets.AddImage(SealRect, Data.SealColor);
            Seal.preserveAspect = true;
            EndTitle = OldTitle != null ? OldTitle.GetComponent<TMP_Text>() : null;
            FlowUiParts.StyleText(EndTitle, Data.EndingTitle, Data.EndTitleFontSize, Data.TitleColor, TitleFont);
            if (OldTitle != null) FlowUiParts.Ornament(EndColumn, Data).SetSiblingIndex(OldTitle.GetSiblingIndex() + 1);
            EndBody = EndingText;
            FlowUiParts.StyleText(EndBody, null, Data.EndBodyFontSize, Data.EndBodyColor, TitleFont);
            FlowUiParts.BrushButton(ReturnButton, Common, TitleFont, Data.ReturnLabel);

            FlowUiParts.BrushButton(SettingsClose, Common, TitleFont, null);
            if (SettingsPanel == null) return;
            foreach (TMP_Text Label in SettingsPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (Label.GetComponentInParent<Button>(true) == null) Label.color = Data.TitleColor;
            }
        }

        public void SetEnding(bool bDisconnected)
        {
            Seal.sprite = bDisconnected ? Data.DisconnectSeal : Data.EndingSeal;
            Seal.enabled = Seal.sprite != null;
            if (EndTitle != null) EndTitle.text = bDisconnected ? Data.DisconnectTitle : Data.EndingTitle;
            if (EndBody != null) EndBody.text = bDisconnected ? Data.DisconnectBody : Data.EndingBody;
        }

        private void StylePanel(GameObject Panel)
        {
            if (Panel == null) return;
            if (Panel.TryGetComponent(out Image Back))
            {
                Back.sprite = Data.Background;
                Back.type = Image.Type.Simple;
                Back.color = Data.BackgroundColor;
            }

            if (Data.Vignette == null) return;
            RectTransform Shade = HudWidgets.CreateStretchRect(Panel.transform, "Vignette");
            Shade.SetAsFirstSibling();
            HudWidgets.AddImage(Shade, Data.VignetteColor).sprite = Data.Vignette;
        }
    }
}
