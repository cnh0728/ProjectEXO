using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ReviveRulesTests
    {
        [Test]
        public void TickProgress_ReviverStaysInRange_CompletesAfterReviveSeconds()
        {
            float Progress = 0f;
            for (int I = 0; I < 39; I++) Progress = ReviveRules.TickProgress(Progress, true, 0.1f, 4f);
            Assert.IsFalse(ReviveRules.IsComplete(Progress));
            Progress = ReviveRules.TickProgress(Progress, true, 0.11f, 4f);
            Assert.IsTrue(ReviveRules.IsComplete(Progress));
            Assert.AreEqual(1f, ReviveRules.TickProgress(Progress, true, 5f, 4f));
        }

        [Test]
        public void TickProgress_ReviverLeaves_ResetsToZero()
        {
            Assert.AreEqual(0f, ReviveRules.TickProgress(0.8f, false, 0.1f, 4f));
        }

        [Test]
        public void IsInRange_UsesSquaredDistanceInclusive()
        {
            Assert.IsTrue(ReviveRules.IsInRange(9f, 3f));
            Assert.IsFalse(ReviveRules.IsInRange(9.01f, 3f));
            Assert.IsFalse(ReviveRules.IsInRange(0f, 0f));
        }

        [Test]
        public void ToPercent_ClampsAndFloors()
        {
            Assert.AreEqual(0, ReviveRules.ToPercent(-1f));
            Assert.AreEqual(49, ReviveRules.ToPercent(0.499f));
            Assert.AreEqual(100, ReviveRules.ToPercent(2f));
        }

        [Test]
        public void ReviveHealth_RatioOfMax()
        {
            Assert.AreEqual(50f, ReviveRules.ReviveHealth(100f, 0.5f), 0.0001f);
            Assert.AreEqual(100f, ReviveRules.ReviveHealth(100f, 3f), 0.0001f);
            Assert.Greater(ReviveRules.ReviveHealth(100f, 0f), 0f);
        }

        [Test]
        public void RespawnRuleData_ReviveValues_MatchApprovedRule()
        {
            FReviveRuleConfig Cfg = AssetDatabase.LoadAssetAtPath<RespawnRuleData>("Assets/Data/Combat/DA_RespawnRules.asset").Config;
            Assert.AreEqual(3f, Cfg.ReviveRadius);
            Assert.AreEqual(4f, Cfg.ReviveSeconds);
            Assert.AreEqual(0.5f, Cfg.ReviveHealthRatio);
        }
    }
}
