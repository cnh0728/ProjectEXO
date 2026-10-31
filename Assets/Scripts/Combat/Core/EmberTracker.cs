using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public enum EEmberOutcome : byte
    {
        /// <summary>불씨만 쌓임. 표식 조건 아님.</summary>
        EmberAdded = 0,
        /// <summary>불씨가 모여 발화. 표식 조건 충족.</summary>
        Ignited = 1,
        /// <summary>발화 중 직접 타격으로 지속 시간 갱신. 표식 조건 충족.</summary>
        Refreshed = 2
    }

    /// <summary>
    /// [2026-10-31 추가] 적 하나의 원거리 불씨·발화 상태 (Combat_Player.md §3 원거리, §4.2, §9). 호스트 소유.
    /// 같은 적에 반복 적중하면 공격자별 불씨가 쌓이고, 횟수가 차면 발화해 틱 피해가 들어간다. 발화 중 직접 타격은 지속 시간을 갱신한다.
    /// 틱 피해의 보너스는 발화시킨 플레이어 기준으로 **한 번만** 적용한다 (§7.1: 직접 타격 피해에 다시 곱하지 않음).
    /// </summary>
    public sealed class EmberTracker
    {
        private struct FEmber
        {
            public int Count;
            public float LastHitTime;
        }

        private readonly Dictionary<ulong, FEmber> EmbersByAttacker = new Dictionary<ulong, FEmber>(4);

        public bool bIsIgnited { get; private set; }
        public float IgnitedUntil { get; private set; }
        public float NextTickTime { get; private set; }
        public ulong IgniterId { get; private set; }
        /// <summary>발화시킨 플레이어의 공격력 (틱 피해 계산용).</summary>
        public float IgniterAttackPower { get; private set; }
        /// <summary>발화시킨 플레이어의 원거리 스킬 피해 보정 합 (한 번만 적용).</summary>
        public float IgniterBonusRateSum { get; private set; }

        public int GetEmberCount(ulong AttackerId, float Time, FCoopRuleConfig Config)
        {
            if (!EmbersByAttacker.TryGetValue(AttackerId, out FEmber Ember))
            {
                return 0;
            }

            return Time - Ember.LastHitTime > Config.EmberWindow ? 0 : Ember.Count;
        }

        /// <summary>원거리 직접 타격 한 건을 등록한다.</summary>
        public EEmberOutcome RegisterRangedHit(ulong AttackerId, float AttackPower, float BonusRateSum, float Time, FCoopRuleConfig Config)
        {
            if (bIsIgnited && Time < IgnitedUntil)
            {
                // 발화 중 직접 타격 → 지속 시간 갱신 (표식 조건). 틱 기준 플레이어도 갱신한 사람으로 바꾼다.
                IgnitedUntil = Time + Config.IgnitionDuration;
                IgniterId = AttackerId;
                IgniterAttackPower = AttackPower;
                IgniterBonusRateSum = BonusRateSum;
                return EEmberOutcome.Refreshed;
            }

            if (bIsIgnited)
            {
                bIsIgnited = false; // 만료된 발화 정리
            }

            EmbersByAttacker.TryGetValue(AttackerId, out FEmber Current);
            if (Current.Count > 0 && Time - Current.LastHitTime > Config.EmberWindow)
            {
                Current.Count = 0;
            }

            Current.Count++;
            Current.LastHitTime = Time;

            if (Current.Count >= Config.EmberCountToIgnite && Config.EmberCountToIgnite > 0)
            {
                Current.Count = 0;
                EmbersByAttacker[AttackerId] = Current;
                bIsIgnited = true;
                IgnitedUntil = Time + Config.IgnitionDuration;
                NextTickTime = Time + Config.IgnitionTickInterval;
                IgniterId = AttackerId;
                IgniterAttackPower = AttackPower;
                IgniterBonusRateSum = BonusRateSum;
                return EEmberOutcome.Ignited;
            }

            EmbersByAttacker[AttackerId] = Current;
            return EEmberOutcome.EmberAdded;
        }

        /// <summary>지금까지 도래한 발화 틱 수를 돌려주고 다음 틱 시각을 넘긴다. 발화가 끝나면 꺼진다.</summary>
        public int Tick(float Time, FCoopRuleConfig Config)
        {
            if (!bIsIgnited)
            {
                return 0;
            }

            int Ticks = 0;
            float Interval = Config.IgnitionTickInterval > 0f ? Config.IgnitionTickInterval : 1f;
            while (Time >= NextTickTime && NextTickTime <= IgnitedUntil)
            {
                Ticks++;
                NextTickTime += Interval;
            }

            if (Time >= IgnitedUntil)
            {
                bIsIgnited = false;
            }

            return Ticks;
        }

        /// <summary>틱 한 번의 HP 피해 (§7.1: 공격력 × 틱 배율 × (1 + 보정 합) × 상태 배율, 보정은 여기서 한 번만).</summary>
        public float ComputeTickDamage(FCoopRuleConfig Config, float EnemyStateMultiplier)
        {
            return DamageFormula.ComputeHpDamage(IgniterAttackPower, Config.IgnitionTickMultiplier, IgniterBonusRateSum, EnemyStateMultiplier);
        }

        public void Reset()
        {
            EmbersByAttacker.Clear();
            bIsIgnited = false;
            IgnitedUntil = 0f;
            NextTickTime = 0f;
            IgniterId = 0;
            IgniterAttackPower = 0f;
            IgniterBonusRateSum = 0f;
        }
    }
}
