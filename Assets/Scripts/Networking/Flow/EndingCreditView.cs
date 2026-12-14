using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    public sealed class EndingCreditView
    {
        private readonly FEndingCreditStyle Style;
        private readonly GameObject Root;
        private readonly CanvasGroup Group;
        private readonly Image Ink;
        private readonly TextMeshProUGUI Text;
        private float ShownAt;
        private float HideAt = -1f;

        public EndingCreditView(Transform Parent, in FEndingCreditStyle InStyle, TMP_FontAsset Font, int SortingOrder)
        {
            Style = InStyle;
            RectTransform Rect = HudWidgets.CreateStretchRect(Parent, "EndingCredit");
            Root = Rect.gameObject;
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = SortingOrder;
            Group = Root.AddComponent<CanvasGroup>();
            Group.blocksRaycasts = false;

            Ink = HudWidgets.AddImage(PlaceBottomRight(HudWidgets.CreateStretchRect(Rect, "Ink")), Style.InkColor);
            Ink.sprite = Style.Ink;
            Ink.raycastTarget = false;
            Ink.type = Image.Type.Filled;
            Ink.fillMethod = Image.FillMethod.Horizontal;
            Ink.fillOrigin = (int)Image.OriginHorizontal.Right;

            Text = HudWidgets.AddText(PlaceBottomRight(HudWidgets.CreateStretchRect(Rect, "Text")), Style.FontSize, Style.TextColor, TextAlignmentOptions.MidlineRight, 0f);
            if (Text != null && Font != null) Text.font = Font;
            Root.SetActive(false);
        }

        public void Show(in FEndingCredit Credit, float Now)
        {
            if (Text == null || string.IsNullOrEmpty(Credit.Name))
            {
                Root.SetActive(false);
                return;
            }

            Text.text = Format(Credit, Style.RoleScale);
            float Width = Text.GetPreferredValues(Text.text).x;
            Text.rectTransform.sizeDelta = new Vector2(Width, Style.FontSize * 1.4f);
            Ink.rectTransform.sizeDelta = Text.rectTransform.sizeDelta + Style.InkPadding * 2f;
            Ink.rectTransform.anchoredPosition = Text.rectTransform.anchoredPosition + new Vector2(Style.InkPadding.x, -Style.InkPadding.y);
            ShownAt = Now;
            HideAt = -1f;
            Root.SetActive(true);
            Tick(Now);
        }

        public void FadeOut(float Now)
        {
            if (Root.activeSelf && HideAt < 0f) HideAt = Now;
        }

        public void Hide() => Root.SetActive(false);

        public void Tick(float Now)
        {
            if (!Root.activeSelf) return;
            float In = Style.FadeInSeconds > 0f ? Mathf.Clamp01((Now - ShownAt) / Style.FadeInSeconds) : 1f;
            float Out = HideAt < 0f ? 1f : Style.FadeOutSeconds > 0f ? 1f - Mathf.Clamp01((Now - HideAt) / Style.FadeOutSeconds) : 0f;
            Ink.fillAmount = Mathf.SmoothStep(0f, 1f, In);
            // 먹이 먼저 번지고 그 위에 글씨가 떠오른다
            Text.alpha = Mathf.Clamp01(In * 2f - 1f);
            Group.alpha = Out;
            if (Out <= 0f) Root.SetActive(false);
        }

        public static string Format(in FEndingCredit Credit, float RoleScale)
        {
            if (string.IsNullOrEmpty(Credit.Role)) return Credit.Name;
            return $"<size={Mathf.RoundToInt(RoleScale * 100f)}%>{Credit.Role}</size>   {Credit.Name}";
        }

        private RectTransform PlaceBottomRight(RectTransform Rect)
        {
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(1f, 0f);
            Rect.anchoredPosition = new Vector2(-Style.Margin.x, Style.Margin.y);
            return Rect;
        }
    }
}
