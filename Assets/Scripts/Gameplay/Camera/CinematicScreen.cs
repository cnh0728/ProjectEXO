using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-073: 컷씬 화면 상태 (이 피어) — 레터박스를 넣고 HUD를 숨겨야 하는가.
    /// 네트워크를 모른다. 컷씬을 재생하는 쪽이 <see cref="Begin"/>·<see cref="End"/>로 알리고(건 쪽이 반드시 푼다 — 횟수로 센다),
    /// 화면을 그리는 쪽(전투 HUD·레터박스·임시 디버그 창)이 <see cref="bActive"/>를 읽는다. <see cref="GameplayInputLock"/>과 같은 방식이다.
    /// </summary>
    public static class CinematicScreen
    {
        private static readonly FCinematicScreenConfig FallbackConfig = new FCinematicScreenConfig();
        private static int Count;
        private static FCinematicScreenConfig Current;

        /// <summary>컷씬 화면인가 — 레터박스를 넣고 HUD를 숨긴다.</summary>
        public static bool bActive => Count > 0;

        /// <summary>가장 최근에 시작한 컷씬의 화면 수치. 꺼진 뒤에도 남아 띠가 빠져나가는 시간에 쓴다.</summary>
        public static FCinematicScreenConfig Config => Current ?? FallbackConfig;

        public static void Begin(FCinematicScreenConfig InConfig)
        {
            if (InConfig != null)
            {
                Current = InConfig;
            }

            Count++;
        }

        public static void End()
        {
            if (Count > 0)
            {
                Count--;
            }
        }

        /// <summary>플레이 시작 때 초기화 (도메인 리로드를 끈 에디터에서도 이전 플레이의 상태가 남지 않게).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Count = 0;
            Current = null;
        }
    }
}
