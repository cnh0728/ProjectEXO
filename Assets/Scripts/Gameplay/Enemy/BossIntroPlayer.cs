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
        private bool bLockHeld;
        private float StartTime;
        private float PreviousElapsed;

        public FBossIntroConfig Config => Data != null ? Data.Config : null;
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
                StartTime = Time.time;
                PreviousElapsed = -1f; // 0초에 시작하는 단계도 첫 틱에 잡는다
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

            PreviousElapsed = Now;
        }

        private void AcquireLock()
        {
            if (bLockHeld) return;
            bLockHeld = true;
            GameplayInputLock.Acquire();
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
