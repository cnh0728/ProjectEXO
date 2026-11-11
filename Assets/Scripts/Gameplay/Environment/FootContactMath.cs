using System.Collections.Generic;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-10 추가] 발 접촉 판정 순수 함수 (EditMode 테스트 대상).
    /// - 수면 진입: 발바닥이 위에서 아래로 수면을 지나는 프레임.
    /// - 착지 시각: 루프 클립의 발 높이 곡선에서 "들림 → 바닥" 전환 (발소리 이벤트 베이크용).
    /// </summary>
    public static class FootContactMath
    {
        /// <summary>이전 프레임에 수면 위, 이번 프레임에 수면 이하이고 충분히 빠르게 내려왔으면 true.</summary>
        public static bool IsSurfaceEntry(float PrevSoleY, float SoleY, float SurfaceY, float DeltaTime, float MinDownSpeed, out float DownSpeed)
        {
            DownSpeed = DeltaTime > 0f ? (PrevSoleY - SoleY) / DeltaTime : 0f;
            return PrevSoleY > SurfaceY && SoleY <= SurfaceY && DownSpeed >= MinDownSpeed;
        }

        /// <summary>
        /// [2026-11-10 추가] 잠긴 몸이 움직인 수평 거리를 누적해 Spacing마다 한 번 true (항적 물결 간격). 넘친 거리는 다음으로 넘긴다
        /// (순간이동처럼 크게 움직여도 한 번만).
        /// </summary>
        public static bool AccumulateWake(ref float Accumulated, float Moved, float Spacing)
        {
            Accumulated += Moved;
            if (Spacing <= 0f || Accumulated < Spacing)
            {
                return false;
            }

            Accumulated %= Spacing;
            return true;
        }

        /// <summary>
        /// 루프 클립의 발 높이 샘플(균등 간격)에서 착지 시각(0~1 정규화)을 찾는다.
        /// 바닥 = 최저 높이. 바닥 + PlantThreshold 아래로 들어오는 순간이 착지이며, 다시 바닥 + LiftThreshold 위로 들려야 다음 착지를 센다.
        /// 루프 경계에서 같은 착지를 두 번 세지 않도록 가장 높은 샘플에서 한 바퀴 돈다.
        /// </summary>
        public static void FindContactTimes(IReadOnlyList<float> Heights, float PlantThreshold, float LiftThreshold, List<float> OutNormalizedTimes)
        {
            OutNormalizedTimes.Clear();
            int Count = Heights != null ? Heights.Count : 0;
            if (Count < 3)
            {
                return;
            }

            float Min = float.PositiveInfinity, Max = float.NegativeInfinity;
            int MaxIndex = 0;
            for (int I = 0; I < Count; I++)
            {
                if (Heights[I] < Min) Min = Heights[I];
                if (Heights[I] > Max) { Max = Heights[I]; MaxIndex = I; }
            }

            if (Max - Min < LiftThreshold)
            {
                return; // 발이 거의 안 들림 (Idle 등)
            }

            bool bLifted = true; // 최고점에서 시작하므로 들린 상태
            for (int Step = 1; Step <= Count; Step++)
            {
                int I = (MaxIndex + Step) % Count;
                float H = Heights[I] - Min;
                if (bLifted && H <= PlantThreshold)
                {
                    OutNormalizedTimes.Add((float)I / Count);
                    bLifted = false;
                }
                else if (!bLifted && H >= LiftThreshold)
                {
                    bLifted = true;
                }
            }

            OutNormalizedTimes.Sort();
        }
    }
}
