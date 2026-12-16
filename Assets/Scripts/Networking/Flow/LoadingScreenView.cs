using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // UI 명세서 7장 로딩 화면. 씬 전환 로딩과 전멸 재시작 덮개가 같은 화면을 쓴다.
    public sealed class LoadingScreenView
    {
        private readonly StartFlowUiData Data;
        private readonly GameObject Root;
        private readonly CanvasGroup Group;
        private readonly GameObject TextGroup;
        private readonly TextMeshProUGUI Label;
        private readonly TextMeshProUGUI Tip;
        private readonly RectTransform Fill;
        private readonly string[] DotTexts;
        private FLoadingBar Bar;
        private bool bFlowVisible;
        private float CoverAlpha;
        private float ShownAt;
        private int LastDots = -1;
        private float LastFill = -1f;

        public LoadingScreenView(Transform Parent, StartFlowUiData InData, TMP_FontAsset Font)
        {
            Data = InData;
            RectTransform RootRect = HudWidgets.CreateStretchRect(Parent, "StartFlowLoading");
            Root = RootRect.gameObject;
            // 부모 캔버스(100) 안에 있어도 사망·재시작 화면(150) 위에 그려야 한다.
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = Data.LoadingSortingOrder;
            Root.AddComponent<GraphicRaycaster>();
            Group = Root.AddComponent<CanvasGroup>();

            RectTransform Clip = HudWidgets.CreateStretchRect(RootRect, "Background");
            Image Blocker = HudWidgets.AddImage(Clip, Color.black);
            Blocker.raycastTarget = true;
            if (Data.LoadingBackground != null)
            {
                Clip.gameObject.AddComponent<RectMask2D>();
                TitleScreenView.AddEnvelopeImage(HudWidgets.CreateStretchRect(Clip, "Art"), Data.LoadingBackground);
            }

            TextGroup = HudWidgets.CreateStretchRect(RootRect, "Progress").gameObject;
            RectTransform LabelRect = TitleScreenView.PlaceCentered(HudWidgets.CreateStretchRect(TextGroup.transform, "Label"), Data.LoadingTextRect);
            Label = HudWidgets.AddText(LabelRect, Data.LoadingFontSize, Data.LoadingTextColor, TextAlignmentOptions.MidlineLeft, 0f);
            if (Label != null && Font != null) Label.font = Font;

            if (Data.bShowTips)
            {
                RectTransform TipRect = TitleScreenView.PlaceCentered(HudWidgets.CreateStretchRect(TextGroup.transform, "Tip"), Data.TipRect);
                Tip = HudWidgets.AddText(TipRect, Data.LoadingFontSize, Data.LoadingTextColor, TextAlignmentOptions.Center, 0f);
                if (Tip != null && Font != null) Tip.font = Font;
            }

            RectTransform Track = TitleScreenView.PlaceCentered(HudWidgets.CreateStretchRect(TextGroup.transform, "Track"), Data.ProgressRect);
            HudWidgets.AddImage(Track, Data.ProgressTrackColor);
            Fill = HudWidgets.CreateRect(Track, "Fill", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            HudWidgets.AddImage(Fill, Data.ProgressFillColor);

            int Count = Mathf.Max(0, Data.DotCount);
            DotTexts = new string[Count + 1];
            for (int I = 0; I <= Count; I++) DotTexts[I] = Data.LoadingText + new string('.', I);

            Apply();
        }

        public bool bShowsProgress => bFlowVisible;

        public void ShowFlow(float Now, string TipText)
        {
            bFlowVisible = true;
            CoverAlpha = 0f;
            ShownAt = Now;
            LoadingProgressRules.Reset(ref Bar, 0f, Now);
            LastDots = -1;
            LastFill = -1f;
            if (Tip != null) Tip.text = TipText ?? string.Empty;
            Apply();
            Tick(Now);
        }

        public void HideFlow()
        {
            bFlowVisible = false;
            CoverAlpha = 0f;
            Apply();
        }

        // shortcut: 전멸 재시작은 실제 진행률이 없어 막대 없이 배경만 덮는다, 재시작에 로드 단계가 생기면 막대를 붙인다.
        public void SetCover(float Alpha)
        {
            if (bFlowVisible || Mathf.Approximately(Alpha, CoverAlpha)) return;
            CoverAlpha = Mathf.Clamp01(Alpha);
            Apply();
        }

        public void SetProgress(float Target, float Now)
        {
            if (bFlowVisible) LoadingProgressRules.SetTarget(ref Bar, Target, Now);
        }

        public void Tick(float Now)
        {
            if (!bFlowVisible) return;

            int Dots = LoadingProgressRules.VisibleDots(Now - ShownAt, Data.DotStepSeconds, DotTexts.Length - 1);
            if (Dots != LastDots && Label != null)
            {
                LastDots = Dots;
                Label.text = DotTexts[Dots];
            }

            float Shown = LoadingProgressRules.Tick(ref Bar, Now, Data.ProgressFillSeconds);
            if (Shown != LastFill)
            {
                LastFill = Shown;
                Fill.anchorMax = new Vector2(Shown, 1f);
            }
        }

        private void Apply()
        {
            float Alpha = bFlowVisible ? 1f : CoverAlpha;
            Root.SetActive(Alpha > 0f);
            Group.alpha = Alpha;
            TextGroup.SetActive(bFlowVisible);
        }
    }
}
