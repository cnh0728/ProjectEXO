using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RadarChartGraphic : MaskableGraphic
    {
        public const int AxisCount = 5;

        [Tooltip("이 스프라이트가 들어 있는 아틀라스 텍스처의 가운데 한 점을 단색 텍스처로 쓴다. 비우면 기본 흰 텍스처 (배치가 하나 늘어난다).")]
        [SerializeField] private Sprite AtlasSprite;
        [Tooltip("동심 오각형 단 수.")]
        [SerializeField, Min(1)] private int RingCount = 4;
        [SerializeField, Min(0f)] private float GridThickness = 1f;
        [SerializeField, Min(0f)] private float OutlineThickness = 1.5f;
        [SerializeField, Min(0f)] private float DotRadius = 6f;
        [Tooltip("격자·축선 색 (낮은 대비).")]
        [SerializeField] private Color GridColor = new Color(1f, 1f, 1f, 0.12f);

        private readonly float[] Values = new float[AxisCount];
        private readonly Color[] DotColors = new Color[AxisCount];
        private Color FillColor = new Color(1f, 1f, 1f, 0.2f);
        private Color OutlineColor = Color.white;
        private float ProgressValue = 1f;

        public Color Grid
        {
            get => GridColor;
            set
            {
                GridColor = value;
                SetVerticesDirty();
            }
        }

        public override Texture mainTexture => AtlasSprite != null ? AtlasSprite.texture : s_WhiteTexture;

        public float Progress
        {
            get => ProgressValue;
            set
            {
                float Clamped = Mathf.Clamp01(value);
                if (!Mathf.Approximately(Clamped, ProgressValue))
                {
                    ProgressValue = Clamped;
                    SetVerticesDirty();
                }
            }
        }

        public static Vector2 AxisDirection(int Axis)
        {
            float Radians = (90f - Axis * (360f / AxisCount)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(Radians), Mathf.Sin(Radians));
        }

        public void SetData(float[] NormalizedValues, Color[] InDotColors, Color InFillColor, Color InOutlineColor)
        {
            for (int I = 0; I < AxisCount; I++)
            {
                Values[I] = NormalizedValues != null && I < NormalizedValues.Length ? Mathf.Clamp01(NormalizedValues[I]) : 0f;
                DotColors[I] = InDotColors != null && I < InDotColors.Length ? InDotColors[I] : Color.white;
            }

            FillColor = InFillColor;
            OutlineColor = InOutlineColor;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper Vh)
        {
            Vh.Clear();
            Rect Area = GetPixelAdjustedRect();
            Vector2 Center = Area.center;
            float Radius = Mathf.Min(Area.width, Area.height) * 0.5f;
            if (Radius <= 0f)
            {
                return;
            }

            Vector2 Uv = new Vector2(0.5f, 0.5f);
            if (AtlasSprite != null)
            {
                Vector4 Outer = UnityEngine.Sprites.DataUtility.GetOuterUV(AtlasSprite);
                Uv = new Vector2((Outer.x + Outer.z) * 0.5f, (Outer.y + Outer.w) * 0.5f);
            }

            Color Tint = color;


            for (int Ring = 1; Ring <= RingCount; Ring++)
            {
                float RingRadius = Radius * Ring / RingCount;
                for (int Axis = 0; Axis < AxisCount; Axis++)
                {
                    AddLine(Vh, Center + AxisDirection(Axis) * RingRadius, Center + AxisDirection((Axis + 1) % AxisCount) * RingRadius, GridThickness, GridColor * Tint, Uv);
                }
            }

            for (int Axis = 0; Axis < AxisCount; Axis++)
            {
                AddLine(Vh, Center, Center + AxisDirection(Axis) * Radius, GridThickness, GridColor * Tint, Uv);
            }

            if (ProgressValue <= 0f)
            {
                return;
            }


            int FanStart = Vh.currentVertCount;
            Vh.AddVert(Center, FillColor * Tint, Uv);
            for (int Axis = 0; Axis < AxisCount; Axis++)
            {
                Vh.AddVert(ValuePoint(Center, Radius, Axis), FillColor * Tint, Uv);
            }

            for (int Axis = 0; Axis < AxisCount; Axis++)
            {
                Vh.AddTriangle(FanStart, FanStart + 1 + Axis, FanStart + 1 + (Axis + 1) % AxisCount);
            }

            for (int Axis = 0; Axis < AxisCount; Axis++)
            {
                AddLine(Vh, ValuePoint(Center, Radius, Axis), ValuePoint(Center, Radius, (Axis + 1) % AxisCount), OutlineThickness, OutlineColor * Tint, Uv);
            }

            for (int Axis = 0; Axis < AxisCount; Axis++)
            {
                if (Values[Axis] > 0f)
                {
                    AddDot(Vh, ValuePoint(Center, Radius, Axis), DotRadius * ProgressValue, DotColors[Axis] * Tint, Uv);
                }
            }
        }

        private Vector2 ValuePoint(Vector2 Center, float Radius, int Axis)
        {
            return Center + AxisDirection(Axis) * (Radius * Values[Axis] * ProgressValue);
        }

        private static void AddLine(VertexHelper Vh, Vector2 From, Vector2 To, float Thickness, Color32 LineColor, Vector2 Uv)
        {
            Vector2 Delta = To - From;
            if (Thickness <= 0f || Delta.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector2 Normal = new Vector2(-Delta.y, Delta.x).normalized * (Thickness * 0.5f);
            int Start = Vh.currentVertCount;
            Vh.AddVert(From - Normal, LineColor, Uv);
            Vh.AddVert(From + Normal, LineColor, Uv);
            Vh.AddVert(To + Normal, LineColor, Uv);
            Vh.AddVert(To - Normal, LineColor, Uv);
            Vh.AddTriangle(Start, Start + 1, Start + 2);
            Vh.AddTriangle(Start, Start + 2, Start + 3);
        }

        private static void AddDot(VertexHelper Vh, Vector2 Position, float Radius, Color32 DotColor, Vector2 Uv)
        {
            const int Segments = 8;
            if (Radius <= 0f)
            {
                return;
            }

            int Start = Vh.currentVertCount;
            Vh.AddVert(Position, DotColor, Uv);
            for (int I = 0; I < Segments; I++)
            {
                float Radians = I * (Mathf.PI * 2f / Segments);
                Vh.AddVert(Position + new Vector2(Mathf.Cos(Radians), Mathf.Sin(Radians)) * Radius, DotColor, Uv);
            }

            for (int I = 0; I < Segments; I++)
            {
                Vh.AddTriangle(Start, Start + 1 + I, Start + 1 + (I + 1) % Segments);
            }
        }
    }
}
