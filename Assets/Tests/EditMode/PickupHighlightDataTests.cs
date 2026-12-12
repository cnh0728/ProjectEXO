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

        [Test]
        public void SuperiorBeacon_IsAssigned_AndHasNoColliders()
        {
            FPickupHighlightConfig Config = AssetDatabase.LoadAssetAtPath<PickupHighlightData>("Assets/Data/Feedback/DA_PickupHighlight.asset").Config;
            Assert.IsNotNull(Config.SuperiorBeaconPrefab, "상급 보상 빛 기둥 프리팹");
            Assert.Greater(Config.SuperiorBeaconIntensity, 1f, "블룸이 잡히려면 HDR 세기가 1보다 커야 한다");
            Assert.Greater(Config.SuperiorBeaconAlpha, 0f);

            UnityEngine.Renderer[] Renderers = Config.SuperiorBeaconPrefab.GetComponentsInChildren<UnityEngine.Renderer>(true);
            Assert.Greater(Renderers.Length, 0);
            foreach (UnityEngine.Renderer Target in Renderers)
            {
                Assert.IsNotNull(Target.sharedMaterial, Target.name);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Target.shadowCastingMode, Target.name);
            }

            Assert.AreEqual(0, Config.SuperiorBeaconPrefab.GetComponentsInChildren<UnityEngine.Collider>(true).Length, "연출 프리팹에는 충돌체를 두지 않는다");
        }
    }
}
