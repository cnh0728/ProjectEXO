using System;

namespace ProjectEXO.Combat.Core
{
    // Core는 UnityEngine을 모르므로 [Serializable] 평범한 클래스로 두고 Data 에셋이 담는다. 시간은 초, 거리는 m.
    [Serializable]
    public sealed class FBossRuleConfig
    {
        public float AttackIntervalMin = 0.7f;
        public float AttackIntervalMax = 1.2f;
        public float RepeatWeightScale = 0.5f;

        // 행동을 이만큼 마칠 때마다 누적 피해 비율로 기본 타겟을 다시 뽑는다. 0 이하면 바꾸지 않는다.
        public int TargetSwitchActionCount = 1;
        // 같은 사람을 이만큼 연속으로 공격하면 다음 공격은 반드시 다른 사람에게 한다. 0 이하면 제한 없음.
        public int MaxSameTargetAttacks = 3;
        // 0 이하면 등 뒤 피격으로 타겟을 바꾸지 않는다 (R03).
        public float BackHitArcDegrees = 120f;

        public float WalkWithinRange = 5f;
        public float WalkSpeed = 2f;

        // 0 이하면 끈다. 공격 사이 타겟 앞(StopDistance 안)에서 타겟을 본 채 옆으로 걷는 속도(m/s).
        public float CooldownStrafeSpeed = 0f;
        // 좌우 벽·구역 끝까지 이 거리까지 재서 더 트인 쪽(가까운 벽 반대쪽)으로 간다.
        public float CooldownStrafeProbeDistance = 3f;
        // 좌우 트인 거리 차가 이 값 이하면 걷던 방향을 유지한다 (매 틱 좌우로 떨지 않게).
        public float CooldownStrafeSideHysteresis = 0.5f;

        // 확률 0 이하면 진입 돌진을 끈다.
        public float EntryLungeRange = 5f;
        public float EntryLungeChance = 0.7f;

        public float DetourBlockedSpeedRatio = 0f;
        public float DetourBlockedSeconds = 0f;
        public float DetourDuration = 0f;
        public float DetourForwardWeight = 0.35f;

        public bool bWaitsForEngage = false;
        // 0 이하면 보스와의 거리 대신 전투 구역 진입으로 판정한다 (DEC-072).

        public float EngageRadius = 0f;
        // 켜면 살아 있고 접속한 플레이어 전원이 시작 조건을 채워야 전투가 시작된다 (최종보스 N01).
        public bool bEngageRequiresAllPlayers = false;

        // 전투 시작(등장 연출 끝) 뒤 공격·이동 없이 타겟만 바라보는 시간. 플레이어가 상황을 파악할 틈.
        public float EngageGraceSeconds = 0f;

        public bool bLocksPlayersInArena = false;

        public bool bNoRespawnAfterKill = false;
        // 이 보스가 레벨 종료 조건일 때, 처치 후 엔딩까지 기다리는 시간(사망 동작·흩어짐·왕 고개 듦 연출).
        public float EndingDelaySeconds = 0f;

        // 첫 페이즈는 항목 없이 시작하고, 그 뒤 페이즈만 순서대로 적는다. 비어 있으면 전환 없음.
        public FBossPhaseConfig[] Phases = new FBossPhaseConfig[0];

        public FBossSummonConfig Summon = new FBossSummonConfig();

        public FBossComboConfig Combo = new FBossComboConfig();

        // 보스 고유 코드(BossAttackRules 하위 클래스·EnemyBrain 보스별 두뇌)를 고른다. 공통 규칙만 쓰는 보스는 Default로 두면 코드 없이 데이터만으로 붙는다.
        public EBossRuleSet RuleSet = EBossRuleSet.Default;
    }

    public enum EBossRuleSet : byte
    {
        Default = 0,
        MiniBoss01 = 1,
        MiniBoss02 = 2,
        FinalBoss = 3
    }

    [Serializable]
    public sealed class FBossPhaseConfig
    {
        public float HealthRatioThreshold = 0.6f;
        public float TransitionDuration = 2f;
        // 0 이하면 1로 본다.
        public float AttackPowerMultiplier = 1.3f;
        // 음수면 고정하지 않는다.
        public int FirstAttackIndex = -1;
        // 고정 첫 공격의 사거리를 못 맞춰 영영 공격하지 않는 것을 막는 안전장치. 0 이하면 제한 없음.
        public float FirstAttackMaxWait = 3f;
        // Max가 0 이하면 FBossRuleConfig의 공격 사이 간격을 그대로 쓴다.
        public float AttackIntervalMin = 0f;
        public float AttackIntervalMax = 0f;
        // 전환 시작 뒤 플레이어·보스를 이 페이즈의 전장(EnemyBrain.PhaseArenas)으로 옮기는 시각(초). 음수면 옮기지 않는다.
        public float RelocateSeconds = -1f;
        // 음수면 전환 연출을 건너뛸 수 없다.
        public float SkipAllowedAfter = -1f;
        // 같은 세션에서 이 전환을 이미 본 뒤(재도전)의 전환 길이(초). 음수면 매번 TransitionDuration 전체.
        public float RetryTransitionDuration = -1f;
        // 첫 회 전환에서 플레이어가 옮겨 갈 전장의 RunOut 지점으로 달려 나가기 시작하는 시각(초). 음수면 달리지 않고 도착 지점으로 바로 옮긴다.
        public float PlayerRunOutSeconds = -1f;
        public float PlayerRunArriveRadius = 0.5f;
        // 도착한 뒤 도착 지점이 보는 쪽으로 도는 속도
        public float PlayerRunTurnDegreesPerSecond = 540f;
        // 전환이 끝날 때 도착 지점에서 이보다 멀면 호스트가 옮긴다 (소유자 이동이 막혔을 때)
        public float PlayerRunSnapDistance = 1.5f;
        // 첫 회 전환에서 보스가 뛰어내릴 지점에서 도착 지점으로 뛰어드는 시각(초). 음수면 이동 시각에 도착 지점으로 바로 옮긴다.
        public float BossLeapSeconds = -1f;
        public float BossLeapDuration = 1.6f;
        public float BossLeapHeight = 1.5f;
        // 뛰어드는 동안 켜는 애니메이터 bool. 컨트롤러 상태의 재생 속도는 BossLeapDuration에 맞춘다(EditMode 테스트가 확인).
        public string BossLeapAnimatorBool = "bPhaseLeap";
    }

    // 넋 소환처럼 보스 공격과 따로 노는 보조 행동. Chance 0이고 bForceOnPhaseEntry가 꺼져 있으면 쓰지 않는다.
    [Serializable]
    public sealed class FBossSummonConfig
    {
        public int MinPhase = 1;
        public float Chance = 0f;
        public float Cooldown = 15f;
        // MinPhase에 들어선 뒤 처음 고르는 공격(전환 후 고정 첫 공격 다음)에서 확률·쿨타임 없이 한 번 소환한다.
        public bool bForceOnPhaseEntry = false;
        // 혼자 남아 소환할 때 보스가 쉬는 최소 시간. 소환체가 나타나 공격을 마칠 때까지(나타남 + 공격 길이) 겹치지 않게 한다.
        public float AloneRestSeconds = 0f;
        // 소환하는 회차에 보스가 공격 대신 재생할 Gesture 행동 번호. 음수면 보스는 소환과 따로 공격한다.
        public int GestureIndex = -1;
    }

    public enum EBossActionKind : byte
    {
        Attack = 0,
        // 피해 판정 없이 정해진 방향으로 LungeDistance만큼 이동한다. 직전 행동이 물러나기면 다시 고르지 않는다.
        Retreat = 1,
        // 재생 없이 타겟이 ApproachRange 안에 들어올 때까지 이동한 뒤, 간격 없이 다시 고른다.
        Approach = 2,
        // 피해 판정 없이 클립만 재생한다. 가중치로 고르지 않고 규칙이 직접 시작한다 (넋 소환 부채질).
        Gesture = 3
    }

    // 같은 행동이 거리 구간마다 가중치가 다를 때 쓴다. 첫 번째로 맞는 구간의 가중치를 쓴다.
    [Serializable]
    public struct FBossBandWeight
    {
        public float MinRange;
        public float MaxRange;
        public float Weight;

        public FBossBandWeight(float InMinRange, float InMaxRange, float InWeight)
        {
            MinRange = InMinRange;
            MaxRange = InMaxRange;
            Weight = InWeight;
        }
    }
}
