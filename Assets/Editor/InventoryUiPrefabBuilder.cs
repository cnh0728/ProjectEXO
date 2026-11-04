using ProjectEXO.Networking;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-04 추가] 한국풍 소울라이크 인벤토리 프리팹 빌더 (PF_InventorySlot, PF_InventoryCanvas).
    /// 에디터에서 실제 UI GameObject 계층을 만들고 InventoryView/InventorySlotWidget의 SerializedField를 연결해 프리팹으로 저장한다.
    /// 기준 해상도 1920×1080, 시안 구조: 좌상단 제목·우상단 엽전·탭 3개·좌측 8×5=40칸 그리드·우측 한지 상세 패널·하단 조작 안내.
    /// 주의: 같은 경로의 프리팹을 덮어쓴다. 아트팀이 프리팹을 손으로 고친 뒤에는 이 빌더를 다시 실행하지 말고 스프라이트 파일만 교체한다.
    /// </summary>
    public static class InventoryUiPrefabBuilder
    {
        private const string SpriteDir = "Assets/Art/UI/Sprites/";
        private const string IconDir = "Assets/Art/UI/Icons/";
        private const string SlotPrefabPath = "Assets/Prefabs/UI/PF_InventorySlot.prefab";
        private const string CanvasPrefabPath = "Assets/Prefabs/UI/PF_InventoryCanvas.prefab";

        private static Color Hex(string H)
        {
            ColorUtility.TryParseHtmlString(H, out Color C);
            return C;
        }

        private static Sprite LoadSprite(string Path)
        {
            Sprite S = AssetDatabase.LoadAssetAtPath<Sprite>(Path);
            if (S == null) throw new System.Exception("스프라이트 없음: " + Path + " (먼저 ProjectEXO/UI/Generate Inventory Art 실행)");
            return S;
        }

        private static TMP_FontAsset LoadFont(string Name)
        {
            TMP_FontAsset F = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Fonts/" + Name + ".asset");
            if (F == null) throw new System.Exception("TMP 폰트 에셋 없음: " + Name);
            return F;
        }

        private static RectTransform NewRect(string Name, Transform Parent)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            return (RectTransform)Go.transform;
        }

        /// <summary>좌상단 기준 배치: 부모 좌상단에서 (X, Y)만큼 아래로, 크기 W×H.</summary>
        private static RectTransform Place(RectTransform Rt, float X, float Y, float W, float H)
        {
            Rt.anchorMin = new Vector2(0, 1);
            Rt.anchorMax = new Vector2(0, 1);
            Rt.pivot = new Vector2(0, 1);
            Rt.anchoredPosition = new Vector2(X, -Y);
            Rt.sizeDelta = new Vector2(W, H);
            return Rt;
        }

        private static void Stretch(RectTransform Rt, float L, float B, float R, float T)
        {
            Rt.anchorMin = Vector2.zero;
            Rt.anchorMax = Vector2.one;
            Rt.offsetMin = new Vector2(L, B);
            Rt.offsetMax = new Vector2(-R, -T);
        }

        private static Image Img(RectTransform Rt, Sprite S, Color C, bool bSliced, bool bRaycast = false)
        {
            Image I = Rt.gameObject.AddComponent<Image>();
            I.sprite = S;
            I.type = bSliced ? Image.Type.Sliced : Image.Type.Simple;
            I.color = C;
            I.raycastTarget = bRaycast;
            return I;
        }

        private static TextMeshProUGUI Txt(RectTransform Rt, string Text, TMP_FontAsset Font, float Size, TextAlignmentOptions Align, Color C)
        {
            TextMeshProUGUI T = Rt.gameObject.AddComponent<TextMeshProUGUI>();
            T.font = Font;
            T.text = Text;
            T.fontSize = Size;
            T.alignment = Align;
            T.color = C;
            T.raycastTarget = false;
            T.textWrappingMode = TextWrappingModes.NoWrap;
            T.overflowMode = TextOverflowModes.Ellipsis;
            return T;
        }

        private static void StyleButton(Button B, Graphic Target)
        {
            B.targetGraphic = Target;
            B.transition = Selectable.Transition.ColorTint;
            ColorBlock Cb = B.colors;
            Cb.normalColor = Hex("#E6E6E6");
            Cb.highlightedColor = Color.white;     // 마우스 오버: 밝아진다
            Cb.pressedColor = Hex("#B4B4B4");
            Cb.selectedColor = Hex("#E6E6E6");     // 클릭 뒤 "선택됨" 색이 남지 않게 normal과 같게
            Cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.75f);
            Cb.colorMultiplier = 1f;
            Cb.fadeDuration = 0.08f;
            B.colors = Cb;
            B.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        // ================= 슬롯 프리팹 =================

        private static InventorySlotWidget BuildSlot(TMP_FontAsset Sans)
        {
            Color Text = Hex("#E8DDCB");
            RectTransform Root = NewRect("PF_InventorySlot", null);
            Root.sizeDelta = new Vector2(108, 108);
            // 슬롯 칸 알파 0.78 (뒤 월드가 격자 사이로 은은히 비친다). 아이콘·수량·테두리는 별도 Image라 불투명.
            Image Bg = Img(Root, LoadSprite(SpriteDir + "T_UI_Slot.png"), new Color(1f, 1f, 1f, 0.78f), true, true);
            Button Btn = Root.gameObject.AddComponent<Button>();
            Btn.targetGraphic = Bg;
            Btn.transition = Selectable.Transition.None;   // 오버/선택은 테두리 Image로 표현
            Btn.navigation = new Navigation { mode = Navigation.Mode.None };
            CanvasGroup Group = Root.gameObject.AddComponent<CanvasGroup>();

            RectTransform HoverRt = NewRect("HoverFrame", Root); Stretch(HoverRt, 0, 0, 0, 0);
            Image Hover = Img(HoverRt, LoadSprite(SpriteDir + "T_UI_SlotHover.png"), Color.white, true); Hover.enabled = false;
            RectTransform IconRt = NewRect("Icon", Root); Stretch(IconRt, 14, 14, 14, 14);
            Image Icon = Img(IconRt, null, Color.white, false); Icon.preserveAspect = true; Icon.enabled = false;
            RectTransform PhRt = NewRect("Placeholder", Root); Stretch(PhRt, 0, 0, 0, 0);
            TextMeshProUGUI Ph = Txt(PhRt, "", Sans, 48, TextAlignmentOptions.Center, Text);
            RectTransform SelRt = NewRect("SelectionFrame", Root); Stretch(SelRt, 0, 0, 0, 0);
            Image Sel = Img(SelRt, LoadSprite(SpriteDir + "T_UI_SlotSelected.png"), Color.white, true); Sel.enabled = false;
            RectTransform CntRt = NewRect("Count", Root); Stretch(CntRt, 6, 6, 11, 6);
            TextMeshProUGUI Cnt = Txt(CntRt, "", Sans, 30, TextAlignmentOptions.BottomRight, Text);
            Cnt.fontStyle = FontStyles.Bold;
            Cnt.outlineWidth = 0.25f;
            Cnt.outlineColor = new Color32(0, 0, 0, 255);

            RectTransform MarkRt = NewRect("EquippedMarker", Root);
            Place(MarkRt, 8, 8, 44, 26);
            Img(MarkRt, LoadSprite(SpriteDir + "T_UI_TabActive.png"), Color.white, true);
            RectTransform MarkTxtRt = NewRect("Label", MarkRt); Stretch(MarkTxtRt, 0, 0, 0, 0);
            Txt(MarkTxtRt, "장착", Sans, 17, TextAlignmentOptions.Center, Hex("#241A0E")).fontStyle = FontStyles.Bold;
            MarkRt.gameObject.SetActive(false);

            InventorySlotWidget Widget = Root.gameObject.AddComponent<InventorySlotWidget>();
            SerializedObject So = new SerializedObject(Widget);
            So.FindProperty("ClickButton").objectReferenceValue = Btn;
            So.FindProperty("Background").objectReferenceValue = Bg;
            So.FindProperty("SelectionFrame").objectReferenceValue = Sel;
            So.FindProperty("HoverFrame").objectReferenceValue = Hover;
            So.FindProperty("IconImage").objectReferenceValue = Icon;
            So.FindProperty("PlaceholderText").objectReferenceValue = Ph;
            So.FindProperty("CountText").objectReferenceValue = Cnt;
            So.FindProperty("EquippedMarker").objectReferenceValue = MarkRt.gameObject;
            So.FindProperty("Group").objectReferenceValue = Group;
            So.ApplyModifiedPropertiesWithoutUndo();

            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(Root.gameObject, SlotPrefabPath);
            Object.DestroyImmediate(Root.gameObject);
            return Saved.GetComponent<InventorySlotWidget>();
        }

        // ================= 캔버스 프리팹 =================

        [MenuItem("ProjectEXO/UI/Build Inventory Prefabs")]
        public static void Build()
        {
            TMP_FontAsset Serif = LoadFont("KR_Serif SDF");
            TMP_FontAsset Sans = LoadFont("KR_Sans SDF");
            InventorySlotWidget SlotPrefab = BuildSlot(Sans);

            Color Text = Hex("#E8DDCB");
            Color Muted = Hex("#B6A58B");
            Color Ink = Hex("#2B211A");
            Sprite TabIdle = LoadSprite(SpriteDir + "T_UI_TabIdle.png");
            Sprite TabActive = LoadSprite(SpriteDir + "T_UI_TabActive.png");
            Sprite Divider = LoadSprite(SpriteDir + "T_UI_Divider.png");

            GameObject CanvasGo = new GameObject("PF_InventoryCanvas", typeof(RectTransform));
            Canvas Canvas = CanvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            CanvasScaler Scaler = CanvasGo.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1920, 1080);
            // [2026-11-04 변경] Expand: 어떤 화면 비율에서도 1920×1080 기준 영역이 통째로 보인다 (좁은 비율에서 우측 패널이 잘리던 문제).
            // 남는 공간은 전체 화면 배경이 채우고, 콘텐츠는 아래 Content(1920×1080)가 중앙에 유지한다.
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            CanvasGo.AddComponent<GraphicRaycaster>();
            InventoryView View = CanvasGo.AddComponent<InventoryView>();

            // ---- InventoryPanel: 전체 화면 (열림/닫힘·페이드 대상) ----
            RectTransform Panel = NewRect("InventoryPanel", CanvasGo.transform);
            Stretch(Panel, 0, 0, 0, 0);
            CanvasGroup Fade = Panel.gameObject.AddComponent<CanvasGroup>();
            // [2026-11-04 변경] 불투명 Backdrop → 반투명 BackgroundDimmer. 게임 카메라 위에 UI만 합성하므로 월드가 비쳐 보인다.
            // 알파는 스프라이트(T_UI_Dimmer, 중앙 ~0.45)에 구워져 있고 Image 색·CanvasGroup 알파는 1이라 중복 적용이 없다.
            // [2026-11-04 변경] 수묵화 먹 번짐: 전체 화면 비네팅이 아니라 인벤토리 콘텐츠(1920×1080)의 1.1배 크기(2112×1188)로 깔리는 불규칙 알파 마스크.
            // 마스크의 먹 번짐 경계가 화면 가장자리 여백 안에서 일어나고 그 바깥은 게임 월드가 그대로 보인다. 늘어나 찌그러지지 않게 16:9 고정 크기 + 중앙 앵커.
            // 화면 전체 클릭 차단은 알파 0의 별도 InputBlocker가 맡는다 (먹 마스크는 raycast 안 받음).
            RectTransform Blocker = NewRect("InputBlocker", Panel); Stretch(Blocker, 0, 0, 0, 0);
            Img(Blocker, null, new Color(0f, 0f, 0f, 0f), false, true);
            RectTransform Dimmer = NewRect("BackgroundDimmer", Panel);
            Dimmer.anchorMin = new Vector2(0.5f, 0.5f);
            Dimmer.anchorMax = new Vector2(0.5f, 0.5f);
            Dimmer.pivot = new Vector2(0.5f, 0.5f);
            Dimmer.sizeDelta = new Vector2(2112, 1188);
            Dimmer.anchoredPosition = Vector2.zero;
            Img(Dimmer, LoadSprite(SpriteDir + "T_UI_InkWash.png"), Color.white, false, false);
            CanvasGroup InkGroup = Dimmer.gameObject.AddComponent<CanvasGroup>();
            InkGroup.blocksRaycasts = false;

            // 콘텐츠 영역: 기준 해상도 크기(1920×1080)를 화면 중앙에 고정. 아래 모든 요소는 이 영역의 좌상단 기준 좌표다.
            RectTransform Content = NewRect("InventoryRoot", Panel);
            CanvasGroup ContentGroup = Content.gameObject.AddComponent<CanvasGroup>(); // 열기·닫기 때 내용 알파 (InventoryView가 제어)
            // [2026-11-04 변경] 먹 번짐 가장자리가 화면 여백 안에서 보이도록 콘텐츠 전체를 86%로 축소 (배치 비율은 그대로, 내부 좌표 변경 없음).
            // UI가 화면을 꽉 채우면 먹 경계를 놓을 여백이 없어 번짐이 화면 밖으로 잘린다. 1.0으로 되돌리면 원래 크기.
            Content.localScale = new Vector3(0.86f, 0.86f, 1f);
            Content.anchorMin = new Vector2(0.5f, 0.5f);
            Content.anchorMax = new Vector2(0.5f, 0.5f);
            Content.pivot = new Vector2(0.5f, 0.5f);
            Content.sizeDelta = new Vector2(1920, 1080);
            Content.anchoredPosition = Vector2.zero;

            // ---- 헤더 ----
            RectTransform Header = NewRect("Header", Content); Stretch(Header, 0, 0, 0, 0);
            RectTransform TitleRt = NewRect("Title", Header); Place(TitleRt, 96, 18, 700, 150);
            TextMeshProUGUI Title = Txt(TitleRt, "소지품", Serif, 96, TextAlignmentOptions.BottomLeft, Text);
            Title.fontStyle = FontStyles.Bold;
            Title.overflowMode = TextOverflowModes.Overflow; // 큰 제목이 영역 높이를 넘어도 잘리지 않게
            RectTransform SubRt = NewRect("Subtitle", Header); Place(SubRt, 102, 160, 130, 40);
            TextMeshProUGUI Subtitle = Txt(SubRt, "인벤토리", Sans, 28, TextAlignmentOptions.MidlineLeft, Muted);
            RectTransform SharedRt = NewRect("SharedLabel", Header); Place(SharedRt, 232, 158, 112, 44);
            Img(SharedRt, LoadSprite(SpriteDir + "T_UI_BrushTag.png"), Color.white, true);
            RectTransform SharedTxtRt = NewRect("Text", SharedRt); Stretch(SharedTxtRt, 0, 0, 0, 0);
            TextMeshProUGUI Shared = Txt(SharedTxtRt, "공유", Sans, 26, TextAlignmentOptions.Center, Text);
            Shared.fontStyle = FontStyles.Bold;

            RectTransform CoinRt = NewRect("CurrencyIcon", Header); Place(CoinRt, 1536, 78, 64, 64);
            Img(CoinRt, LoadSprite(IconDir + "T_Icon_Coin.png"), Color.white, false);
            RectTransform CurRt = NewRect("CurrencyText", Header); Place(CurRt, 1616, 70, 208, 80);
            TextMeshProUGUI Currency = Txt(CurRt, "엽전   0", Sans, 46, TextAlignmentOptions.MidlineLeft, Text);

            // ---- 탭 ----
            RectTransform Tabs = NewRect("Tabs", Content); Stretch(Tabs, 0, 0, 0, 0);
            string[] TabNames = { "AllTab", "ConsumableTab", "EquipmentTab" };
            string[] TabLabels = { "전체", "소모품", "장비" };
            string[] TabIcons = { "T_Icon_TabAll.png", "T_Icon_TabConsumable.png", "T_Icon_TabEquipment.png" };
            Button[] TabButtons = new Button[3];
            TextMeshProUGUI[] TabTexts = new TextMeshProUGUI[3];
            for (int I = 0; I < 3; I++)
            {
                RectTransform TabRt = NewRect(TabNames[I], Tabs);
                Place(TabRt, 96 + I * 264, 214, 240, 72);
                Image TabImg = Img(TabRt, I == 0 ? TabActive : TabIdle, Color.white, true, true);
                Button B = TabRt.gameObject.AddComponent<Button>();
                StyleButton(B, TabImg);
                RectTransform IconRt = NewRect("Icon", TabRt); Place(IconRt, 30, 14, 44, 44);
                Img(IconRt, LoadSprite(IconDir + TabIcons[I]), Hex("#D9C9A8"), false);
                RectTransform LabelRt = NewRect("Label", TabRt); Place(LabelRt, 84, 0, 140, 72);
                TabTexts[I] = Txt(LabelRt, TabLabels[I], Sans, 36, TextAlignmentOptions.MidlineLeft, Muted);
                TabTexts[I].fontStyle = FontStyles.Bold;
                TabButtons[I] = B;
            }

            // ---- 좌측: 40칸 그리드 ----
            RectTransform GridPanel = NewRect("SlotPanel", Content);
            Place(GridPanel, 96, 304, 1020, 690);
            // 슬롯 패널 알파 0.80: 권장 0.90~0.95로 시작했으나 8×5 격자가 화면 중앙을 덮어 중앙의 캐릭터·적이 안 보여 Game View를 보며 낮췄다.
            // 슬롯 칸(0.78)·아이콘·텍스트는 선명하게 유지된다. 값은 프리팹의 SlotPanel Image 색 알파에서 바로 조정한다.
            Img(GridPanel, LoadSprite(SpriteDir + "T_UI_PanelMain.png"), new Color(1f, 1f, 1f, 0.80f), true, true);
            RectTransform Grid = NewRect("SlotGrid", GridPanel);
            Place(Grid, 36, 36, 948, 588);
            GridLayoutGroup Glg = Grid.gameObject.AddComponent<GridLayoutGroup>();
            Glg.cellSize = new Vector2(108, 108);
            Glg.spacing = new Vector2(12, 12);
            Glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
            Glg.startAxis = GridLayoutGroup.Axis.Horizontal;
            Glg.childAlignment = TextAnchor.UpperLeft;
            Glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            Glg.constraintCount = 8;
            RectTransform CountRt = NewRect("SlotCountText", GridPanel); Place(CountRt, 48, 632, 420, 44);
            TextMeshProUGUI SlotCount = Txt(CountRt, "수량   0 / 40", Sans, 28, TextAlignmentOptions.MidlineLeft, Muted);

            // ---- 우측: 한지 상세 패널 ----
            RectTransform Detail = NewRect("DetailPanel", Content);
            Place(Detail, 1140, 304, 684, 690);
            Img(Detail, LoadSprite(SpriteDir + "T_UI_Hanji.png"), new Color(1f, 1f, 1f, 0.97f), true, true); // 한지 패널 알파 0.97
            RectTransform IconBgRt = NewRect("IconFrame", Detail); Place(IconBgRt, 44, 48, 200, 200);
            Img(IconBgRt, LoadSprite(SpriteDir + "T_UI_Slot.png"), Color.white, true);
            RectTransform BigIconRt = NewRect("ItemIcon", IconBgRt); Stretch(BigIconRt, 14, 14, 14, 14);
            Image BigIcon = Img(BigIconRt, null, Color.white, false); BigIcon.preserveAspect = true; BigIcon.enabled = false;
            RectTransform NameRt = NewRect("ItemName", Detail); Place(NameRt, 268, 44, 380, 84);
            TextMeshProUGUI ItemName = Txt(NameRt, "", Serif, 58, TextAlignmentOptions.MidlineLeft, Ink);
            ItemName.fontStyle = FontStyles.Bold;
            ItemName.enableAutoSizing = true; ItemName.fontSizeMin = 32; ItemName.fontSizeMax = 58;
            RectTransform KindRt = NewRect("ItemKindTag", Detail); Place(KindRt, 262, 134, 176, 52);
            Img(KindRt, LoadSprite(SpriteDir + "T_UI_BrushTag.png"), Color.white, true);
            RectTransform KindTxtRt = NewRect("ItemKind", KindRt); Stretch(KindTxtRt, 0, 0, 0, 0);
            TextMeshProUGUI ItemKind = Txt(KindTxtRt, "", Sans, 28, TextAlignmentOptions.Center, Text);
            ItemKind.fontStyle = FontStyles.Bold;
            RectTransform CountTxtRt = NewRect("ItemCount", Detail); Place(CountTxtRt, 268, 196, 380, 52);
            TextMeshProUGUI ItemCount = Txt(CountTxtRt, "", Sans, 34, TextAlignmentOptions.MidlineLeft, Ink);
            RectTransform Div1 = NewRect("Divider1", Detail); Place(Div1, 40, 276, 604, 4);
            Img(Div1, Divider, new Color(Ink.r, Ink.g, Ink.b, 0.7f), false);
            RectTransform DescRt = NewRect("ItemDescription", Detail); Place(DescRt, 48, 298, 588, 184);
            TextMeshProUGUI ItemDesc = Txt(DescRt, "", Sans, 30, TextAlignmentOptions.TopLeft, Ink);
            ItemDesc.textWrappingMode = TextWrappingModes.Normal;
            ItemDesc.overflowMode = TextOverflowModes.Ellipsis;
            ItemDesc.lineSpacing = 10f;
            RectTransform Div2 = NewRect("Divider2", Detail); Place(Div2, 40, 490, 604, 4);
            Img(Div2, Divider, new Color(Ink.r, Ink.g, Ink.b, 0.7f), false);
            RectTransform EffectRt = NewRect("ItemEffect", Detail); Place(EffectRt, 48, 508, 588, 56);
            RectTransform HeartRt = NewRect("Heart", EffectRt); Place(HeartRt, 0, 8, 40, 40);
            Img(HeartRt, LoadSprite(IconDir + "T_Icon_Heart.png"), Color.white, false);
            RectTransform EffTxtRt = NewRect("Text", EffectRt); Place(EffTxtRt, 56, 0, 520, 56);
            TextMeshProUGUI EffectText = Txt(EffTxtRt, "", Sans, 32, TextAlignmentOptions.MidlineLeft, Hex("#6B2A25"));
            EffectText.fontStyle = FontStyles.Bold;
            RectTransform ActRt = NewRect("ActionButton", Detail); Place(ActRt, 112, 572, 460, 100);
            Image ActImg = Img(ActRt, LoadSprite(SpriteDir + "T_UI_BrushButton.png"), Color.white, true, true);
            Button ActButton = ActRt.gameObject.AddComponent<Button>();
            StyleButton(ActButton, ActImg);
            RectTransform ActLblRt = NewRect("Label", ActRt); Stretch(ActLblRt, 40, 0, 40, 0);
            TextMeshProUGUI ActLabel = Txt(ActLblRt, "사용하기", Sans, 44, TextAlignmentOptions.Center, Text);
            ActLabel.fontStyle = FontStyles.Bold;

            // ---- 하단 조작 안내 (구현된 키만: I, ESC) ----
            RectTransform Footer = NewRect("Footer", Content); Place(Footer, 1000, 1014, 824, 46);
            TextMeshProUGUI Controls = Txt(Footer, new InventoryUiStrings().Controls, Sans, 28, TextAlignmentOptions.MidlineRight, Muted);
            Controls.richText = true;

            // ---- InventoryView 연결 ----
            SerializedObject So = new SerializedObject(View);
            System.Action<string, Object> SetRef = (Field, Obj) =>
            {
                SerializedProperty P = So.FindProperty(Field);
                if (P == null) throw new System.Exception("필드 없음: " + Field);
                P.objectReferenceValue = Obj;
            };
            SetRef("PanelRoot", Panel.gameObject); SetRef("FadeGroup", Fade);
            SetRef("InkGroup", InkGroup); SetRef("InkRect", Dimmer); SetRef("ContentGroup", ContentGroup);
            SetRef("TitleText", Title); SetRef("SubtitleText", Subtitle); SetRef("SharedLabelText", Shared);
            SetRef("AllTabButton", TabButtons[0]); SetRef("ConsumableTabButton", TabButtons[1]); SetRef("EquipmentTabButton", TabButtons[2]);
            SetRef("AllTabLabel", TabTexts[0]); SetRef("ConsumableTabLabel", TabTexts[1]); SetRef("EquipmentTabLabel", TabTexts[2]);
            SetRef("TabIdleSprite", TabIdle); SetRef("TabActiveSprite", TabActive);
            SetRef("CurrencyText", Currency);
            SetRef("SlotGrid", Grid); SetRef("SlotPrefab", SlotPrefab); SetRef("SlotCountText", SlotCount);
            SetRef("ItemIconImage", BigIcon); SetRef("ItemNameText", ItemName); SetRef("ItemKindText", ItemKind);
            SetRef("ItemDescriptionText", ItemDesc); SetRef("ItemCountText", ItemCount);
            SetRef("ItemEffectRoot", EffectRt.gameObject); SetRef("ItemEffectText", EffectText);
            SetRef("ActionButton", ActButton); SetRef("ActionLabel", ActLabel);
            SetRef("ControlsText", Controls);
            So.ApplyModifiedPropertiesWithoutUndo();

            Panel.gameObject.SetActive(false);
            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(CanvasGo, CanvasPrefabPath);
            Object.DestroyImmediate(CanvasGo);
            Debug.Log("[InventoryUiPrefabBuilder] 저장: " + (Saved != null ? CanvasPrefabPath : "실패"));
        }
    }
}
