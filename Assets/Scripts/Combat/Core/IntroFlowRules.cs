using System;

namespace ProjectEXO.Combat.Core
{
    // Host-owned per player; only ever moves forward.
    public enum EIntroProgress : byte
    {
        None = 0,
        DialogueDone = 1,
        Ready = 2,
    }

    public enum EIntroPhase : byte
    {
        None,
        Dialogue,
        DialogueWaiting,
        SajuCheck,
        ReadyWaiting,
        Done,
    }

    public enum EDialogueInputResult : byte
    {
        Ignored,
        NextLine,
        Finished,
    }

    public struct FDialogueCursor
    {
        public int Index;
        public int Count;
        public bool bFinished;
        public int LastInputFrame;
    }

    // UI 명세서 5·6장 도입 대화·사주 확인 규칙 (DEC-166).
    public static class IntroFlowRules
    {
        public static readonly EFiveElement[] BarOrder =
        {
            EFiveElement.Wood, EFiveElement.Fire, EFiveElement.Earth, EFiveElement.Metal, EFiveElement.Water,
        };

        // 명세 6-4: 왼쪽부터 시주, 일주, 월주, 연주. 윗줄 천간, 아랫줄 지지.
        public static readonly ESajuPosition[] CellOrder =
        {
            ESajuPosition.HourStem, ESajuPosition.DayStem, ESajuPosition.MonthStem, ESajuPosition.YearStem,
            ESajuPosition.HourBranch, ESajuPosition.DayBranch, ESajuPosition.MonthBranch, ESajuPosition.YearBranch,
        };

        public const int DayStemCellIndex = 1;

        public static FDialogueCursor StartDialogue(int LineCount)
        {
            return new FDialogueCursor { Index = 0, Count = Math.Max(0, LineCount), bFinished = LineCount <= 0, LastInputFrame = int.MinValue };
        }

        // Click and Space in the same frame count once (명세 5-7).
        public static EDialogueInputResult Advance(ref FDialogueCursor Cursor, int Frame)
        {
            if (Cursor.bFinished || Frame == Cursor.LastInputFrame) return EDialogueInputResult.Ignored;
            Cursor.LastInputFrame = Frame;
            if (Cursor.Index + 1 < Cursor.Count)
            {
                Cursor.Index++;
                return EDialogueInputResult.NextLine;
            }

            Cursor.bFinished = true;
            return EDialogueInputResult.Finished;
        }

        public static EDialogueInputResult Skip(ref FDialogueCursor Cursor, int Frame)
        {
            if (Cursor.bFinished) return EDialogueInputResult.Ignored;
            Cursor.LastInputFrame = Frame;
            Cursor.Index = Math.Max(0, Cursor.Count - 1);
            Cursor.bFinished = true;
            return EDialogueInputResult.Finished;
        }

        // Disconnected players are no longer in the list, so the rest are not kept waiting.
        public static bool IsEveryoneAtLeast(EIntroProgress[] Progress, int Count, EIntroProgress Step)
        {
            if (Progress == null || Count <= 0) return false;
            for (int I = 0; I < Count && I < Progress.Length; I++)
            {
                if (Progress[I] < Step) return false;
            }

            return true;
        }

        // A player who arrives after a partner has already finished (reconnect) joins the run without the intro.
        public static bool ShouldSkipForLateJoin(EIntroProgress[] OtherProgress, int Count)
        {
            if (OtherProgress == null) return false;
            for (int I = 0; I < Count && I < OtherProgress.Length; I++)
            {
                if (OtherProgress[I] >= EIntroProgress.Ready) return true;
            }

            return false;
        }

        // 명세 5-1 "도입에서만": a run continued from a later checkpoint has no intro, like the tutorial.
        public static bool ShouldPlayIntro(int ActiveCheckpointIndex, int MaxIntroCheckpointIndex)
        {
            return ActiveCheckpointIndex <= MaxIntroCheckpointIndex;
        }

        public static EIntroPhase Next(EIntroPhase Phase, bool bLocalStepDone, bool bEveryoneDialogueDone, bool bEveryoneReady)
        {
            switch (Phase)
            {
                case EIntroPhase.Dialogue:
                    if (!bLocalStepDone) return Phase;
                    return bEveryoneDialogueDone ? EIntroPhase.SajuCheck : EIntroPhase.DialogueWaiting;
                case EIntroPhase.DialogueWaiting:
                    return bEveryoneDialogueDone ? EIntroPhase.SajuCheck : Phase;
                case EIntroPhase.SajuCheck:
                    if (!bLocalStepDone) return Phase;
                    return bEveryoneReady ? EIntroPhase.Done : EIntroPhase.ReadyWaiting;
                case EIntroPhase.ReadyWaiting:
                    return bEveryoneReady ? EIntroPhase.Done : Phase;
                default:
                    return Phase;
            }
        }

        // 명세 6-4: 막대 길이 = 배율 ÷ 2.81 (최대값은 데이터).
        public static float BarRatio(float Multiplier, float Max)
        {
            if (Max <= 0f || float.IsNaN(Multiplier)) return 0f;
            float Ratio = Multiplier / Max;
            return Ratio < 0f ? 0f : (Ratio > 1f ? 1f : Ratio);
        }

        // 0 → value over the fill time, eased out so the bar settles instead of stopping hard.
        public static float FillProgress(float Elapsed, float Seconds)
        {
            if (Seconds <= 0f) return 1f;
            float T = Elapsed / Seconds;
            if (T <= 0f) return 0f;
            if (T >= 1f) return 1f;
            float Inv = 1f - T;
            return 1f - Inv * Inv;
        }

        public static bool CanPressButtons(float Now, float ShownAt, float GuardSeconds, bool bTransitioning)
        {
            return !bTransitioning && Now - ShownAt >= GuardSeconds;
        }
    }
}
