using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    // 공통 행동 규칙 도우미: 구간별 가중치·행동 쿨타임·연결 공격·페이즈별 간격·전원 진입. 공격 선택 흐름은 BossAttackRules.
    public static partial class BossRules
    {
        public static bool IsEngageReady(FBossRuleConfig Cfg, int MetCount, int AliveCount)
        {
            return Cfg.bEngageRequiresAllPlayers ? AliveCount > 0 && MetCount >= AliveCount : MetCount > 0;
        }

        // 그로기·경직 등으로 행동이 끊기면 부른다. 연결 공격 뒷부분과 다가가기를 버린다. 공격 사이 간격은 그대로 적용된다.
        public static void InterruptAction(BossRuleState S)
        {
            S.PlayingIndex = -1;
            S.PendingChainIndex = -1;
            S.bChainContinues = false;
            S.bApproaching = false;
            EndCombo(S);
            S.bRetreatPending = false;
        }

        // 연결 공격 앞부분이 끝난 틱처럼 재생은 멈췄지만 행동이 끝나지 않은 상태. 이 동안 타겟을 바꾸거나 페이즈를 넘기지 않는다.
        public static bool IsActionInProgress(BossRuleState S)
        {
            return S.PendingChainIndex >= 0 || S.bChainContinues || S.bComboActive;
        }

        // 타겟이 쓰러지거나 끊김, 다른 플레이어가 우선 영역에 오름: 하던 행동만 마치고 연속을 끊는다.
        public static void RequestComboBreak(BossRuleState S)
        {
            if (S.bComboActive)
            {
                S.bComboBreakRequested = true;
            }
        }

        // 물러나기 반응(R06). 쿨타임 중이면 무시한다. 하던 행동을 마친 뒤 보스 고유 규칙이 실행한다.
        public static bool RequestRetreat(BossRuleState S, FBossRuleConfig Cfg, float Now)
        {
            int Index = Cfg != null && Cfg.Combo != null ? Cfg.Combo.RetreatIndex : -1;
            if (Index < 0 || !S.bFirstAttackDone || Now < S.GetReadyTime(Index))
            {
                return false;
            }

            S.bRetreatPending = true;
            return true;
        }

        internal static void EndCombo(BossRuleState S)
        {
            S.bComboActive = false;
            S.ComboCount = 0;
            S.ComboDone = 0;
            S.ComboStage = -1;
            S.bComboSingleUsed = false;
            S.bComboFinisher = false;
            S.bComboBreakRequested = false;
        }

        internal static void StartCooldown(BossRuleState S, IReadOnlyList<IBossAttackOption> Attacks, int Index, float Now)
        {
            float Cooldown = Attacks[Index] != null ? Attacks[Index].Cooldown : 0f;
            if (Cooldown <= 0f)
            {
                return;
            }

            S.SetReadyTime(Index, Now + Cooldown);
        }

        internal static bool IsChainHead(IReadOnlyList<IBossAttackOption> Attacks, int Index)
        {
            return Attacks != null && Index >= 0 && Index + 1 < Attacks.Count && Attacks[Index] != null && Attacks[Index].bChainsToNext && Attacks[Index + 1] != null;
        }

        internal static float RollInterval(BossRuleState S, FBossRuleConfig Cfg, float Random01)
        {
            float Min = Cfg.AttackIntervalMin;
            float Max = Cfg.AttackIntervalMax;
            FBossPhaseConfig Phase = GetCurrentPhase(S, Cfg);
            if (Phase != null && Phase.AttackIntervalMax > 0f)
            {
                Min = Phase.AttackIntervalMin;
                Max = Phase.AttackIntervalMax;
            }

            return Min + (Max - Min) * Clamp01(Random01);
        }

        public static float GetDistanceWeight(IBossAttackOption Option, float Distance)
        {
            IReadOnlyList<FBossBandWeight> Bands = Option.BandWeights;
            if (Bands == null || Bands.Count == 0)
            {
                return Option.Weight > 0f && Distance >= Option.MinRange && Distance <= Option.MaxRange ? Option.Weight : 0f;
            }

            for (int I = 0; I < Bands.Count; I++)
            {
                if (Distance >= Bands[I].MinRange && Distance <= Bands[I].MaxRange)
                {
                    return Bands[I].Weight > 0f ? Bands[I].Weight : 0f;
                }
            }

            return 0f;
        }

        internal static bool IsKind(IReadOnlyList<IBossAttackOption> Attacks, int Index, EBossActionKind Kind)
        {
            return Index >= 0 && Index < Attacks.Count && Attacks[Index] != null && Attacks[Index].Kind == Kind;
        }
    }
}
