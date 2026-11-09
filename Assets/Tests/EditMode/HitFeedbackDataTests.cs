using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-09 추가] 피격 연출 데이터 ↔ 에셋 검증 (DEC-027): DA_HitFeedback이 있고 수치 범위가 말이 되는지,
    /// 전용 Volume 프로필 VP_HitFeedback에 Vignette 오버라이드가 들어 있는지 Play 없이 확인한다.
    /// </summary>
    public sealed class HitFeedbackDataTests
    {
        private const string DataPath = "Assets/Data/Feedback/DA_HitFeedback.asset";
        private const string ProfilePath = "Assets/Data/Feedback/VP_HitFeedback.asset";

        [Test]
        public void HitFeedbackData_AssetExists_AndRangesAreSane()
        {
            HitFeedbackData Data = AssetDatabase.LoadAssetAtPath<HitFeedbackData>(DataPath);
            Assert.IsNotNull(Data, DataPath);

            FHitFeedbackConfig Cfg = Data.Config;
            FHitFeedbackTuning T = Cfg.Tuning;

            Assert.Greater(T.ShakeStrengthPerDamageRatio, 0f);
            Assert.GreaterOrEqual(T.ShakeMinStrength, 0f);
            Assert.LessOrEqual(T.ShakeMinStrength, T.ShakeMaxStrength);
            Assert.GreaterOrEqual(T.ShakeStackCap, T.ShakeMaxStrength, "누적 상한은 단발 상한 이상");
            Assert.GreaterOrEqual(T.ShakeMinDuration, 0.15f - 1e-4f, "요구: 지속 0.15~0.25초");
            Assert.LessOrEqual(T.ShakeMaxDuration, 0.25f + 1e-4f, "요구: 지속 0.15~0.25초");
            Assert.LessOrEqual(T.ShakeMinDuration, T.ShakeMaxDuration);
            Assert.GreaterOrEqual(T.ShakeDecayPower, 1f, "1 미만은 ease-in이 된다");

            Assert.Greater(T.FlashIntensityPerDamageRatio, 0f);
            Assert.LessOrEqual(T.FlashMinIntensity, T.FlashMaxIntensity);
            Assert.LessOrEqual(T.FlashMaxIntensity, 1f);
            Assert.GreaterOrEqual(T.FlashFadeSeconds, 0.3f - 1e-4f, "요구: 페이드 0.3~0.5초");
            Assert.LessOrEqual(T.FlashFadeSeconds, 0.5f + 1e-4f, "요구: 페이드 0.3~0.5초");

            Assert.Greater(T.LowHealthThreshold, 0f);
            Assert.LessOrEqual(T.LowHealthThreshold, 1f);
            Assert.LessOrEqual(T.LowHealthMinIntensity, T.LowHealthMaxIntensity);
            Assert.LessOrEqual(T.LowHealthMaxIntensity, 1f);
            Assert.Greater(T.LowHealthPulsePeriod, 0f);
            Assert.GreaterOrEqual(T.LowHealthPulseDepth, 0f);
            Assert.LessOrEqual(T.LowHealthPulseDepth, 1f);
            Assert.Greater(T.LowHealthFadeSeconds, 0f);

            Assert.GreaterOrEqual(Cfg.ShakePositionMeters, 0f);
            Assert.GreaterOrEqual(Cfg.ShakeRotationDegrees, 0f);
            Assert.Greater(Cfg.ShakeFrequencyHz, 0f);
            Assert.GreaterOrEqual(Cfg.DefaultShakeIntensityScale, 0f);
            Assert.Greater(Cfg.VignetteFullIntensity, 0f);
        }

        [Test]
        public void HitFeedbackVolumeProfile_HasVignetteOverride()
        {
            VolumeProfile Profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            Assert.IsNotNull(Profile, ProfilePath);

            Assert.IsTrue(Profile.TryGet(out Vignette Vignette), "VP_HitFeedback에 Vignette 오버라이드가 없다");
            Assert.IsTrue(Vignette.active);
            Assert.IsTrue(Vignette.intensity.overrideState, "intensity 오버라이드가 켜져 있어야 weight 섞기가 동작한다");
            Assert.IsTrue(Vignette.color.overrideState);
            Assert.IsTrue(Vignette.smoothness.overrideState);
            Assert.Greater(Vignette.intensity.value, 0f);
        }

        [Test]
        public void HitFeedbackVolumeProfile_PriorityAboveMoodVolume()
        {
            HitFeedbackData Data = AssetDatabase.LoadAssetAtPath<HitFeedbackData>(DataPath);
            Assert.IsNotNull(Data, DataPath);

            // 아트 씬 무드 Volume은 priority 기본값(0) 근처다. 피격 Volume이 그보다 커야 위에 겹친다.
            Assert.Greater(Data.Config.VolumePriority, 0f);
        }
    }
}
