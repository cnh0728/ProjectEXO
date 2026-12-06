using System;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // UI 명세서 4장 시작 화면. 씬의 메인 패널을 실행 중에만 다시 배치해 LV_MainMenu 구조와 참조를 그대로 둔다.
    public sealed class TitleScreenView
    {
        private readonly StartFlowUiData Data;
        private readonly CanvasGroup Group;
        private readonly Image Logo;
        private float ShownAt;
        private float FadeOutAt;
        private Action PendingPlay;
        private float LastLogoAlpha = -1f;

        public TitleScreenView(RectTransform Panel, StartFlowUiData InData, UiCommonData Common, Button[] Buttons, RectTransform Status, GameObject OldTitle, float Now)
        {
            Data = InData;
            Group = Panel.GetComponent<CanvasGroup>();
            if (Group == null) Group = Panel.gameObject.AddComponent<CanvasGroup>();

            if (Data.TitleBackground != null)
            {
                RectTransform Back = HudWidgets.CreateStretchRect(Panel, "TitleBackground");
                Back.SetAsFirstSibling();
                AddEnvelopeImage(Back, Data.TitleBackground);
            }

            if (Data.Logo != null)
            {
                RectTransform LogoRect = PlaceTopLeft(HudWidgets.CreateRect(Panel, "TitleLogo", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Data.LogoRect);
                Logo = HudWidgets.AddImage(LogoRect, Color.white);
                Logo.sprite = Data.Logo;
                Logo.preserveAspect = true;
            }

            for (int I = 0; I < Buttons.Length && I < Data.ButtonPositions.Length; I++)
            {
                if (Buttons[I] == null) continue;
                RectTransform Rect = (RectTransform)Buttons[I].transform;
                Rect.SetParent(Panel, false);
                Vector2 Size = Common != null ? Common.ButtonSize : Rect.sizeDelta;
                PlaceTopLeft(Rect, new Rect(Data.ButtonPositions[I], Size));
            }

            if (Status != null)
            {
                Status.SetParent(Panel, false);
                PlaceTopLeft(Status, Data.StatusRect);
            }

            if (OldTitle != null) OldTitle.SetActive(false);
            Restart(Now);
        }

        public bool bFadingOut => PendingPlay != null;

        public void Restart(float Now)
        {
            ShownAt = Now;
            PendingPlay = null;
            Group.alpha = 1f;
            Group.interactable = true;
            Group.blocksRaycasts = true;
            LastLogoAlpha = -1f;
            Tick(Now);
        }

        public void BeginPlay(float Now, Action Proceed)
        {
            if (PendingPlay != null) return;
            PendingPlay = Proceed;
            FadeOutAt = Now;
            Group.interactable = false;
            if (Data.PlayFadeOutSeconds <= 0f) Tick(Now);
        }

        public void Tick(float Now)
        {
            if (Logo != null)
            {
                float Alpha = Data.LogoFadeInSeconds <= 0f ? 1f : Mathf.Clamp01((Now - ShownAt) / Data.LogoFadeInSeconds);
                if (Alpha != LastLogoAlpha)
                {
                    LastLogoAlpha = Alpha;
                    Color C = Logo.color;
                    C.a = Alpha;
                    Logo.color = C;
                }
            }

            if (PendingPlay == null) return;
            float K = Data.PlayFadeOutSeconds <= 0f ? 1f : Mathf.Clamp01((Now - FadeOutAt) / Data.PlayFadeOutSeconds);
            Group.alpha = 1f - K;
            if (K < 1f) return;

            Group.blocksRaycasts = false;
            Action Proceed = PendingPlay;
            PendingPlay = null;
            Proceed?.Invoke();
        }

        internal static void AddEnvelopeImage(RectTransform Rect, Sprite Art)
        {
            Image Img = HudWidgets.AddImage(Rect, Color.white);
            Img.sprite = Art;
            // 16:9가 아닌 창에서도 빈 띠 없이 채우도록 넘치는 쪽을 자른다.
            AspectRatioFitter Fit = Rect.gameObject.AddComponent<AspectRatioFitter>();
            Fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Fit.aspectRatio = Art.rect.width / Mathf.Max(1f, Art.rect.height);
        }

        internal static RectTransform PlaceTopLeft(RectTransform Rect, Rect Spec)
        {
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(Spec.x, -Spec.y);
            Rect.sizeDelta = Spec.size;
            return Rect;
        }
    }
}
