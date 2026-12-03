using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeaponTraceSweepTests
    {
        [Test]
        public void GetSweepSteps_Off_ChecksCurrentOnly()
        {
            Assert.AreEqual(1, WeaponTrace.GetSweepSteps(true, 0f, Vector3.zero, Vector3.forward, Vector3.right * 5f, Vector3.right * 5f + Vector3.forward));
        }

        [Test]
        public void GetSweepSteps_FirstFrameOfWindow_ChecksCurrentOnly()
        {
            Assert.AreEqual(1, WeaponTrace.GetSweepSteps(false, 0.2f, Vector3.zero, Vector3.forward, Vector3.right * 5f, Vector3.right * 5f + Vector3.forward));
        }

        [Test]
        public void GetSweepSteps_FastTip_SplitsByMaxStep()
        {
            Vector3 Base = Vector3.zero;
            Assert.AreEqual(5, WeaponTrace.GetSweepSteps(true, 0.2f, Base, new Vector3(0f, 0f, 2f), Base, new Vector3(1f, 0f, 2f)), "끝이 1m 움직이면 0.2m 간격으로 5번");
        }

        [Test]
        public void GetSweepSteps_HugeJump_IsCapped()
        {
            Assert.AreEqual(16, WeaponTrace.GetSweepSteps(true, 0.2f, Vector3.zero, Vector3.zero, Vector3.right * 100f, Vector3.right * 100f), "한 프레임에 크게 튀어도 검사 수는 16번까지");
        }
    }
}
