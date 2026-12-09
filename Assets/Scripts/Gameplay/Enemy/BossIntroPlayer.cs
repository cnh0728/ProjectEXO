using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BossIntroPlayer : MonoBehaviour
    {
        [SerializeField] private BossIntroData Data;
        [SerializeField] private EnemyFeedbackPlayer Feedback;
        [Tooltip("컷씬이 시작될 때 호스트가 보스를 옮겨 놓는 자리. 씬 인스턴스에서 채운다. 비우면 제자리에서 진행한다.")]
        [SerializeField] private Transform StagePoint;

        private bool bRunning;
        private bool bPlayedBefore;
        private bool bLockHeld;
        private bool bRevealRaised;
        private float StartTime;
        private float PreviousElapsed;

        public FBossIntroConfig Config => Data != null ? Data.Config : null;
        public BossIntroData IntroData => Data;
        public Transform IntroStagePoint => StagePoint;
        public bool bIsRunning => bRunning;
        public float Elapsed => bRunning ? Time.time - StartTime : 0f;

        // 전투 전에 숨는 보스가 이 피어의 컷씬에서 이미 나타났는가
        public bool bHasRevealed => bRunning && (Data == null || Elapsed >= Data.GetRevealTime());

        public int StartedStepCount => bRunning ? BossIntroRules.CountStartedSteps(Config, Elapsed) : 0;

        public event Action Started;
        public event Action<int, FBossIntroStep> StepStarted;
        public event Action<bool> Finished;
        public event Action SkipRequested;
        public event Action Revealed;

        private void Reset()
        {
            Feedback = GetComponent<EnemyFeedbackPlayer>();
        }

        private void Awake()
        {
            if (Feedback == null) Feedback = GetComponent<EnemyFeedbackPlayer>();
        }

        private void OnDisable()
        {
            SetRunning(false);
        }

        public void SetRunning(bool bRun)
        {
            if (bRun == bRunning)
            {
                return;
            }

            if (bRun)
            {
                bRunning = true;
                float Offset = bPlayedBefore ? Mathf.Max(0f, BossIntroRules.GetRetryOffset(Config)) : 0f;
                bPlayedBefore = true;
                StartTime = Time.time - Offset;
                PreviousElapsed = Offset > 0f ? Offset - 0.0001f : -1f;
                bRevealRaised = bHasRevealed;
                AcquireLock();
                Started?.Invoke();
                return;
            }

            bool bCutShort = Elapsed < BossIntroRules.GetTotalDuration(Config) - 0.05f;
            bRunning = false;
            ReleaseLock();
            Finished?.Invoke(bCutShort);
        }

        private void Update()
        {
            if (!bRunning)
            {
                return;
            }

            FBossIntroConfig Cfg = Config;
            float Now = Elapsed;
            for (int I = 0; Cfg != null && I < Cfg.Steps.Length; I++)
            {
                FBossIntroStep Step = Cfg.Steps[I];
                if (BossIntroRules.HasStepStarted(Step, PreviousElapsed, Now))
                {
                    if (Step.Cue != EEnemyCue.None && Feedback != null) Feedback.PlayCue(Step.Cue);
                    StepStarted?.Invoke(I, Step);
                }
            }

            FBossIntroBeat[] Beats = Data != null ? Data.Beats : null;
            for (int I = 0; Beats != null && I < Beats.Length; I++)
            {
                FBossIntroBeat Beat = Beats[I];
                if (Beat != null && Beat.Cue != EEnemyCue.None && Feedback != null
                    && BossIntroBeatRules.HasCrossed(Data.GetBeatTime(I), PreviousElapsed, Now))
                {
                    if (Beat.bSnap) Feedback.PlayCueAtBone(Beat.Cue, Beat.SnapBone);
                    else Feedback.PlayCue(Beat.Cue);
                }
            }

            if (!bRevealRaised && bHasRevealed)
            {
                bRevealRaised = true;
                Revealed?.Invoke();
            }

            PreviousElapsed = Now;
        }

        private void AcquireLock()
        {
            if (bLockHeld) return;
            bLockHeld = true;
            GameplayInputLock.Acquire(Data != null && Data.Presentation != null ? Data.Presentation.PlayerStopSeconds : 0f);
            GameplayInputLock.SkipPressed += OnSkipPressed;
        }

        private void ReleaseLock()
        {
            if (!bLockHeld) return;
            bLockHeld = false;
            GameplayInputLock.SkipPressed -= OnSkipPressed;
            GameplayInputLock.Release();
        }

        private void OnSkipPressed()
        {
            if (bRunning) SkipRequested?.Invoke();
        }
    }
}
