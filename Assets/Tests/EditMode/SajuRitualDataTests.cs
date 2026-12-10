using NUnit.Framework;
using ProjectEXO.Networking.Flow;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class SajuRitualDataTests
    {
        private const string RitualPath = "Assets/Data/UI/DA_SajuRitual.asset";
        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";

        [Test]
        public void SajuUi_ReferencesRitual()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.IsNotNull(Ui, SajuUiPath);
            Assert.AreEqual(Load(), Ui.Ritual, "DA_SajuUi.Ritual");
        }

        [Test]
        public void Ritual_AssetsAssigned()
        {
            SajuRitualData Data = Load();
            Assert.IsNotNull(Data.PaperSprite, nameof(Data.PaperSprite));
            Assert.IsNotNull(Data.BurnMaterial, nameof(Data.BurnMaterial));
            Assert.AreEqual("EXO/UI/PaperBurn", Data.BurnMaterial.shader.name, "burn material shader");
            // Read through SerializedObject: the test assembly does not reference TextMeshPro.
            SerializedObject Fonts = new SerializedObject(Data);
            Assert.IsNotNull(Fonts.FindProperty("BrushFont").objectReferenceValue, "BrushFont");
            Assert.IsNotNull(Fonts.FindProperty("HanjaFont").objectReferenceValue, "HanjaFont");
            Assert.IsNotNull(Data.EmberSprite, nameof(Data.EmberSprite));
            Assert.IsNotNull(Data.AshSprite, nameof(Data.AshSprite));
            Assert.IsNotNull(Data.SmokeSprite, nameof(Data.SmokeSprite));
        }

        [Test]
        public void Ritual_CopyFilledAndFormatsValid()
        {
            SajuRitualData Data = Load();
            Assert.AreEqual(5, Data.ElementPhrases.Length, nameof(Data.ElementPhrases));
            Assert.AreEqual(5, Data.ElementOmens.Length, nameof(Data.ElementOmens));
            foreach (string Line in Data.ElementPhrases) Assert.IsFalse(string.IsNullOrWhiteSpace(Line), nameof(Data.ElementPhrases));
            foreach (string Line in Data.ElementOmens) Assert.IsFalse(string.IsNullOrWhiteSpace(Line), nameof(Data.ElementOmens));
            Assert.DoesNotThrow(() => string.Format(Data.DayLineFormat, "무오"), nameof(Data.DayLineFormat));
            Assert.DoesNotThrow(() => string.Format(Data.FateDayLineFormat, "무오"), nameof(Data.FateDayLineFormat));
            Assert.DoesNotThrow(() => string.Format(Data.StemLineFormat, "戊", "무", "흙(土)"), nameof(Data.StemLineFormat));
            Assert.DoesNotThrow(() => string.Format(Data.WhyLineFormat, "2000.1.1", "戊午", "戊", "土", "원거리 공격"), nameof(Data.WhyLineFormat));
            Assert.DoesNotThrow(() => string.Format(Data.DateFormat, 2000, 1, 1), nameof(Data.DateFormat));
        }

        // The brush font has no hanja: anything it draws must stay hangul or TMP shows empty boxes.
        [Test]
        public void Ritual_BrushFontCopyHasNoHanja()
        {
            SajuRitualData Data = Load();
            string[] BrushCopy = { Data.YearSuffix, Data.MonthSuffix, Data.DaySuffix, Data.PaperFooter, Data.DayLineFormat, Data.FateDayLineFormat };
            foreach (string Line in BrushCopy) AssertNoHanja(Line);
            foreach (string Line in Data.ElementOmens) AssertNoHanja(Line);
        }

        // Progress 1 must mean the whole sheet is gone and progress 0 must leave it untouched, or text and embers drift from the shader.
        [Test]
        public void BurnField_SpansWholePaper()
        {
            SajuRitualData Data = Load();
            float Aspect = Data.PaperSprite.rect.width / Data.PaperSprite.rect.height;
            FPaperBurnShape Shape = Data.BuildShape(Aspect);
            float Min = float.MaxValue;
            float Max = float.MinValue;
            for (int Y = 0; Y <= 40; Y++)
            {
                for (int X = 0; X <= 40; X++)
                {
                    float Progress = PaperBurnField.ProgressAt(Shape, new Vector2(X / 40f, Y / 40f));
                    Min = Mathf.Min(Min, Progress);
                    Max = Mathf.Max(Max, Progress);
                }
            }

            Assert.GreaterOrEqual(Min, 0f, "a point is already burnt at progress 0");
            Assert.LessOrEqual(Max, 1f, "a point is still unburnt at progress 1");
            Assert.Less(PaperBurnField.ProgressAt(Shape, Data.Ignition), 0.3f, "the ignition point should go early");
        }

        private static void AssertNoHanja(string Line)
        {
            foreach (char Character in Line)
            {
                Assert.IsFalse(Character >= '一' && Character <= '鿿', $"'{Line}' has hanja '{Character}' but uses the brush font");
            }
        }

        private static SajuRitualData Load()
        {
            SajuRitualData Data = AssetDatabase.LoadAssetAtPath<SajuRitualData>(RitualPath);
            Assert.IsNotNull(Data, RitualPath);
            return Data;
        }
    }
}
