namespace ProjectEXO.Combat.Core
{
    public static class KoreanParticle
    {
        private const char HangulFirst = '가';
        private const char HangulLast = '힣';

        // 을/를: last Hangul syllable with a final consonant takes 을. Non-Hangul endings (digits, Latin) cannot be judged, so both are shown.
        public static string Object(string Word)
        {
            if (string.IsNullOrEmpty(Word)) return "을(를)";
            char Last = Word[Word.Length - 1];
            if (Last < HangulFirst || Last > HangulLast) return "을(를)";
            return (Last - HangulFirst) % 28 != 0 ? "을" : "를";
        }
    }
}
