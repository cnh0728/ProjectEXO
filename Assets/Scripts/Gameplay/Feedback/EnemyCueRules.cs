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
            if (Current == EEnemyState.Intro) return EEnemyCue.IntroStart; // [2026-11-18 추가] DEC-071: 진입 컷씬 시작
            if (Previous == EEnemyState.Groggy) return EEnemyCue.GroggyExit;
            if (Previous == EEnemyState.PhaseChange) return EEnemyCue.PhaseChangeEnd;
            // [2026-11-18 변경] DEC-071: 컷씬을 거쳤으면 컷씬이 끝나는 순간이 전투 시작이다 (컷씬이 없거나 재도전이면 대기 → 전투)
            if (Previous == EEnemyState.PreFight || Previous == EEnemyState.Intro) return EEnemyCue.FightStart;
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
                // [2026-11-18 변경] DEC-071: 전투 전 연출(달빛·가면·꽃잎)은 진입 컷씬 동안에도 켜 둔다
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

        /// <summary>
        /// [2026-11-18 추가] DEC-074: 큐로 일찍 끈 유지 줄(EndOnCue)을 다시 켤 수 있게 되는 상태 — 전투 전 대기로 돌아갔을 때(재도전·컷씬 중 리셋).
        /// 컷씬이 끝나 전투로 넘어갈 때는 풀지 않는다 (벗은 가면이 다시 씌워지지 않게).
        /// </summary>
        public static bool ClearsEndedSustains(EEnemyState Current)
        {
            return Current == EEnemyState.PreFight;
        }

        private static bool IsEngaged(EEnemyState State)
        {
            return State != EEnemyState.PreFight && State != EEnemyState.Intro && State != EEnemyState.Dead
                && State != EEnemyState.Patrol && State != EEnemyState.Alert && State != EEnemyState.Bowing;
        }
    }
}
