using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ReviveVisualDataTests
    {
        [Test]
        public void ReviveVisualData_HasDecalMaterialsAndVfx()
        {
            ReviveVisualData Data = AssetDatabase.LoadAssetAtPath<ReviveVisualData>("Assets/Data/Feedback/DA_ReviveVisual.asset");
            Assert.IsNotNull(Data);
            FReviveVisualConfig Cfg = Data.Config;
            foreach (Material Decal in new[] { Cfg.RingMaterial, Cfg.FillMaterial })
            {
                Assert.IsNotNull(Decal);
                Assert.AreEqual("Shader Graphs/Decal", Decal.shader.name, $"{Decal.name}: DecalProjector는 데칼 셰이더만 그린다");
            }

            Assert.IsNotNull(Cfg.ChannelVfxPrefab);
            Assert.IsNotNull(Cfg.ChannelVfxPrefab.GetComponent<ParticleSystem>(), "방출량을 진행도로 조절하려면 루트에 ParticleSystem");
            Assert.IsNotNull(Cfg.CompleteVfxPrefab);
            Assert.LessOrEqual(Cfg.ChannelMinRate, Cfg.ChannelMaxRate);
            Assert.LessOrEqual(Cfg.AngleFadeStart, Cfg.AngleFadeEnd);
        }

        [Test]
        public void PlayerPrefab_HasReviveZone_WithData()
        {
            GameObject Player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Player.prefab");
            Assert.IsNotNull(Player);
            Assert.IsTrue(Player.TryGetComponent(out ReviveZoneVisual Visual));
            Assert.IsNotNull(new SerializedObject(Visual).FindProperty("Data").objectReferenceValue, "DA_ReviveVisual 연결");
            Assert.IsNotNull(Player.GetComponent<ReviveZoneDriver>());
        }

        [Test]
        public void PcRenderer_HasActiveDecalFeature()
        {
            UniversalRendererData Renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            Assert.IsNotNull(Renderer);
            bool bFound = false;
            foreach (ScriptableRendererFeature Feature in Renderer.rendererFeatures)
            {
                bFound |= Feature is DecalRendererFeature && Feature.isActive;
            }

            Assert.IsTrue(bFound, "부활 범위 원은 데칼이라 PC 렌더러에 Decal 기능이 켜져 있어야 한다");
        }
    }
}
