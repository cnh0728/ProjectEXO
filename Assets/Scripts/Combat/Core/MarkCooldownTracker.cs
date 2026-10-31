using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 플레이어별 표식 쿨타임 (Combat_Player.md §4.1·§4.4). 호스트가 세션당 하나를 가진다.
    /// 쿨타임은 표식을 새기는 순간 시작하고, 다른 플레이어의 완성·리셋과 무관하게 진행한다. 타임스탬프 비교만 쓴다 (§11-3).
    /// </summary>
    public sealed class MarkCooldownTracker
    {
        private readonly Dictionary<ulong, float> CooldownEndByPlayer = new Dictionary<ulong, float>(4);

        public bool IsOnCooldown(ulong PlayerId, float Time)
        {
            return CooldownEndByPlayer.TryGetValue(PlayerId, out float End) && Time < End;
        }

        public float GetRemaining(ulong PlayerId, float Time)
        {
            if (!CooldownEndByPlayer.TryGetValue(PlayerId, out float End))
            {
                return 0f;
            }

            float Remaining = End - Time;
            return Remaining > 0f ? Remaining : 0f;
        }

        public void Start(ulong PlayerId, float Time, float Duration)
        {
            CooldownEndByPlayer[PlayerId] = Time + (Duration > 0f ? Duration : 0f);
        }

        public void Clear()
        {
            CooldownEndByPlayer.Clear();
        }
    }
}
