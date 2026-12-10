using System.IO;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class UiToneContrastTests
    {
        private const string InventoryDataPath = "Assets/Data/UI/DA_InventoryUi.asset";
        private const string MenuDataPath = "Assets/Data/UI/DA_GameMenu.asset";
        private const string CommonDataPath = "Assets/Data/UI/DA_UiCommon.asset";
        private const string IntroDataPath = "Assets/Data/UI/DA_IntroUi.asset";
        private const string TutorialDataPath = "Assets/Data/UI/DA_TutorialQuests.asset";
        private const string DeathDataPath = "Assets/Data/UI/DA_DeathScreen.asset";
        private const string HudDataPath = "Assets/Data/UI/DA_Hud.asset";
        private const string LobbyDataPath = "Assets/Data/UI/DA_LobbyUi.asset";
        // WCAG AA: 작은 글자 4.5, 제목·본문은 더 여유 있게 7
        private const float MainTextRatio = 7f;
        private const float SubTextRatio = 4.5f;

        [Test]
        public void Inventory_TextOnBackground_MeetsContrast()
        {
            InventoryUiData Data = AssetDatabase.LoadAssetAtPath<InventoryUiData>(InventoryDataPath);
            Assert.IsNotNull(Data, InventoryDataPath);
            float Back = CenterLuminance(Data.BackgroundSprite);

            AssertContrast(Data.TitleColor, Back, MainTextRatio, "제목");
            AssertContrast(Data.BodyColor, Back, MainTextRatio, "본문");
            AssertContrast(Data.InfoEffectColor, Back, SubTextRatio, "효과 줄");
            AssertContrast(Data.PrimaryTagColor, Back, SubTextRatio, "주스킬 꼬리표");
            AssertContrast(Data.StatusStyle.GlyphReadingColor, Back, SubTextRatio, "명식 한글 읽기");
            AssertContrast(Data.StatusStyle.EmptyTextColor, Back, SubTextRatio, "빈 칸 글자");
        }

        [Test]
        public void Status_TextOnDim_MeetsContrast()
        {
            GameMenuData Menu = AssetDatabase.LoadAssetAtPath<GameMenuData>(MenuDataPath);
            Assert.IsNotNull(Menu, MenuDataPath);
            // shortcut: 덮개 뒤 게임 화면은 알 수 없어 덮개 색만으로 본다, 밝은 구역에서 문제가 보이면 캡처 기반 검사로
            float Back = Luminance(Menu.StatusDimColor);

            AssertContrast(Menu.TitleColor, Back, MainTextRatio, "스테이터스 제목");
            AssertContrast(Menu.BodyColor, Back, SubTextRatio, "스테이터스 본문");
            AssertContrast(Menu.PanelStyle.GlyphReadingColor, Back, SubTextRatio, "스테이터스 한글 읽기");
            AssertContrast(Menu.GaugeValueColor, Luminance(Menu.GaugeBoxColor), MainTextRatio, "체력·기력 숫자");
        }

        [Test]
        public void Common_PopupKeyButtonText_MeetsContrast()
        {
            UiCommonData Data = AssetDatabase.LoadAssetAtPath<UiCommonData>(CommonDataPath);
            Assert.IsNotNull(Data, CommonDataPath);

            AssertContrast(Data.PopupTextColor, CenterLuminance(Data.PopupSprite), MainTextRatio, "팝업 문구");
            AssertContrast(Data.KeyTextColor, Luminance(Data.KeyColor), SubTextRatio, "키 칸 글자");
            AssertContrast(Data.ButtonTextColor, Luminance(Data.ButtonNormalColor), SubTextRatio, "버튼 글자");
            AssertContrast(Data.ButtonTextColor, Luminance(Data.ButtonHoverColor), SubTextRatio, "버튼 마우스 올림 글자");
        }

        // shortcut: 반투명 바탕은 불투명으로 보고 잰다(뒤 게임 화면을 알 수 없음), 밝은 장면에서 문제가 보이면 캡처 기반 검사로
        [Test]
        public void IntroDialogueSajuCheck_Text_MeetsContrast()
        {
            IntroUiData Data = AssetDatabase.LoadAssetAtPath<IntroUiData>(IntroDataPath);
            Assert.IsNotNull(Data, IntroDataPath);
            float DialogueBack = Luminance(Data.BackgroundColor);
            float ShadeBack = Luminance(Data.ShadeColor);

            AssertContrast(Data.SpeakerColor, DialogueBack, MainTextRatio, "대화 화자");
            AssertContrast(Data.TextColor, DialogueBack, MainTextRatio, "대사");
            AssertContrast(Data.TitleColor, ShadeBack, MainTextRatio, "사주 확인 제목");
            AssertContrast(Data.InfoLabelColor, ShadeBack, SubTextRatio, "사주 확인 이름표");
        }

        [Test]
        public void TutorialDeathHud_Text_MeetsContrast()
        {
            TutorialQuestData Tutorial = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(TutorialDataPath);
            DeathScreenData Death = AssetDatabase.LoadAssetAtPath<DeathScreenData>(DeathDataPath);
            HudData Hud = AssetDatabase.LoadAssetAtPath<HudData>(HudDataPath);
            Assert.IsNotNull(Tutorial, TutorialDataPath);
            Assert.IsNotNull(Death, DeathDataPath);
            Assert.IsNotNull(Hud, HudDataPath);
            float Panel = Luminance(Tutorial.PanelColor);
            float Modal = Luminance(Tutorial.ModalColor);
            float Overlay = Luminance(Death.OverlayColor);
            float Toast = Luminance(Hud.ToastBackColor);

            AssertContrast(Tutorial.TitleColor, Panel, MainTextRatio, "튜토리얼 제목");
            AssertContrast(Tutorial.BodyColor, Panel, MainTextRatio, "튜토리얼 본문");
            AssertContrast(Tutorial.PrimaryColor, Panel, SubTextRatio, "튜토리얼 부제·강조");
            AssertContrast(Tutorial.CheckColor, Panel, SubTextRatio, "튜토리얼 완료");
            AssertContrast(Tutorial.ModalTitleColor, Modal, MainTextRatio, "튜토리얼 안내창 제목");
            AssertContrast(Tutorial.ModalBodyColor, Modal, MainTextRatio, "튜토리얼 안내창 본문");
            AssertContrast(Death.SpectateColor, Overlay, MainTextRatio, "사망 안내");
            AssertContrast(Hud.ToastTextColor, Toast, MainTextRatio, "알림 글자");
            AssertContrast(Hud.ToastAlertColor, Toast, SubTextRatio, "경고 알림 글자");
        }

        [Test]
        public void LobbyEnding_Text_MeetsContrast()
        {
            LobbyUiData Data = AssetDatabase.LoadAssetAtPath<LobbyUiData>(LobbyDataPath);
            Assert.IsNotNull(Data, LobbyDataPath);
            float Back = CenterLuminance(Data.Background);

            AssertContrast(Data.TitleColor, Back, MainTextRatio, "로비·끝 제목");
            AssertContrast(Data.EndBodyColor, Back, MainTextRatio, "끝 화면 본문");
            AssertContrast(Data.StatusColor, Back, SubTextRatio, "로비 상태 문구");
            AssertContrast(Data.LabelColor, Back, SubTextRatio, "부적 글자 이름");
            AssertContrast(Data.EyebrowColor, Back, SubTextRatio, "제목 위 한자");
            AssertContrast(Data.CodeColor, Luminance(Data.CodeCellBackColor), MainTextRatio, "부적 글자");
            AssertContrast(Data.InputTextColor, Back, MainTextRatio, "입력 글자");
            AssertContrast(Data.InputPlaceholderColor, Back, SubTextRatio, "입력 안내");
            AssertContrast(Data.MarkColor, Back, SubTextRatio, "갈래 한자");
            AssertContrast(Data.DescColor, Back, SubTextRatio, "갈래 설명");
            AssertContrast(Data.LeaveColor, Back, SubTextRatio, "물러난다");
        }

        private static void AssertContrast(Color Text, float BackLuminance, float Min, string Name)
        {
            float TextLuminance = Luminance(Text);
            float Ratio = (Mathf.Max(TextLuminance, BackLuminance) + 0.05f) / (Mathf.Min(TextLuminance, BackLuminance) + 0.05f);
            Assert.GreaterOrEqual(Ratio, Min, $"{Name} 대비 {Ratio:F2} < {Min}");
        }

        private static float Luminance(Color Value)
        {
            Color Linear = Value.linear;
            return 0.2126f * Linear.r + 0.7152f * Linear.g + 0.0722f * Linear.b;
        }

        // 텍스처 임포트 설정(읽기 불가·압축)과 상관없이 원본 PNG로 잰다
        private static float CenterLuminance(Sprite Value)
        {
            Assert.IsNotNull(Value, "바탕 스프라이트");
            Texture2D Source = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(Source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(Value))));
                int Width = Source.width;
                int Height = Source.height;
                double Sum = 0;
                int Count = 0;
                for (int Y = Height / 4; Y < Height * 3 / 4; Y += 4)
                {
                    for (int X = Width / 4; X < Width * 3 / 4; X += 4)
                    {
                        Sum += Luminance(Source.GetPixel(X, Y));
                        Count++;
                    }
                }
                return (float)(Sum / Count);
            }
            finally
            {
                Object.DestroyImmediate(Source);
            }
        }
    }
}
