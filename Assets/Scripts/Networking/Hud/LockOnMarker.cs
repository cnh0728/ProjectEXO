using ProjectEXO.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    internal sealed class LockOnMarker
    {
        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly float PopScale;
        private readonly float PopSeconds;
        private LockOnTarget LastTarget;
        private float PopElapsed;
        private bool bVisible = true;

        public LockOnMarker(RectTransform InCanvasRect, Sprite RingSprite, float DotSize, Color DotColor, float RingDiameter, Color RingColor, float InPopScale, float InPopSeconds)
        {
            CanvasRect = InCanvasRect;
            PopScale = Mathf.Max(1f, InPopScale);
            PopSeconds = Mathf.Max(0f, InPopSeconds);
            Vector2 Center = new Vector2(0.5f, 0.5f);

            Root = HudWidgets.CreateRect(InCanvasRect, "LockOnMarker", Center, Center, Center, Vector2.zero, Vector2.zero);
            RectTransform Ring = HudWidgets.CreateRect(Root, "Ring", Center, Center, Center, Vector2.zero, new Vector2(RingDiameter, RingDiameter));
            Image RingImage = HudWidgets.AddImage(Ring, RingColor);
            RingImage.sprite = RingSprite;
            RingImage.preserveAspect = true;

            RectTransform Dot = HudWidgets.CreateRect(Root, "Dot", Center, Center, Center, Vector2.zero, new Vector2(DotSize, DotSize));
            Image DotImage = HudWidgets.AddImage(Dot, DotColor);
            DotImage.sprite = AimCrosshair.GetDiscSprite();
            DotImage.preserveAspect = true;
            SetVisible(false);
        }

        public void Tick(Camera ViewCamera, LockOnTarget Target, float DeltaTime)
        {
            if (Target != LastTarget)
            {
                LastTarget = Target;
                PopElapsed = 0f;
            }

            if (ViewCamera == null || Target == null || !Target.isActiveAndEnabled)
            {
                SetVisible(false);
                return;
            }

            Vector3 ScreenPoint = ViewCamera.WorldToScreenPoint(Target.AimPosition);
            if (ScreenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            Root.anchoredPosition = LocalPoint;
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
