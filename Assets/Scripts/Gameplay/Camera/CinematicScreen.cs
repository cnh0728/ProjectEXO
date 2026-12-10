using System;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class CinematicScreen
    {
        private static readonly FCinematicScreenConfig FallbackConfig = new FCinematicScreenConfig();
        private static int Count;
        private static FCinematicScreenConfig Current;

        public static event Action<bool> ActiveChanged;

        public static bool bActive => Count > 0;

        public static FCinematicScreenConfig Config => Current ?? FallbackConfig;

        // 건너뛰기를 누른 사람 수 / 접속한 사람 수 (호스트가 알려 준 값)
        public static int SkipVotes { get; private set; }
        public static int SkipNeeded { get; private set; }
        // A cutscene each player skips alone (boss finisher) shows the skip hint without votes.
        public static bool bLocalSkip { get; private set; }

        public static void Begin(FCinematicScreenConfig InConfig)
        {
            if (InConfig != null)
            {
                Current = InConfig;
            }

            Count++;
            if (Count == 1)
            {
                ClearSkipVotes();
                ActiveChanged?.Invoke(true);
            }
        }

        public static void End()
        {
            if (Count > 0)
            {
                Count--;
                if (Count == 0)
                {
                    ClearSkipVotes();
                    ActiveChanged?.Invoke(false);
                }
            }
        }

        public static void SetSkipVotes(int Votes, int Needed)
        {
            SkipVotes = Mathf.Max(0, Votes);
            SkipNeeded = Mathf.Max(0, Needed);
        }

        public static void SetLocalSkip(bool bValue)
        {
            bLocalSkip = bValue;
        }

        private static void ClearSkipVotes()
        {
            SkipVotes = 0;
            SkipNeeded = 0;
            bLocalSkip = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Count = 0;
            Current = null;
            ActiveChanged = null;
            ClearSkipVotes();
        }
    }
}
