using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-01 추가] 사망·부활·체크포인트 규칙 수치. 전부 [임시] (DEC-018).
    /// 2인 협동 기본: 한 명이 죽으면 살아 있는 동료가 반경 안에 머무는 동안 게이지가 차서 부활. 둘 다 죽으면 체크포인트에서 재시작.
    /// </summary>
    [Serializable]
    public sealed class FReviveRuleConfig
    {
        /// <summary>동료가 이 거리(m) 안에 있어야 게이지가 찬다.</summary>
        public float ReviveRadius = 3f;
        /// <summary>게이지가 가득 차는 데 걸리는 시간(초). 동료가 반경 안에 연속으로 머문 시간.</summary>
        public float ReviveDuration = 4f;
        /// <summary>true면 동료가 반경을 벗어나는 순간 게이지가 0으로 돌아간다. false면 <see cref="ProgressDrainMultiplier"/> 속도로 줄어든다.</summary>
        public bool bResetProgressWhenOutOfRange = true;
        public float ProgressDrainMultiplier = 1f;
        /// <summary>부활 직후 체력 비율 (최대 체력 기준).</summary>
        public float RevivedHealthRatio = 0.5f;

        /// <summary>전멸 확인 후 체크포인트 재시작까지의 대기(초).</summary>
        public float PartyWipeRespawnDelay = 3f;
        /// <summary>부활·재시작 때 체력 물약을 최대 개수로 채운다 (다크소울류).</summary>
        public bool bRefillConsumablesOnRevive = true;
        /// <summary>
        /// [2026-11-04 폐기] 더 이상 어떤 동작에도 쓰이지 않는다. 회복약 회복량은 DA_Item_Potion(40)이 정한다 (DESIGN-GAMEPLAY-INV-001).
        /// 이미 저장된 DA_RespawnRules.asset의 직렬화 필드를 깨지 않으려고 필드는 남긴다. 다음 정리 때 제거 가능.
        /// </summary>
        public float DefaultConsumableHeal = 50f;
        /// <summary>체크포인트 재시작 때 적을 초기 상태로 되돌린다.</summary>
        public bool bResetEnemiesOnCheckpointRespawn = true;
    }
}
