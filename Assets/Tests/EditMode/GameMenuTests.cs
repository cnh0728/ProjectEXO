using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class GameMenuTests
    {
        private const string DataPath = "Assets/Data/UI/DA_GameMenu.asset";
        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";

        [Test]
        public void ElementBar_GainShowsLightPart()
        {
            FElementBarSegments S = ElementBarRules.Split(1.2f, 1.9f, 2.5f);
            Assert.AreEqual(0.48f, S.BaseEnd, 1e-4f);
            Assert.AreEqual(0.76f, S.BonusEnd, 1e-4f);
            Assert.AreEqual(S.BonusEnd, S.LossEnd, 1e-4f, "오르면 빗금 없음");
        }

        [Test]
        public void ElementBar_LossShowsHatchUpToBase()
        {
            FElementBarSegments S = ElementBarRules.Split(1.5f, 1.2f, 2.5f);
            Assert.AreEqual(0.48f, S.BaseEnd, 1e-4f, "진한 부분 = 지금 값");
            Assert.AreEqual(S.BaseEnd, S.BonusEnd, 1e-4f, "옅은 부분 없음");
            Assert.AreEqual(0.6f, S.LossEnd, 1e-4f, "빗금은 원래 값까지");
        }

        [Test]
        public void ElementBar_ClampsAndSurvivesBadInput()
        {
            FElementBarSegments S = ElementBarRules.Split(3f, 4f, 2.5f);
            Assert.AreEqual(1f, S.BaseEnd);
            Assert.AreEqual(1f, S.BonusEnd);
            S = ElementBarRules.Split(0.5f, 0.5f, 0f);
            Assert.AreEqual(0.5f, S.BaseEnd, 1e-4f, "끝값 0 이하 = 1");
            S = ElementBarRules.Split(float.NaN, 1f, 2f);
            Assert.AreEqual(0f, S.BaseEnd);
            Assert.AreEqual(0.5f, S.BonusEnd, 1e-4f);
        }

        [Test]
        public void ElementBar_RowOrderIsWoodFireEarthMetalWater()
        {
            CollectionAssert.AreEqual(new[] { EFiveElement.Wood, EFiveElement.Fire, EFiveElement.Earth, EFiveElement.Metal, EFiveElement.Water }, ElementBarRules.RowOrder);
        }

        [Test]
        public void Data_MatchesStatusSpec()
        {
            GameMenuData Data = AssetDatabase.LoadAssetAtPath<GameMenuData>(DataPath);
            SajuUiData SajuUi = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsNotNull(SajuUi, SajuUiPath);
            Assert.Less(Data.SortingOrder, 10, "인벤토리(10)·튜토리얼 말풍선(11)보다 아래");
            Assert.AreEqual(2.81f, SajuUi.MultiplierBarMax, 1e-4f, "UI 명세서 10-4 막대 끝");
            Assert.AreEqual(400f, Data.MyPanelPosition.x);
            Assert.AreEqual(1072f, Data.PartnerPanelPosition.x);
            Assert.AreEqual(448f, Data.PanelSize.x);
            Assert.AreEqual(0.4f, Data.StatusCombatAlpha, 1e-4f);
            Assert.AreEqual(3, Data.PanelLayout.AccessoryCount);
            Assert.IsNotNull(Data.PanelStyle.CellSprite, "칸 테두리 스프라이트");
            Assert.IsNotNull(Data.PanelStyle.LockSprite, "자물쇠 스프라이트");
            foreach (UnityEngine.Sprite Brush in new[] { Data.PanelStyle.Brush.FillSprite, Data.PanelStyle.Brush.DrySprite, Data.PanelStyle.Brush.FrameSprite })
            {
                Assert.IsNotNull(Brush, "붓획 막대 스프라이트");
                Assert.Greater(Brush.border.x, 0f, Brush.name + " 왼쪽 9분할");
                Assert.Greater(Brush.border.z, 0f, Brush.name + " 오른쪽 9분할");
            }
        }
    }
}
