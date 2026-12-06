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
        private Image FrameImage;
        private Color FrameBaseColor;
        private readonly BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
        private readonly HudData Data;

        private Color FillColor;
        private float LastRatio = float.NaN;
        private float ShownFill = float.NaN;
        private float ShownLost = float.NaN;
        private bool bDanger;
        private bool bFrameTinted;
        private float FlashStart = float.NegativeInfinity;
        private bool bFlashTinted;

        public float Fill => Tracker.Fill;
        public float Lost => Tracker.Delay;
        public bool bActive => Root.gameObject.activeSelf;

        public UiGauge(Transform Parent, string Name, Vector2 Anchor, Vector2 Pivot, Vector2 Position, Vector2 Size, Color InFillColor, HudData InData, bool bWithFrame)
        {
            Data = InData;
            FillColor = InFillColor;
            FrameBaseColor = Data.FrameColor;
            Tracker.Configure(Data.LostHoldSeconds, Data.LostDrainSeconds);

            Root = HudWidgets.CreateRect(Parent, Name, Anchor, Anchor, Pivot, Position, Size);
            AddSprite(HudWidgets.AddImage(Root, Data.EmptyColor), Data.GaugeSprite);
            LostRect = CreateBar(Root, "Lost");
            LostImage = AddSprite(HudWidgets.AddImage(LostRect, LostColor(FillColor)), Data.GaugeSprite);
            FillRect = CreateBar(Root, "Fill");
            FillImage = AddSprite(HudWidgets.AddImage(FillRect, FillColor), Data.GaugeSprite);

            if (bWithFrame && Data.GaugeFrameSprite != null)
            {
                RectTransform FrameRect = HudWidgets.CreateStretchRect(Root, "Frame");
                FrameImage = HudWidgets.AddImage(FrameRect, Data.FrameColor);
                FrameImage.sprite = Data.GaugeFrameSprite;
                FrameImage.type = Image.Type.Sliced;
            }

            ResetRatio(1f);
        }

        // The shared player frame sits outside this gauge, so only the danger tint is borrowed.
        public void UseFrame(Image SharedFrame)
        {
            FrameImage = SharedFrame;
            FrameBaseColor = SharedFrame != null ? SharedFrame.color : Data.FrameColor;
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

        public void SetDanger(bool bInDanger)
        {
            bDanger = bInDanger;
        }

        public void Flash(float Now)
        {
            FlashStart = Now;
        }

        public void Tick(float Now)
        {
            if (Tracker.bIsAnimating)
            {
                Tracker.Tick(Now);
                Apply();
            }

            TickFrame(Now);
            TickFlash(Now);
        }

        private void TickFrame(float Now)
        {
            if (FrameImage == null) return;
            if (bDanger)
            {
                float Wave = 0.5f + 0.5f * Mathf.Sin(Now * (2f * Mathf.PI / Data.DangerBlinkPeriod));
                FrameImage.color = Color.Lerp(FrameBaseColor, Data.DangerFrameColor, Wave);
                bFrameTinted = true;
            }
            else if (bFrameTinted)
            {
                FrameImage.color = FrameBaseColor;
                bFrameTinted = false;
            }
        }

        private void TickFlash(float Now)
        {
            float Elapsed = Now - FlashStart;
            if (Elapsed >= 0f && Elapsed < Data.ShortBlinkSeconds && Data.ShortBlinkSeconds > 0f)
            {
                float Phase = Elapsed / Data.ShortBlinkSeconds * Data.ShortBlinkCount;
                float Wave = Mathf.Sin((Phase - Mathf.Floor(Phase)) * Mathf.PI);
                FillImage.color = Color.Lerp(FillColor, Data.ShortBlinkColor, Wave);
                bFlashTinted = true;
            }
            else if (bFlashTinted)
            {
                FillImage.color = FillColor;
                bFlashTinted = false;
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
