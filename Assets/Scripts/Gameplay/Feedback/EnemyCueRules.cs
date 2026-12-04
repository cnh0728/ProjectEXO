using ProjectEXO.Combat.Core;

namespace ProjectEXO.Gameplay
{
    public static class EnemyCueRules
    {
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
            if (Current == EEnemyState.Intro) return EEnemyCue.IntroStart; // [2026-11-18 추가] DEC-071: 진입 컷씬 시작
            if (Previous == EEnemyState.Groggy) return EEnemyCue.GroggyExit;
            if (Previous == EEnemyState.PhaseChange) return EEnemyCue.PhaseChangeEnd;
            // DEC-071: 컷씬을 거쳤으면 컷씬이 끝나는 순간이 전투 시작이다 (컷씬이 없거나 재도전이면 대기 → 전투)
            if (Previous == EEnemyState.PreFight || Previous == EEnemyState.Intro) return EEnemyCue.FightStart;
            return EEnemyCue.None;
        }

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

        public static bool IsSustainActive(EEnemySustain Sustain, EEnemyState State, bool bEnraged)
        {
            switch (Sustain)
            {
                // DEC-071: 전투 전 연출(달빛·가면·꽃잎)은 진입 컷씬 동안에도 켜 둔다
                case EEnemySustain.PreFight: return State == EEnemyState.PreFight || State == EEnemyState.Intro;
                case EEnemySustain.Intro: return State == EEnemyState.Intro;
                case EEnemySustain.PreFightOnly: return State == EEnemyState.PreFight; // [2026-11-18 추가] DEC-072: 컷씬이 시작되면 꺼진다
                case EEnemySustain.Engaged: return IsEngaged(State);
                case EEnemySustain.Groggy: return State == EEnemyState.Groggy;
                case EEnemySustain.PhaseChange: return State == EEnemyState.PhaseChange;
                case EEnemySustain.Enraged: return bEnraged && IsEngaged(State);
                default: return false;
            }
        }

        public static bool ClearsEndedSustains(EEnemyState Current)
        {
            return Current == EEnemyState.PreFight;
        }

        private static bool IsEngaged(EEnemyState State)
        {
            return State != EEnemyState.PreFight && State != EEnemyState.Intro && State != EEnemyState.Dead
                && State != EEnemyState.Patrol && State != EEnemyState.Alert && State != EEnemyState.Bowing && State != EEnemyState.Investigate;
        }
    }
}
