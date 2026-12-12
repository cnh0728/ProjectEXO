using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // 엔딩에서 형제가 따로따로 걷게 하는 흔들림 (DEC-205). 시간만으로 계산해 두 사람 화면이 같다.
    [Serializable]
    public struct FEndingWalk
    {
        [Tooltip("걷기 동작 한 바퀴(두 걸음)에 나아가는 거리(m). 걸은 거리로 동작을 돌려 발이 미끄러지지 않는다.")]
        [Min(0.1f)] public float StrideMeters;

        [Header("걸음 빠르기")]
        [Tooltip("고르게 걸을 때보다 앞서거나 뒤처지는 거리(m).")]
        [Min(0f)] public float PaceMeters;
        [Tooltip("빠르기가 바뀌는 잦기(초당).")]
        [Min(0f)] public float PaceFrequency;

        [Header("몸 흔들림")]
        [Min(0f)] public float SwayMeters;
        [Min(0f)] public float SwayDegrees;
        [Min(0f)] public float SwayFrequency;

        [Header("형·아우 (같은 값이면 똑같이 걷는다)")]
        public float ElderSeed;
        public float YoungerSeed;
        [Range(0f, 1f)] public float ElderPhase;
        [Range(0f, 1f)] public float YoungerPhase;

        [Header("발소리")]
        [Tooltip("동작에서 발이 땅에 닿는 순간(0~1).")]
        public float[] FootContacts;
        public AudioClip[] Footsteps;
        [Range(0f, 1f)] public float FootstepVolume;

        public float GetTravel(float Distance, float Seconds, float Elapsed, float Seed)
        {
            float T = Seconds > 0f ? Mathf.Clamp01(Elapsed / Seconds) : 1f;
            return Distance * T + PaceMeters * Wander(Elapsed * PaceFrequency, Seed);
        }

        public float GetSway(float Elapsed, float Seed) => SwayMeters * Wander(Elapsed * SwayFrequency, Seed + 31.7f);

        public float GetSwayYaw(float Elapsed, float Seed) => SwayDegrees * Wander(Elapsed * SwayFrequency, Seed + 67.3f);

        public float GetCycle(float Travel, float Phase) => Travel / Mathf.Max(StrideMeters, 0.1f) + Phase;

        public int CountContacts(float FromCycle, float ToCycle)
        {
            int Count = 0;
            for (int I = 0; FootContacts != null && I < FootContacts.Length; I++)
            {
                Count += Mathf.Max(0, Mathf.FloorToInt(ToCycle - FootContacts[I]) - Mathf.FloorToInt(FromCycle - FootContacts[I]));
            }

            return Count;
        }

        // 0에서 시작해야 컷 첫 프레임의 자리가 데이터와 같다
        private static float Wander(float X, float Seed) => (Mathf.PerlinNoise(X, Seed) - Mathf.PerlinNoise(0f, Seed)) * 2f;
    }
}
