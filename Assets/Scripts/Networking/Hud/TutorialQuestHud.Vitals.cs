using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // TUT00: 체력(주머니 끈)과 기력(노란 원)이 어디에 보이는지 알려 준다.
    public sealed partial class TutorialQuestHud
    {
        private float VitalsElapsed;
        private float VitalsLastStamina;
        private bool bHealthDemoPlayed;

        private void ResetVitals()
        {
            VitalsElapsed = 0f;
            VitalsLastStamina = 0f;
            bHealthDemoPlayed = false;
        }

        private void TickVitals()
        {
            switch (Tracker.CurrentCondition)
            {
                case ETutorialCondition.HealthShown:
                    // 컷씬이나 메뉴로 창이 가려진 동안은 읽는 시간으로 치지 않는다
                    if (!HudCanvas.enabled) return;
                    VitalsElapsed += Time.unscaledDeltaTime;
                    if (!bHealthDemoPlayed && VitalsElapsed >= Data.HealthDemoDelay)
                    {
                        bHealthDemoPlayed = true;
                        BoundPlayer.PlayHealthDemo(Data.HealthDemoRatio, Data.HealthDemoSeconds);
                    }

                    if (VitalsElapsed >= Data.HealthReadSeconds) Report(ETutorialCondition.HealthShown);
                    break;
                case ETutorialCondition.StaminaSpent:
                    // 앞 단계에서 쓴 기력이 덜 찼을 수 있어 "가득 차지 않음"이 아니라 줄어드는 순간을 본다
                    float Stamina = BoundPlayer.StaminaRatio;
                    if (Stamina < VitalsLastStamina) Report(ETutorialCondition.StaminaSpent);
                    VitalsLastStamina = Stamina;
                    break;
            }
        }
    }
}
