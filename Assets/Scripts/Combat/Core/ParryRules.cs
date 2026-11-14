using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 피격 판정 규칙 (Combat_Player.md §3, §11-9·10, DEC-003·DEC-013). 순수 함수.
    /// 회피 무적이 먼저이고(모든 공격은 회피 가능), 패링은 패링 가능 공격에 한해 창 안에서만 성립한다.
    /// 패링 불가 공격에 패링을 시도하면 그대로 맞는다. 기력 소모·후딜은 패링 입력 시점에 이미 치렀으므로 여기서 다루지 않는다.
    /// </summary>
    public static class ParryRules
    {
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow)
        {
            if (bInDodgeInvulnerability)
            {
                return EIncomingAttackResult.Dodged;
            }

            if (bInParryWindow && bAttackParryable)
            {
                return EIncomingAttackResult.Parried;
            }

            return EIncomingAttackResult.Hit;
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-047: 방향 조건을 더한 판정. 패링 창 안이어도 공격이 전방 범위 밖에서 오면 맞는다. 회피 무적은 방향과 무관하다.
        /// </summary>
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bAttackFromParryArc)
        {
            return Resolve(bAttackParryable, bInDodgeInvulnerability, bInParryWindow && bAttackFromParryArc);
        }

        /// <summary>
        /// [2026-11-13 추가] 가드 추가 (개발자 지시): 패링 창 밖이라도 가드 중이면 패링 가능 공격 + 전방 범위(패링과 같은 각도)는 막는다.
        /// 패링 불가 공격은 가드도 불가. 우선순위: 회피 무적 → 패링 → 가드 → 피격.
        /// </summary>
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bGuarding, bool bAttackFromParryArc)
        {
            return Resolve(bAttackParryable, bAttackParryable, bInDodgeInvulnerability, bInParryWindow, bGuarding, bAttackFromParryArc);
        }

        /// <summary>
        /// [2026-11-14 추가] DEC-064 ⑥ (개발자 지시): 가드 가능 여부를 패링 가능 여부와 분리한다 (금군 돌진 = 패링 가능·가드 불가).
        /// 우선순위는 그대로: 회피 무적 → 패링 → 가드 → 피격.
        /// </summary>
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bAttackGuardable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bGuarding, bool bAttackFromParryArc)
        {
            EIncomingAttackResult Result = Resolve(bAttackParryable, bInDodgeInvulnerability, bInParryWindow, bAttackFromParryArc);
            return Result == EIncomingAttackResult.Hit && bGuarding && bAttackGuardable && bAttackFromParryArc ? EIncomingAttackResult.Guarded : Result;
        }

        /// <summary>
        /// [2026-11-13 추가] 가드로 받은 피해 나누기. 기력 소모 = 막은 피해 × <paramref name="StaminaPerDamage"/>.
        /// 기력이 모자라면 남은 기력으로 막을 수 있는 만큼(기력 ÷ 계수)만 막고 나머지는 HP 피해로 돌려준다. 반환값 = HP 피해(0이면 가드 유지, 0보다 크면 가드 브레이크).
        /// 소유자(기력 차감·경직)와 호스트(HP)가 같은 식을 쓴다.
        /// </summary>
        public static float ResolveGuard(float IncomingDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            return ResolveGuard(IncomingDamage, 0f, Stamina, StaminaPerDamage, out StaminaCost);
        }

        /// <summary>
        /// [2026-11-14 추가] DEC-064 ⑪: 공격별 기력 피해(<paramref name="AttackStaminaDamage"/>)가 있으면 그 값이 가드에 필요한 기력이다. 0이면 기존 식(피해 × 계수).
        /// 기력이 모자라면 막은 비율(남은 기력 ÷ 필요 기력)만큼만 막고 나머지 피해가 HP로 간다 — 기존 식과 같은 결과.
        /// </summary>
        public static float ResolveGuard(float IncomingDamage, float AttackStaminaDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            float Damage = DamageFormula.ComputeIncomingDamage(IncomingDamage);
            float Available = Math.Max(0f, Stamina);
            float Needed = AttackStaminaDamage > 0f ? AttackStaminaDamage : Damage * StaminaPerDamage;
            if (Needed <= 0f)
            {
                StaminaCost = 0f;
                return 0f; // 필요 기력 0 = 기력 소모 없이 전부 막음
            }

            if (Needed <= Available)
            {
                StaminaCost = Needed;
                return 0f;
            }

            StaminaCost = Available;
            return Damage * (1f - Available / Needed);
        }

        /// <summary>[2026-11-13 추가] 가드 브레이크 경직 시간 = 초과 피해 × 초당 비율, [최소, 최대]로 자른다.</summary>
        public static float ComputeGuardBreakStun(float OverflowDamage, float SecondsPerDamage, float MinSeconds, float MaxSeconds)
        {
            float Seconds = Math.Max(0f, OverflowDamage) * SecondsPerDamage;
            return Math.Min(Math.Max(Seconds, MinSeconds), Math.Max(MinSeconds, MaxSeconds));
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-047: 공격이 전방 패링 범위 안에서 왔는지. 정면(+Z)과 공격자 방향(평면 x·z)의 끼인각이 ArcDegrees/2 이하면 안이다.
        /// ArcDegrees가 360 이상이면 방향 제한이 없다. 공격자 방향이 0 벡터(겹침)면 안으로 본다.
        /// </summary>
        public static bool IsInParryArc(float ForwardX, float ForwardZ, float ToAttackerX, float ToAttackerZ, float ArcDegrees)
        {
            if (ArcDegrees >= 360f)
            {
                return true;
            }

            double ForwardLength = Math.Sqrt(ForwardX * ForwardX + ForwardZ * ForwardZ);
            double ToLength = Math.Sqrt(ToAttackerX * ToAttackerX + ToAttackerZ * ToAttackerZ);
            if (ForwardLength < 1e-6 || ToLength < 1e-6)
            {
                return true;
            }

            double Cos = (ForwardX * ToAttackerX + ForwardZ * ToAttackerZ) / (ForwardLength * ToLength);
            double HalfArcRadians = Math.Max(0.0, ArcDegrees) * 0.5 * Math.PI / 180.0;
            return Cos >= Math.Cos(HalfArcRadians) - 1e-9;
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-041: 진행 중인 공격(일반·강·반격·회피공격·발사)을 패링 입력으로 끊을 수 있는지.
        /// 전 구간 허용이면 언제든, 아니면 후딜 허용일 때 판정이 끝난 뒤(경과 ≥ 선딜+판정)만. 기력은 호출 측이 따로 확인한다.
        /// </summary>
        public static bool CanParryCancelAction(float Elapsed, float ActiveEnd, bool bAllowInRecovery, bool bAllowDuringAttack)
        {
            if (bAllowDuringAttack)
            {
                return true;
            }

            return bAllowInRecovery && Elapsed >= ActiveEnd;
        }

        /// <summary>패링 성공 시 피해 무효 (§3). 그 외에는 적 공격 피해값을 그대로 적용한다.</summary>
        public static float ResolveIncomingDamage(EIncomingAttackResult Result, float EnemyAttackDamage)
        {
            return Result == EIncomingAttackResult.Hit ? DamageFormula.ComputeIncomingDamage(EnemyAttackDamage) : 0f;
        }
    }
}
