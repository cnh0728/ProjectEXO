using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    internal sealed class CoopMarkIndicator
    {
        private readonly RectTransform Root;
        private readonly Image Timer;
        private readonly Image Icon;
        private readonly TextMeshProUGUI Label;
        private readonly Color MineColor;
        private readonly Color PartnerColor;
        private readonly string MineText;
        private readonly string PartnerText;
        private readonly float PopScale;
        private readonly float PopSeconds;
        private long LastOwner = NetworkEnemy.NoMarkOwner;
        private NetworkEnemy LastEnemy;
        private float PopElapsed;
        private bool bVisible = true;

        public CoopMarkIndicator(RectTransform Canvas, Sprite RingSprite, float BottomOffset, float Diameter, float IconSize, float FontSize, TMP_FontAsset Font,
            Color TrackColor, Color InMineColor, Color InPartnerColor, string InMineText, string InPartnerText, float InPopScale, float InPopSeconds)
        {
            MineColor = InMineColor;
            PartnerColor = InPartnerColor;
            MineText = InMineText;
            PartnerText = InPartnerText;
            PopScale = Mathf.Max(1f, InPopScale);
            PopSeconds = Mathf.Max(0f, InPopSeconds);
            Vector2 BottomCenter = new Vector2(0.5f, 0f);
            Vector2 Center = new Vector2(0.5f, 0.5f);

            Root = HudWidgets.CreateRect(Canvas, "CoopMarkIndicator", BottomCenter, BottomCenter, Center, new Vector2(0f, BottomOffset), new Vector2(Diameter, Diameter));

            RectTransform TrackRect = HudWidgets.CreateRect(Root, "Track", Center, Center, Center, Vector2.zero, new Vector2(Diameter, Diameter));
            Image Track = HudWidgets.AddImage(TrackRect, TrackColor);
            Track.sprite = RingSprite;
            Track.preserveAspect = true;

            RectTransform TimerRect = HudWidgets.CreateRect(Root, "Timer", Center, Center, Center, Vector2.zero, new Vector2(Diameter, Diameter));
            Timer = HudWidgets.AddImage(TimerRect, MineColor);
            Timer.sprite = RingSprite;
            Timer.preserveAspect = true;
            Timer.type = Image.Type.Filled;
            Timer.fillMethod = Image.FillMethod.Radial360;
            Timer.fillOrigin = (int)Image.Origin360.Top;
            Timer.fillClockwise = false;

            RectTransform IconRect = HudWidgets.CreateRect(Root, "Icon", Center, Center, Center, Vector2.zero, new Vector2(IconSize, IconSize));
            IconRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Icon = HudWidgets.AddImage(IconRect, MineColor);

            RectTransform LabelRect = HudWidgets.CreateRect(Root, "Label", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(Diameter * 3f, FontSize + 6f));
            Label = HudWidgets.AddText(LabelRect, FontSize, MineColor, TextAlignmentOptions.Top, 0f);
            if (Label != null && Font != null)
            {
                Label.font = Font;
            }

            SetVisible(false);
        }

        public void Tick(NetworkEnemy Enemy, ulong LocalClientId, float DeltaTime)
        {
            if (Enemy == null || !Enemy.bHasMark)
            {
                LastOwner = NetworkEnemy.NoMarkOwner;
                LastEnemy = null;
                SetVisible(false);
                return;
            }

            long Owner = Enemy.MarkOwner.Value;
            float Remaining = Enemy.MarkRemainingSeconds;
            if (Owner != LastOwner || Enemy != LastEnemy)
            {
                LastOwner = Owner;
                LastEnemy = Enemy;
                PopElapsed = 0f;
                bool bMine = Owner == (long)LocalClientId;
                Color Tint = bMine ? MineColor : PartnerColor;
                Timer.color = Tint;
                Icon.color = Tint;
                if (Label != null)
                {
                    Label.color = Tint;
                    Label.SetText(bMine ? MineText : PartnerText);
                }
            }

            SetVisible(true);
            float Duration = Enemy.MarkDuration;
            Timer.fillAmount = Duration > 0f ? Mathf.Clamp01(Remaining / Duration) : 0f;
            PopElapsed += DeltaTime;
            float T = PopSeconds > 0f ? Mathf.Clamp01(PopElapsed / PopSeconds) : 1f;
            float Scale = Mathf.Lerp(PopScale, 1f, 1f - (1f - T) * (1f - T));
            Root.localScale = new Vector3(Scale, Scale, 1f);
        }

        public void SetVisible(bool bInVisible)
        {
            if (bVisible == bInVisible)
            {
                return;
            }

            bVisible = bInVisible;
            Root.gameObject.SetActive(bInVisible);
        }
    }
}
