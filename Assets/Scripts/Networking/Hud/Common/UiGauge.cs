using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 게이지 공통 규칙: 비율 채움, 숫자 없음, 줄어든 구간(옅은 같은 색)을 남겼다가 줄임, 늘 때는 바로.
    internal sealed class UiGauge
    {
        public readonly RectTransform Root;
        private readonly RectTransform FillRect;
        private readonly RectTransform LostRect;
        private readonly Image FillImage;
        private readonly Image LostImage;
        private readonly BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
        private readonly HudData Data;

        private Color FillColor;
        private float LastRatio = float.NaN;
        private float ShownFill = float.NaN;
        private float ShownLost = float.NaN;

        public float Fill => Tracker.Fill;
        public float Lost => Tracker.Delay;
        public bool bActive => Root.gameObject.activeSelf;

        public UiGauge(Transform Parent, string Name, Vector2 Anchor, Vector2 Pivot, Vector2 Position, Vector2 Size, Color InFillColor, HudData InData)
        {
            Data = InData;
            FillColor = InFillColor;
            Tracker.Configure(Data.LostHoldSeconds, Data.LostDrainSeconds);

            Root = HudWidgets.CreateRect(Parent, Name, Anchor, Anchor, Pivot, Position, Size);
            AddSprite(HudWidgets.AddImage(Root, Data.EmptyColor), Data.GaugeSprite);
            LostRect = CreateBar(Root, "Lost");
            LostImage = AddSprite(HudWidgets.AddImage(LostRect, LostColor(FillColor)), Data.GaugeSprite);
            FillRect = CreateBar(Root, "Fill");
            FillImage = AddSprite(HudWidgets.AddImage(FillRect, FillColor), Data.GaugeSprite);

            ResetRatio(1f);
        }

        public void SetActive(bool bInActive)
        {
            if (Root.gameObject.activeSelf != bInActive) Root.gameObject.SetActive(bInActive);
        }

        public void SetFillColor(Color InFillColor)
        {
            if (FillColor == InFillColor) return;
            FillColor = InFillColor;
            FillImage.color = FillColor;
            LostImage.color = LostColor(FillColor);
        }

        // Max HP changing (equipment) keeps the bar length and only recomputes the ratio (8-7).
        public void SetRatio(float Ratio, float Now)
        {
            if (Ratio == LastRatio) return;
            LastRatio = Ratio;
            Tracker.SetFill(Ratio, Now);
            Apply();
        }

        public void ResetRatio(float Ratio)
        {
            LastRatio = Ratio;
            Tracker.Reset(Ratio);
            Apply();
        }

        public void Tick(float Now)
        {
            if (Tracker.bIsAnimating)
            {
                Tracker.Tick(Now);
                Apply();
            }
        }

        private void Apply()
        {
            float FillRatio = Tracker.Fill;
            float LostRatio = Tracker.Delay;
            if (FillRatio != ShownFill)
            {
                ShownFill = FillRatio;
                FillRect.anchorMax = new Vector2(FillRatio, 1f);
            }

            if (LostRatio != ShownLost)
            {
                ShownLost = LostRatio;
                LostRect.anchorMax = new Vector2(LostRatio, 1f);
            }
        }

        private Color LostColor(Color Source)
        {
            Color Light = Color.Lerp(Source, Color.white, Data.LostLighten);
            Light.a = Source.a;
            return Light;
        }

        private static RectTransform CreateBar(RectTransform Parent, string Name)
        {
            RectTransform Rect = HudWidgets.CreateRect(Parent, Name, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Rect.offsetMin = Vector2.zero;
            Rect.offsetMax = Vector2.zero;
            return Rect;
        }

        private static Image AddSprite(Image Target, Sprite Value)
        {
            if (Value != null) Target.sprite = Value;
            return Target;
        }
    }
}
