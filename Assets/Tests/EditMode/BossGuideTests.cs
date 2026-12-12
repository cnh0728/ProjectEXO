using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossGuideTests
    {
        private const string DataPath = "Assets/Data/UI/DA_TutorialQuests.asset";
        private const int MaxBodyLines = 3;

        private static readonly string[] BossPaths =
        {
            "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset",
            "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset",
            "Assets/Data/Combat/DA_Enemy_FinalBoss.asset"
        };

        private static TutorialQuestData Load()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            return Data;
        }

        [Test]
        public void BossGuides_EveryBoss_HasOneGuideInItsOwnArea()
        {
            HashSet<ETutorialArea> Areas = new HashSet<ETutorialArea>();
            List<EnemyCombatData> Bosses = new List<EnemyCombatData>();
            foreach (BossGuideData Guide in Load().BossGuides)
            {
                Assert.IsNotNull(Guide, "빈 안내");
                Assert.AreNotEqual(ETutorialArea.None, Guide.Area, $"{Guide.name} 영역");
                Assert.IsTrue(Areas.Add(Guide.Area), $"{Guide.name} 영역이 다른 안내와 겹친다");
                Bosses.Add(Guide.Boss);
            }

            Assert.AreEqual(BossPaths.Length, Bosses.Count);
            foreach (string Path in BossPaths)
            {
                CollectionAssert.Contains(Bosses, AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path), Path);
            }
        }

        [Test]
        public void BossGuides_Pages_AreFilledAndFitTheWindow()
        {
            foreach (BossGuideData Guide in Load().BossGuides)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(Guide.Title), $"{Guide.name} 제목");
                Assert.Greater(Guide.Pages.Length, 0, $"{Guide.name} 장 수");
                for (int I = 0; I < Guide.Pages.Length; I++)
                {
                    FBossGuidePage Page = Guide.Pages[I];
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Page.Category), $"{Guide.name} {I + 1}장 카테고리");
                    Assert.IsNotNull(Page.Image, $"{Guide.name} {I + 1}장 그림");
                    Assert.AreEqual(16f / 9f, Page.Image.rect.width / Page.Image.rect.height, 0.02f, $"{Guide.name} {I + 1}장 그림 비율 (16:9)");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Page.Body), $"{Guide.name} {I + 1}장 설명");
                    Assert.LessOrEqual(Page.Body.Split('\n').Length, MaxBodyLines, $"{Guide.name} {I + 1}장 줄 수");
                }
            }
        }

        [Test]
        public void BossGuideWindow_ArtAndPageKeys_AreAssigned()
        {
            TutorialQuestData Data = Load();
            Assert.IsNotNull(Data.ModalWindowSprite, "창 그림");
            Assert.IsNotNull(Data.ModalTagSprite, "머리띠 그림");
            Assert.IsNotNull(Data.ModalFrameSprite, "액자 그림");
            Assert.IsNotNull(Data.ModalArrowSprite, "화살표 그림");
            Assert.Greater(Data.ModalFrameSprite.border.sqrMagnitude, 0f, "액자 9분할 테두리");
            Assert.Greater(Data.ModalPreviousBindings.Length, 0, "이전 장 키");
            Assert.Greater(Data.ModalNextBindings.Length, 0, "다음 장 키");
            foreach (string Binding in Data.ModalNextBindings)
            {
                CollectionAssert.DoesNotContain(Data.ModalPreviousBindings, Binding, "이전·다음 장 키가 겹친다");
                CollectionAssert.DoesNotContain(Data.ModalConfirmBindings, Binding, "다음 장·확인 키가 겹친다");
            }
        }
    }
}
