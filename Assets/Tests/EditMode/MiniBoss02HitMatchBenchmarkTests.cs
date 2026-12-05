using NUnit.Framework;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    [Category("Benchmark")]
    public sealed class MiniBoss02HitMatchBenchmarkTests
    {
        [Test]
        public void HitMatch_CurrentPrefab_Reports()
        {
            string Report60 = MiniBoss02HitMatch.Measure(new FMiniBoss02HitSettings { FrameRate = 60f });
            string Report30 = MiniBoss02HitMatch.Measure(new FMiniBoss02HitSettings { FrameRate = 30f });
            string Swings = MiniBoss02HitMatch.Swings(new FMiniBoss02HitSettings());
            string Rope = MiniBoss02HitMatch.RopeHeights(null, true);
            TestContext.WriteLine(Report60 + "\n" + Report30 + "\n" + Swings + "\n" + Rope);
            Debug.Log("[MiniBoss02HitMatch]\n" + Report60 + "\n" + Report30 + "\n" + Swings + "\n" + Rope);
            Assert.Pass();
        }
    }
}
