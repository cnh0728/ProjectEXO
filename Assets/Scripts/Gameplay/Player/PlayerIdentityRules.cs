using System.Collections.Generic;
using System.Text;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-02 추가] 플레이어 슬롯 번호·닉네임 규칙 (DEC-022). 순수 C#, 네트워크·엔진을 모른다. EditMode 테스트 대상.
    /// 호스트가 <c>NetworkPlayer</c>에서 호출해 슬롯을 배정하고 닉네임을 확정한다. 클라이언트는 결정하지 않는다.
    /// 지금은 로비 입력이 없어 요청 닉네임이 항상 비어 있고 자동 이름 <c>Player {슬롯}</c>이 나온다.
    /// 향후 로비 입력은 같은 <see cref="ResolveNickname"/>를 거치므로 HUD·표시 코드는 바뀌지 않는다.
    /// </summary>
    public static class PlayerIdentityRules
    {
        /// <summary>닉네임 최대 글자 수 (문자 단위).</summary>
        public const int MaxNicknameLength = 16;
        /// <summary>동기화 컨테이너(FixedString64Bytes)에 들어갈 수 있는 UTF-8 바이트 상한.</summary>
        public const int MaxNicknameUtf8Bytes = 61;
        public const string DefaultNicknamePrefix = "Player ";

        /// <summary>1부터 시작해 사용 중이지 않은 가장 작은 슬롯 번호. 퇴장으로 비면 재접속 시 그 번호를 다시 쓴다 (중복 방지).</summary>
        public static int FindLowestFreeSlot(IReadOnlyList<int> UsedSlots)
        {
            int Slot = 1;
            while (Contains(UsedSlots, Slot))
            {
                Slot++;
            }

            return Slot;
        }

        public static string MakeDefaultNickname(int Slot)
        {
            return DefaultNicknamePrefix + Slot;
        }

        /// <summary>
        /// 요청 닉네임을 검증해 확정한다. 앞뒤 공백 제거 후 1~<see cref="MaxNicknameLength"/>자, UTF-8 <see cref="MaxNicknameUtf8Bytes"/>바이트 이하면 그대로,
        /// 아니면(빈 값 포함) 자동 이름. 호스트 전용 호출을 전제로 한다.
        /// </summary>
        public static string ResolveNickname(string Requested, int Slot)
        {
            return TryNormalizeNickname(Requested, out string Normalized) ? Normalized : MakeDefaultNickname(Slot);
        }

        /// <summary>요청 닉네임이 규칙을 만족하면 정규화된 값을 돌려준다. 실패하면 false.</summary>
        public static bool TryNormalizeNickname(string Requested, out string Normalized)
        {
            Normalized = null;
            if (string.IsNullOrWhiteSpace(Requested))
            {
                return false;
            }

            string Trimmed = Requested.Trim();
            if (Trimmed.Length > MaxNicknameLength)
            {
                return false;
            }

            // 제어 문자(줄바꿈 등)는 거부한다. 표시 깨짐·로그 주입 방지
            for (int I = 0; I < Trimmed.Length; I++)
            {
                if (char.IsControl(Trimmed[I]))
                {
                    return false;
                }
            }

            if (Encoding.UTF8.GetByteCount(Trimmed) > MaxNicknameUtf8Bytes)
            {
                return false;
            }

            Normalized = Trimmed;
            return true;
        }

        private static bool Contains(IReadOnlyList<int> List, int Value)
        {
            if (List == null)
            {
                return false;
            }

            for (int I = 0; I < List.Count; I++)
            {
                if (List[I] == Value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
