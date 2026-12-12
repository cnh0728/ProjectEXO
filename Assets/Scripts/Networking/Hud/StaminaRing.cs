using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // 캐릭터 왼쪽 위(오행주머니 위)를 따라다니는 기력 원. 쓰는 동안만 보이고 다 차면 사라진다. 지형·캐릭터에 가려지지 않게 화면 위에 그린다.
    internal sealed class StaminaRing
    {
        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly CanvasGroup Group;
        private readonly Image Fill;
        private readonly HudData Data;
        private float LastUseTime = float.NegativeInfinity;
        private float FlashStart = float.NegativeInfinity;

        public StaminaRing(RectTransform InCanvasRect, HudData InData)
        {
            CanvasRect = InCanvasRect;
            Data = InData;
            Vector2 Center = new Vector2(0.5f, 0.5f);
            Vector2 Size = Vector2.one * Data.StaminaRingSize;
            Root = HudWidgets.CreateRect(InCanvasRect, "StaminaRing", Center, Center, Center, Vector2.zero, Size);
            Group = Root.gameObject.AddComponent<CanvasGroup>();

            // 바탕이 채움보다 살짝 두꺼워 밝은 배경에서도 테두리가 보인다
            float Back = Data.StaminaRingThickness + Data.StaminaRingBorder * 2f;
            AddRing("Back", Size, Back, Data.EmptyColor);
            Fill = AddRing("Fill", Size - Vector2.one * (Data.StaminaRingBorder * 2f), Data.StaminaRingThickness, Data.StaminaColor);
            Fill.type = Image.Type.Filled;
            Fill.fillMethod = Image.FillMethod.Radial360;
            Fill.fillOrigin = (int)Image.Origin360.Top;
            Hide();
        }

        public void Flash(float Now)
        {
            FlashStart = Now;
            LastUseTime = Now;
        }

        public void Hide()
        {
            LastUseTime = float.NegativeInfinity;
            SetAlpha(0f);
        }

        public void Tick(Camera ViewCamera, Transform Owner, float Ratio, float Now, float DeltaTime)
        {
            if (Owner == null || ViewCamera == null)
            {
                Hide();
                return;
            }

            if (Ratio < 0.999f) LastUseTime = Now;
            float Target = Now - LastUseTime < Data.StaminaRingHideDelay ? 1f : 0f;
            SetAlpha(Mathf.MoveTowards(Group.alpha, Target, DeltaTime / Mathf.Max(0.01f, Data.StaminaRingFadeSeconds)));
            if (Group.alpha <= 0f)
            {
                return;
            }

            Vector3 World = Owner.position + Vector3.up * Data.StaminaRingOffset.y + ViewCamera.transform.right * Data.StaminaRingOffset.x;
            Vector3 ScreenPoint = ViewCamera.WorldToScreenPoint(World);
            if (ScreenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
            {
                SetAlpha(0f);
                return;
            }

            Root.anchoredPosition = LocalPoint;
            Fill.fillAmount = Ratio;
            float Elapsed = Now - FlashStart;
            float Wave = Elapsed < Data.ShortBlinkSeconds ? Mathf.Abs(Mathf.Sin(Elapsed / Data.ShortBlinkSeconds * Data.ShortBlinkCount * Mathf.PI)) : 0f;
            Fill.color = Color.Lerp(Data.StaminaColor, Data.ShortBlinkColor, Wave);
        }

        private void SetAlpha(float Alpha)
        {
            Group.alpha = Alpha;
            bool bShow = Alpha > 0f;
            if (Root.gameObject.activeSelf != bShow) Root.gameObject.SetActive(bShow);
        }

        private Image AddRing(string Name, Vector2 Size, float Thickness, Color Tint)
        {
            Vector2 Center = new Vector2(0.5f, 0.5f);
            Image Ring = HudWidgets.AddImage(HudWidgets.CreateRect(Root, Name, Center, Center, Center, Vector2.zero, Size), Tint);
            Ring.sprite = AimCrosshair.CreateRingSprite("StaminaRing" + Name, Thickness, Size.x);
            return Ring;
        }
    }
}
