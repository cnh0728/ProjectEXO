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

        public static void Begin(FCinematicScreenConfig InConfig)
        {
            if (InConfig != null)
            {
                Current = InConfig;
            }

            Count++;
            if (Count == 1)
            {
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
                    ActiveChanged?.Invoke(false);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Count = 0;
            Current = null;
            ActiveChanged = null;
        }
    }
}
