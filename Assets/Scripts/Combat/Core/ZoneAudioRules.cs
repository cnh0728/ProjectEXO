using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FZoneAudioReaction
    {
        public bool bLouderAfterDoorOpens;
        public float DoorOpenVolume;
        public float DoorFadeSeconds;
        public bool bSilentInBossFight;
        public float BossFightFadeSeconds;
        public bool bEndsWithBoss;
        public float BossEndFadeSeconds;
    }

    // 구역 소리의 목표 볼륨과 페이드. 문·보스 신호를 어디서 읽는지는 모른다.
    public static class ZoneAudioRules
    {
        // 등장 연출부터 전투곡이 나오므로 연출도 전투로 친다.
        public static bool IsBossFight(EEnemyState State)
        {
            return State == EEnemyState.Intro || BossStageRules.GetStage(State) == EBossStage.Fighting;
        }

        public static float ResolveVolume(in FZoneAudioReaction Reaction, float Volume, float FadeSeconds, bool bDoorOpened, bool bBossFight, bool bBossDefeated, out float ReactionFade)
        {
            if (Reaction.bEndsWithBoss && bBossDefeated)
            {
                ReactionFade = Reaction.BossEndFadeSeconds;
                return 0f;
            }

            if (Reaction.bSilentInBossFight && bBossFight)
            {
                ReactionFade = Reaction.BossFightFadeSeconds;
                return 0f;
            }

            if (Reaction.bLouderAfterDoorOpens && bDoorOpened)
            {
                ReactionFade = Reaction.DoorFadeSeconds;
                return Reaction.DoorOpenVolume;
            }

            ReactionFade = FadeSeconds;
            return Volume;
        }

        // 초당 변화량. 되돌아갈 때는 이전 목표와의 폭으로 나눠 남은 비율만큼만 걸린다.
        public static float FadeSpeed(float Current, float PreviousTarget, float Target, float Seconds)
        {
            if (Seconds <= 0f) return float.PositiveInfinity;
            return Math.Max(Math.Abs(Target - PreviousTarget), Math.Abs(Target - Current)) / Seconds;
        }

        public static float StepVolume(float Current, float Target, float Speed, float DeltaTime)
        {
            float Distance = Target - Current;
            if (float.IsInfinity(Speed) || Math.Abs(Distance) <= Speed * DeltaTime) return Target;
            return Current + Math.Sign(Distance) * Speed * DeltaTime;
        }
    }
}
