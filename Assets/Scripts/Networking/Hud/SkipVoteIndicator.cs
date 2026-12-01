using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // 컷씬 건너뛰기에 동의한 사람 수를 화면 오른쪽 아래 체크 칸으로 보인다. 아무도 누르지 않았으면 Canvas를 꺼 둔다
    public sealed class SkipVoteIndicator
    {
        private const int MaxSlots = 4;
        private const int SpriteSize = 64;

        private static Sprite BoxSprite;
        private static Sprite CheckSprite;

        private readonly Canvas LayerCanvas;
        private readonly RectTransform Label;
        private readonly Image[] Boxes = new Image[MaxSlots];
        private readonly Image[] Checks = new Image[MaxSlots];
        private readonly float Step;
        private readonly float RightMargin;
        private int AppliedVotes = -1;
        private int AppliedSlots = -1;

        public bool bIsValid => LayerCanvas != null;

        public SkipVoteIndicator(Transform Parent, Vector2 ReferenceResolution, int SortingOrder, TMP_FontAsset Font, string LabelText,
            float FontSize, float SlotSize, float SlotGap, Vector2 Margin, Color BoxColor, Color CheckColor, Color TextColor)
        {
            EnsureSprites();
            LayerCanvas = HudWidgets.CreateOverlayCanvas(Parent, "SkipVoteCanvas", ReferenceResolution, SortingOrder);
            LayerCanvas.enabled = false;
            Transform Root = LayerCanvas.transform;
            Step = SlotSize + SlotGap;
            RightMargin = Margin.x;

            Vector2 BottomRight = new Vector2(1f, 0f);
            for (int I = 0; I < MaxSlots; I++)
            {
                RectTransform Slot = HudWidgets.CreateRect(Root, $"Slot{I}", BottomRight, BottomRight, BottomRight,
                    new Vector2(-Margin.x - I * Step, Margin.y), new Vector2(SlotSize, SlotSize));
                Boxes[I] = HudWidgets.AddImage(Slot, BoxColor);
                Boxes[I].sprite = BoxSprite;
                RectTransform CheckRect = HudWidgets.CreateStretchRect(Slot, "Check");
                Checks[I] = HudWidgets.AddImage(CheckRect, CheckColor);
                Checks[I].sprite = CheckSprite;
            }

            Label = HudWidgets.CreateRect(Root, "Label", BottomRight, BottomRight, new Vector2(1f, 0f),
                new Vector2(-Margin.x - Step, Margin.y), new Vector2(240f, SlotSize));
            TextMeshProUGUI Text = HudWidgets.AddText(Label, FontSize, TextColor, TextAlignmentOptions.MidlineRight, 0f);
            if (Text != null)
            {
                if (Font != null) Text.font = Font;
                Text.text = LabelText;
            }
        }

        public void Tick()
        {
            int Votes = CinematicScreen.bActive ? CinematicScreen.SkipVotes : 0;
            bool bVisible = Votes > 0;
            if (LayerCanvas.enabled != bVisible) LayerCanvas.enabled = bVisible;
            if (!bVisible)
            {
                return;
            }

            int Slots = Mathf.Clamp(Mathf.Max(CinematicScreen.SkipNeeded, Votes), 1, MaxSlots);
            if (Votes == AppliedVotes && Slots == AppliedSlots)
            {
                return;
            }

            AppliedVotes = Votes;
            AppliedSlots = Slots;
            // 칸 0이 맨 오른쪽이고, 체크는 읽는 순서대로 왼쪽 칸부터 채운다
            for (int I = 0; I < MaxSlots; I++)
            {
                Boxes[I].enabled = I < Slots;
                Checks[I].enabled = I < Slots && Slots - 1 - I < Votes;
            }

            Label.anchoredPosition = new Vector2(-RightMargin - Slots * Step, Label.anchoredPosition.y);
        }

        private static void EnsureSprites()
        {
            if (BoxSprite != null && CheckSprite != null)
            {
                return;
            }

            BoxSprite = DrawSprite("SkipVoteBox", (X, Y) => X < 5 || Y < 5 || X >= SpriteSize - 5 || Y >= SpriteSize - 5);
            CheckSprite = DrawSprite("SkipVoteCheck", (X, Y) =>
                DistanceToSegment(X, Y, 14f, 34f, 27f, 20f) < 4.5f || DistanceToSegment(X, Y, 27f, 20f, 50f, 46f) < 4.5f);
        }

        private static Sprite DrawSprite(string Name, System.Func<int, int, bool> bFilled)
        {
            Texture2D Texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false) { name = Name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color32[] Pixels = new Color32[SpriteSize * SpriteSize];
            for (int Y = 0; Y < SpriteSize; Y++)
            {
                for (int X = 0; X < SpriteSize; X++)
                {
                    Pixels[Y * SpriteSize + X] = bFilled(X, Y) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }

            Texture.SetPixels32(Pixels);
            Texture.Apply(false, true);
            return Sprite.Create(Texture, new Rect(0f, 0f, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistanceToSegment(float X, float Y, float Ax, float Ay, float Bx, float By)
        {
            Vector2 P = new Vector2(X + 0.5f, Y + 0.5f);
            Vector2 A = new Vector2(Ax, Ay);
            Vector2 Ab = new Vector2(Bx, By) - A;
            float T = Mathf.Clamp01(Vector2.Dot(P - A, Ab) / Ab.sqrMagnitude);
            return Vector2.Distance(P, A + Ab * T);
        }
    }
}
