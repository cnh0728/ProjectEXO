using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>적 공격 한 종류 (Combat_Player.md §11-9: 패링 가능 여부와 인스턴스 ID를 둔다). 수치는 [임시].</summary>
    [Serializable]
    // [2026-11-14 변경] 일반몹 공격 선택(MobRules.SelectAttack)이 거리·가중치를 읽는다
    // [2026-11-16 변경] DEC-066 5-A단계: 보스 공격 선택(BossRules)도 같은 값을 읽는다 — IBossAttackOption은 IMobAttackOption을 잇는다
    public sealed class FEnemyAttackDefinition : IBossAttackOption
    {
        // [2026-11-16 추가] DEC-066: 보스 공격 선택 조건 (몬스터 기획안 5-3). 보스 규칙(bUsesBossRules)을 쓰는 적만 읽는다.
        [Tooltip("전투 첫 공격 후보에서 뺀다 (미니보스 1 돌진 계열).")]
        public bool bExcludedFromFirstAttack = false;
        [Tooltip("이 페이즈부터 후보가 된다. 0 = 처음부터, 1 = 두 번째 페이즈부터.")]
        public int MinPhase = 0;
        bool IBossAttackOption.bExcludedFromFirstAttack => bExcludedFromFirstAttack;
        int IBossAttackOption.MinPhase => MinPhase;

        // [2026-11-14 추가] 일반몹 공격 선택 (잡몹 기획안 4-3): MinRange ≤ 타겟 거리 ≤ Range인 공격 중 Weight 가중치 랜덤. 보스(순환 선택)는 쓰지 않는다.
        [Tooltip("이 거리보다 가까우면 후보에서 뺀다(m). 돌진 계열 4.")]
        public float MinRange = 0f;
        [Tooltip("일반몹 공격 선택 가중치. 0이면 후보에서 뺀다.")]
        public float Weight = 1f;
        float IMobAttackOption.MinRange => MinRange;
        float IMobAttackOption.MaxRange => Range;
        float IMobAttackOption.Weight => Weight;

        public string Name = "Slash";
        /// <summary>AC_Enemy의 트리거 이름.</summary>
        public string AnimatorTrigger = "Attack0";
        /// <summary>[2026-11-03 추가] 길이 보정용 클립 직접 참조 (DEC-027: 이름 매칭 대신 참조). 비어 있으면 <see cref="ClipName"/>으로 찾는다.</summary>
        public AnimationClip Clip;
        /// <summary>[2026-11-03 변경] 이전 데이터 호환용 이름. 새 데이터는 <see cref="Clip"/>을 쓴다.</summary>
        public string ClipName = "";
        public bool bParryable = true;
        public float Windup = 0.8f;
        public float Active = 0.25f;
        public float Recovery = 0.8f;
        public float Damage = 20f;
        public float Range = 2.2f;
        // [2026-11-07 추가] DEC-051 (개발자 지시): 이 공격에 맞은 플레이어가 밀려나는 거리. 보스 공격마다 기획이 기입한다. 0 = 넉백 없음.
        [Tooltip("맞은 플레이어가 공격자 반대 방향으로 밀려나는 수평 거리(m). 밀려나는 시간은 플레이어 수치(KnockbackDuration). 패링·회피로 막으면 적용하지 않는다.")]
        public float Knockback = 0f;

        // [2026-11-13 추가] 적 원거리 공격 (개발자 지시: 적 화살도 가드·패링 대상). 프리팹이 있으면 활성 구간 시작에 무기 궤적 대신 투사체 1발을 쏜다.
        // 맞은 플레이어는 근접과 같은 판정(회피 → 패링 → 가드 → 피격, bParryable·전방 범위)을 거친다. 비어 있으면 근접 공격.
        [Tooltip("Projectile 컴포넌트가 있는 프리팹 (예: 활 화살 프리팹). 비우면 근접 공격.")]
        public GameObject ProjectilePrefab;
        [Tooltip("적 루트 기준 발사 위치(로컬, m). 정면(+Z)으로 쏜다.")]
        public Vector3 ProjectileSpawnOffset = new Vector3(0f, 1.4f, 0.6f);
        public float ProjectileSpeed = 20f;
        public float ProjectileGravity = 0f;
        public float ProjectileRadius = 0.1f;
        public float ProjectileLifetime = 3f;

        // [2026-11-14 추가] DEC-064 2단계 (개발자 지시): 가드 가능 여부를 패링과 분리 (금군 돌진 = 패링 가능·가드 불가).
        // 기존 "패링 불가 = 가드 불가"(DEC-060 ②)인 공격은 데이터에서 둘 다 끈다.
        [Tooltip("가드로 막을 수 있는지. 패링 가능 여부(bParryable)와 별개.")]
        public bool bGuardable = true;
        [Tooltip("가드로 막았을 때 깎이는 기력. 0이면 기존 식(막은 피해 × 플레이어 GuardStaminaPerDamage).")]
        public float StaminaDamage = 0f;
        [Tooltip("타수. 타마다 판정 창(Active)을 따로 열고 따로 패링·가드한다. 피해·기력 피해는 타당 값, 넉백은 마지막 타만.")]
        public int HitCount = 1;
        [Tooltip("다단 공격에서 한 타의 판정이 끝나고 다음 타 판정이 시작될 때까지(초).")]
        public float HitInterval = 0.4f;
        [Tooltip("판정 구간(Active × 타수 + 간격) 동안 정면으로 달려드는 최대 거리(m). 타겟 앞·벽에서 멈춘다. 0 = 제자리.")]
        public float LungeDistance = 0f;

        public bool bIsRanged => ProjectilePrefab != null;
        public int Hits => HitCount < 1 ? 1 : HitCount;
        /// <summary>준비 동작이 끝난 뒤 첫 판정 시작부터 마지막 판정 끝까지.</summary>
        public float StrikeDuration => Hits * Active + (Hits - 1) * HitInterval;
        public float TotalDuration => Windup + StrikeDuration + Recovery;
    }

    /// <summary>적(훈련용 미니보스) 전투 수치. 전부 [임시]. Phase C에서 ScriptableObject로 옮긴다.</summary>
    [Serializable]
    public sealed class FEnemyCombatConfig
    {
        [Header("게이지 [임시]")]
        public float MaxHealth = 300f;
        public float MaxPosture = 100f;
        /// <summary>[2026-10-31 추가] 미니·최종 보스 true. 일반 잡몹은 false (태세 게이지 없음, Combat_Player.md §2).</summary>
        public bool bUsesPosture = true;

        [Header("협동 표식·태세·그로기·발화 [임시] — Phase B 규칙 코어 (Combat.Core)")]
        /// <summary>[2026-10-31 추가] 그로기 시간·상태 배율은 여기로 옮겼다 (이전 GroggyDuration/StateMultiplier* 필드 제거).</summary>
        public FCoopRuleConfig Rules = new FCoopRuleConfig();

        // [2026-11-14 추가] 일반몹(금군) 행동 규칙 (잡몹 기획안 4장). 켜면 MobRules가 행동을 정한다. 보스는 끈다.
        [Header("일반몹 행동 — Combat.Core MobRules")]
        public bool bUsesMobRules = false;
        public FMobRuleConfig Mob = new FMobRuleConfig();
        // [2026-11-14 추가] DEC-064 3단계: 시야 가림 검사·경로 탐색 (UnityEngine 타입이라 Core의 FMobRuleConfig가 아니라 여기 둔다)
        [Tooltip("감지 가림 검사에서 시야를 막는 레이어. 눈높이끼리 직선을 그어 이 레이어에 먼저 닿으면 못 본 것으로 한다.")]
        public LayerMask SightBlockerMask = ~0;
        [Tooltip("가림 검사에 쓰는 눈높이(m, 몹·플레이어 공통).")]
        public float EyeHeight = 1.6f;
        [Tooltip("NavMesh 경로를 다시 구하는 주기(초). NavMesh가 없으면 직선 이동.")]
        public float PathRefreshSeconds = 0.3f;

        // [2026-11-16 추가] DEC-066 5-A단계: 보스 행동 규칙 (몬스터 기획안 3장·5장). 켜면 BossRules가 공격 선택·타겟·페이즈를 정한다.
        // 꺼져 있으면 기존 순환 공격 방식(훈련 보스) 그대로. bUsesMobRules와 함께 켜지 않는다.
        [Header("보스 행동 — Combat.Core BossRules")]
        public bool bUsesBossRules = false;
        public FBossRuleConfig Boss = new FBossRuleConfig();

        [Header("이동 [임시]")]
        [Tooltip("기본 이동 속도(m/s). 보스 규칙을 쓰는 적은 추적 속도 — 타겟이 Boss.WalkWithinRange 안이면 Boss.WalkSpeed로 걷는다.")]
        public float MoveSpeed = 2.5f;
        public float RotationSpeedDegrees = 360f;
        public float AggroRange = 15f;
        public float StopDistance = 1.8f;

        // [2026-11-07 추가] DEC-051: 플레이어 공격의 넉백 거리(무기·플레이어 수치의 FHitImpact.Knockback)만큼 이 시간 동안 밀려난다. 행동은 끊지 않는다.
        [Header("피격 넉백 [임시] — DEC-051")]
        [Tooltip("플레이어 공격에 맞아 밀려나는 데 걸리는 시간(초). 거리는 공격 쪽 데이터가 정한다. 그로기 중에도 밀린다.")]
        public float KnockbackDuration = 0.2f;
        // [2026-11-16 추가] DEC-066 (개발자 승인): 넉백을 적마다 끈다. 기본은 밀림(DEC-051 그대로). 미니보스 1은 끔 — 밀리면 꽃자리 타겟·거리 구간이 흔들린다
        [Tooltip("켜면 플레이어 공격에 밀려나지 않는다.")]
        public bool bKnockbackImmune = false;

        [Header("공격 [임시]")]
        public float AttackCooldown = 2.0f;
        // [2026-11-14 변경] DEC-064 ⑧ (개발자 지시): 패링 경직은 없애지 않고 기본 0초로 둔다. 0이면 패링당해도 공격을 끊지 않고 이어 간다.
        [Tooltip("근접 공격을 패링당했을 때 공격이 끊기고 멈추는 시간(초). 0 = 경직 없음(막힌 타만 무효, 공격 계속).")]
        public float ParriedStaggerDuration = 0f;
        // [2026-11-14 추가] 개발자 지시 "잡기 예고 — 임시로 빌보드 이미지": 패링·가드 불가 공격(bParryable=false)의 준비 동작 동안 적 머리 위에 띄운다.
        // 정식 연출이 정해지면 이미지만 바꾸거나 이 데이터를 교체한다. 비우면 예고 없음.
        [Header("가드 불가 예고 [임시] — 빌보드 이미지")]
        [Tooltip("패링·가드 불가 공격 준비 동안 적 머리 위에 띄울 이미지. 비우면 표시하지 않는다.")]
        public Sprite UnparryableWarningSprite;
        [Tooltip("적 루트 기준 표시 높이(m).")]
        public float UnparryableWarningHeight = 2.4f;
        [Tooltip("표시 크기(m, 이미지 긴 변 기준).")]
        public float UnparryableWarningSize = 0.7f;
        public float BladeLength = 1.1f;
        public float BladeRadius = 0.18f;

        public FEnemyAttackDefinition[] Attacks =
        {
            new FEnemyAttackDefinition { Name = "Slash", AnimatorTrigger = "Attack0", bParryable = true, Windup = 0.8f, Active = 0.25f, Recovery = 0.8f, Damage = 20f, Range = 2.2f },
            new FEnemyAttackDefinition { Name = "Grab", AnimatorTrigger = "Attack1", bParryable = false, bGuardable = false, Windup = 1.1f, Active = 0.3f, Recovery = 1.0f, Damage = 35f, Range = 2.0f },
        };

        public FEnemyAttackDefinition GetAttack(int Index)
        {
            if (Attacks == null || Attacks.Length == 0)
            {
                return null;
            }

            return Attacks[Mathf.Clamp(Index, 0, Attacks.Length - 1)];
        }
    }
}
