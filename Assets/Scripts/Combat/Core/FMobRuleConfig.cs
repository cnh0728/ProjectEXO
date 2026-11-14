using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-14 추가] 일반몹 행동 규칙 수치 (잡몹 기획안 4-4, 금군 Mob01 기준값). 전부 데이터(DA_Enemy_*의 <c>Mob</c>)에서 바꾼다.
    /// <see cref="FCoopRuleConfig"/>와 같은 방식: Core는 UnityEngine을 모르므로 [Serializable] 평범한 클래스. 시간은 초, 거리는 m.
    /// </summary>
    [Serializable]
    public sealed class FMobRuleConfig
    {
        // 감지·전투 이탈 (N07·N15)
        public float DetectRange = 10f;
        /// <summary>정면 중심 시야각. 360 이상이면 방향 제한 없음 (개발자 추가 요청 "시야에 보여야 감지" — 가림 검사는 Gameplay 계층).</summary>
        public float DetectFovDegrees = 360f;
        public float AlertDuration = 0.8f;
        public float DisengageRange = 15f;
        public float RangedChaseMaxSeconds = 5f;
        public float PatrolSpeed = 1f;

        // 공격 선택 (N08~N14)
        public float AttackIntervalMin = 1.0f;
        public float AttackIntervalMax = 1.5f;
        public float RepeatWeightScale = 0.5f;
        /// <summary>전투 진입 후 첫 공격으로 고정할 공격 번호 (N09). 음수면 고정하지 않는다.</summary>
        public int FirstAttackIndex = 0;

        // 피격 반응 (N06)
        public float HitstunDuration = 0.3f;
        public float FlinchPause = 0.1f;

        // 가드 (N05·R07, 개발자 지시: 강공격 = 가드 브레이크)
        public int GuardTriggerLightHits = 2;
        public float GuardStreakResetSeconds = 2f;
        /// <summary>shortcut: 호스트는 콤보 종료를 모른다 → 마지막 일반공격 피격 뒤 이 간격 동안 추가 타가 없으면 콤보가 끝난 것으로 본다. 콤보 종료를 동기화하면 제거.</summary>
        public float GuardComboGapSeconds = 0.8f;
        public float GuardReleaseDelay = 0.5f;
        public float GuardLightMultiplier = 0f;
        public float GuardOtherMultiplier = 0.3f;
        public float GuardBreakStunDuration = 0.8f;

        // 동시 절 (N02)
        public float BowPeriod = 45f;
        public float BowDuration = 3f;
        public float BowDamageMultiplier = 0.1f;

        /// <summary>백어택 배율 (개발자 지시: 일반몹은 즉사급). 0 이하면 공격자 수치(DA_PlayerCombat)를 쓴다.</summary>
        public float BackAttackMultiplier = 10f;

        // 사망·재생성 (N01, 4-5)
        public float CorpseSeconds = 30f;
        public float DissolveSeconds = 1.5f;
        public float RespawnDelay = 10f;
        public float RespawnClearDistance = 20f;
    }
}
