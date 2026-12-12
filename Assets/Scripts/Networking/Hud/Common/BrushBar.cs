using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    public static class BrushBar
    {
        public static Image AddTrack(RectTransform Bar, Color Tint, FBrushBarStyle Brush)
        {
            if (!Brush.bEnabled) return HudWidgets.AddImage(Bar, Tint);
            RectTransform Rect = HudWidgets.CreateStretchRect(Bar, "Track");
            Rect.offsetMin = new Vector2(0f, -Brush.Overhang.y);
            Rect.offsetMax = Brush.Overhang;
            return AddSliced(Rect, Tint, Brush.FillSprite);
        }

        public static Image AddSliced(RectTransform Rect, Color Tint, Sprite Value)
        {
            Image Result = HudWidgets.AddImage(Rect, Tint);
            SetSliced(Result, Value);
            return Result;
        }

        public static void SetSliced(Image Target, Sprite Value)
        {
            if (Value == null) return;
            Target.sprite = Value;
            Target.type = Image.Type.Sliced;
        }

        // Every stroke starts at the left end, because a brush sprite cut in the middle shows a second blunt start.
        public static void SetEnd(RectTransform Rect, float Ratio, float BarWidth, FBrushBarStyle Brush)
        {
            Rect.anchorMin = Vector2.zero;
            Rect.anchorMax = new Vector2(Ratio, 1f);
            Rect.offsetMin = new Vector2(0f, -Brush.Overhang.y);
            Rect.offsetMax = new Vector2(Mathf.Min(Brush.Overhang.x, Ratio * BarWidth), Brush.Overhang.y);
        }
    }
}
