using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-071: 컷씬 동안 이 피어의 플레이어 조작을 막는 잠금 (네트워크를 모른다 — 각 피어가 자기 화면의 컷씬에 맞춰 스스로 건다).
    /// 잠근 쪽이 반드시 풀어야 하므로 횟수로 센다. <see cref="PlayerInputReader"/>가 잠긴 동안 모든 조작 입력을 0으로 돌려주고,
    /// 잠긴 동안 건너뛰기 키가 눌리면 <see cref="SkipPressed"/>를 낸다.
    /// </summary>
    public static class GameplayInputLock
    {
        private static int Count;
        private static int LockedFrame = -100;

        public static bool bLocked => Count > 0;

        /// <summary>잠금이 걸린 직후(그 프레임과 다음 프레임)인지 — 누르고 있던 공격(충전)을 놓은 것으로 처리하는 데 쓴다.</summary>
        public static bool bJustLocked => Count > 0 && Time.frameCount - LockedFrame <= 1;

        /// <summary>잠긴 동안 건너뛰기 키가 눌렸다 (이 피어의 플레이어).</summary>
        public static event Action SkipPressed;

        // [2026-11-18 추가] DEC-074: 잠금 직후 걷던 입력을 서서히 줄이는 시간(초) — 뚝 멈추지 않고 한두 걸음 느려지며 멈춘다 (개발자 지시 "걸어가다가 멈추는 느낌")
        private static float CoastSeconds;
        private static float LockedTime;

        public static void Acquire()
        {
            Acquire(0f);
        }

        /// <summary>[2026-11-18 추가] DEC-074: 잠그되, 처음 <paramref name="InCoastSeconds"/>초 동안은 걷던 이동 입력을 서서히 줄여 넘긴다 (0 = 즉시 멈춤).</summary>
        public static void Acquire(float InCoastSeconds)
        {
            if (Count == 0)
            {
                LockedFrame = Time.frameCount;
                LockedTime = Time.time;
                CoastSeconds = Mathf.Max(0f, InCoastSeconds);
            }

            Count++;
        }

        /// <summary>[2026-11-18 추가] DEC-074: 잠긴 동안 걷던 이동 입력에 곱할 배율 (1 → 0, 부드럽게). 잠기지 않았거나 시간이 지나면 0.</summary>
        public static float CoastScale
        {
            get
            {
                if (Count == 0 || CoastSeconds <= 0f)
                {
                    return 0f;
                }

                float T = Mathf.Clamp01((Time.time - LockedTime) / CoastSeconds);
                return 1f - T * T * (3f - 2f * T);
            }
        }

        public static void Release()
        {
            if (Count > 0)
            {
                Count--;
            }
        }

        public static void RaiseSkipPressed()
        {
            SkipPressed?.Invoke();
        }

        /// <summary>플레이 시작 때 초기화 (도메인 리로드를 끈 에디터에서도 이전 플레이의 잠금이 남지 않게).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Count = 0;
            LockedFrame = -100;
            CoastSeconds = 0f; // [2026-11-18 추가]
            LockedTime = 0f;
            SkipPressed = null;
        }
    }
}
