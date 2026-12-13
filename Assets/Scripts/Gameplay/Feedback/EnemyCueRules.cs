using ProjectEXO.Combat.Core;

namespace ProjectEXO.Gameplay
{
    // 동기화되는 EEnemyState에서 연출 시점을 뽑는다. 새 네트워크 메시지 없이 각 피어가 자기 화면의 연출을 정하려는 것이다.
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
            if (Current == EEnemyState.Intro) return EEnemyCue.IntroStart;
            if (Previous == EEnemyState.Groggy) return EEnemyCue.GroggyExit;
            if (Previous == EEnemyState.PhaseChange) return EEnemyCue.PhaseChangeEnd;
            // 컷씬을 거쳤으면 컷씬이 끝나는 순간이 전투 시작이다 (컷씬이 없거나 재도전이면 대기 → 전투)
            if (Previous == EEnemyState.PreFight || Previous == EEnemyState.Intro) return EEnemyCue.FightStart;
            return EEnemyCue.None;
        }

        // 페이즈 번호는 클라이언트에 동기화되지 않으므로 상태 값의 흐름으로 각 피어가 스스로 판단한다.
        // shortcut: 전환이 끝난 뒤에 접속한 피어는 false로 시작한다 — 2명이 모여야 전투가 시작되는 지금 구조에서는 해당 경우가 없다.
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
                // 전투 전 연출(달빛·가면·꽃잎)은 진입 컷씬 동안에도 켜 둔다
                case EEnemySustain.PreFight: return State == EEnemyState.PreFight || State == EEnemyState.Intro;
                case EEnemySustain.Intro: return State == EEnemyState.Intro;
                case EEnemySustain.PreFightOnly: return State == EEnemyState.PreFight;
                case EEnemySustain.Engaged: return IsEngaged(State);
                // 컷씬에서 전투로 넘어갈 때 음악이 끊기지 않게 한 줄로 묶는다
                case EEnemySustain.IntroAndEngaged: return State == EEnemyState.Intro || IsEngaged(State);
                case EEnemySustain.Groggy: return State == EEnemyState.Groggy;
                case EEnemySustain.PhaseChange: return State == EEnemyState.PhaseChange;
                case EEnemySustain.Enraged: return bEnraged && IsEngaged(State);
                // 바뀐 외형은 쓰러져도 남고 재도전(대기)에서만 돌아간다. 전환 중과 이후를 한 줄로 묶어 둘 사이에 원래 모습이 비치지 않는다.
                case EEnemySustain.PhaseTwoLook: return State == EEnemyState.PhaseChange || (bEnraged && State != EEnemyState.PreFight && State != EEnemyState.Intro);
                default: return false;
            }
        }

        // 큐로 일찍 끈 유지 줄(EndOnCue)은 전투 전 대기로 돌아가야 다시 켤 수 있다. 컷씬이 끝나 전투로 넘어갈 때 풀면 벗은 가면이 다시 씌워진다.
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
