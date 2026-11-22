using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    [DisallowMultipleComponent]
    public sealed class BossHealthBar : MonoBehaviour
    {
        private enum EPhase : byte
        {
            Hidden,
            Visible,
            DeathPending,
            Dying,
        }

        [SerializeField] private Canvas BarCanvas;
        [SerializeField] private CanvasGroup Group;
        [SerializeField] private RectTransform Anchor;
        [SerializeField] private RectTransform Body;
        [SerializeField] private RectTransform Gauge;
        [SerializeField] private Image BackImage;
        [SerializeField] private Image DelayImage;
        [SerializeField] private Image FillImage;
        [SerializeField] private Image FrameImage;
        [SerializeField] private Image InkImage;
        [SerializeField] private RectTransform PostureGauge;
        [SerializeField] private Image PostureBackImage;
        [SerializeField] private Image PostureFillImage;
        [SerializeField] private Image PostureBrokenImage;
        [SerializeField] private TMP_Text NameLabel;
        [Tooltip("보스 이름 폰트. 바꾸려면 여기만 교체한다.")]
        [SerializeField] private TMP_FontAsset NameFont;

        private readonly BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
        private BossHealthBarData Data;
        private FBossHealthBarTiming Timing = FBossHealthBarTiming.Default;
        private FBossHealthBarStyle Style;
        private EPhase Phase = EPhase.Hidden;
        private float MaxHp = 1f;
        private float AppearStart = float.NegativeInfinity;
        private float HitTime = float.NegativeInfinity;
        private float DeathMarkTime;
        private float DeathStart;
        private float BottomMargin;
        private Vector2 ShakeOffset;
        private bool bListening;
        private float PostureMax;
        private float PostureRatio = 1f;

        public object Owner { get; private set; }
        public bool bIsShowing => Phase != EPhase.Hidden;
        public bool bIsDying => Phase == EPhase.DeathPending || Phase == EPhase.Dying;
        public float FillRatio => Tracker.Fill;
        public float DelayRatio => Tracker.Delay;
        public float PostureFillRatio => PostureRatio;
        public bool bPostureBroken { get; private set; }
        public bool bPostureVisible => PostureMax > 0f;

        private static float Now => Time.unscaledTime;

        private void Awake()
        {
            if (NameLabel != null && NameFont != null)
            {
                NameLabel.font = NameFont;
            }

            HideImmediate();
        }

        private void OnDestroy()
        {
            StopListening();
        }

        public void Claim(object NewOwner)
        {
            Owner = NewOwner;
        }

        public void Release(object OldOwner)
        {
            if (Owner == OldOwner)
            {
                Owner = null;
                HideImmediate();
            }
        }

        public void ApplyData(BossHealthBarData InData)
        {
            Data = InData;
            if (Data == null)
            {
                Debug.LogError("[BossHealthBar] BossHealthBarData가 비어 있어 기본값으로 표시한다.", this);
                Style = new FBossHealthBarStyle();
                Timing = FBossHealthBarTiming.Default;
                return;
            }

            Style = Data.Style;
            Timing = Data.Timing;
            Tracker.Configure(Timing.DelayHoldSeconds, Timing.DelayDrainSeconds);
            ApplyStyle();
            ApplyLayout(Data.Layout);
        }

        public void Init(string BossName, float MaxHealth)
        {
            MaxHp = Mathf.Max(0.0001f, MaxHealth);
            if (NameLabel != null)
            {
                string Subtitle = Data != null ? Data.Subtitle : null;
                float Scale = Data != null ? Data.Layout.SubtitleFontScale : 0.7f;
                NameLabel.text = string.IsNullOrEmpty(Subtitle) ? BossName : $"{BossName} <size={Mathf.RoundToInt(Scale * 100f)}%>{Subtitle}</size>";
            }

            Tracker.Configure(Timing.DelayHoldSeconds, Timing.DelayDrainSeconds);
            Tracker.Reset(1f);
            ApplyGauge();
        }

        public void Init(BossHealthBarData InData, float MaxHealth)
        {
            ApplyData(InData);
            Init(InData != null ? InData.DisplayName : string.Empty, MaxHealth);
        }

        public void ShowAppear(float CurrentHealth)
        {
            Tracker.Reset(CurrentHealth / MaxHp);
            ApplyGauge();
            Phase = EPhase.Visible;
            AppearStart = Now;
            HitTime = float.NegativeInfinity;
            ResetVisuals();
            SetCanvasVisible(!CinematicScreen.bActive);
            StartListening();
            Wake();
            Tick();
        }

        public void SetHealth(float CurrentHealth)
        {
            if (Phase == EPhase.Hidden || Phase == EPhase.Dying)
            {
                Tracker.Reset(CurrentHealth / MaxHp);
                ApplyGauge();
                return;
            }

            if (Tracker.SetFill(CurrentHealth / MaxHp, Now))
            {
                HitTime = Now;
            }

            ApplyGauge();
            Wake();
        }

        public void SetPosture(float Current, float Max, bool bBroken)
        {
            bool bJustBroke = bBroken && !bPostureBroken;
            PostureMax = Mathf.Max(0f, Max);
            PostureRatio = PostureMax > 0f ? Mathf.Clamp01(Current / PostureMax) : 0f;
            bPostureBroken = bBroken;
            ApplyPosture();

            if (bJustBroke && Phase == EPhase.Visible)
            {
                HitTime = Now;
                Wake();
            }
        }

        public void PlayDeath()
        {
            if (Phase == EPhase.Hidden || bIsDying)
            {
                return;
            }

            Phase = EPhase.DeathPending;
            DeathMarkTime = Now;
            Wake();
        }

        public void ResetToFull()
        {
            Tracker.Reset(1f);
            ApplyGauge();
            PostureRatio = 1f;
            bPostureBroken = false;
            ApplyPosture();
        }

        public void HideImmediate()
        {
            Phase = EPhase.Hidden;
            ResetVisuals();
            if (Group != null) Group.alpha = 0f;
            SetCanvasVisible(false);
            StopListening();
            enabled = false;
        }

        private void Update()
        {
            Tick();
        }

        private void Wake()
        {
            enabled = Phase != EPhase.Hidden;
        }

        private void StartListening()
        {
            if (!bListening)
            {
                CinematicScreen.ActiveChanged += OnCinematicChanged;
                bListening = true;
            }
        }

        private void StopListening()
        {
            if (bListening)
            {
                CinematicScreen.ActiveChanged -= OnCinematicChanged;
                bListening = false;
            }
        }

        private void OnCinematicChanged(bool bActive)
        {
            SetCanvasVisible(!bActive);
            if (!bActive && Phase == EPhase.DeathPending)
            {
                Wake();
            }
        }

        private void Tick()
        {
            if (Phase == EPhase.Hidden)
            {
                enabled = false;
                return;
            }

            float T = Now;
            bool bCinematic = CinematicScreen.bActive;
            SetCanvasVisible(!bCinematic);

            bool bDelayMoving = Tracker.Tick(T);
            ApplyGauge();

            bool bAppearing = TickAppear(T);
            bool bShaking = TickHitFeedback(T);
            bool bDeathRunning = TickDeath(T, bCinematic);

            if (Phase == EPhase.Hidden)
            {
                return;
            }

            if (!bDelayMoving && !bAppearing && !bShaking && !bDeathRunning)
            {
                enabled = false;
            }
        }

        private bool TickAppear(float T)
        {
            float Duration = Timing.AppearSeconds;
            float K = Duration > 0f ? Mathf.Clamp01((T - AppearStart) / Duration) : 1f;
            float Eased = K * K * (3f - 2f * K);
            if (Phase != EPhase.Dying && Group != null)
            {
                Group.alpha = Eased;
            }

            if (Anchor != null)
            {
                Anchor.anchoredPosition = new Vector2(0f, BottomMargin - (1f - Eased) * Timing.AppearRisePixels);
            }

            return K < 1f;
        }

        private bool TickHitFeedback(float T)
        {
            float Since = T - HitTime;
            bool bShaking = Since < Timing.ShakeSeconds;
            Vector2 Offset = Vector2.zero;
            if (bShaking && Timing.ShakeSeconds > 0f)
            {
                float Strength = Timing.ShakePixels * (1f - Since / Timing.ShakeSeconds);
                Offset = Random.insideUnitCircle * Strength;
            }

            if (Body != null && Offset != ShakeOffset)
            {
                ShakeOffset = Offset;
                Body.anchoredPosition = Offset;
            }

            bool bFlashing = Since < Timing.FrameFlashSeconds;
            if (FrameImage != null && Style != null && Phase != EPhase.Dying)
            {
                float K = Timing.FrameFlashSeconds > 0f ? Mathf.Clamp01(Since / Timing.FrameFlashSeconds) : 1f;
                FrameImage.color = Color.Lerp(Style.FrameFlashColor, Style.FrameColor, K);
            }

            return bShaking || bFlashing;
        }

        private bool TickDeath(float T, bool bCinematic)
        {
            if (Phase == EPhase.DeathPending)
            {
                if (T - DeathMarkTime < Timing.DeathGraceSeconds)
                {
                    return true;
                }

                if (bCinematic)
                {
                    return false;
                }

                Phase = EPhase.Dying;
                DeathStart = T;
                if (InkImage != null && Style != null)
                {
                    InkImage.enabled = Style.Ink != null;
                }
            }

            if (Phase != EPhase.Dying)
            {
                return false;
            }

            float Duration = Mathf.Max(0.0001f, Timing.DeathFadeSeconds);
            float K = Mathf.Clamp01((T - DeathStart) / Duration);
            float InkPortion = Mathf.Clamp(Timing.DeathInkPortion, 0.01f, 1f);
            float InkK = Smooth(Mathf.Clamp01(K / InkPortion));
            float FadeK = InkPortion < 1f ? Smooth(Mathf.Clamp01((K - InkPortion) / (1f - InkPortion))) : (K >= 1f ? 1f : 0f);

            if (InkImage != null && Style != null)
            {
                Color Ink = Style.InkColor;
                Ink.a = InkK;
                InkImage.color = Ink;
                InkImage.rectTransform.localScale = new Vector3(Mathf.Lerp(0.3f, 1.05f, InkK), Mathf.Lerp(0.6f, 1.1f, InkK), 1f);
            }

            if (FrameImage != null && Style != null)
            {
                FrameImage.color = Color.Lerp(Style.FrameColor, Style.InkColor, InkK * 0.7f);
            }

            if (NameLabel != null && Style != null)
            {
                NameLabel.color = Color.Lerp(Style.NameColor, Style.InkColor, InkK * 0.7f);
            }

            if (Group != null)
            {
                Group.alpha = 1f - FadeK;
            }

            if (K >= 1f)
            {
                HideImmediate();
                return false;
            }

            return true;
        }

        private void ApplyGauge()
        {
            if (FillImage != null) FillImage.fillAmount = Tracker.Fill;
            if (DelayImage != null) DelayImage.fillAmount = Tracker.Delay;
        }

        private void ApplyPosture()
        {
            bool bShow = PostureMax > 0f && Style != null;
            if (PostureBackImage != null) PostureBackImage.enabled = bShow && Style.Back != null;
            if (PostureFillImage != null)
            {
                PostureFillImage.enabled = bShow && !bPostureBroken && Style.PostureFill != null;
                PostureFillImage.fillAmount = PostureRatio;
            }

            if (PostureBrokenImage != null) PostureBrokenImage.enabled = bShow && bPostureBroken && Style.PostureBroken != null;
        }

        private void ApplyStyle()
        {
            SetImage(FrameImage, Style.Frame, Style.FrameColor);
            SetImage(BackImage, Style.Back, Style.BackColor);
            SetImage(DelayImage, Style.Delay, Style.DelayColor);
            SetImage(FillImage, Style.Fill, Style.FillColor);
            SetImage(InkImage, Style.Ink, Style.InkColor);
            SetImage(PostureBackImage, Style.Back, Style.PostureBackColor);
            SetImage(PostureFillImage, Style.PostureFill, Style.PostureFillColor);
            SetImage(PostureBrokenImage, Style.PostureBroken, Style.PostureBrokenColor);
            if (NameLabel != null) NameLabel.color = Style.NameColor;

            FitToFrame(Gauge, Style.GaugeRect);
            FitToFrame(PostureGauge, Style.PostureRect);
            ApplyPosture();
            ResetVisuals();
        }

        private static void FitToFrame(RectTransform Target, Rect R)
        {
            if (Target == null) return;
            Target.anchorMin = new Vector2(R.xMin, R.yMin);
            Target.anchorMax = new Vector2(R.xMax, R.yMax);
            Target.offsetMin = Vector2.zero;
            Target.offsetMax = Vector2.zero;
        }

        private void ApplyLayout(FBossHealthBarLayout Layout)
        {
            BottomMargin = Layout.BottomMargin;
            if (Anchor != null)
            {
                float Aspect = 0.1f;
                if (Style != null && Style.Frame != null && Style.Frame.rect.width > 0f)
                {
                    Aspect = Style.Frame.rect.height / Style.Frame.rect.width;
                }

                Anchor.sizeDelta = new Vector2(Layout.Width, Layout.Width * Aspect);
                Anchor.anchoredPosition = new Vector2(0f, BottomMargin);
            }

            if (NameLabel != null)
            {
                NameLabel.fontSize = Layout.NameFontSize;
                RectTransform LabelRect = NameLabel.rectTransform;
                LabelRect.anchorMin = new Vector2(Layout.NameLeftInset, 1f);
                LabelRect.anchorMax = new Vector2(1f, 1f);
                LabelRect.pivot = new Vector2(0f, 0f);
                LabelRect.anchoredPosition = new Vector2(0f, Layout.NameGap);
                LabelRect.sizeDelta = new Vector2(0f, Layout.NameHeight);
            }
        }

        private void ResetVisuals()
        {
            ShakeOffset = Vector2.zero;
            if (Body != null) Body.anchoredPosition = Vector2.zero;
            if (Style == null) return;
            if (FrameImage != null) FrameImage.color = Style.FrameColor;
            if (NameLabel != null) NameLabel.color = Style.NameColor;
            if (InkImage != null)
            {
                Color Ink = Style.InkColor;
                Ink.a = 0f;
                InkImage.color = Ink;
                InkImage.rectTransform.localScale = Vector3.one;
                InkImage.enabled = false;
            }
        }

        private void SetCanvasVisible(bool bVisible)
        {
            if (BarCanvas != null && BarCanvas.enabled != bVisible)
            {
                BarCanvas.enabled = bVisible;
            }
        }

        private static void SetImage(Image Target, Sprite Sprite, Color Tint)
        {
            if (Target == null) return;
            Target.sprite = Sprite;
            Target.color = Tint;
            Target.enabled = Sprite != null;
        }

        private static float Smooth(float K)
        {
            return K * K * (3f - 2f * K);
        }
    }
}
