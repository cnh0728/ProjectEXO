using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class StageMoodHoldAreaTests
    {
        private static readonly Vector3 Size = new Vector3(20f, 0f, 40f);

        [Test]
        public void ComputeHoldAreaStrength_DeepInside_ReturnsStrength()
        {
            Assert.AreEqual(0.55f, StageMoodOverride.ComputeHoldAreaStrength(new Vector3(0f, 30f, 0f), Size, 4f, 0.55f), 0.0001f, "높이는 보지 않는다");
        }

        [Test]
        public void ComputeHoldAreaStrength_Outside_ReturnsZero()
        {
            Assert.AreEqual(0f, StageMoodOverride.ComputeHoldAreaStrength(new Vector3(11f, 0f, 0f), Size, 4f, 0.55f));
            Assert.AreEqual(0f, StageMoodOverride.ComputeHoldAreaStrength(new Vector3(0f, 0f, -21f), Size, 4f, 0.55f));
        }

        [Test]
        public void ComputeHoldAreaStrength_InsideEdgeBand_RampsUp()
        {
            Assert.AreEqual(0.275f, StageMoodOverride.ComputeHoldAreaStrength(new Vector3(8f, 0f, 0f), Size, 4f, 0.55f), 0.0001f, "경계에서 2m 안 = 폭 4m의 절반");
            Assert.AreEqual(0.55f, StageMoodOverride.ComputeHoldAreaStrength(new Vector3(8f, 0f, 0f), Size, 0f, 0.55f), 0.0001f, "폭 0이면 바로 최소 세기");
        }

        [Test]
        public void MiniBoss01Moods_HoldAreaCoversPondSouthOfHome()
        {
            foreach (string Path in new[] { "Assets/Data/Feedback/DA_StageMood_MiniBoss01.asset", "Assets/Data/Feedback/DA_StageMood_MiniBoss01_PhaseTwo.asset" })
            {
                StageMoodData Mood = AssetDatabase.LoadAssetAtPath<StageMoodData>(Path);
                Assert.IsNotNull(Mood, Path);
                Assert.IsTrue(Mood.bUseHoldArea, Path);
                Assert.Less(Mood.HoldAreaOffset.z, -20f, Path + " 연못은 보스 대기 자리(정자) 남쪽");
                Assert.Greater(Mood.HoldAreaSize.x, 50f, Path);
                Assert.Greater(Mood.HoldAreaSize.z, 50f, Path);
                Assert.That(Mood.HoldAreaStrength, Is.InRange(0.3f, 0.8f), Path + " 전투 전 연못 측정값(약 55%) 근처");
            }
        }
    }
}
