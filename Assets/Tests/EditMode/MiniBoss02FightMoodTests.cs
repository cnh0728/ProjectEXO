using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02FightMoodTests
    {
        private const string MoodPath = "Assets/VFX/Enemy/PF_FX_MB2_FightMood.prefab";
        private const string MoodDataPath = "Assets/Data/Feedback/DA_StageMood_MiniBoss02.asset";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";

        [Test]
        public void FightMood_Prefab_UsesOwnDataAndGlobalVolumeOnly()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MoodPath);
            Assert.IsNotNull(Prefab, MoodPath);
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), "연출 프리팹에는 충돌체를 두지 않는다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Light>(true), "조명을 새로 만들지 않고 앰비언트·후처리로만 바꾼다");

            StageMoodOverride Mood = Prefab.GetComponent<StageMoodOverride>();
            Assert.IsNotNull(Mood);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<StageMoodData>(MoodDataPath), Mood.MoodData, "미니보스 1 데이터를 가리키면 앞마당이 경회루 색이 된다");

            Volume PostVolume = Mood.PostVolume;
            Assert.IsNotNull(PostVolume);
            Assert.IsTrue(PostVolume.isGlobal);
            Assert.AreEqual(0f, PostVolume.weight, "평소 0, StageMoodOverride가 올린다");
            Assert.IsNotNull(PostVolume.sharedProfile);
            Assert.AreEqual("VP_FX_MB2_FightMood", PostVolume.sharedProfile.name);
        }

        [Test]
        public void FightMoodData_EarthTone_WarmAmbientAndFog()
        {
            StageMoodData Data = AssetDatabase.LoadAssetAtPath<StageMoodData>(MoodDataPath);
            Assert.IsNotNull(Data, MoodDataPath);
            Assert.Greater(Data.AmbientTint.r, Data.AmbientTint.b, "흙(土) 톤: 앰비언트가 따뜻한 쪽");
            Assert.Greater(Data.FogColor.r, Data.FogColor.b, "흙(土) 톤: 안개가 황토 회색");
            Assert.Greater(Data.FadeInSeconds, 0f, "전투 시작에 화면이 튀지 않게");
            Assert.Greater(Data.FadeOutSeconds, 0f, "다른 분위기가 바로 이어 켜지지 않으므로 천천히 풀린다");
        }

        [Test]
        public void Feedback_FightMood_OnlyStageMoodAndAnchoredAtHome()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            int MoodCount = 0;
            foreach (FEnemySustainCue Cue in Feedback.Sustains)
            {
                if (Cue.Prefab == null || Cue.Prefab.GetComponent<StageMoodOverride>() == null)
                {
                    continue;
                }

                MoodCount++;
                Assert.AreEqual(EEnemySustain.Engaged, Cue.Sustain, "전투 중에만 켠다");
                Assert.AreEqual(MoodPath, AssetDatabase.GetAssetPath(Cue.Prefab));
                Assert.IsTrue(Cue.Anchor.bAtHome, "보스가 어디서 전투를 시작하든 앞마당 기준으로 같은 자리에 놓는다");
                Assert.IsFalse(Cue.Anchor.bScaleWithBody);
            }

            Assert.AreEqual(1, MoodCount, "StageMoodOverride는 한 번에 하나만 켜진다는 전제 — 원래 앰비언트를 하나만 기억한다");
        }
    }
}
