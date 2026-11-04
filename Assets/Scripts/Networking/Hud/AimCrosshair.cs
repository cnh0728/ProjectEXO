using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-04 추가] 활 조준점 (DEC-032). 로컬 플레이어가 조준 중일 때만(<see cref="ProjectEXO.Gameplay.PlayerCombatController.bIsAiming"/>) 화면 중앙에 표시.
    /// [2026-11-04 변경] DEC-035: 네 줄·당김 막대·착탄 예측 마커·낙차선을 걷어 내고 조준점만 남겼다.
    /// [2026-11-04 변경] DEC-037 (개발자 지시): 차징 게이지 — 가운데 점 + 고정 바깥 원 + 그 사이 반투명 연한 원.
    /// 연한 원은 차징 0에서 바깥 원 크기, 차징이 오를수록 점 크기 쪽으로 줄어들고, 완충(1)이면 사라진다.
    /// 원 모양은 코드로 만든 텍스처(테두리 원)를 쓴다. 표시 전용, 게임 로직 없음.
    /// </summary>
    public sealed class AimCrosshair
    {
        private const int CircleTextureSize = 128;
        private static Sprite RingSprite;

        private readonly RectTransform Root;
        private readonly RectTransform ChargeCircle;
        private readonly float DotSize;
        private readonly float RingDiameter;
        private bool bVisible = true;

        public AimCrosshair(RectTransform Canvas, float InDotSize, Color DotColor, float InRingDiameter, float RingThickness, Color RingColor, Color ChargeColor)
        {
            DotSize = InDotSize;
            RingDiameter = InRingDiameter;
            Vector2 Center = new Vector2(0.5f, 0.5f);

            Root = HudWidgets.CreateRect(Canvas, "AimReticle", Center, Center, Center, Vector2.zero, Vector2.zero);
            Sprite Ring = GetRingSprite(Mathf.Max(1f, RingThickness), InRingDiameter);

            RectTransform Outer = HudWidgets.CreateRect(Root, "Ring", Center, Center, Center, Vector2.zero, new Vector2(InRingDiameter, InRingDiameter));
            AddSpriteImage(Outer, Ring, RingColor);

            ChargeCircle = HudWidgets.CreateRect(Root, "ChargeCircle", Center, Center, Center, Vector2.zero, new Vector2(InRingDiameter, InRingDiameter));
            AddSpriteImage(ChargeCircle, Ring, ChargeColor);

            RectTransform Dot = HudWidgets.CreateRect(Root, "Dot", Center, Center, Center, Vector2.zero, new Vector2(InDotSize, InDotSize));
            HudWidgets.AddImage(Dot, DotColor);
            SetVisible(false);
        }

        /// <param name="bShow">로컬 플레이어가 조준 중인가.</param>
        /// <param name="ChargeRatio">차징 0~1.</param>
        public void Tick(bool bShow, float ChargeRatio)
        {
            SetVisible(bShow);
            if (!bShow)
            {
                return;
            }

            float Ratio = Mathf.Clamp01(ChargeRatio);
            bool bShowCharge = Ratio < 0.999f;
            if (ChargeCircle.gameObject.activeSelf != bShowCharge) ChargeCircle.gameObject.SetActive(bShowCharge);
            if (bShowCharge)
            {
                float Diameter = Mathf.Lerp(RingDiameter, DotSize, Ratio);
                ChargeCircle.sizeDelta = new Vector2(Diameter, Diameter);
            }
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

        private static void AddSpriteImage(RectTransform Rect, Sprite Sprite, Color Color)
        {
            Image Result = HudWidgets.AddImage(Rect, Color);
            Result.sprite = Sprite;
            Result.type = Image.Type.Simple;
            Result.preserveAspect = true;
        }

        /// <summary>테두리 원 텍스처를 한 번 만들어 둔다. 두께는 화면 지름 대비 비율로 맞춘다(작게 줄어든 원도 같은 비율의 선).</summary>
        private static Sprite GetRingSprite(float Thickness, float Diameter)
        {
            if (RingSprite != null)
            {
                return RingSprite;
            }

            int Size = CircleTextureSize;
            float Radius = Size * 0.5f - 1f;
            float Width = Mathf.Max(1.5f, Size * (Thickness / Mathf.Max(1f, Diameter)));
            Texture2D Texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "AimRing", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color32[] Pixels = new Color32[Size * Size];
            Vector2 Middle = new Vector2((Size - 1) * 0.5f, (Size - 1) * 0.5f);
            for (int Y = 0; Y < Size; Y++)
            {
                for (int X = 0; X < Size; X++)
                {
                    float Distance = Vector2.Distance(new Vector2(X, Y), Middle);
                    // 테두리 안쪽·바깥쪽 1px 부드럽게
                    float Outer = Mathf.Clamp01(Radius - Distance + 0.5f);
                    float Inner = Mathf.Clamp01(Distance - (Radius - Width) + 0.5f);
                    byte Alpha = (byte)Mathf.RoundToInt(255f * Mathf.Min(Outer, Inner));
                    Pixels[Y * Size + X] = new Color32(255, 255, 255, Alpha);
                }
            }

            Texture.SetPixels32(Pixels);
            Texture.Apply(false, true);
            RingSprite = Sprite.Create(Texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            RingSprite.name = "AimRing";
            return RingSprite;
        }
    }
}
