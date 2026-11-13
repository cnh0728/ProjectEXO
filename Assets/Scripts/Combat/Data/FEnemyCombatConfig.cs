using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>적 공격 한 종류 (Combat_Player.md §11-9: 패링 가능 여부와 인스턴스 ID를 둔다). 수치는 [임시].</summary>
    [Serializable]
    public sealed class FEnemyAttackDefinition
    {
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

        public bool bIsRanged => ProjectilePrefab != null;
        public float TotalDuration => Windup + Active + Recovery;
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

        [Header("이동 [임시]")]
        public float MoveSpeed = 2.5f;
        public float RotationSpeedDegrees = 360f;
        public float AggroRange = 15f;
        public float StopDistance = 1.8f;

        // [2026-11-07 추가] DEC-051: 플레이어 공격의 넉백 거리(무기·플레이어 수치의 FHitImpact.Knockback)만큼 이 시간 동안 밀려난다. 행동은 끊지 않는다.
        [Header("피격 넉백 [임시] — DEC-051")]
        [Tooltip("플레이어 공격에 맞아 밀려나는 데 걸리는 시간(초). 거리는 공격 쪽 데이터가 정한다. 그로기 중에도 밀린다.")]
        public float KnockbackDuration = 0.2f;

        [Header("공격 [임시]")]
        public float AttackCooldown = 2.0f;
        public float ParriedStaggerDuration = 1.2f;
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
            new FEnemyAttackDefinition { Name = "Grab", AnimatorTrigger = "Attack1", bParryable = false, Windup = 1.1f, Active = 0.3f, Recovery = 1.0f, Damage = 35f, Range = 2.0f },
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
