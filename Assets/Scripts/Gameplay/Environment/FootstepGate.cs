using System.Collections.Generic;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-10 추가] 발소리 이벤트 거르기 (EditMode 테스트 대상).
    /// 블렌드 트리에서 이웃 클립의 착지 위상이 반 주기 어긋나면(한 클립은 왼발, 옆 클립은 오른발) 섞일 때 두 클립의 다른 발 이벤트가
    /// 거의 동시에 와서 한 걸음이 두 번 울린다. 그래서
    ///  1) 비중이 가장 큰(동률이면 목록에서 먼저 나온) 클립의 이벤트만 받고,
    ///  2) 발 상관없이 마지막 발소리로부터 최소 간격 안의 이벤트는 버린다 (주도 클립이 바뀌는 순간의 겹침).
    /// </summary>
    public sealed class FootstepGate
    {
        private float LastAcceptedTime = float.NegativeInfinity;

        /// <summary>발 상관없이 발소리 사이 최소 간격(초).</summary>
        public float MinInterval { get; set; }

        public FootstepGate(float MinIntervalSeconds)
        {
            MinInterval = MinIntervalSeconds;
        }

        /// <summary>주도 클립의 이벤트이고 간격이 충분하면 받아들이고 시각을 기록한다.</summary>
        public bool TryAccept(float Now, bool bIsDominantClip)
        {
            if (!bIsDominantClip || Now - LastAcceptedTime < MinInterval)
            {
                return false;
            }

            LastAcceptedTime = Now;
            return true;
        }

        public void Reset()
        {
            LastAcceptedTime = float.NegativeInfinity;
        }

        /// <summary>비중이 가장 큰 항목의 인덱스 (동률이면 앞쪽). 비어 있으면 -1.</summary>
        public static int IndexOfDominant(IReadOnlyList<float> Weights)
        {
            int Best = -1;
            float BestWeight = float.NegativeInfinity;
            for (int I = 0; Weights != null && I < Weights.Count; I++)
            {
                if (Weights[I] > BestWeight)
                {
                    BestWeight = Weights[I];
                    Best = I;
                }
            }

            return Best;
        }
    }
}
