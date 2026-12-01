using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public sealed class FBossIntroStep
    {
        public string Note;
        public float StartTime;
        public float Duration = 1f;
        public EEnemyCue Cue = EEnemyCue.None;
    }

    [Serializable]
    public sealed class FBossIntroConfig
    {
        public FBossIntroStep[] Steps = Array.Empty<FBossIntroStep>();
        // 진입 순간 누르고 있던 키로 넘어가는 것을 막는다
        public float SkipAllowedAfter = 0.5f;
        // 재도전 때 이 단계부터 다시 재생. -1 = 재도전은 컷씬 없이 바로 전투
        public int RetryStartStep = -1;
    }

    // 호스트 소유. 재도전으로 초기화해도 bPlayedOnce는 남는다
    public sealed class BossIntroState
    {
        public bool bRunning;
        public bool bPlayedOnce;
        // 재도전으로 중간 단계부터 시작하면 그만큼 앞당겨진다
        public float StartTime;
        public float StartOffset;
    }

    public static class BossIntroRules
    {
        public static float GetTotalDuration(FBossIntroConfig Cfg)
        {
            float Total = 0f;
            for (int I = 0; Cfg != null && Cfg.Steps != null && I < Cfg.Steps.Length; I++)
            {
                FBossIntroStep Step = Cfg.Steps[I];
                if (Step != null)
                {
                    float End = Step.StartTime + Math.Max(0f, Step.Duration);
                    if (End > Total) Total = End;
                }
            }

            return Total;
        }

        public static bool TryBegin(BossIntroState S, FBossIntroConfig Cfg, float Now)
        {
            if (S.bRunning || GetTotalDuration(Cfg) <= 0f)
            {
                return false;
            }

            float Offset = 0f;
            if (S.bPlayedOnce)
            {
                Offset = GetRetryOffset(Cfg);
                if (Offset < 0f)
                {
                    return false;
                }
            }

            S.bRunning = true;
            S.bPlayedOnce = true;
            S.StartOffset = Offset;
            S.StartTime = Now - Offset;
            return true;
        }

        public static float GetRetryOffset(FBossIntroConfig Cfg)
        {
            if (Cfg == null || Cfg.Steps == null || Cfg.RetryStartStep < 0 || Cfg.RetryStartStep >= Cfg.Steps.Length || Cfg.Steps[Cfg.RetryStartStep] == null)
            {
                return -1f;
            }

            return Cfg.Steps[Cfg.RetryStartStep].StartTime;
        }

        // 재도전으로 중간부터 시작해도 0부터 센다
        public static float GetSinceBegin(BossIntroState S, float Now)
        {
            return Now - S.StartTime - S.StartOffset;
        }

        public static bool CanSkip(BossIntroState S, FBossIntroConfig Cfg, float Now)
        {
            return S.bRunning && GetSinceBegin(S, Now) >= Math.Max(0f, Cfg.SkipAllowedAfter);
        }

        // 접속한 플레이어 전원이 눌러야 건너뛴다. 혼자 접속한 디버그 플레이는 1명이 전원이다
        public static bool IsSkipAgreed(int Votes, int ConnectedPlayers)
        {
            return Votes > 0 && Votes >= ConnectedPlayers;
        }

        public static bool Tick(BossIntroState S, FBossIntroConfig Cfg, float Now, bool bSkipRequested)
        {
            if (!S.bRunning)
            {
                return false;
            }

            bool bTimeUp = Now - S.StartTime >= GetTotalDuration(Cfg);
            if (bTimeUp || (bSkipRequested && CanSkip(S, Cfg, Now)))
            {
                S.bRunning = false;
                return true;
            }

            return false;
        }

        public static void Cancel(BossIntroState S)
        {
            S.bRunning = false;
        }

        // 처음 틱은 Previous에 음수를 넘겨 0초 단계도 잡는다
        public static bool HasStepStarted(FBossIntroStep Step, float PreviousElapsed, float CurrentElapsed)
        {
            return Step != null && Step.StartTime > PreviousElapsed && Step.StartTime <= CurrentElapsed;
        }

        // 경과 시간까지 시작한 단계 수 (단계는 시작 시각 순서)
        public static int CountStartedSteps(FBossIntroConfig Cfg, float Elapsed)
        {
            int Count = 0;
            for (int I = 0; Cfg != null && Cfg.Steps != null && I < Cfg.Steps.Length; I++)
            {
                if (Cfg.Steps[I] != null && Cfg.Steps[I].StartTime <= Elapsed) Count = I + 1;
            }

            return Count;
        }

        public static bool Validate(FBossIntroConfig Cfg, out string Error)
        {
            Error = null;
            if (Cfg == null || Cfg.Steps == null)
            {
                Error = "설정이 비어 있다";
                return false;
            }

            float Previous = 0f;
            for (int I = 0; I < Cfg.Steps.Length; I++)
            {
                FBossIntroStep Step = Cfg.Steps[I];
                if (Step == null) { Error = $"단계 {I}: 비어 있다"; return false; }
                if (Step.StartTime < 0f) { Error = $"단계 {I}: 시작 시각이 음수"; return false; }
                if (Step.Duration <= 0f) { Error = $"단계 {I}: 길이가 0 이하"; return false; }
                if (Step.StartTime < Previous) { Error = $"단계 {I}: 앞 단계보다 먼저 시작한다 (시작 시각 순서로 적는다)"; return false; }
                Previous = Step.StartTime;
            }

            if (Cfg.SkipAllowedAfter < 0f) { Error = "건너뛰기 허용 시각이 음수"; return false; }
            if (Cfg.RetryStartStep >= Cfg.Steps.Length) { Error = "재도전 시작 단계 번호가 단계 수를 넘는다"; return false; }
            return true;
        }
    }
}
