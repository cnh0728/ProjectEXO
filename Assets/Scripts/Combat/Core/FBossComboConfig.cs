using System;

namespace ProjectEXO.Combat.Core
{
    // 근접에서 행동을 간격 없이 이어 쓰는 연속 행동과, 근접 바로 밖 구간의 세 갈래 선택(돌진·계속 접근·도약). 끄면 공통 규칙만 쓴다.
    [Serializable]
    public sealed class FBossComboConfig
    {
        public bool bEnabled = false;

        // 이 거리 안 = 근접 구간. 행동이 끝날 때 타겟이 이 거리 밖이면 연속을 끊는다.
        public float ComboRange = 1.5f;
        // ComboRange 초과 ~ 이 거리 = 세 갈래 구간.
        public float MidRangeMax = 3f;

        // 페이즈 번호(0 = 첫 페이즈)로 읽는다. 배열보다 페이즈가 많으면 마지막 값을 쓴다.
        public int[] MinCountByPhase = { 1, 2 };
        public int[] MaxCountByPhase = { 2, 3 };

        // 2개 이상 연속을 다 채운 뒤에만 쉰다. 1개짜리는 공격 사이 간격만.
        public float RestMin = 1f;
        public float RestMax = 1.5f;

        // 이 단계 행동(돌진)은 연속의 마지막 자리에만, FinisherMinPhase부터 FinisherChance 확률로 들어간다.
        public int FinisherStage = 2;
        public int FinisherMinPhase = 1;
        public float FinisherChance = 0.4f;
        // 이 단계 행동(연격)은 한 연속에 한 번만.
        public int SingleUseStage = 0;

        // 세 갈래 선택 확률. 합이 1이 아니면 비율로 쓴다.
        public float MidLungeShare = 1f / 3f;
        public float MidApproachShare = 1f / 3f;
        public float MidLeapShare = 1f / 3f;
        // 계속 접근: 0 이하면 제한 없음 (타겟이 MidRangeMax 밖으로 나가면 접근을 멈춘다).
        public float ApproachTimeout = 0f;

        // Attacks 배열 번호. 음수면 그 행동을 쓰지 않는다.
        public int LeapIndex = -1;
        public int RetreatIndex = -1;

        public int GetMinCount(int Phase) => Read(MinCountByPhase, Phase, 1);
        public int GetMaxCount(int Phase) => Read(MaxCountByPhase, Phase, 1);

        private static int Read(int[] Values, int Phase, int Fallback)
        {
            if (Values == null || Values.Length == 0)
            {
                return Fallback;
            }

            int Index = Phase < 0 ? 0 : (Phase >= Values.Length ? Values.Length - 1 : Phase);
            return Values[Index] < 1 ? 1 : Values[Index];
        }
    }

    // 연속 행동 단계를 갖는 행동. -1 = 연속 행동에 쓰지 않음.
    public interface IBossComboOption
    {
        int ComboStage { get; }
    }
}
