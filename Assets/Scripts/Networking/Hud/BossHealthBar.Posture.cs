using ProjectEXO.Combat.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 보스 태세 게이지 [HUD_E06]: 줄어든 구간, 그로기 중 색 바꿈 + 남은 그로기 시간만큼 다시 차오름, 끝나면 0.5초 동안 완전 복구.
    public sealed partial class BossHealthBar
    {
        private readonly BossGaugeDelayTracker PostureTracker = new BossGaugeDelayTracker();
        private Image PostureDelayImage;
        private Image GaugeFrameImage;
        private Image PostureFrameImage;
        private float PostureMax;
        private float PostureTarget = 1f;
        private float GroggyStart;
        private float GroggySeconds;
        private float RecoverStart = float.NegativeInfinity;
        private float RecoverFrom = 1f;
        private bool bRecovering;

        public float PostureFillRatio => PostureTracker.Fill;
        public float PostureDelayRatio => PostureTracker.Delay;
        public bool bPostureBroken { get; private set; }
        public bool bPostureVisible => PostureMax > 0f;
        public Color PostureFillColor => PostureFillImage != null ? PostureFillImage.color : Color.clear;

        public void SetPosture(float Current, float Max, bool bBroken)
        {
            SetPosture(Current, Max, bBroken, 0f);
        }

        // GroggySeconds: length of the groggy window, used to refill the gauge while groggy. 0 shows it full at once.
        public void SetPosture(float Current, float Max, bool bBroken, float InGroggySeconds)
        {
            bool bJustBroke = bBroken && !bPostureBroken;
            bool bJustRecovered = !bBroken && bPostureBroken;
            PostureMax = Mathf.Max(0f, Max);
            PostureTarget = PostureMax > 0f ? Mathf.Clamp01(Current / PostureMax) : 0f;
            bPostureBroken = bBroken;

            if (bJustBroke)
            {
                GroggyStart = Now;
                GroggySeconds = Mathf.Max(0f, InGroggySeconds);
                bRecovering = false;
                PostureTracker.Reset(GroggySeconds > 0f ? 0f : 1f);
            }
            else if (bJustRecovered)
            {
                RecoverFrom = PostureTracker.Fill;
                RecoverStart = Now;
                bRecovering = true;
            }
            else if (!bBroken && !bRecovering)
            {
                PostureTracker.SetFill(PostureTarget, Now);
            }

            ApplyPosture();
            if (bJustBroke && Phase == EPhase.Visible)
            {
                HitTime = Now;
            }

            if (Phase == EPhase.Visible) Wake();
        }

        private void ResetPosture()
        {
            PostureTarget = 1f;
            bPostureBroken = false;
            bRecovering = false;
            PostureTracker.Reset(1f);
            ApplyPosture();
        }

        private bool TickPosture(float T)
        {
            if (bPostureBroken)
            {
                if (GroggySeconds <= 0f) return false;
                float K = Mathf.Clamp01((T - GroggyStart) / GroggySeconds);
                PostureTracker.Reset(K);
                ApplyPosture();
                return K < 1f;
            }

            if (bRecovering)
            {
                float Duration = Style != null ? Style.PostureRecoverSeconds : 0f;
                float K = Duration > 0f ? Mathf.Clamp01((T - RecoverStart) / Duration) : 1f;
                PostureTracker.Reset(Mathf.Lerp(RecoverFrom, PostureTarget, K * K * (3f - 2f * K)));
                if (K >= 1f) bRecovering = false;
                ApplyPosture();
                return bRecovering;
            }

            bool bMoving = PostureTracker.Tick(T);
            if (bMoving) ApplyPosture();
            return bMoving;
        }

        private void ApplyPosture()
        {
            bool bShow = PostureMax > 0f && Style != null;
            if (PostureBackImage != null) PostureBackImage.enabled = bShow && Style.Back != null;
            if (PostureFillImage != null)
            {
                PostureFillImage.enabled = bShow && Style.PostureFill != null;
                PostureFillImage.fillAmount = PostureTracker.Fill;
                if (Style != null) PostureFillImage.color = bPostureBroken ? Style.PostureGroggyColor : Style.PostureFillColor;
            }

            if (PostureDelayImage != null)
            {
                PostureDelayImage.enabled = bShow && Style.Delay != null && !bPostureBroken;
                PostureDelayImage.fillAmount = PostureTracker.Delay;
            }

            if (PostureBrokenImage != null) PostureBrokenImage.enabled = bShow && bPostureBroken && Style.PostureBroken != null;
            if (PostureFrameImage != null) PostureFrameImage.enabled = bShow && Style.BarFrame != null;
        }

        private void ApplyPostureStyle()
        {
            if (PostureGauge != null && PostureFillImage != null)
            {
                if (PostureDelayImage == null)
                {
                    PostureDelayImage = CreateStretchImage(PostureGauge, "Delay");
                    PostureDelayImage.type = Image.Type.Filled;
                    PostureDelayImage.fillMethod = Image.FillMethod.Horizontal;
                    PostureDelayImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                    PostureDelayImage.transform.SetSiblingIndex(PostureFillImage.transform.GetSiblingIndex());
                }

                PostureDelayImage.sprite = Style.Delay;
                PostureDelayImage.color = Style.PostureDelayColor;
            }

            GaugeFrameImage = EnsureBarFrame(Gauge, GaugeFrameImage);
            PostureFrameImage = EnsureBarFrame(PostureGauge, PostureFrameImage);
        }

        private Image EnsureBarFrame(RectTransform Parent, Image Existing)
        {
            if (Parent == null) return Existing;
            Image Frame = Existing != null ? Existing : CreateStretchImage(Parent, "BarFrame");
            Frame.transform.SetAsLastSibling();
            RectTransform Rect = Frame.rectTransform;
            float Pad = Style.BarFramePadding;
            Rect.offsetMin = new Vector2(-Pad, -Pad);
            Rect.offsetMax = new Vector2(Pad, Pad);
            Frame.sprite = Style.BarFrame;
            Frame.type = Style.BarFrame != null && Style.BarFrame.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            Frame.color = Style.FrameColor;
            Frame.enabled = Style.BarFrame != null;
            return Frame;
        }

        private void SetFrameColor(Color Value)
        {
            if (FrameImage != null) FrameImage.color = Value;
            if (GaugeFrameImage != null) GaugeFrameImage.color = Value;
            if (PostureFrameImage != null) PostureFrameImage.color = Value;
            if (BellImage != null) BellImage.color = Value;
        }

        private static Image CreateStretchImage(RectTransform Parent, string Name)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Go.layer = Parent.gameObject.layer;
            RectTransform Rect = (RectTransform)Go.transform;
            Rect.SetParent(Parent, false);
            Rect.anchorMin = Vector2.zero;
            Rect.anchorMax = Vector2.one;
            Rect.offsetMin = Vector2.zero;
            Rect.offsetMax = Vector2.zero;
            Image Result = Go.GetComponent<Image>();
            Result.raycastTarget = false;
            return Result;
        }
    }
}
