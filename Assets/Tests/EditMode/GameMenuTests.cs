using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class GameMenuTests
    {
        private const string DataPath = "Assets/Data/UI/DA_GameMenu.asset";

        [Test]
        public void SplitBar_GainShowsLightPart()
        {
            StatusView.SplitBar(1.2f, 1.9f, 2.5f, out float Base, out float Total);
            Assert.AreEqual(0.48f, Base, 1e-4f);
            Assert.AreEqual(0.76f, Total, 1e-4f);
        }

        [Test]
        public void SplitBar_LossOnlyShortensDarkPart()
        {
            StatusView.SplitBar(1.5f, 1.2f, 2.5f, out float Base, out float Total);
            Assert.AreEqual(0.48f, Base, 1e-4f);
            Assert.AreEqual(Base, Total, 1e-4f);
        }

        [Test]
        public void SplitBar_ClampsAndSurvivesZeroMax()
        {
            StatusView.SplitBar(3f, 4f, 2.5f, out float Base, out float Total);
            Assert.AreEqual(1f, Base);
            Assert.AreEqual(1f, Total);
            StatusView.SplitBar(0.5f, 0.5f, 0f, out Base, out Total);
            Assert.AreEqual(0.5f, Base, 1e-4f);
            Assert.AreEqual(0.5f, Total, 1e-4f);
        }

        [Test]
        public void Data_RowsCoverEveryElementOnce()
        {
            GameMenuData Data = AssetDatabase.LoadAssetAtPath<GameMenuData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.AreEqual(5, Data.RowOrder.Length, "오행 막대는 다섯 줄");
            for (EFiveElement Element = EFiveElement.Wood; Element <= EFiveElement.Water; Element++)
            {
                Assert.Contains(Element, Data.RowOrder, $"{Element} 줄 없음");
                Assert.AreEqual(System.Array.IndexOf(Data.RowOrder, Element), System.Array.LastIndexOf(Data.RowOrder, Element), $"{Element} 줄 중복");
            }

            Assert.Less(Data.SortingOrder, 10, "인벤토리(10)·튜토리얼 말풍선(11)보다 아래");
            Assert.Greater(Data.MultiplierBarMax, 0f);
        }
    }
}
