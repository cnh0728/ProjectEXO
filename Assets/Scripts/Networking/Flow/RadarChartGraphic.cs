using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-11 추가] 축 5개짜리 레이더 차트 (사주 화면의 오행 분포, 개발자 지시). 격자(동심 오각형)·축선·값 다각형(면 + 테두리)·꼭짓점 점을
    /// 메시 하나로 그린다. 축 0이 위쪽이고 시계 방향으로 돈다.
    /// 배칭(DEC-058): 색은 전부 정점 색으로 넣고, 텍스처는 <see cref="AtlasSprite"/>가 들어 있는 아틀라스의 한 점만 쓴다 —
    /// 기본 흰 텍스처를 쓰면 주변 이미지(아틀라스)와 텍스처가 달라 배치가 끊긴다. 그 점의 색은 불투명한 밝은 색이어야 한다.
    /// 값·색은 <see cref="SetData"/>로, 펼쳐지는 연출은 <see cref="Progress"/>(0 = 중심에 모임, 1 = 다 펼침)로 넣는다. 로직은 없다.
    /// </summary>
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

        public override Texture mainTexture => AtlasSprite != null ? AtlasSprite.texture : s_WhiteTexture;

        /// <summary>0 = 값 다각형이 중심에 모여 있음, 1 = 다 펼쳐짐. 격자는 항상 그린다.</summary>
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

        /// <summary>축 꼭짓점 방향 (단위 벡터). 축 0이 위, 시계 방향. 라벨 배치도 같은 식을 쓴다.</summary>
        public static Vector2 AxisDirection(int Axis)
        {
            float Radians = (90f - Axis * (360f / AxisCount)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(Radians), Mathf.Sin(Radians));
        }

        /// <summary>
        /// 값(0~1로 이미 맞춘 것, 길이 5)과 색을 넣는다. <paramref name="InDotColors"/>는 꼭짓점 점의 색, 면·테두리는 한 가지 색.
        /// 값이 0인 축은 점을 그리지 않는다.
        /// </summary>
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

            // 아틀라스 안의 한 점. 모든 정점이 같은 UV를 쓰므로 그 점의 색이 곧 "흰 텍스처" 구실을 한다.
            Vector2 Uv = new Vector2(0.5f, 0.5f);
            if (AtlasSprite != null)
            {
                Vector4 Outer = UnityEngine.Sprites.DataUtility.GetOuterUV(AtlasSprite);
                Uv = new Vector2((Outer.x + Outer.z) * 0.5f, (Outer.y + Outer.w) * 0.5f);
            }

            Color Tint = color; // Graphic.color (CanvasGroup 페이드와는 별개의 기본 색)

            // 격자: 동심 오각형 + 축선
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

            // 값 다각형: 면(중심에서 부채꼴) → 테두리 → 점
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

        /// <summary>팔각형 점 (원에 가깝게 보이는 최소한의 정점).</summary>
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
