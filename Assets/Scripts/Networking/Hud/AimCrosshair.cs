using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    public sealed class AimCrosshair
    {
        private const int CircleTextureSize = 128;
        private static Sprite RingSprite;
        private static Sprite DiscSprite;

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

        internal static Sprite GetRingSprite(float Thickness, float Diameter)
        {
            if (RingSprite == null)
            {
                RingSprite = CreateRingSprite("AimRing", Thickness, Diameter);
            }

            return RingSprite;
        }

        internal static Sprite CreateRingSprite(string Name, float Thickness, float Diameter)
        {
            return CreateCircleSprite(Name, Mathf.Max(1.5f, CircleTextureSize * (Thickness / Mathf.Max(1f, Diameter))));
        }

        internal static Sprite GetDiscSprite()
        {
            if (DiscSprite == null)
            {
                DiscSprite = CreateCircleSprite("HudDisc", 0f);
            }

            return DiscSprite;
        }

        private static Sprite CreateCircleSprite(string Name, float RingWidth)
        {
            int Size = CircleTextureSize;
            float Radius = Size * 0.5f - 1f;
            Texture2D Texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = Name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color32[] Pixels = new Color32[Size * Size];
            Vector2 Middle = new Vector2((Size - 1) * 0.5f, (Size - 1) * 0.5f);
            for (int Y = 0; Y < Size; Y++)
            {
                for (int X = 0; X < Size; X++)
                {
                    float Distance = Vector2.Distance(new Vector2(X, Y), Middle);
                    float Outer = Mathf.Clamp01(Radius - Distance + 0.5f);
                    float Inner = RingWidth > 0f ? Mathf.Clamp01(Distance - (Radius - RingWidth) + 0.5f) : 1f;
                    byte Alpha = (byte)Mathf.RoundToInt(255f * Mathf.Min(Outer, Inner));
                    Pixels[Y * Size + X] = new Color32(255, 255, 255, Alpha);
                }
            }

            Texture.SetPixels32(Pixels);
            Texture.Apply(false, true);
            Sprite Result = Sprite.Create(Texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            Result.name = Name;
            return Result;
        }
    }
}
