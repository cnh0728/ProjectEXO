using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed class SajuPreviewView : MonoBehaviour
    {

        private readonly float[] BeforeValues = new float[RadarChartGraphic.AxisCount];
        private readonly float[] AfterValues = new float[RadarChartGraphic.AxisCount];
        private readonly Color[] DotColors = new Color[RadarChartGraphic.AxisCount];
        private readonly Color[] NoDots = new Color[RadarChartGraphic.AxisCount];
        private readonly TMP_Text[] AxisLabels = new TMP_Text[RadarChartGraphic.AxisCount];
        private RadarChartGraphic BeforeRadar;
        private RadarChartGraphic AfterRadar;
        private TMP_Text Footer;
        private InventoryUiStrings Strings;
        private InventoryUiTheme Theme;

        public static SajuPreviewView Create(RectTransform Parent, TMP_FontAsset Font, InventoryUiStrings InStrings, InventoryUiTheme InTheme, Vector2 TopLeft)
        {
            float Size = InTheme.RadarSize;
            float LabelWidth = InTheme.RadarLabelWidth;
            float LabelHeight = InTheme.RadarLabelHeight;
            float FooterHeight = InTheme.RadarLabelSize * 1.8f;
            RectTransform Root = NewRect("SajuPreview", Parent);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0f, 1f);
            Root.anchoredPosition = TopLeft;
            Root.sizeDelta = new Vector2(Size + LabelWidth * 2f, Size + LabelHeight * 2f + FooterHeight);

            SajuPreviewView View = Root.gameObject.AddComponent<SajuPreviewView>();
            View.Strings = InStrings;
            View.Theme = InTheme;
            Vector2 Center = new Vector2(Root.sizeDelta.x * 0.5f, -(LabelHeight + Size * 0.5f));
            View.BeforeRadar = NewRadar(Root, "Before", Center, Size, InTheme.RadarGrid);
            View.AfterRadar = NewRadar(Root, "After", Center, Size, Color.clear);
            for (int I = 0; I < RadarChartGraphic.AxisCount; I++)
            {
                Vector2 Position = Center + RadarChartGraphic.AxisDirection(I) * (Size * 0.5f + InTheme.RadarLabelGap);
                View.AxisLabels[I] = NewText(Root, "Axis" + I, Font, InTheme.RadarLabelSize, Position, new Vector2(LabelWidth, LabelHeight), TextAlignmentOptions.Center);
                View.DotColors[I] = InTheme.GetRadarElementColor((EFiveElement)((int)EFiveElement.Wood + I));
            }

            View.Footer = NewText(Root, "Footer", Font, InTheme.RadarLabelSize, new Vector2(Root.sizeDelta.x * 0.5f, -(Root.sizeDelta.y - FooterHeight * 0.5f)),
                new Vector2(Root.sizeDelta.x, FooterHeight), TextAlignmentOptions.Center);
            return View;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        public void ShowCurrent(NetworkPlayer Player)
        {
            if (Player == null || Player.CombatController == null || !Player.TryGetSkillMultipliersWith(Player.CombatController.ItemStats.QiLetters, out FFiveElementValues Current))
            {
                Hide();
                return;
            }

            Fill(Current, Current, Player.PrimarySkill);
            Footer.text = string.Format(Strings.SajuRadarPrimaryFormat, Strings.SkillName(Player.PrimarySkill));
            Show();
        }

        public void ShowItem(NetworkPlayer Player, ItemData Item)
        {
            if (Item == null || !Item.bAccessory || Player == null || !Player.TryGetSkillMultipliersWith(default, out _))
            {
                Hide();
                return;
            }

            AccessoryEffectText.TryGetQiPreview(Item, Player, out FFiveElementValues BeforeQi, out FFiveElementValues AfterQi);
            Player.TryGetSkillMultipliersWith(BeforeQi, out FFiveElementValues Before);
            Player.TryGetSkillMultipliersWith(AfterQi, out FFiveElementValues After);
            EPlayerSkill PrimaryNow = Player.PrimarySkill;
            EPlayerSkill PrimaryAfter = Player.ResolvePrimarySkillWith(AfterQi);
            Fill(Before, After, PrimaryAfter);
            Footer.text = PrimaryAfter != PrimaryNow ? string.Format(Strings.PrimarySwitchFormat, Strings.SkillName(PrimaryAfter)) : string.Empty;
            Show();
        }

        private void Show()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        private void Fill(in FFiveElementValues Before, in FFiveElementValues After, EPlayerSkill Primary)
        {
            float Max = Mathf.Max(0.1f, Theme.RadarMultiplierMax);
            for (int I = 0; I < RadarChartGraphic.AxisCount; I++)
            {
                EFiveElement Element = (EFiveElement)((int)EFiveElement.Wood + I);
                EPlayerSkill Skill = SajuRules.GetPrimarySkill(Element);
                float B = Before.Get(Element);
                float A = After.Get(Element);
                BeforeValues[I] = B / Max;
                AfterValues[I] = A / Max;

                string Name = Strings.SkillName(Skill) + (Skill == Primary ? Strings.SajuRadarPrimaryTag : string.Empty);
                string BText = B.ToString(Strings.SajuRadarNumberFormat);
                string AText = A.ToString(Strings.SajuRadarNumberFormat);
                AxisLabels[I].color = Theme.Text;
                AxisLabels[I].fontStyle = Skill == Primary ? FontStyles.Bold : FontStyles.Normal;
                AxisLabels[I].text = BText == AText ? string.Format(Strings.SajuRadarAxisFormat, Name, BText)
                    : A > B ? string.Format(Strings.SajuRadarAxisUpFormat, Name, BText, AText)
                    : string.Format(Strings.SajuRadarAxisDownFormat, Name, BText, AText, Theme.DecreaseHex);
            }

            BeforeRadar.SetData(BeforeValues, DotColors, Theme.RadarBeforeFill, Theme.RadarBeforeOutline);
            AfterRadar.SetData(AfterValues, NoDots, Color.clear, Theme.RadarAfterOutline);
            Footer.color = Theme.Text;
        }

        private static RadarChartGraphic NewRadar(RectTransform Parent, string Name, Vector2 Center, float Size, Color Grid)
        {
            RectTransform Rt = NewRect(Name, Parent);
            Rt.anchorMin = Rt.anchorMax = new Vector2(0f, 1f);
            Rt.pivot = new Vector2(0.5f, 0.5f);
            Rt.anchoredPosition = Center;
            Rt.sizeDelta = new Vector2(Size, Size);
            RadarChartGraphic Radar = Rt.gameObject.AddComponent<RadarChartGraphic>();
            Radar.raycastTarget = false;
            Radar.Grid = Grid;
            return Radar;
        }

        private static RectTransform NewRect(string Name, Transform Parent)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.layer = Parent.gameObject.layer;
            Go.transform.SetParent(Parent, false);
            return (RectTransform)Go.transform;
        }

        private static TMP_Text NewText(RectTransform Parent, string Name, TMP_FontAsset Font, float Size, Vector2 Center, Vector2 SizeDelta, TextAlignmentOptions Align)
        {
            RectTransform Rt = NewRect(Name, Parent);
            Rt.anchorMin = Rt.anchorMax = new Vector2(0f, 1f);
            Rt.pivot = new Vector2(0.5f, 0.5f);
            Rt.anchoredPosition = Center;
            Rt.sizeDelta = SizeDelta;
            TextMeshProUGUI Label = Rt.gameObject.AddComponent<TextMeshProUGUI>();
            Label.font = Font;
            Label.fontSize = Size;
            Label.alignment = Align;
            Label.richText = true;
            Label.raycastTarget = false;
            Label.enableWordWrapping = false;
            return Label;
        }
    }
}
