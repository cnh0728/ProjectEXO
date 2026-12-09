namespace ProjectEXO.Combat.Core
{
    public struct FIntroCutTiming
    {
        public int FirstLine;
        public int LineCount;
        public float Seconds;
        public bool bPlayAfterSkip;
    }

    // 인트로 기획안 3·8·9장: 대사 컷은 대사가 넘어갈 때까지 멈춰 있고, 대사 없는 컷은 길이만큼 재생한다. 두 화면은 같은 대사 번호를 본다.
    public static class IntroCutRules
    {
        public static bool IsCutDone(in FIntroCutTiming Cut, float Elapsed, int SharedLine, bool bSkipped)
        {
            if (bSkipped && !Cut.bPlayAfterSkip) return true;
            if (Cut.LineCount > 0) return SharedLine >= Cut.FirstLine + Cut.LineCount;
            return Elapsed >= Cut.Seconds;
        }

        // Each player sends the line it wants shown; the furthest one wins, so one press moves both screens.
        public static int ResolveSharedLine(byte[] Requested, int Count, int Local)
        {
            int Result = Local;
            for (int I = 0; Requested != null && I < Count && I < Requested.Length; I++)
            {
                if (Requested[I] > Result) Result = Requested[I];
            }

            return Result;
        }

        // Asking for the line after the shown one (not +1 on my own value) makes two presses on the same line count once.
        public static byte NextLineRequest(int ShownLine)
        {
            int Next = ShownLine + 1;
            return (byte)(Next > byte.MaxValue ? byte.MaxValue : (Next < 0 ? 0 : Next));
        }

        // Skip value = the highest scene number the player asked to skip; pressing again in the same scene cancels.
        public static byte ToggleSkip(byte Current, byte Scene)
        {
            return Current >= Scene ? (byte)(Scene - 1) : Scene;
        }

        public static bool IsEveryoneSkipping(byte[] Skip, int Count, byte Scene)
        {
            if (Skip == null || Count <= 0) return false;
            for (int I = 0; I < Count && I < Skip.Length; I++)
            {
                if (Skip[I] < Scene) return false;
            }

            return true;
        }
    }
}
