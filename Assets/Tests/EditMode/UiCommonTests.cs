using System.Text;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class UiCommonTests
    {
        private const string DataPath = "Assets/Data/UI/DA_UiCommon.asset";
        private const string MenuDataPath = "Assets/Data/UI/DA_GameMenu.asset";
        private const string ButtonFontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";
        private const string MainMenuScenePath = "Assets/Scenes/LV_MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";

        private static EUiKeyAction Esc(FUiFocusState State) => UiKeyRouting.ResolveEsc(in State);
        private static EUiKeyAction Tab(FUiFocusState State) => UiKeyRouting.ResolveTab(in State);

        [Test]
        public void ResolveEsc_PopupOverEverything_ClosesOnlyPopup()
        {
            FUiFocusState State = new FUiFocusState { bPopupOpen = true, bMenuOpen = true, bInventoryOpen = true, bStatusOpen = true, bModalOpen = true };
            Assert.AreEqual(EUiKeyAction.ClosePopup, Esc(State));
        }

        [Test]
        public void ResolveEsc_WindowOrder_InventoryThenStatusThenMenu()
        {
            Assert.AreEqual(EUiKeyAction.CloseInventory, Esc(new FUiFocusState { bInventoryOpen = true, bMenuOpen = true, bStatusOpen = true }));
            Assert.AreEqual(EUiKeyAction.CancelItemDrag, Esc(new FUiFocusState { bInventoryOpen = true, bItemDragging = true }));
            Assert.AreEqual(EUiKeyAction.CloseStatus, Esc(new FUiFocusState { bMenuOpen = true, bStatusOpen = true }));
            Assert.AreEqual(EUiKeyAction.CloseMenu, Esc(new FUiFocusState { bMenuOpen = true }));
            Assert.AreEqual(EUiKeyAction.OpenMenu, Esc(new FUiFocusState()));
        }

        [Test]
        public void ResolveEsc_TutorialModal_IsNotSkipped()
        {
            Assert.AreEqual(EUiKeyAction.None, Esc(new FUiFocusState { bModalOpen = true }));
        }

        [Test]
        public void ResolveTab_FromMenu_SwitchesToInventory()
        {
            Assert.AreEqual(EUiKeyAction.MenuToInventory, Tab(new FUiFocusState { bMenuOpen = true }));
            Assert.AreEqual(EUiKeyAction.MenuToInventory, Tab(new FUiFocusState { bMenuOpen = true, bStatusOpen = true }));
            Assert.AreEqual(EUiKeyAction.OpenInventory, Tab(new FUiFocusState()));
            Assert.AreEqual(EUiKeyAction.CloseInventory, Tab(new FUiFocusState { bInventoryOpen = true }));
        }

        [Test]
        public void ResolveTab_PopupModalOrDrag_DoesNothing()
        {
            Assert.AreEqual(EUiKeyAction.None, Tab(new FUiFocusState { bPopupOpen = true, bMenuOpen = true }));
            Assert.AreEqual(EUiKeyAction.None, Tab(new FUiFocusState { bModalOpen = true }));
            Assert.AreEqual(EUiKeyAction.None, Tab(new FUiFocusState { bInventoryOpen = true, bItemDragging = true }));
        }

        [Test]
        public void Data_SpritesAreAssigned_AndWithinBudget()
        {
            UiCommonData Data = AssetDatabase.LoadAssetAtPath<UiCommonData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            AssertSprite(Data.ButtonSprite, nameof(Data.ButtonSprite), 512, true);
            AssertSprite(Data.PopupSprite, nameof(Data.PopupSprite), 512, true);
            AssertSprite(Data.KeySprite, nameof(Data.KeySprite), 128, true);
        }

        [Test]
        public void Data_MatchesSpecSizes_AndPopupSitsAboveEveryCanvas()
        {
            UiCommonData Data = AssetDatabase.LoadAssetAtPath<UiCommonData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.AreEqual(new Vector2(278f, 62f), Data.ButtonSize, "UI 명세서 3-4 Button01");
            Assert.AreEqual(0.15f, Data.WindowFadeSeconds, 1e-4f, "UI 명세서 3-4 창 0.15초");
            Assert.Greater(Data.PopupSortingOrder, 100, "시작 화면 캔버스(100)·인벤토리(10)·튜토리얼(11)보다 위");
            Assert.Greater(Data.PopupDimColor.a, 0f, "팝업 뒤를 어둡게 덮는다");

            GameMenuData Menu = AssetDatabase.LoadAssetAtPath<GameMenuData>(MenuDataPath);
            Assert.IsNotNull(Menu, MenuDataPath);
            Assert.AreEqual(Data.ButtonSize.y + 112f, Menu.ButtonSpacing, 1e-3f, "UI 명세서 9장 버튼 사이 세로 간격 112");
            Assert.AreEqual("인벤토리", Menu.InventoryLabel);
            Assert.AreEqual("게임 종료", Menu.QuitLabel);
            Assert.AreEqual("시작 화면으로 돌아가시겠습니까?", Menu.QuitConfirmText);
        }

        [Test]
        public void ButtonFont_HasEveryGlyphUsedByCommonParts()
        {
            UiCommonData Data = AssetDatabase.LoadAssetAtPath<UiCommonData>(DataPath);
            GameMenuData Menu = AssetDatabase.LoadAssetAtPath<GameMenuData>(MenuDataPath);
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ButtonFontPath);
            Assert.IsNotNull(FontAsset, ButtonFontPath);
            Font Source = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(Source, "Dynamic 폰트는 원본 폰트 파일을 참조해야 한다");
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));

            string All = string.Concat(Data.ConfirmLabel, Data.CancelLabel, Menu.InventoryLabel, Menu.StatusLabel, Menu.SettingsLabel, Menu.QuitLabel,
                Menu.QuitConfirmText, Menu.BackKey, Menu.BackLabel, "게임 시작게임을 종료하시겠습니까?");
            StringBuilder Missing = new StringBuilder();
            foreach (char Character in All)
            {
                if (char.IsWhiteSpace(Character)) continue;
                if (!FontEngine.TryGetGlyphIndex(Character, out uint Glyph) || Glyph == 0) Missing.Append(Character);
            }

            Assert.That(Missing.ToString(), Is.Empty, "본명조에 없는 글자");
        }

        [Test]
        public void Scenes_WireUiCommonAndButtonFont()
        {
            string Guid = AssetDatabase.AssetPathToGUID(DataPath);
            string FontGuid = AssetDatabase.AssetPathToGUID(ButtonFontPath);
            foreach (string ScenePath in new[] { MainMenuScenePath, GameScenePath })
            {
                string Text = System.IO.File.ReadAllText(ScenePath);
                StringAssert.Contains($"UiCommon: {{fileID: 11400000, guid: {Guid}, type: 2}}", Text, $"{ScenePath}: DA_UiCommon 연결");
                StringAssert.Contains($"ButtonFont: {{fileID: 11400000, guid: {FontGuid}, type: 2}}", Text, $"{ScenePath}: 버튼 글꼴(본명조) 연결");
            }
        }

        private static void AssertSprite(Sprite Value, string Name, int MaxSide, bool bSliced)
        {
            Assert.IsNotNull(Value, $"{Name} 비어 있음");
            // Sprite.texture is the packed atlas once SA_UI_Common packs it, so check the source image.
            Texture2D Source = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(Value));
            Assert.IsNotNull(Source, $"{Name} 원본 이미지");
            Assert.LessOrEqual(Mathf.Max(Source.width, Source.height), MaxSide, $"{Name} 원본 이미지 크기");
            if (bSliced) Assert.Greater(Value.border.sqrMagnitude, 0f, $"{Name} 9분할 경계");
        }
    }
}
