using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 연계 표시 [HUD_E07]: 보스 가슴(락온 지점)에 붙는 88×88 원. 테두리가 남은 시간만큼 시계 방향으로 줄어든다.
    internal sealed class CoopMarkIndicator
    {
        private enum EPhase { Hidden, Holding, Burst, Fading }

        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly CanvasGroup Group;
        private readonly Image Ring;
        private readonly Image Highlight;
        private readonly HudData Data;

        private EPhase Phase = EPhase.Hidden;
        private NetworkEnemy Enemy;
        private LockOnTarget Anchor;
        private long Owner = NetworkEnemy.NoMarkOwner;
        private float Total;
        private float LastRemaining;
        private float PhaseStart;
        private bool bVisible = true;

        public bool bIsShowing => Phase != EPhase.Hidden;
        public bool bIsHighlighted => Highlight.enabled;
        public float RingFill => Ring.fillAmount;

        public CoopMarkIndicator(RectTransform InCanvasRect, HudData InData)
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
            Highlight.sprite = Data.LinkRingSprite;
            Highlight.preserveAspect = true;

            RectTransform RingRect = HudWidgets.CreateRect(Root, "Ring", Center, Center, Center, Vector2.zero, Size);
            Ring = HudWidgets.AddImage(RingRect, Data.LinkColor);
            Ring.sprite = Data.LinkRingSprite;
            Ring.preserveAspect = true;
            Ring.type = Image.Type.Filled;
            Ring.fillMethod = Image.FillMethod.Radial360;
            Ring.fillOrigin = (int)Image.Origin360.Top;
            // Counter-clockwise fill from the top: the emptied part sweeps clockwise as time runs out.
            Ring.fillClockwise = false;

            RectTransform DotRect = HudWidgets.CreateRect(Root, "Dot", Center, Center, Center, Vector2.zero, new Vector2(Data.LinkDotSize, Data.LinkDotSize));
            Image Dot = HudWidgets.AddImage(DotRect, Data.LinkColor);
            Dot.sprite = Data.LinkDotSprite;
            Dot.preserveAspect = true;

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
                    Ring.fillAmount = Total > 0f ? Mathf.Clamp01(LastRemaining / Total) : 0f;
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
            Highlight.enabled = Owner != (long)LocalClientId;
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
