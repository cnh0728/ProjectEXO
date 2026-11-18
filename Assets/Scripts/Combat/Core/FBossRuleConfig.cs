using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-16 추가] 보스 행동 규칙 수치 (몬스터 기획안 3-2·5-3·5-4, 미니보스 1 기준값). 미니보스 1 개발 1단계: 공격 선택만.
    /// <see cref="FMobRuleConfig"/>와 같은 방식: Core는 UnityEngine을 모르므로 [Serializable] 평범한 클래스. 시간은 초.
    /// 거리 구간(근접 0~2.5m / 돌진 2.5~5m)과 가중치는 공격마다 다르므로 여기가 아니라 공격 정의(<see cref="IBossAttackOption"/>)에 둔다.
    /// </summary>
    [Serializable]
    public sealed class FBossRuleConfig
    {
        // 공격 선택 (5-3 N06·N10·N11)
        /// <summary>공격 하나가 끝나고 다음 공격을 고르기까지의 대기 시간 범위 (공격 사이 간격).</summary>
        public float AttackIntervalMin = 0.7f;
        public float AttackIntervalMax = 1.2f;
        /// <summary>바로 앞에 쓴 행동의 가중치에 곱하는 값.</summary>
        public float RepeatWeightScale = 0.5f;

        // [2026-11-16 추가] 2단계: 타겟 규칙 (3-3 타겟 주기 전환, 5-3 타겟 규칙)
        /// <summary>행동을 이 횟수만큼 마칠 때마다 기본 타겟을 다른 플레이어로 바꾼다. 0 이하면 바꾸지 않는다. 기획 [TBD: 제안 3] — 임시값.</summary>
        public int TargetSwitchActionCount = 3;
        /// <summary>등 뒤 판정 범위(도, 보스 정면의 반대 방향 중심). 이 안에서 맞으면 다음 공격 타겟 = 때린 플레이어 (R03). 0 이하면 끈다.</summary>
        public float BackHitArcDegrees = 120f;

        // [2026-11-16 추가] 5-A단계: 이동 (5-3 N13). 타겟이 이 거리 밖이면 추적 속도(적 데이터의 MoveSpeed), 안이면 걷기 속도로 접근·방향 맞춤.
        public float WalkWithinRange = 5f;
        public float WalkSpeed = 2f;

        // [2026-11-16 추가] 5-B단계: 진입 돌진 (5-3 N12). 다가가던 중 타겟이 이 거리 안으로 들어오는 순간, 이 확률로 공격 사이 간격을 무시하고
        // 그 거리에서 쓸 수 있는 공격(돌진 구간)을 바로 쓴다. 전투 첫 공격 전에는 적용하지 않는다. 확률 0 이하면 끈다.
        public float EntryLungeRange = 5f;
        public float EntryLungeChance = 0.7f;

        // [2026-11-16 추가] 6-A단계: 전투 전 대기 (3-2 "보스: 배치 위치에서 전투 전 대기", 5-3 N01).
        // 켜면 전투 시작 조건(전투 구역에 첫 플레이어 진입)이 충족될 때까지 제자리에서 행동하지 않는다. 끄면 처음부터 전투 상태(훈련 보스 방식).
        public bool bWaitsForEngage = false;

        // [2026-11-18 추가] DEC-072 (개발자 지시 "구역 안은 자유롭게 걷다가 보스 근처에서 발동"): 전투 시작 조건을 전투 구역 진입 대신 보스와의 수평 거리(m)로 본다.
        // 0 이하면 기존 방식(전투 구역에 첫 플레이어 진입). 진입 컷씬이 있는 보스는 이 조건에서 컷씬이 시작된다.
        public float EngageRadius = 0f;

        // [2026-11-16 추가] 6-B단계: 전투 중 플레이어를 전투 구역에 가둔다 (5-1 "보이지 않는 벽 — 들어오기만 가능").
        // 켜면 전투가 시작된 뒤 구역 안에 있는 플레이어는 나가지 못하고, 밖에 있는 플레이어는 들어올 수 있다. 처치·재도전 때 풀린다. 끄면 벽 없음.
        public bool bLocksPlayersInArena = false;

        // [2026-11-16 추가] 6-B단계: 처치된 뒤에는 전멸 재시작(체크포인트 리셋)으로 되살아나지 않는다 (3장 "보스 리스폰 없음", "처치와 전멸 동시 → 처치 우선").
        // 끄면 기존 방식(전멸 재시작 때 죽은 적도 리셋 — 훈련 보스).
        public bool bNoRespawnAfterKill = false;

        // [2026-11-16 추가] 4단계: 페이즈 (3-2 페이즈 전환, 5-3 페이즈). 첫 페이즈는 항목 없이 시작하고, 여기에는 그 뒤의 페이즈만 순서대로 적는다.
        // 비어 있으면 페이즈 전환이 없다. 미니보스 1 = 1개(HP 60%, 2초, ×1.3, 첫 공격 P07) — 값은 데이터 에셋에 넣는다.
        public FBossPhaseConfig[] Phases = new FBossPhaseConfig[0];
    }

    /// <summary>[2026-11-16 추가] 4단계: 두 번째 이후 페이즈 하나의 진입 조건과 변화. 페이즈별 공격 추가는 공격 정의의 <see cref="IBossAttackOption.MinPhase"/>로 정한다.</summary>
    [Serializable]
    public sealed class FBossPhaseConfig
    {
        /// <summary>HP 비율(0~1)이 이 값 이하로 처음 내려가면 이 페이즈로 전환한다.</summary>
        public float HealthRatioThreshold = 0.6f;
        /// <summary>전환(강화) 연출 시간(초). 이 동안 무적이고 행동하지 않는다.</summary>
        public float TransitionDuration = 2f;
        /// <summary>이 페이즈에서 모든 공격 피해에 곱하는 값 (공격력 배율). 0 이하면 1로 본다.</summary>
        public float AttackPowerMultiplier = 1.3f;
        /// <summary>전환 직후 첫 공격으로 고정할 공격 번호. 음수면 고정하지 않는다.</summary>
        public int FirstAttackIndex = -1;
        /// <summary>
        /// [2026-11-16 추가] 5-B단계: 전환 연출이 끝난 뒤 고정 첫 공격의 사거리를 맞추려고 기다리는 최대 시간(초). 지나면 고정을 풀고 평소대로 고른다.
        /// 기획에 없는 안전장치 — 플레이어가 계속 붙어 있거나 보스가 벽에 막혀 사거리를 못 맞추면 공격을 영영 안 하게 되는 것을 막는다. 0 이하면 제한 없음.
        /// </summary>
        public float FirstAttackMaxWait = 3f;
    }
}
