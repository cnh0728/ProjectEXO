using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 [HUD_E07] 위치(보스 가슴에 붙어 따라감) + DEC-083 초안 모양(남은 시간 원·마름모·글자, 소유자 색) — DEC-164.
    internal sealed class CoopMarkIndicator
    {
        private enum EPhase { Hidden, Holding, Burst, Fading }

        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly CanvasGroup Group;
        private readonly Image Timer;
        private readonly Image Highlight;
        private readonly Image Icon;
        private readonly TextMeshProUGUI Label;
        private readonly HudData Data;

        private EPhase Phase = EPhase.Hidden;
        private NetworkEnemy Enemy;
        private LockOnTarget Anchor;
        private long Owner = NetworkEnemy.NoMarkOwner;
        private float Total;
        private float LastRemaining;
        private float PhaseStart;
        private bool bVisible = true;
        private bool bMine;

        public bool bIsShowing => Phase != EPhase.Hidden;
        public bool bIsMine => bMine;
        public bool bIsHighlighted => Highlight.enabled;
        public float RingFill => Timer.fillAmount;

        public CoopMarkIndicator(RectTransform InCanvasRect, HudData InData, Sprite RingSprite, TMP_FontAsset Font)
        {
            CanvasRect = InCanvasRect;
            Data = InData;
            Vector2 Center = new Vector2(0.5f, 0.5f);
            Vector2 Size = new Vector2(Data.LinkMarkSize, Data.LinkMarkSize);
            Root = HudWidgets.CreateRect(InCanvasRect, "CoopMark", Center, Center, Center, Vector2.zero, Size);
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Group.blocksRaycasts = false;
            Group.interactable = false;

            RectTransform HighlightRect = HudWidgets.CreateRect(Root, "Highlight", Center, Center, Center, Vector2.zero, Size * Data.LinkHighlightScale);
            Highlight = HudWidgets.AddImage(HighlightRect, Data.LinkHighlightColor);
            Highlight.sprite = RingSprite;
            Highlight.preserveAspect = true;

            RectTransform TrackRect = HudWidgets.CreateRect(Root, "Track", Center, Center, Center, Vector2.zero, Size);
            Image Track = HudWidgets.AddImage(TrackRect, Data.LinkTrackColor);
            Track.sprite = RingSprite;
            Track.preserveAspect = true;

            RectTransform TimerRect = HudWidgets.CreateRect(Root, "Timer", Center, Center, Center, Vector2.zero, Size);
            Timer = HudWidgets.AddImage(TimerRect, Data.LinkMineColor);
            Timer.sprite = RingSprite;
            Timer.preserveAspect = true;
            Timer.type = Image.Type.Filled;
            Timer.fillMethod = Image.FillMethod.Radial360;
            Timer.fillOrigin = (int)Image.Origin360.Top;
            // Counter-clockwise fill from the top: the emptied part sweeps clockwise as time runs out.
            Timer.fillClockwise = false;

            RectTransform IconRect = HudWidgets.CreateRect(Root, "Icon", Center, Center, Center, Vector2.zero, new Vector2(Data.LinkIconSize, Data.LinkIconSize));
            IconRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Icon = HudWidgets.AddImage(IconRect, Data.LinkMineColor);

            Vector2 BottomCenter = new Vector2(0.5f, 0f);
            RectTransform LabelRect = HudWidgets.CreateRect(Root, "Label", BottomCenter, BottomCenter, new Vector2(0.5f, 1f), new Vector2(0f, -4f),
                new Vector2(Data.LinkMarkSize * 3f, Data.LinkFontSize + 6f));
            Label = HudWidgets.AddText(LabelRect, Data.LinkFontSize, Data.LinkMineColor, TextAlignmentOptions.Top, 0f);
            if (Label != null && Font != null)
            {
                Label.font = Font;
            }

            SetVisible(false);
        }

        public void Tick(Camera ViewCamera, NetworkEnemy Candidate, ulong LocalClientId, float Now)
        {
            if (Enemy != null && (!Enemy.IsSpawned || Enemy.State == Combat.Core.EEnemyState.Dead))
            {
                Hide();
            }

            bool bTrackedHasMark = Enemy != null && Enemy.bHasMark;
            if (Phase == EPhase.Holding && !bTrackedHasMark)
            {
                Phase = LastRemaining > Data.LinkCompleteMinRemaining ? EPhase.Burst : EPhase.Fading;
                PhaseStart = Now;
            }

            if (Candidate != null && Candidate.bHasMark && (Phase != EPhase.Holding || Candidate != Enemy || Candidate.MarkOwner.Value != Owner))
            {
                Begin(Candidate, LocalClientId, Now);
            }

            if (Phase == EPhase.Hidden || !Place(ViewCamera))
            {
                SetVisible(false);
                if (Phase != EPhase.Holding) Phase = EPhase.Hidden;
                return;
            }

            SetVisible(true);
            switch (Phase)
            {
                case EPhase.Holding:
                    LastRemaining = Enemy.MarkRemainingSeconds;
                    Timer.fillAmount = Total > 0f ? Mathf.Clamp01(LastRemaining / Total) : 0f;
                    float T = Data.LinkAppearSeconds > 0f ? Mathf.Clamp01((Now - PhaseStart) / Data.LinkAppearSeconds) : 1f;
                    SetScale(Mathf.Lerp(Data.LinkAppearScale, 1f, 1f - (1f - T) * (1f - T)));
                    Group.alpha = 1f;
                    break;
                case EPhase.Burst:
                    float B = Data.LinkBurstSeconds > 0f ? Mathf.Clamp01((Now - PhaseStart) / Data.LinkBurstSeconds) : 1f;
                    SetScale(Mathf.Lerp(1f, Data.LinkBurstScale, B));
                    Group.alpha = 1f - B;
                    if (B >= 1f) Hide();
                    break;
                case EPhase.Fading:
                    float F = Data.LinkFadeSeconds > 0f ? Mathf.Clamp01((Now - PhaseStart) / Data.LinkFadeSeconds) : 1f;
                    Group.alpha = 1f - F;
                    if (F >= 1f) Hide();
                    break;
            }
        }

        public void Hide()
        {
            Phase = EPhase.Hidden;
            Enemy = null;
            Anchor = null;
            Owner = NetworkEnemy.NoMarkOwner;
            SetVisible(false);
        }

        private void Begin(NetworkEnemy Target, ulong LocalClientId, float Now)
        {
            Enemy = Target;
            Anchor = Target.GetComponentInChildren<LockOnTarget>();
            Owner = Target.MarkOwner.Value;
            LastRemaining = Target.MarkRemainingSeconds;
            // A counter-made mark lasts longer than the config value; the remaining time at first sight is the real length.
            Total = Mathf.Max(Target.MarkDuration, LastRemaining);
            Phase = EPhase.Holding;
            PhaseStart = Now;

            bMine = Owner == (long)LocalClientId;
            Highlight.enabled = !bMine;
            Color Tint = bMine ? Data.LinkMineColor : Data.LinkPartnerColor;
            Timer.color = Tint;
            Icon.color = Tint;
            if (Label != null)
            {
                Label.color = Tint;
                Label.SetText(bMine ? Data.LinkMineText : Data.LinkPartnerText);
            }
        }

        private bool Place(Camera ViewCamera)
        {
            if (ViewCamera == null || Enemy == null) return false;
            Vector3 World = Anchor != null ? Anchor.AimPosition : Enemy.transform.position + Vector3.up * 1.5f;
            Vector3 ScreenPoint = ViewCamera.WorldToScreenPoint(World);
            if (ScreenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
            {
                return false;
            }

            Root.anchoredPosition = LocalPoint;
            return true;
        }

        private void SetScale(float Scale)
        {
            Root.localScale = new Vector3(Scale, Scale, 1f);
        }

        public void SetVisible(bool bInVisible)
        {
            if (bVisible == bInVisible) return;
            bVisible = bInVisible;
            Root.gameObject.SetActive(bInVisible);
        }
    }
}
