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
    }

    /// <summary>[2026-11-18 추가] DEC-071: 컷씬 진행 상태 (호스트 소유). 재도전으로 초기화해도 <see cref="bPlayedOnce"/>는 남는다 — 두 번째부터는 생략.</summary>
    public sealed class BossIntroState
    {
        public bool bRunning;
        public bool bPlayedOnce;
        public float StartTime;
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

        /// <summary>컷씬을 시작한다. 단계가 없거나, 이미 진행 중이거나, 한 번 본 뒤면 false.</summary>
        public static bool TryBegin(BossIntroState S, FBossIntroConfig Cfg, float Now)
        {
            if (S.bRunning || S.bPlayedOnce || GetTotalDuration(Cfg) <= 0f)
            {
                return false;
            }

            S.bRunning = true;
            S.bPlayedOnce = true;
            S.StartTime = Now;
            return true;
        }

        /// <summary>지금 건너뛸 수 있는지.</summary>
        public static bool CanSkip(BossIntroState S, FBossIntroConfig Cfg, float Now)
        {
            return S.bRunning && Now - S.StartTime >= Math.Max(0f, Cfg.SkipAllowedAfter);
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
            return true;
        }
    }
}
