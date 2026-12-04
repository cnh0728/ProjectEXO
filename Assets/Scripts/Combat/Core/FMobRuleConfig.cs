using System;

namespace ProjectEXO.Combat.Core
{
    // Core는 UnityEngine을 모르므로 [Serializable] 평범한 클래스. 실제 값은 DA_Enemy_*의 Mob. 시간은 초, 거리는 m.
    [Serializable]
    public sealed class FMobRuleConfig
    {
        // 감지·전투 이탈 (N07·N15)
        public float DetectRange = 10f;
        // 360 이상이면 방향 제한 없음
        public float DetectFovDegrees = 360f;
        public float AlertDuration = 0.8f;
        public float DisengageRange = 15f;
        public float RangedChaseMaxSeconds = 5f;
        public float PatrolSpeed = 1f;

        // 공격 선택 (N08~N14)
        public float AttackIntervalMin = 1.0f;
        public float AttackIntervalMax = 1.5f;
        public float RepeatWeightScale = 0.5f;
        public int FirstAttackIndex = 0;

        // 피격 반응 (N06)
        public float HitstunDuration = 0.3f;
        public float FlinchPause = 0.1f;

        // 가드 (N05·R07, 개발자 지시: 강공격 = 가드 브레이크)
        public int GuardTriggerLightHits = 2;
        public float GuardStreakResetSeconds = 2f;
        // shortcut: 호스트는 콤보 종료를 모른다 → 마지막 일반공격 피격 뒤 이 간격 동안 추가 타가 없으면 콤보가 끝난 것으로 본다. 콤보 종료를 동기화하면 제거.
        public float GuardComboGapSeconds = 0.8f;
        public float GuardReleaseDelay = 0.5f;
        public float GuardLightMultiplier = 0f;
        public float GuardOtherMultiplier = 0.3f;
        public float GuardBreakStunDuration = 0.8f;

        // 동시 절 (N02)
        public float BowPeriod = 45f;
        public float BowDuration = 3f;
        public float BowDamageMultiplier = 0.1f;

        // 0 이하면 공격자 수치(DA_PlayerCombat)를 쓴다
        public float BackAttackMultiplier = 10f;

        // 사망·재생성 (N01, 4-5)
        public float CorpseSeconds = 30f;
        public float DissolveSeconds = 1.5f;
        public float RespawnDelay = 10f;
        public float RespawnClearDistance = 20f;

        // 유인/은신 (유인/은신 기획안 4장)
        public float ProximityDetectRange = 4f;
        // 이보다 빠르게 서서 움직이는 플레이어만 근접 감지에 걸린다
        public float ProximityMinPlayerSpeed = 0.5f;
        // 앉은 플레이어 가림 판정 높이 — 낮은 엄폐물(1.2m)보다 낮아야 "사이에 있으면 엄폐"가 된다
        public float CrouchSightHeight = 0.6f;
        public float BellHearRange = 15f;
        public float InvestigateTurnSeconds = 1f;
        public float InvestigateSpeed = 2f;
        public float InvestigateLookSeconds = 3f;
        public float InvestigateSpacing = 2f;
    }
}
