using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    public sealed partial class SajuSetupView
    {
        [Header("결과 창 — 부적 꾸밈 대상 (DEC-193)")]
        [Tooltip("화면 순서: 시주 / 일주 / 월주 / 연주 기둥의 바탕 Image.")]
        [SerializeField] private Image[] PillarBackgrounds = new Image[PillarCount];
        [Tooltip("일주 기둥의 붉은 테두리. 부적 꾸밈일 때 숨긴다.")]
        [SerializeField] private Image DayPillarFrame;
        [Tooltip("일주 꼬리표 바탕. 부적 꾸밈일 때 일주 부적 위의 인장이 된다.")]
        [SerializeField] private Image DayPillarTagImage;
        [SerializeField] private Image DayMasterStripImage;
        [SerializeField] private Image ReinputImage;

        private const int DayPillarIndex = 1;
        private bool bTalismanStyled;
        private bool bSealStyled;

        private void ApplyTalismanStyle()
        {
            if (bTalismanStyled || UiData == null || UiData.TalismanSprite == null)
            {
                return;
            }

            bTalismanStyled = true;
            for (int I = 0; I < PillarBackgrounds.Length; I++)
            {
                SetRuleSprite(PillarBackgrounds[I], UiData.TalismanSprite, UiData.TalismanTint);
                if (I < Pillars.Length && Pillars[I] != null && Pillars[I].Title != null)
                {
                    Pillars[I].Title.color = UiData.TalismanTitleColor;
                }
            }

            if (DayPillarFrame != null)
            {
                DayPillarFrame.gameObject.SetActive(false);
            }

            ApplySeal();
            SetRuleSprite(DayMasterStripImage, UiData.StripRuleSprite, UiData.StripRuleColor);
            if (UiData.ReinputRuleSprite != null)
            {
                SetRuleSprite(ReinputImage, UiData.ReinputRuleSprite, UiData.ReinputRuleColor);
                TMP_Text Label = ReinputButton != null ? ReinputButton.GetComponentInChildren<TMP_Text>(true) : null;
                if (Label != null)
                {
                    Label.color = UiData.ReinputTextColor;
                }
            }

            if (Radar != null)
            {
                Radar.Grid = UiData.TalismanRadarGridColor;
            }
        }

        private void ApplySeal()
        {
            Image DayBackground = DayPillarIndex < PillarBackgrounds.Length ? PillarBackgrounds[DayPillarIndex] : null;
            if (UiData.SealSprite == null || DayPillarTagImage == null || DayBackground == null)
            {
                return;
            }

            bSealStyled = true;
            // The seal rides on the day talisman so it follows the pillar in both wide and narrow layouts.
            RectTransform Seal = DayPillarTagImage.rectTransform;
            Seal.SetParent(DayBackground.rectTransform, false);
            Seal.SetAsLastSibling();
            Seal.anchorMin = Vector2.one;
            Seal.anchorMax = Vector2.one;
            Seal.pivot = new Vector2(0.5f, 0.5f);
            Seal.sizeDelta = UiData.SealSize;
            Seal.anchoredPosition = UiData.SealOffset;
            Seal.localRotation = Quaternion.Euler(0f, 0f, UiData.SealAngle);
            Seal.localScale = Vector3.one;
            SetRuleSprite(DayPillarTagImage, UiData.SealSprite, UiData.SealColor);

            if (DayPillarTagText != null)
            {
                DayPillarTagText.color = UiData.SealTextColor;
                DayPillarTagText.fontSize = UiData.SealFontSize;
                DayPillarTagText.enableAutoSizing = false;
                DayPillarTagText.alignment = TextAlignmentOptions.Center;
                DayPillarTagText.lineSpacing = 0f;
            }
        }

        private string DayPillarTagFor(bool bBirthDayPillar)
        {
            if (bSealStyled)
            {
                return bBirthDayPillar ? UiData.BirthDaySealText : UiData.DaySealText;
            }

            return bBirthDayPillar ? UiData.BirthDayPillarBadge : UiData.DayPillarTag;
        }

        private static void SetRuleSprite(Image Target, Sprite Source, Color Tint)
        {
            if (Target == null || Source == null)
            {
                return;
            }

            Target.sprite = Source;
            Target.type = Image.Type.Simple;
            Target.color = Tint;
        }
    }
}
