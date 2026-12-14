using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // Builds the real windows off-scene and measures the text, so a longer sentence or a wider font is caught here.
    public sealed class TutorialTextFitTests
    {
        private const string DataPath = "Assets/Data/UI/DA_TutorialQuests.asset";
        private const string ScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string TitleFontPath = "Assets/Art/UI/Fonts/KR_Deogon SDF.asset";
        private const string BodyFontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";
        private const float MinMargin = 6f;
        private const float DotGap = 5f;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly string[] BossGuideRows = { "Title", "Category", "Body", "Confirm" };

        private GameObject Root;
        private TutorialQuestData Data;
        private UnityEngine.Object TitleFont;
        private UnityEngine.Object BodyFont;

        [SetUp]
        public void SetUp()
        {
            Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            TitleFont = AssetDatabase.LoadMainAssetAtPath(TitleFontPath);
            BodyFont = AssetDatabase.LoadMainAssetAtPath(BodyFontPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsNotNull(TitleFont, TitleFontPath);
            Assert.IsNotNull(BodyFont, BodyFontPath);
        }

        [TearDown]
        public void TearDown() => DestroyRoot();

        [Test]
        public void Scene_TutorialHud_UsesTitleAndBodyFonts()
        {
            Match Found = Regex.Match(File.ReadAllText(ScenePath), @"TutorialQuestHud\r?\n  Data:[^\n]*\n  TitleFont: \{[^}]*guid: (\w+)[^}]*\}\r?\n  BodyFont: \{[^}]*guid: (\w+)");
            Assert.IsTrue(Found.Success, "씬의 TutorialQuestHud에 제목·본문 글꼴이 연결돼 있지 않다");
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(TitleFontPath), Found.Groups[1].Value, "제목 글꼴");
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(BodyFontPath), Found.Groups[2].Value, "본문 글꼴");
        }

        [Test]
        public void Panel_EveryStep_TextStaysInside()
        {
            string Subtitle = string.Format(Data.PrimaryLabelFormat, LongestSkillName());
            foreach (FTutorialGroup Group in Data.Groups)
            {
                int Dots = 0;
                foreach (FTutorialStep Step in Group.Steps) Dots += Step.bExtra ? 0 : 1;
                foreach (FTutorialStep Step in Group.Steps)
                {
                    foreach (string Body in BodiesOf(Step))
                    {
                        CheckPanel(Group.Title, Group.bCombat ? Subtitle : null, Dots, Step.Keys, Body, string.IsNullOrEmpty(Step.SuccessText) ? Data.CompleteText : Step.SuccessText);
                    }
                }

                CheckPanel(Group.Title, null, Dots, null, Data.FinishText, null);
            }

            CheckPanel(Data.CoopHintTitle, null, 0, null, Data.CoopHintMakerText, null);
            CheckPanel(Data.CoopHintTitle, null, 0, null, Data.CoopHintPartnerText, null);
            CheckPanel(Data.ReviveHintTitle, null, 0, null, string.Format(Data.ReviveHintFormat, "2.5", "10"), null);
        }

        [Test]
        public void Bubble_EveryStep_TextStaysInside()
        {
            foreach (FTutorialGroup Group in Data.Groups)
            {
                foreach (FTutorialStep Step in Group.Steps) CheckBubble(Step.Keys != null && Step.Keys.Length > 0 ? Step.Keys[0] : null, Step.Description);
            }

            CheckBubble(null, Data.InventoryCombatText);
            CheckBubble(null, Data.FinishText);
        }

        [Test]
        public void BossGuide_EveryPage_TextStaysInItsRow()
        {
            object Window = Create("BossGuideWindow", Data, TitleFont, BodyFont, (Action)(() => { }), (Action)(() => { }), (Action)(() => { }));
            MethodInfo Show = Window.GetType().GetMethod("Show", Flags);
            RectTransform Frame = (RectTransform)Root.transform.Find("BossGuideCanvas/Window");
            foreach (BossGuideData Guide in Data.BossGuides)
            {
                for (int I = 0; I < Guide.Pages.Length; I++)
                {
                    Show.Invoke(Window, new object[] { Guide, I });
                    foreach (string RowName in BossGuideRows)
                    {
                        RectTransform Row = (RectTransform)Frame.Find(RowName);
                        foreach (Component Text in TextsIn(Row)) AssertInside(Text, Row, 0f, $"{Guide.name} {I + 1}장 {RowName}");
                    }

                    Component Body = TextsIn((RectTransform)Frame.Find("Body"))[0];
                    Assert.AreEqual(Guide.Pages[I].Body.Split('\n').Length, LineCount(Body), $"{Guide.name} {I + 1}장: 한 문장이 두 줄로 나뉜다");
                }
            }

            RectTransform Button = (RectTransform)Frame.Find("Confirm");
            Assert.Less(-Button.anchoredPosition.y + Button.sizeDelta.y, Data.ModalWindowSize.y - 24f, "버튼이 창 아래 탄 가장자리에 걸린다");
        }

        private IEnumerable<string> BodiesOf(FTutorialStep Step)
        {
            yield return Step.Description;
            if (!string.IsNullOrEmpty(Step.PartialDescription)) yield return Step.PartialDescription;
            if (Step.Skill != EPlayerSkill.None) yield return $"{Step.Description}\n[{Data.PrimaryTag}] {Data.PrimaryNote}";
        }

        private string LongestSkillName()
        {
            string Longest = "";
            foreach (string Name in Data.SkillNames)
            {
                if (Name != null && Name.Length > Longest.Length) Longest = Name;
            }

            return Longest;
        }

        private void CheckPanel(string Title, string Subtitle, int Dots, string[] Keys, string Body, string Check)
        {
            object Panel = Create("TutorialPanel", Data, TitleFont, BodyFont);
            Panel.GetType().GetMethod("Show", Flags).Invoke(Panel, new object[] { Title, Subtitle, Dots, 0, Keys, Body, Data.SkipHintText });
            if (Check != null) Panel.GetType().GetMethod("ShowCheck", Flags).Invoke(Panel, new object[] { Check, 0 });
            RectTransform Frame = (RectTransform)Panel.GetType().GetField("Root", Flags).GetValue(Panel);
            foreach (Component Text in TextsIn(Frame))
            {
                Rect Area = AssertInside(Text, Frame, MinMargin, $"패널 '{Title}' / '{Body}' {Text.name}");
                if (Text.name != "Title" || Dots == 0) continue;
                float DotsLeft = Frame.rect.xMax - Data.Padding.x - Dots * (Data.DotSize + DotGap);
                Assert.Less(Area.xMax, DotsLeft, $"'{Title}' 제목이 진행 점과 겹친다");
            }
        }

        private void CheckBubble(string Key, string Body)
        {
            object Bubble = Create("TutorialBubble", Data, BodyFont);
            MethodInfo Show = Bubble.GetType().GetMethod("Show", Flags);
            Show.Invoke(Bubble, new object[] { Key, Body, null, Enum.ToObject(Show.GetParameters()[3].ParameterType, 0) });
            RectTransform Frame = (RectTransform)Bubble.GetType().GetField("Root", Flags).GetValue(Bubble);
            foreach (Component Text in TextsIn(Frame)) AssertInside(Text, Frame, MinMargin, $"말풍선 '{Body}' {Text.name}");
        }

        private object Create(string TypeName, params object[] Arguments)
        {
            DestroyRoot();
            Root = new GameObject("TutorialTextFit", typeof(RectTransform), typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
            object[] All = new object[Arguments.Length + 1];
            All[0] = Root.transform;
            Arguments.CopyTo(All, 1);
            Type Kind = typeof(TutorialQuestHud).Assembly.GetType("ProjectEXO.Networking.Hud." + TypeName, true);
            return Activator.CreateInstance(Kind, Flags, null, All, null);
        }

        private void DestroyRoot()
        {
            if (Root != null) UnityEngine.Object.DestroyImmediate(Root);
        }

        // The test assembly does not reference TextMeshPro, so its members are read by name.
        private static List<Component> TextsIn(RectTransform Parent)
        {
            List<Component> Result = new List<Component>();
            foreach (Component Part in Parent.GetComponentsInChildren<Component>(false))
            {
                if (Part.GetType().Name == "TextMeshProUGUI" && !string.IsNullOrEmpty((string)Get(Part, "text"))) Result.Add(Part);
            }

            Assert.IsNotEmpty(Result, Parent.name);
            return Result;
        }

        private static object Get(object Target, string Property) => Target.GetType().GetProperty(Property).GetValue(Target);

        private static int LineCount(Component Text)
        {
            object Info = Get(Text, "textInfo");
            return (int)Info.GetType().GetField("lineCount").GetValue(Info);
        }

        private static Rect AssertInside(Component Text, RectTransform Frame, float Margin, string Label)
        {
            Text.GetType().GetMethod("ForceMeshUpdate", new[] { typeof(bool), typeof(bool) }).Invoke(Text, new object[] { true, true });
            Bounds Area = (Bounds)Get(Text, "textBounds");
            Vector2 Min = Frame.InverseTransformPoint(Text.transform.TransformPoint(Area.min));
            Vector2 Max = Frame.InverseTransformPoint(Text.transform.TransformPoint(Area.max));
            Rect Limit = Frame.rect;
            Assert.IsTrue(Min.x >= Limit.xMin + Margin && Max.x <= Limit.xMax - Margin && Min.y >= Limit.yMin + Margin && Max.y <= Limit.yMax - Margin,
                $"{Label}: 글자 {Min}~{Max} 가 칸 {Limit.min}~{Limit.max} 밖으로 나간다");
            return Rect.MinMaxRect(Min.x, Min.y, Max.x, Max.y);
        }
    }
}
