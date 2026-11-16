using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-16 추가] DEC-068 (개발자 지시, 기획자 확인): 일반공격의 연계 조건 = 한 콤보의 1·2·3타를 같은 대상에게 모두 적중 (11/12 회의).
    /// 이전에는 마지막 타만 적중하면 조건을 충족했다. 공격자(소유자) 쪽에서 대상별로 "이번 콤보에서 몇 타째까지 빠짐없이 맞혔는지"를 센다.
    /// 순수 C#. 대상은 호출자가 주는 정수 ID로 구분한다.
    /// </summary>
    public sealed class LightComboHitTracker
    {
        private readonly Dictionary<int, int> LandedThrough = new Dictionary<int, int>(4);

        /// <summary>새 콤보(1타) 또는 일반공격이 아닌 행동이 시작될 때: 이전 콤보의 기록을 지운다.</summary>
        public void BeginCombo()
        {
            LandedThrough.Clear();
        }

        /// <summary>
        /// 이번 콤보의 <paramref name="ComboIndex"/>타째(1부터)가 대상에 적중했다. 1타부터 이 타까지 그 대상에게 빠짐없이 맞았으면 true.
        /// 앞 타를 건너뛰고 맞았으면 그 대상의 기록을 지운다 (이번 콤보로는 조건을 충족할 수 없다).
        /// </summary>
        public bool RegisterHit(int TargetId, int ComboIndex)
        {
            if (ComboIndex <= 0)
            {
                return false;
            }

            LandedThrough.TryGetValue(TargetId, out int Through);
            if (ComboIndex == Through)
            {
                return true; // 같은 타가 한 대상에 두 번 보고된 경우 (쌍검의 두 칼날 등)
            }

            if (ComboIndex == Through + 1)
            {
                LandedThrough[TargetId] = ComboIndex;
                return true;
            }

            LandedThrough.Remove(TargetId);
            return false;
        }
    }
}
