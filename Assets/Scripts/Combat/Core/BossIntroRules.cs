using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-071: 보스전 진입 컷씬의 한 단계 (멈춤·가면 벗기·정적·뒤틀림·포효·타이틀 등).
    /// 시각(초)은 컷씬 시작 기준이다. 단계가 시작될 때 낼 연출은 <see cref="Cue"/>(적 연출 데이터의 줄) — 카메라·동작은 이 단계의 시작 이벤트를 구독해서 붙인다.
    /// </summary>
    [Serializable]
    public sealed class FBossIntroStep
    {
        /// <summary>편집용 메모 (동작에 쓰지 않는다).</summary>
        public string Note;
        public float StartTime;
        public float Duration = 1f;
        /// <summary>단계가 시작될 때 한 번 내는 연출. None이면 없음.</summary>
        public EEnemyCue Cue = EEnemyCue.None;
    }

    /// <summary>[2026-11-18 추가] DEC-071: 보스전 진입 컷씬의 순서·시간. 값은 데이터 에셋(BossIntroData)에 있다.</summary>
    [Serializable]
    public sealed class FBossIntroConfig
    {
        public FBossIntroStep[] Steps = Array.Empty<FBossIntroStep>();
        /// <summary>컷씬이 시작되고 이 시간(초)이 지나야 건너뛸 수 있다 (진입 순간 누르고 있던 키로 넘어가는 것 방지).</summary>
        public float SkipAllowedAfter = 0.5f;
        /// <summary>
        /// [2026-11-18 추가] DEC-075: 재도전(한 번 본 뒤) 때 이 단계부터 다시 재생한다 (기획 "재도전 시 2단계(꺾임)부터"). -1 = 재도전은 컷씬 없이 바로 전투 (DEC-071 방식).
        /// </summary>
        public int RetryStartStep = -1;
    }

    /// <summary>[2026-11-18 추가] DEC-071: 컷씬 진행 상태 (호스트 소유). 재도전으로 초기화해도 <see cref="bPlayedOnce"/>는 남는다 — 두 번째부터는 생략.</summary>
    public sealed class BossIntroState
    {
        public bool bRunning;
        public bool bPlayedOnce;
        /// <summary>컷씬 시각 0이 되는 시각 (재도전으로 중간 단계부터 시작하면 그만큼 앞당겨진다 — 경과 시간이 그 단계의 시작 시각부터 흐른다).</summary>
        public float StartTime;
        /// <summary>[2026-11-18 추가] DEC-075: 이번 재생이 컷씬 몇 초 지점에서 시작했는가 (첫 재생 0, 재도전은 재시작 단계의 시작 시각).</summary>
        public float StartOffset;
    }

    /// <summary>
    /// [2026-11-18 추가] DEC-071: 보스전 진입 컷씬 규칙 (순수 함수 — EditMode로 검증).
    /// 흐름: 전투 전 대기 → (구역 진입) <see cref="TryBegin"/> → 컷씬 → <see cref="Tick"/>이 true(시간 종료 또는 건너뛰기) → 전투 시작.
    /// 컷씬이 없거나(단계 0개) 이미 한 번 본 뒤(재도전)면 TryBegin이 false — 호출자는 바로 전투를 시작한다.
    /// </summary>
    public static class BossIntroRules
    {
        /// <summary>컷씬 전체 길이(초) = 가장 늦게 끝나는 단계의 끝.</summary>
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

        /// <summary>
        /// 컷씬을 시작한다. 단계가 없거나 이미 진행 중이면 false. 한 번 본 뒤(재도전)에는 재시작 단계(<see cref="FBossIntroConfig.RetryStartStep"/>)가 있으면 그 단계부터, 없으면 false.
        /// [2026-11-18 변경] DEC-075: 재도전도 꺾임부터 다시 재생할 수 있다 (기획).
        /// </summary>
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

        /// <summary>[2026-11-18 추가] DEC-075: 재도전 때 시작하는 컷씬 시각(초). 재도전을 생략하는 설정이거나 단계 번호가 잘못됐으면 -1.</summary>
        public static float GetRetryOffset(FBossIntroConfig Cfg)
        {
            if (Cfg == null || Cfg.Steps == null || Cfg.RetryStartStep < 0 || Cfg.RetryStartStep >= Cfg.Steps.Length || Cfg.Steps[Cfg.RetryStartStep] == null)
            {
                return -1f;
            }

            return Cfg.Steps[Cfg.RetryStartStep].StartTime;
        }

        /// <summary>[2026-11-18 추가] DEC-075: 이번 재생을 시작하고 실제로 흐른 시간(초) — 재도전으로 중간부터 시작해도 0부터 센다.</summary>
        public static float GetSinceBegin(BossIntroState S, float Now)
        {
            return Now - S.StartTime - S.StartOffset;
        }

        /// <summary>지금 건너뛸 수 있는지. [2026-11-18 변경] DEC-075: 재도전으로 중간부터 시작해도 시작하고 나서의 시간으로 센다.</summary>
        public static bool CanSkip(BossIntroState S, FBossIntroConfig Cfg, float Now)
        {
            return S.bRunning && GetSinceBegin(S, Now) >= Math.Max(0f, Cfg.SkipAllowedAfter);
        }

        /// <summary>한 틱. 컷씬이 끝났으면(시간 종료 또는 유효한 건너뛰기 요청) true를 한 번 돌려주고 진행 상태를 끈다.</summary>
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

        /// <summary>재도전·리셋: 진행 중이던 컷씬을 끈다. 한 번 봤다는 기록은 남긴다.</summary>
        public static void Cancel(BossIntroState S)
        {
            S.bRunning = false;
        }

        /// <summary>경과 시간이 Previous → Current로 흐르는 사이에 이 단계가 시작됐는지. 처음 틱은 Previous에 음수를 넘겨 0초 단계도 잡는다.</summary>
        public static bool HasStepStarted(FBossIntroStep Step, float PreviousElapsed, float CurrentElapsed)
        {
            return Step != null && Step.StartTime > PreviousElapsed && Step.StartTime <= CurrentElapsed;
        }

        /// <summary>데이터 점검: 단계가 시작 시각 순서이고 길이가 양수인지. 문제가 있으면 false와 이유.</summary>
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
            if (Cfg.RetryStartStep >= Cfg.Steps.Length) { Error = "재도전 시작 단계 번호가 단계 수를 넘는다"; return false; } // [2026-11-18 추가] DEC-075
            return true;
        }
    }
}
