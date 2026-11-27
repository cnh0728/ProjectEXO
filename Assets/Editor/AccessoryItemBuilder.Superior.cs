using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Networking.Flow;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static partial class AccessoryItemBuilder
    {
        public const int SuperiorIdOffset = 200;
        public const float SuperiorQiValue = 1.5f;
        private const string SuperiorIdentSuffix = "_Superior";
        private const string SuperiorNamePrefix = "상급 ";
        private const string CostMarker = "\n대가:";
        private const float OuterBorderInset = 0.075f;
        private const float InnerBorderInset = 0.125f;
        private const float BorderThickness = 0.014f;
        private const float KnotRadius = 0.075f;
        private const float KnotHoleRadius = 0.03f;

        private static readonly Vector2[] KnotCenters =
        {
            new Vector2(-0.43f, 0.57f), new Vector2(0.43f, 0.57f), new Vector2(-0.43f, -0.73f), new Vector2(0.43f, -0.73f)
        };

        private static void AddSuperiorRows(List<FRow> Rows)
        {
            int NormalCount = Rows.Count;
            for (int I = 0; I < NormalCount; I++)
            {
                FRow Normal = Rows[I];
                if (Normal.Type == EItemType.Vital)
                {
                    continue;
                }

                FRow Row = Normal;
                Row.Id = Normal.Id + SuperiorIdOffset;
                Row.Ident = Normal.Ident + SuperiorIdentSuffix;
                Row.Name = SuperiorNamePrefix + Normal.Name;
                Row.Tier = EItemTier.Superior;
                Row.bHasCost = false;
                Row.Cost = default;
                if (Normal.Effect.Field == EItemStatField.SajuQi)
                {
                    Row.Effect.Value = SuperiorQiValue;
                    Row.Short = Normal.Short.Replace("+1.0", "+" + SuperiorQiValue.ToString("0.0"));
                    Row.Detail = Normal.Detail.Replace("글자 하나를", $"글자 {SuperiorQiValue:0.0}개 분량을");
                }
                else
                {
                    int CostAt = Normal.Detail.IndexOf(CostMarker, System.StringComparison.Ordinal);
                    Row.Detail = CostAt >= 0 ? Normal.Detail.Substring(0, CostAt) : Normal.Detail;
                }

                Rows.Add(Row);
            }
        }

        private static Color DrawSuperiorBorder(Color C, Vector2 P, float Body, float Inside, SajuUiData SajuUi, Color Halo)
        {
            Color Seal = SajuUi != null ? SajuUi.SealRed : Color.red;
            float Outer = Mathf.Abs(Body + OuterBorderInset) - BorderThickness;
            float Inner = Mathf.Abs(Body + InnerBorderInset) - BorderThickness * 0.6f;
            float Knot = 10f;
            for (int I = 0; I < KnotCenters.Length; I++)
            {
                Vector2 D = P - KnotCenters[I];
                float Diamond = Mathf.Abs(D.x) + Mathf.Abs(D.y) - KnotRadius;
                Knot = Mathf.Min(Knot, Mathf.Max(Diamond, -(D.magnitude - KnotHoleRadius)));
            }

            float Lines = Mathf.Min(Mathf.Min(Outer, Inner), Knot);
            C = Over(C, Halo, Fill(Lines - 0.012f, 0.012f) * Inside);
            return Over(C, Seal, Fill(Lines, 0.012f) * Inside);
        }
    }
}
