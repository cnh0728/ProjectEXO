using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-071: 보스전 진입 컷씬 재생기 (보스 프리팹, 모든 피어). 네트워크를 모른다.
    /// 컷씬의 시작·끝은 이미 동기화되는 적 상태 값(EEnemyState.Intro)으로 정해지고, Networking(NetworkEnemy)이 <see cref="SetRunning"/>으로 알린다.
    /// 이 컴포넌트는 각 피어에서 (1) 플레이어 조작을 잠그고 (2) 순서 데이터(<see cref="BossIntroData"/>)의 단계가 시작될 때 이벤트·연출을 낸다.
    /// 카메라·동작·UI는 <see cref="Started"/>·<see cref="StepStarted"/>·<see cref="Finished"/>를 구독해서 붙인다 (2·3단계).
    /// 이 컴포넌트가 없는 보스는 컷씬 없이 바로 전투를 시작한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossIntroPlayer : MonoBehaviour
    {
        [SerializeField] private BossIntroData Data;
        [SerializeField] private EnemyFeedbackPlayer Feedback;

        private bool bRunning;
        private bool bPlayedBefore; // [2026-11-18 추가] DEC-075
        private bool bLockHeld;
        private float StartTime;
        private float PreviousElapsed;

        public FBossIntroConfig Config => Data != null ? Data.Config : null;
        /// <summary>[2026-11-18 추가] DEC-074: 박자(가면 벗기·관절 꺾임·조명)를 읽는 연출 컴포넌트용.</summary>
        public BossIntroData IntroData => Data;
        public bool bIsRunning => bRunning;
        /// <summary>컷씬 시작 후 흐른 시간(초). 진행 중이 아니면 0.</summary>
        public float Elapsed => bRunning ? Time.time - StartTime : 0f;

        /// <summary>컷씬 시작 (이 피어).</summary>
        public event Action Started;
        /// <summary>단계 시작: 단계 번호와 내용.</summary>
        public event Action<int, FBossIntroStep> StepStarted;
        /// <summary>컷씬 끝. true = 끝까지 보지 않고 끝났다(건너뛰기·재도전·디스폰).</summary>
        public event Action<bool> Finished;
        /// <summary>이 피어의 플레이어가 건너뛰기 키를 눌렀다 — Networking이 호스트에 요청한다.</summary>
        public event Action SkipRequested;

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

        /// <summary>상태 값이 컷씬(Intro)인 동안 true로 부른다. 같은 값으로 다시 불러도 된다.</summary>
        public void SetRunning(bool bRun)
        {
            if (bRun == bRunning)
            {
                return;
            }

            if (bRun)
            {
                bRunning = true;
                // [2026-11-18 변경] DEC-075: 이 피어에서 한 번 본 뒤(재도전)면 재시작 단계부터 — 호스트의 BossIntroRules.TryBegin과 같은 규칙 (기획 "재도전 시 꺾임부터")
                float Offset = bPlayedBefore ? Mathf.Max(0f, BossIntroRules.GetRetryOffset(Config)) : 0f;
                bPlayedBefore = true;
                StartTime = Time.time - Offset;
                PreviousElapsed = Offset > 0f ? Offset - 0.0001f : -1f; // 0초에 시작하는 단계도 첫 틱에 잡는다 / 재도전은 재시작 단계부터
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

            // [2026-11-18 추가] DEC-074: 단계 안의 박자 — 연출 큐(가면 벗기·뼈 소리)를 낸다. 자세·꺾임·조명은 각 연출 컴포넌트가 경과 시간으로 직접 계산한다
            FBossIntroBeat[] Beats = Data != null ? Data.Beats : null;
            for (int I = 0; Beats != null && I < Beats.Length; I++)
            {
                FBossIntroBeat Beat = Beats[I];
                if (Beat != null && Beat.Cue != EEnemyCue.None && Feedback != null
                    && BossIntroBeatRules.HasCrossed(Data.GetBeatTime(I), PreviousElapsed, Now))
                {
                    Feedback.PlayCue(Beat.Cue);
                }
            }

            PreviousElapsed = Now;
        }

        private void AcquireLock()
        {
            if (bLockHeld) return;
            bLockHeld = true;
            // [2026-11-18 변경] DEC-074: 잠금 직후 걷던 입력을 서서히 줄여 한두 걸음 느려지며 멈춘다 (시간은 데이터)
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
