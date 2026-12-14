using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    public sealed partial class TutorialQuestHud
    {
        private float StepVisibleSeconds;

        private void TickStepTimeout()
        {
            // 메뉴·컷씬으로 창이 가려진 동안은 세지 않는다
            if (Tracker.bFinished || CompleteUntil >= 0f || !HudCanvas.enabled || !Steps[Tracker.StepIndex].bAutoPass) return;
            StepVisibleSeconds += Time.unscaledDeltaTime;
            if (StepVisibleSeconds < Data.StepTimeoutSeconds) return;
            Debug.LogWarning($"[TutorialQuestHud] '{Tracker.CurrentCondition}' 단계가 {Data.StepTimeoutSeconds:F0}초 안에 끝나지 않아 넘어갑니다.", this);
            ReportFailure(Tracker.CurrentCondition, 1);
        }
    }
}
