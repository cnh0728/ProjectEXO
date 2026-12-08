using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ProximityDoorTests
    {
        private const string DataPath = "Assets/Data/Environment/DA_ProximityDoor_Gate.asset";

        [Test]
        public void ShouldBeOpen_ClosedDoor_OpensOnlyInsideOpenRadius()
        {
            Assert.IsTrue(ProximityDoorRules.ShouldBeOpen(false, 5f * 5f, 6f, 8f));
            Assert.IsFalse(ProximityDoorRules.ShouldBeOpen(false, 7f * 7f, 6f, 8f));
        }

        [Test]
        public void ShouldBeOpen_OpenDoor_StaysOpenUntilCloseRadius()
        {
            Assert.IsTrue(ProximityDoorRules.ShouldBeOpen(true, 7f * 7f, 6f, 8f));
            Assert.IsFalse(ProximityDoorRules.ShouldBeOpen(true, 9f * 9f, 6f, 8f));
            Assert.IsFalse(ProximityDoorRules.ShouldBeOpen(true, float.MaxValue, 6f, 8f));
        }

        [Test]
        public void StepProgress_OpenAndClose_ClampsAndUsesOwnDuration()
        {
            Assert.AreEqual(0.5f, ProximityDoorRules.StepProgress(0f, true, 0.6f, 1.2f, 1.5f), 1e-5f);
            Assert.AreEqual(1f, ProximityDoorRules.StepProgress(0.9f, true, 1f, 1.2f, 1.5f));
            Assert.AreEqual(0.5f, ProximityDoorRules.StepProgress(1f, false, 0.75f, 1.2f, 1.5f), 1e-5f);
            Assert.AreEqual(0f, ProximityDoorRules.StepProgress(0.1f, false, 1f, 1.2f, 1.5f));
            Assert.AreEqual(1f, ProximityDoorRules.StepProgress(0f, true, 0.01f, 0f, 0f));
        }

        [Test]
        public void ProximityDoorData_Asset_ValidRadiiTimesAndClips()
        {
            ProximityDoorData Data = AssetDatabase.LoadAssetAtPath<ProximityDoorData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            FProximityDoorConfig Cfg = Data.Settings;
            Assert.Greater(Cfg.OpenRadius, 0f);
            Assert.Greater(Cfg.CloseRadius, Cfg.OpenRadius);
            Assert.Greater(Cfg.OpenSeconds, 0f);
            Assert.Greater(Cfg.CloseSeconds, 0f);
            Assert.Greater(Cfg.CheckInterval, 0f);
            Assert.IsNotNull(Cfg.OpenClip, "OpenClip");
            Assert.IsNotNull(Cfg.CloseClip, "CloseClip");
        }
    }
}
