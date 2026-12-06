using System;

namespace ProjectEXO.Combat.Core
{
    public struct FHudToast
    {
        public string Text;
        public int Kind;
        public float ShownAt;
        public float RefreshedAt;
    }

    // UI 명세서 8-4 알림: 최대 N개, 새 알림은 아래, 넘치면 가장 오래된 것을 즉시 뺌, 같은 문구는 합치고 시간을 다시 센다.
    public sealed class HudToastQueue
    {
        private readonly FHudToast[] Entries;

        public int Count { get; private set; }
        public int Capacity => Entries.Length;

        public HudToastQueue(int InCapacity)
        {
            Entries = new FHudToast[Math.Max(1, InCapacity)];
        }

        public FHudToast this[int Index] => Entries[Index];

        // Returns true when the visible list changed order or length (caller relayouts); a merge only refreshes the timer.
        public bool Push(string Text, int Kind, float Now)
        {
            for (int I = 0; I < Count; I++)
            {
                if (Entries[I].Kind == Kind && string.Equals(Entries[I].Text, Text, StringComparison.Ordinal))
                {
                    Entries[I].RefreshedAt = Now;
                    return false;
                }
            }

            if (Count == Entries.Length)
            {
                RemoveAt(0);
            }

            Entries[Count++] = new FHudToast { Text = Text, Kind = Kind, ShownAt = Now, RefreshedAt = Now };
            return true;
        }

        public bool Expire(float Now, float Seconds)
        {
            bool bChanged = false;
            for (int I = Count - 1; I >= 0; I--)
            {
                if (Now - Entries[I].RefreshedAt >= Seconds)
                {
                    RemoveAt(I);
                    bChanged = true;
                }
            }

            return bChanged;
        }

        public void Clear()
        {
            for (int I = 0; I < Count; I++) Entries[I] = default;
            Count = 0;
        }

        public static float Alpha(in FHudToast Toast, float Now, float Seconds, float FadeSeconds)
        {
            if (FadeSeconds <= 0f) return Now - Toast.RefreshedAt < Seconds ? 1f : 0f;
            float In = (Now - Toast.ShownAt) / FadeSeconds;
            float Out = (Seconds - (Now - Toast.RefreshedAt)) / FadeSeconds;
            float Value = Math.Min(In, Out);
            return Value < 0f ? 0f : (Value > 1f ? 1f : Value);
        }

        private void RemoveAt(int Index)
        {
            for (int I = Index; I < Count - 1; I++) Entries[I] = Entries[I + 1];
            Count--;
            Entries[Count] = default;
        }
    }
}
