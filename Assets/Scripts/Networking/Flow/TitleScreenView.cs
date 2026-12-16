using System;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // UI 명세서 4장 시작 화면. 씬에도 같은 배치가 저장돼 있지만, 데이터가 바뀌어도 맞도록 실행 때 다시 적용한다.
    public sealed class TitleScreenView
    {
        private static readonly Vector2 SpecScreenSize = new Vector2(1920f, 1080f);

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

            Logo = ApplyLayout(Panel, Data, Common, Buttons, Status);
            if (OldTitle != null) OldTitle.SetActive(false);
            Restart(Now);
        }

        // 씬에 저장된 미리보기와 실행 중 화면이 같은 코드로 배치되도록, 이미 있는 배경·로고는 다시 쓴다.
        public static Image ApplyLayout(RectTransform Panel, StartFlowUiData Data, UiCommonData Common, Button[] Buttons, RectTransform Status)
        {
            if (Data.TitleBackground != null)
            {
                RectTransform Back = Panel.Find("TitleBackground") as RectTransform;
                if (Back == null) Back = HudWidgets.CreateStretchRect(Panel, "TitleBackground");
                Back.SetAsFirstSibling();
                AddEnvelopeImage(Back, Data.TitleBackground);
            }

            Image LogoImage = null;
            if (Data.Logo != null)
            {
                RectTransform LogoRect = Panel.Find("TitleLogo") as RectTransform;
                if (LogoRect == null) LogoRect = HudWidgets.CreateStretchRect(Panel, "TitleLogo");
                PlaceCentered(LogoRect, Data.LogoRect);
                LogoImage = GetOrAddImage(LogoRect);
                LogoImage.sprite = Data.Logo;
                LogoImage.preserveAspect = true;
            }

            for (int I = 0; I < Buttons.Length && I < Data.ButtonPositions.Length; I++)
            {
                if (Buttons[I] == null) continue;
                RectTransform Rect = (RectTransform)Buttons[I].transform;
                Rect.SetParent(Panel, false);
                Vector2 Size = Common != null ? Common.ButtonSize : Rect.sizeDelta;
                PlaceCentered(Rect, new Rect(Data.ButtonPositions[I], Size));
            }

            if (Status != null)
            {
                Status.SetParent(Panel, false);
                PlaceCentered(Status, Data.StatusRect);
            }

            return LogoImage;
        }

        private static Image GetOrAddImage(RectTransform Rect)
        {
            Image Img = Rect.GetComponent<Image>();
            return Img != null ? Img : HudWidgets.AddImage(Rect, Color.white);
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
            Image Img = GetOrAddImage(Rect);
            Img.sprite = Art;
            // 16:9가 아닌 창에서도 빈 띠 없이 채우도록 넘치는 쪽을 자른다.
            AspectRatioFitter Fit = Rect.GetComponent<AspectRatioFitter>();
            if (Fit == null) Fit = Rect.gameObject.AddComponent<AspectRatioFitter>();
            Fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Fit.aspectRatio = Art.rect.width / Mathf.Max(1f, Art.rect.height);
        }

        // 명세 좌표는 1920×1080 왼쪽 위 기준이라, 16:9가 아닌 창에서도 가운데가 맞도록 화면 중앙 기준으로 옮긴다.
        internal static RectTransform PlaceCentered(RectTransform Rect, Rect Spec)
        {
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0.5f, 0.5f);
            Rect.anchoredPosition = new Vector2(Spec.center.x - SpecScreenSize.x * 0.5f, SpecScreenSize.y * 0.5f - Spec.center.y);
            Rect.sizeDelta = Spec.size;
            return Rect;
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
