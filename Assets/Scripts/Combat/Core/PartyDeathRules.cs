namespace ProjectEXO.Combat.Core
{
    public enum EDeathScreen : byte
    {
        None,
        Death,
        Spectate,
        WipePending,
        Wipe,
    }

    // 사망·관전·전멸 판정 (UI 명세서 12·13장). 판정은 호스트, 표시는 각 클라이언트.
    public static class PartyDeathRules
    {
        public static bool IsPartyWiped(int AliveCount, int TotalCount)
        {
            return TotalCount > 0 && AliveCount <= 0;
        }

        public static byte SlotBit(int Slot)
        {
            return Slot >= 0 && Slot < 8 ? (byte)(1 << Slot) : (byte)0;
        }

        public static byte MarkReady(byte Mask, int Slot)
        {
            return (byte)(Mask | SlotBit(Slot));
        }

        public static bool IsReady(byte Mask, int Slot)
        {
            byte Bit = SlotBit(Slot);
            return Bit != 0 && (Mask & Bit) != 0;
        }

        // 슬롯 번호로 센다: 동료가 나가 남은 사람의 목록 순서가 바뀌어도 누른 기록이 어긋나지 않게.
        public static bool AreAllReady(byte Mask, byte RequiredMask)
        {
            return RequiredMask != 0 && (Mask & RequiredMask) == RequiredMask;
        }

        // 버튼은 전멸 화면이 뜬 뒤에만 보이므로 그 전 요청은 버린다.
        public static bool CanAcceptReady(double Now, double WipeShowAt)
        {
            return WipeShowAt >= 0.0 && Now >= WipeShowAt;
        }

        public static EDeathScreen ResolveScreen(bool bLocalDead, float LocalDeadSeconds, float FallSeconds, bool bWipeDeclared, bool bWipeShown, bool bSpectating)
        {
            if (!bLocalDead) return EDeathScreen.None;
            if (bWipeShown) return EDeathScreen.Wipe;
            bool bFallen = LocalDeadSeconds >= FallSeconds;
            if (bWipeDeclared) return bFallen ? EDeathScreen.WipePending : EDeathScreen.None;
            if (!bFallen) return EDeathScreen.None;
            return bSpectating ? EDeathScreen.Spectate : EDeathScreen.Death;
        }
    }

    public static class ScreenFade
    {
        // 처음 Fade초 동안 나타나고 Total초에 다 사라진다.
        public static float Alpha(float Elapsed, float Total, float Fade)
        {
            if (Elapsed < 0f || Elapsed >= Total) return 0f;
            if (Fade <= 0f) return 1f;
            float In = Elapsed / Fade;
            float Out = (Total - Elapsed) / Fade;
            float Result = In < Out ? In : Out;
            return Result > 1f ? 1f : Result;
        }

        public static float Toward(float Current, float Target, float DeltaTime, float Seconds)
        {
            if (Seconds <= 0f) return Target;
            float Step = DeltaTime / Seconds;
            if (Current < Target) return Current + Step > Target ? Target : Current + Step;
            return Current - Step < Target ? Target : Current - Step;
        }
    }

    // 관전 화면에 동료 기력을 그리려고 소유자가 1바이트로 보낸다 (UI 명세서 12-5).
    public static class StaminaSyncRules
    {
        public static byte Quantize(float Ratio)
        {
            if (!(Ratio > 0f)) return 0;
            if (Ratio >= 1f) return 255;
            return (byte)(Ratio * 255f + 0.5f);
        }

        public static float Dequantize(byte Value)
        {
            return Value / 255f;
        }

        public static bool ShouldSend(byte LastSent, byte Current, float Threshold)
        {
            if (Current == LastSent) return false;
            // 비었을 때와 가득 찼을 때는 작은 차이라도 정확히 맞춘다.
            if (Current == 0 || Current == 255) return true;
            int Diff = Current > LastSent ? Current - LastSent : LastSent - Current;
            return Diff >= Threshold * 255f;
        }
    }
}
