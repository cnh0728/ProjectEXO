using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-074: 진입 컷씬 구간별 조명 값 계산기 (보스 프리팹, 모든 피어). 네트워크를 모른다.
    /// 컷씬 박자 데이터(<see cref="BossIntroData.Beats"/>)의 조명 키·깜빡임에서 지금의 달빛 배율·식힘 정도·키라이트 깜빡임 배율을 낸다.
    /// 조명에 직접 쓰지 않는다 — 달빛 프리팹의 <see cref="BossIntroLightResponder"/>가 이 값을 읽어 자기 조명에 곱한다
    /// (달빛은 연출 재생기가 만든 별도 오브젝트라 보스가 조명을 모른다). 컷씬이 아니면 중립 값(1, 0, 1).
    /// 값은 요청한 프레임에 한 번만 계산한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossIntroLightDirector : MonoBehaviour
    {
        [SerializeField] private BossIntroPlayer Intro;

        private FBossIntroLightKey[] Keys = System.Array.Empty<FBossIntroLightKey>();
        private float[] FlickerTimes = System.Array.Empty<float>();
        private int KeyCount;
        private int FlickerCount;
        private bool bRunning;
        private int EvaluatedFrame = -1;
        private float CachedScale = 1f;
        private float CachedCool;
        private float CachedReveal; // [2026-11-18 추가] DEC-075
        private float CachedFlicker = 1f;

        /// <summary>식힘 정도 1일 때의 달빛 색 (데이터).</summary>
        public Color CoolColor => Intro != null && Intro.IntroData != null ? Intro.IntroData.Presentation.MoonCoolColor : Color.white;
        /// <summary>[2026-11-18 추가] DEC-075: 붉은 정도 1일 때의 달빛 색 (데이터).</summary>
        public Color RevealColor => Intro != null && Intro.IntroData != null ? Intro.IntroData.Presentation.MoonRevealColor : Color.red;
        public bool bIsRunning => bRunning;

        private void Reset()
        {
            Intro = GetComponent<BossIntroPlayer>();
        }

        private void Awake()
        {
            if (Intro == null) Intro = GetComponent<BossIntroPlayer>();
        }

        private void OnEnable()
        {
            if (Intro != null)
            {
                Intro.Started += OnIntroStarted;
                Intro.Finished += OnIntroFinished;
            }
        }

        private void OnDisable()
        {
            if (Intro != null)
            {
                Intro.Started -= OnIntroStarted;
                Intro.Finished -= OnIntroFinished;
            }

            bRunning = false;
            EvaluatedFrame = -1;
        }

        private void OnIntroStarted()
        {
            BossIntroData Data = Intro.IntroData;
            if (Data == null)
            {
                return;
            }

            // 키·깜빡임 시각은 컷씬 시작 때 한 번만 구한다 (배열은 늘어날 때만 새로 만든다)
            int Total = Data.Beats != null ? Data.Beats.Length : 0;
            if (Keys.Length < Total)
            {
                Keys = new FBossIntroLightKey[Total];
                FlickerTimes = new float[Total];
            }

            KeyCount = 0;
            FlickerCount = 0;
            for (int I = 0; I < Total; I++)
            {
                FBossIntroBeat Beat = Data.Beats[I];
                float Time = Data.GetBeatTime(I);
                if (Beat == null || Time < 0f)
                {
                    continue;
                }

                if (Beat.bLightKey)
                {
                    Keys[KeyCount++] = new FBossIntroLightKey { Time = Time, MoonScale = Beat.MoonScale, CoolBlend = Beat.CoolBlend, RevealBlend = Beat.RevealBlend, BlendSeconds = Beat.LightBlendSeconds };
                }

                if (Beat.bFlicker)
                {
                    FlickerTimes[FlickerCount++] = Time;
                }
            }

            bRunning = true;
            EvaluatedFrame = -1;
            HoldUntil = -1f; // [2026-11-18 추가] DEC-075
        }

        private void OnIntroFinished(bool bCutShort)
        {
            bRunning = false; // 중립 값으로 — 건너뛰기·리셋이면 그 프레임에 원래 밝기·색으로 돌아간다
            EvaluatedFrame = -1;
            // [2026-11-18 추가] DEC-075: 붉은 달빛이 걸린 뒤 끝났으면 잠시 그대로 둔다 — 전투 시작 때 달빛이 꺼지기 전에 원래 색이 번쩍이지 않게 (기획: 붉은 조명으로 바뀐 채 전투)
            FBossIntroPresentation P = Intro != null && Intro.IntroData != null ? Intro.IntroData.Presentation : null;
            HoldUntil = P != null && CachedReveal > 0.001f ? Time.time + P.RevealHoldSeconds : -1f;
        }

        private float HoldUntil = -1f; // [2026-11-18 추가] DEC-075

        /// <summary>
        /// 지금의 달빛 배율·식힘 정도(0~1)·붉은 정도(0~1)·키라이트 깜빡임 배율. 컷씬이 아니면 1, 0, 0, 1.
        /// [2026-11-18 변경] DEC-075: 붉은 정도 추가.
        /// </summary>
        public void Evaluate(out float MoonScale, out float CoolBlend, out float RevealBlend, out float Flicker)
        {
            if (EvaluatedFrame != Time.frameCount)
            {
                EvaluatedFrame = Time.frameCount;
                Compute();
            }

            MoonScale = CachedScale;
            CoolBlend = CachedCool;
            RevealBlend = CachedReveal;
            Flicker = CachedFlicker;
        }

        private void Compute()
        {
            if (!bRunning && Time.time < HoldUntil)
            {
                CachedFlicker = 1f; // [2026-11-18 추가] DEC-075: 끝난 뒤 잠시 붉은 달빛 유지 (깜빡임은 멈춤)
                return;
            }

            if (!bRunning || Intro == null || Intro.IntroData == null)
            {
                CachedScale = 1f;
                CachedCool = 0f;
                CachedReveal = 0f;
                CachedFlicker = 1f;
                return;
            }

            float Elapsed = Intro.Elapsed;
            BossIntroBeatRules.EvaluateLight(Keys, KeyCount, Elapsed, out CachedScale, out CachedCool, out CachedReveal);
            FBossIntroPresentation P = Intro.IntroData.Presentation;
            float Flicker = 1f;
            for (int I = 0; I < FlickerCount; I++)
            {
                Flicker *= BossIntroBeatRules.FlickerFactor(Elapsed - FlickerTimes[I], P.FlickerSeconds, P.FlickerDepth, P.FlickerPulses);
            }

            CachedFlicker = Flicker;
        }
    }
}
