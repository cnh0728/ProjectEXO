using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-18 추가] DEC-073: 컷씬 레터박스 — 화면 위아래의 검은 띠 2장. 전투 HUD와 다른 전용 Canvas라서 HUD를 숨겨도 남고,
    /// 띠가 움직여도 HUD가 다시 배칭되지 않는다. 평소에는 Canvas를 꺼 둔다(그리기 0).
    /// 켜고 끄는 신호와 수치는 <see cref="CinematicScreen"/>에서 읽는다 — 띠 높이는 화면비로 계산한다 (<see cref="BossIntroShotRules.GetLetterboxBarRatio"/>).
    /// </summary>
    public sealed class LetterboxLayer
    {
        private readonly Canvas LayerCanvas;
        private readonly RectTransform TopBar;
        private readonly RectTransform BottomBar;
        private float Amount;
        private float AppliedRatio = -1f;

        /// <summary>띠가 들어온 정도 0(없음)~1(다 들어옴).</summary>
        public float CurrentAmount => Amount;
        public bool bIsValid => LayerCanvas != null;

        public LetterboxLayer(Transform Parent, int SortingOrder)
        {
            GameObject Go = new GameObject("LetterboxCanvas", typeof(RectTransform), typeof(Canvas));
            Go.transform.SetParent(Parent, false);
            LayerCanvas = Go.GetComponent<Canvas>();
            LayerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            LayerCanvas.sortingOrder = SortingOrder;
            LayerCanvas.enabled = false;

            TopBar = CreateBar(Go.transform, "Top");
            BottomBar = CreateBar(Go.transform, "Bottom");
        }

        private static RectTransform CreateBar(Transform Parent, string Name)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Image));
            Go.transform.SetParent(Parent, false);
            Image Bar = Go.GetComponent<Image>();
            Bar.color = Color.black;
            Bar.raycastTarget = false;
            RectTransform Rect = (RectTransform)Go.transform;
            Rect.offsetMin = Vector2.zero;
            Rect.offsetMax = Vector2.zero;
            return Rect;
        }

        /// <summary>매 프레임. 컷씬 화면이면 띠를 밀어 넣고 아니면 뺀다. 다 빠지면 Canvas를 끈다.</summary>
        public void Tick(float DeltaTime, float ScreenAspect)
        {
            bool bWanted = CinematicScreen.bActive;
            if (!bWanted && Amount <= 0f)
            {
                if (LayerCanvas.enabled) LayerCanvas.enabled = false;
                return;
            }

            FCinematicScreenConfig Cfg = CinematicScreen.Config;
            float Seconds = bWanted ? Cfg.LetterboxInSeconds : Cfg.LetterboxOutSeconds;
            Amount = Seconds > 0f ? Mathf.MoveTowards(Amount, bWanted ? 1f : 0f, DeltaTime / Seconds) : (bWanted ? 1f : 0f);

            float Ratio = BossIntroShotRules.GetLetterboxBarRatio(ScreenAspect, Cfg.LetterboxAspect) * Mathf.SmoothStep(0f, 1f, Amount);
            bool bVisible = Ratio > 0f;
            if (LayerCanvas.enabled != bVisible) LayerCanvas.enabled = bVisible;
            if (!bVisible || Mathf.Approximately(Ratio, AppliedRatio))
            {
                return;
            }

            // 위 띠는 화면 위 가장자리에서 아래로, 아래 띠는 아래 가장자리에서 위로 자란다 (화면 밖에서 밀려 들어오는 모습)
            AppliedRatio = Ratio;
            TopBar.anchorMin = new Vector2(0f, 1f - Ratio);
            TopBar.anchorMax = new Vector2(1f, 1f);
            BottomBar.anchorMin = new Vector2(0f, 0f);
            BottomBar.anchorMax = new Vector2(1f, Ratio);
        }
    }
}
