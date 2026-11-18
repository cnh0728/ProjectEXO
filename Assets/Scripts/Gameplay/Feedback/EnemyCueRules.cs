using ProjectEXO.Combat.Core;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 상태 값(모든 피어에 동기화되는 EEnemyState)에서 연출 시점을 뽑는 규칙. 순수 함수라 EditMode로 검증한다.
    /// 새 네트워크 메시지 없이 각 피어가 자기 화면의 연출을 스스로 정하기 위한 것이다 — 게임 규칙에는 영향이 없다.
    /// </summary>
    public static class EnemyCueRules
    {
        /// <summary>상태가 Previous → Current로 바뀔 때 한 번 터지는 연출. 해당 없으면 None.</summary>
        public static EEnemyCue GetTransitionCue(EEnemyState Previous, EEnemyState Current)
        {
            if (Previous == Current)
            {
                return EEnemyCue.None;
            }

            if (Current == EEnemyState.Dead) return EEnemyCue.Death;
            if (Current == EEnemyState.Groggy) return EEnemyCue.GroggyEnter;
            if (Current == EEnemyState.PhaseChange) return EEnemyCue.PhaseChangeStart;
            if (Current == EEnemyState.PreFight) return EEnemyCue.None; // 재도전으로 대기 상태에 돌아감 — 터지는 연출 없음
            if (Previous == EEnemyState.Groggy) return EEnemyCue.GroggyExit;
            if (Previous == EEnemyState.PhaseChange) return EEnemyCue.PhaseChangeEnd;
            if (Previous == EEnemyState.PreFight) return EEnemyCue.FightStart;
            return EEnemyCue.None;
        }

        /// <summary>
        /// 페이즈 전환을 마친 뒤인지(Enraged). 페이즈 번호는 클라이언트에 동기화되지 않으므로 상태 값의 흐름으로 각 피어가 스스로 판단한다.
        /// shortcut: 전환이 끝난 뒤에 접속한 피어는 false로 시작한다 — 2명이 모여야 전투가 시작되는 지금 구조에서는 해당 경우가 없다.
        /// </summary>
        public static bool UpdateEnraged(bool bWasEnraged, EEnemyState Previous, EEnemyState Current)
        {
            if (Current == EEnemyState.PreFight)
            {
                return false; // 재도전: 페이즈 1부터
            }

            if (Previous == EEnemyState.PhaseChange && Current != EEnemyState.Dead)
            {
                return true;
            }

            return bWasEnraged;
        }

        /// <summary>유지 연출을 지금 켜 둘지.</summary>
        public static bool IsSustainActive(EEnemySustain Sustain, EEnemyState State, bool bEnraged)
        {
            switch (Sustain)
            {
                case EEnemySustain.PreFight: return State == EEnemyState.PreFight;
                case EEnemySustain.Engaged: return IsEngaged(State);
                case EEnemySustain.Groggy: return State == EEnemyState.Groggy;
                case EEnemySustain.PhaseChange: return State == EEnemyState.PhaseChange;
                case EEnemySustain.Enraged: return bEnraged && IsEngaged(State);
                default: return false;
            }
        }

        private static bool IsEngaged(EEnemyState State)
        {
            return State != EEnemyState.PreFight && State != EEnemyState.Dead
                && State != EEnemyState.Patrol && State != EEnemyState.Alert && State != EEnemyState.Bowing;
        }
    }
}
