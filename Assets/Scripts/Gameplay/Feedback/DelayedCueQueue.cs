using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>예약된 연출 큐 하나.</summary>
    public struct FDelayedCue
    {
        public EFeedbackCue Cue;
        /// <summary>재생할 시각(초). 호출자가 넘긴 시계 기준.</summary>
        public float DueTime;
        public Vector3 Position;
        /// <summary>true면 재생 시 CueTriggered를 올려 다른 피어에 전파한다.</summary>
        public bool bReplicate;
    }

    /// <summary>
    /// [2026-11-02 추가] 지연 재생 큐 (순수 C#, 고정 용량, 할당 없음). "n초 뒤에 이 연출"을 코드에서 예약할 때 쓴다.
    /// 애니메이션 이벤트가 없는 동작(코드 타이밍)에 anim notify처럼 쓰는 용도. 순서는 보장하지 않고 시각이 된 것부터 꺼낸다.
    /// </summary>
    public sealed class DelayedCueQueue
    {
        private readonly FDelayedCue[] Items;
        private int Count;

        public DelayedCueQueue(int Capacity = 8)
        {
            Items = new FDelayedCue[Capacity > 0 ? Capacity : 1];
        }

        public int PendingCount => Count;
        public int Capacity => Items.Length;

        /// <summary>가득 차면 false (가장 오래된 것을 밀어내지 않는다 — 연출은 빠져도 되지만 예측 가능해야 한다).</summary>
        public bool TryAdd(in FDelayedCue Item)
        {
            if (Count >= Items.Length)
            {
                return false;
            }

            Items[Count++] = Item;
            return true;
        }

        /// <summary>시각이 된 항목을 하나 꺼낸다. 여러 개면 가장 이른 것부터.</summary>
        public bool TryPopDue(float Now, out FDelayedCue Item)
        {
            int Best = -1;
            for (int I = 0; I < Count; I++)
            {
                if (Items[I].DueTime <= Now && (Best < 0 || Items[I].DueTime < Items[Best].DueTime))
                {
                    Best = I;
                }
            }

            if (Best < 0)
            {
                Item = default;
                return false;
            }

            Item = Items[Best];
            Items[Best] = Items[--Count];
            Items[Count] = default;
            return true;
        }

        public void Clear()
        {
            for (int I = 0; I < Count; I++) Items[I] = default;
            Count = 0;
        }
    }
}
