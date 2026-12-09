using NUnit.Framework;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class PickupHighlightDataTests
    {
        [Test]
        public void IdleOutline_IsOn_AndThinnerThanPickupOutline()
        {
            PickupHighlightData Data = AssetDatabase.LoadAssetAtPath<PickupHighlightData>("Assets/Data/Feedback/DA_PickupHighlight.asset");
            Assert.IsNotNull(Data);
            FPickupHighlightConfig Config = Data.Config;
            Assert.IsNotNull(Config.OutlineMaterial);
            Assert.Greater(Config.IdleAlpha, 0f, "드랍 템은 줍기 대상이 아니어도 외곽선이 보여야 한다");
            Assert.Greater(Config.IdleOutlineScale, 1f, "껍데기가 메시보다 커야 테두리가 보인다");
            Assert.Less(Config.IdleOutlineScale, Config.OutlineScale, "상시 외곽선은 줍기 외곽선보다 얇게");
            Assert.Less(Config.IdleOutlineScale, Config.SuperiorOutlineScale);
        }
    }
}
