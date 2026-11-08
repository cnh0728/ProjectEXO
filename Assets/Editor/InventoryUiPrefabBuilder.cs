using ProjectEXO.Networking;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-04 추가] 한국풍 소울라이크 인벤토리 프리팹 빌더 (PF_InventorySlot, PF_InventoryCanvas).
    /// 에디터에서 실제 UI GameObject 계층을 만들고 InventoryView/위젯의 SerializedField를 연결해 프리팹으로 저장한다.
    /// [2026-11-08 변경] 섹션 재구성: 엽전·탭(전체/소모품/장비) 제거. 좌상단 제목 + 우상단 P1 나 / P2 동료 칩, 왼쪽 어두운 패널 안에
    /// 위에서부터 ① 물약(둘이 함께 사용, 행 + 게이지) ② 장비(한 번에 한 명만 사용, 카드 2열 + 사용자 배지·자물쇠) ③ 획득 아이템(10열 격자 + N / 40),
    /// 오른쪽 한지 상세 패널은 탭 2개(아이템 정보 / 우리 사주). 기존 스프라이트·폰트·색을 그대로 쓰고 새 요소도 같은 재질로 만든다.
    /// 새 프리팹 PF_InventoryPotionRow·PF_InventoryEquipCard 추가. PF_InventorySlot은 있으면 그대로 쓴다(재생성하지 않음).
    /// [2026-11-08 변경] 획득 아이템 격자 40칸(4행) → 10칸(1행, 수는 PartyInventory.LootSlotCapacity). 왼쪽·상세 패널 높이 808 → 540, 블록을 134px 내려 세로 중앙 유지.
    /// 주의: 같은 경로의 프리팹을 덮어쓴다. 아트팀이 프리팹을 손으로 고친 뒤에는 이 빌더를 다시 실행하지 말고 스프라이트 파일만 교체한다.
    /// </summary>
    public static class InventoryUiPrefabBuilder
    {
        private const string SpriteDir = "Assets/Art/UI/Sprites/";
        private const string IconDir = "Assets/Art/UI/Icons/";
        private const string SlotPrefabPath = "Assets/Prefabs/UI/PF_InventorySlot.prefab";
        private const string PotionRowPrefabPath = "Assets/Prefabs/UI/PF_InventoryPotionRow.prefab";
        private const string EquipCardPrefabPath = "Assets/Prefabs/UI/PF_InventoryEquipCard.prefab";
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

        /// <summary>우상단 기준 배치: 부모 오른쪽 끝에서 RightMargin 안쪽, 위에서 Y 아래로, 크기 W×H (부모 폭이 바뀌어도 오른쪽에 붙는다).</summary>
        private static RectTransform PlaceRight(RectTransform Rt, float RightMargin, float Y, float W, float H)
        {
            Rt.anchorMin = new Vector2(1, 1);
            Rt.anchorMax = new Vector2(1, 1);
            Rt.pivot = new Vector2(1, 1);
            Rt.anchoredPosition = new Vector2(-RightMargin, -Y);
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

        private static LayoutElement Fixed(RectTransform Rt, float H, float W = -1f)
        {
            LayoutElement Le = Rt.gameObject.AddComponent<LayoutElement>();
            Le.preferredHeight = H;
            Le.minHeight = H;
            if (W > 0f) { Le.preferredWidth = W; Le.minWidth = W; }
            return Le;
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

        private static void SetRefs(Object Target, params (string Field, Object Value)[] Refs)
        {
            SerializedObject So = new SerializedObject(Target);
            foreach ((string Field, Object Value) in Refs)
            {
                SerializedProperty P = So.FindProperty(Field);
                if (P == null) throw new System.Exception("필드 없음: " + Field + " (" + Target.GetType().Name + ")");
                P.objectReferenceValue = Value;
            }

            So.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================= 슬롯 프리팹 (획득 아이템 격자) =================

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
            SetRefs(Widget, ("ClickButton", Btn), ("Background", Bg), ("SelectionFrame", Sel), ("HoverFrame", Hover), ("IconImage", Icon),
                ("PlaceholderText", Ph), ("CountText", Cnt), ("EquippedMarker", MarkRt.gameObject), ("Group", Group));

            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(Root.gameObject, SlotPrefabPath);
            Object.DestroyImmediate(Root.gameObject);
            return Saved.GetComponent<InventorySlotWidget>();
        }

        // ================= 카드 공통 (물약 행 · 장비 카드) =================

        private struct FCardParts
        {
            public RectTransform Root;
            public Image Bg;
            public Button Btn;
            public CanvasGroup Group;
            public Image Hover;
            public Image Sel;
            public Image Icon;
            public TextMeshProUGUI Placeholder;
        }

        /// <summary>어두운 슬롯 질감(T_UI_Slot) 카드 바탕 + 선택/오버 테두리 + 아이콘. 격자 슬롯과 같은 재질이다.</summary>
        private static FCardParts BuildCardBase(string Name, float W, float H, float IconX, float IconY, float IconSize, TMP_FontAsset Sans)
        {
            FCardParts P = new FCardParts();
            P.Root = NewRect(Name, null);
            P.Root.sizeDelta = new Vector2(W, H);
            P.Bg = Img(P.Root, LoadSprite(SpriteDir + "T_UI_Slot.png"), new Color(1f, 1f, 1f, 0.78f), true, true);
            P.Btn = P.Root.gameObject.AddComponent<Button>();
            P.Btn.targetGraphic = P.Bg;
            P.Btn.transition = Selectable.Transition.None;
            P.Btn.navigation = new Navigation { mode = Navigation.Mode.None };
            P.Group = P.Root.gameObject.AddComponent<CanvasGroup>();
            RectTransform HoverRt = NewRect("HoverFrame", P.Root); Stretch(HoverRt, 0, 0, 0, 0);
            P.Hover = Img(HoverRt, LoadSprite(SpriteDir + "T_UI_SlotHover.png"), Color.white, true); P.Hover.enabled = false;
            RectTransform IconRt = NewRect("Icon", P.Root); Place(IconRt, IconX, IconY, IconSize, IconSize);
            P.Icon = Img(IconRt, null, Color.white, false); P.Icon.preserveAspect = true; P.Icon.enabled = false;
            RectTransform PhRt = NewRect("Placeholder", P.Root); Place(PhRt, IconX, IconY, IconSize, IconSize);
            P.Placeholder = Txt(PhRt, "", Sans, IconSize * 0.5f, TextAlignmentOptions.Center, Hex("#E8DDCB"));
            RectTransform SelRt = NewRect("SelectionFrame", P.Root); Stretch(SelRt, 0, 0, 0, 0);
            P.Sel = Img(SelRt, LoadSprite(SpriteDir + "T_UI_SlotSelected.png"), Color.white, true); P.Sel.enabled = false;
            return P;
        }

        /// <summary>물약 행: 아이콘 · 이름 · 한 줄 설명 · 붉은 게이지 칸(최대 수량만큼 복제) · "3/5".</summary>
        private static InventoryItemCardWidget BuildPotionRow(TMP_FontAsset Sans)
        {
            Color Text = Hex("#E8DDCB");
            Color Muted = Hex("#B6A58B");
            FCardParts P = BuildCardBase("PF_InventoryPotionRow", 948, 110, 16, 14, 82, Sans);
            Fixed(P.Root, 110).flexibleWidth = 1f; // 세로 레이아웃(PotionList) 안에서 높이 고정·폭 채움

            RectTransform NameRt = NewRect("Name", P.Root); Place(NameRt, 118, 14, 460, 44);
            TextMeshProUGUI Name = Txt(NameRt, "", Sans, 32, TextAlignmentOptions.MidlineLeft, Text);
            Name.fontStyle = FontStyles.Bold;
            RectTransform DescRt = NewRect("Description", P.Root); Place(DescRt, 118, 60, 480, 36);
            TextMeshProUGUI Desc = Txt(DescRt, "", Sans, 24, TextAlignmentOptions.MidlineLeft, Muted);

            RectTransform CountRt = NewRect("Count", P.Root); PlaceRight(CountRt, 26, 30, 110, 50);
            TextMeshProUGUI Count = Txt(CountRt, "", Sans, 36, TextAlignmentOptions.MidlineRight, Text);
            Count.fontStyle = FontStyles.Bold;

            RectTransform GaugeRt = NewRect("Gauge", P.Root); PlaceRight(GaugeRt, 152, 34, 200, 42);
            HorizontalLayoutGroup Hlg = GaugeRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            Hlg.spacing = 8f;
            Hlg.childAlignment = TextAnchor.MiddleRight;
            Hlg.childControlWidth = false; Hlg.childControlHeight = false;
            Hlg.childForceExpandWidth = false; Hlg.childForceExpandHeight = false;
            RectTransform CellRt = NewRect("CellTemplate", GaugeRt);
            CellRt.sizeDelta = new Vector2(28, 40);
            Image Cell = Img(CellRt, LoadSprite(SpriteDir + "T_UI_GaugeCell.png"), Color.white, false);
            CellRt.gameObject.SetActive(false); // 런타임에 MaxStack만큼 복제

            InventoryItemCardWidget Widget = P.Root.gameObject.AddComponent<InventoryItemCardWidget>();
            SetRefs(Widget, ("ClickButton", P.Btn), ("Background", P.Bg), ("SelectionFrame", P.Sel), ("HoverFrame", P.Hover), ("IconImage", P.Icon),
                ("PlaceholderText", P.Placeholder), ("NameText", Name), ("Group", P.Group),
                ("DescriptionText", Desc), ("GaugeRoot", GaugeRt), ("GaugeCellTemplate", Cell), ("CountText", Count));

            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(P.Root.gameObject, PotionRowPrefabPath);
            Object.DestroyImmediate(P.Root.gameObject);
            return Saved.GetComponent<InventoryItemCardWidget>();
        }

        /// <summary>배지: 작은 탭/붓 태그 스프라이트 + 글씨. 오른쪽 정렬 레이아웃 안에서 켜진 것만 자리를 차지한다.</summary>
        private static (RectTransform Root, TextMeshProUGUI Label) BuildBadge(string Name, Transform Parent, Sprite S, TMP_FontAsset Sans, Color TextColor)
        {
            RectTransform Rt = NewRect(Name, Parent);
            Img(Rt, S, Color.white, true);
            LayoutElement Le = Rt.gameObject.AddComponent<LayoutElement>();
            Le.preferredWidth = 120; Le.minWidth = 120; Le.preferredHeight = 42; Le.minHeight = 42;
            RectTransform LblRt = NewRect("Label", Rt); Stretch(LblRt, 6, 0, 6, 0);
            TextMeshProUGUI Lbl = Txt(LblRt, "", Sans, 22, TextAlignmentOptions.Center, TextColor);
            Lbl.fontStyle = FontStyles.Bold;
            Rt.gameObject.SetActive(false);
            return (Rt, Lbl);
        }

        /// <summary>장비 카드: 아이콘 · 이름 · 보유 수량 · 자물쇠(남은 사본 없음) · 배지("장착 중" = 황동 탭, 내 것만).</summary>
        private static InventoryItemCardWidget BuildEquipCard(TMP_FontAsset Sans)
        {
            Color Text = Hex("#E8DDCB");
            FCardParts P = BuildCardBase("PF_InventoryEquipCard", 462, 92, 14, 14, 64, Sans);

            RectTransform NameRt = NewRect("Name", P.Root); Place(NameRt, 96, 6, 150, 50);
            TextMeshProUGUI Name = Txt(NameRt, "", Sans, 32, TextAlignmentOptions.MidlineLeft, Text);
            Name.fontStyle = FontStyles.Bold;
            // [2026-11-08 추가] DEC-054: 보유 수량 "×2" (수량 = 동시에 쓸 수 있는 인원)
            RectTransform CntRt = NewRect("Count", P.Root); Place(CntRt, 98, 54, 150, 30);
            TextMeshProUGUI Cnt = Txt(CntRt, "", Sans, 22, TextAlignmentOptions.MidlineLeft, Hex("#B6A58B"));
            RectTransform LockRt = NewRect("LockIcon", P.Root); Place(LockRt, 196, 30, 32, 32);
            Img(LockRt, LoadSprite(IconDir + "T_Icon_Lock.png"), Color.white, false);
            LockRt.gameObject.SetActive(false);

            RectTransform Badges = NewRect("Badges", P.Root); PlaceRight(Badges, 14, 25, 220, 42);
            HorizontalLayoutGroup Hlg = Badges.gameObject.AddComponent<HorizontalLayoutGroup>();
            Hlg.spacing = 8f;
            Hlg.childAlignment = TextAnchor.MiddleRight;
            Hlg.childControlWidth = true; Hlg.childControlHeight = true;
            Hlg.childForceExpandWidth = false; Hlg.childForceExpandHeight = false;
            // [2026-11-08 변경] 배지는 "장착 중" 하나만 (동료 배지 제거 — 두 개가 카드 폭을 넘쳤음)
            (RectTransform LocalBadge, TextMeshProUGUI LocalLbl) = BuildBadge("LocalBadge", Badges, LoadSprite(SpriteDir + "T_UI_TabActive.png"), Sans, Hex("#241A0E"));

            InventoryItemCardWidget Widget = P.Root.gameObject.AddComponent<InventoryItemCardWidget>();
            SetRefs(Widget, ("ClickButton", P.Btn), ("Background", P.Bg), ("SelectionFrame", P.Sel), ("HoverFrame", P.Hover), ("IconImage", P.Icon),
                ("PlaceholderText", P.Placeholder), ("NameText", Name), ("Group", P.Group), ("CountText", Cnt),
                ("LockIcon", LockRt.gameObject), ("LocalBadge", LocalBadge.gameObject), ("LocalBadgeText", LocalLbl));

            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(P.Root.gameObject, EquipCardPrefabPath);
            Object.DestroyImmediate(P.Root.gameObject);
            return Saved.GetComponent<InventoryItemCardWidget>();
        }

        // ================= 캔버스 프리팹 =================

        [MenuItem("ProjectEXO/UI/Build Inventory Prefabs")]
        public static void Build()
        {
            TMP_FontAsset Serif = LoadFont("KR_Serif SDF");
            TMP_FontAsset Sans = LoadFont("KR_Sans SDF");
            // 격자 슬롯 프리팹은 바뀐 것이 없으므로 있으면 그대로 쓴다 (GUID·내용 보존)
            InventorySlotWidget SlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlotPrefabPath)?.GetComponent<InventorySlotWidget>() ?? BuildSlot(Sans);
            InventoryItemCardWidget PotionRowPrefab = BuildPotionRow(Sans);
            InventoryItemCardWidget EquipCardPrefab = BuildEquipCard(Sans);

            Color Text = Hex("#E8DDCB");
            Color Muted = Hex("#B6A58B");
            Color Ink = Hex("#2B211A");
            Sprite TabIdle = LoadSprite(SpriteDir + "T_UI_TabIdle.png");
            Sprite TabActive = LoadSprite(SpriteDir + "T_UI_TabActive.png");
            Sprite Divider = LoadSprite(SpriteDir + "T_UI_Divider.png");
            InventoryUiStrings DefaultStrings = new InventoryUiStrings();

            GameObject CanvasGo = new GameObject("PF_InventoryCanvas", typeof(RectTransform));
            Canvas Canvas = CanvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            CanvasScaler Scaler = CanvasGo.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1920, 1080);
            // [2026-11-04 변경] Expand: 어떤 화면 비율에서도 1920×1080 기준 영역이 통째로 보인다 (좁은 비율에서 우측 패널이 잘리던 문제).
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            CanvasGo.AddComponent<GraphicRaycaster>();
            InventoryView View = CanvasGo.AddComponent<InventoryView>();

            // ---- InventoryPanel: 전체 화면 (열림/닫힘·페이드 대상) ----
            RectTransform Panel = NewRect("InventoryPanel", CanvasGo.transform);
            Stretch(Panel, 0, 0, 0, 0);
            CanvasGroup Fade = Panel.gameObject.AddComponent<CanvasGroup>();
            // [2026-11-04 변경] 수묵화 먹 번짐: 인벤토리 콘텐츠(1920×1080)의 1.1배(2112×1188)로 깔리는 불규칙 알파 마스크. 바깥은 게임 월드가 그대로 보인다.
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
            CanvasGroup ContentGroup = Content.gameObject.AddComponent<CanvasGroup>();
            // [2026-11-04 변경] 먹 번짐 가장자리가 화면 여백 안에서 보이도록 콘텐츠 전체를 86%로 축소 (배치 비율은 그대로).
            Content.localScale = new Vector3(0.86f, 0.86f, 1f);
            Content.anchorMin = new Vector2(0.5f, 0.5f);
            Content.anchorMax = new Vector2(0.5f, 0.5f);
            Content.pivot = new Vector2(0.5f, 0.5f);
            Content.sizeDelta = new Vector2(1920, 1080);
            Content.anchoredPosition = Vector2.zero;

            // ---- 헤더: 제목 + P1 나 / P2 동료 칩 ----
            RectTransform Header = NewRect("Header", Content); Stretch(Header, 0, 0, 0, 0);
            RectTransform TitleRt = NewRect("Title", Header); Place(TitleRt, 96, 152, 700, 150); // [2026-11-08 변경] 획득 칸 10개로 패널이 낮아져 블록 전체를 134px 내려 세로 중앙 유지
            TextMeshProUGUI Title = Txt(TitleRt, DefaultStrings.Title, Serif, 96, TextAlignmentOptions.BottomLeft, Text);
            Title.fontStyle = FontStyles.Bold;
            Title.overflowMode = TextOverflowModes.Overflow;
            RectTransform LocalChip = NewRect("LocalChip", Header); Place(LocalChip, 1440, 210, 170, 64);
            Img(LocalChip, TabIdle, Color.white, true);
            RectTransform LocalChipTxt = NewRect("Text", LocalChip); Stretch(LocalChipTxt, 0, 0, 0, 0);
            TextMeshProUGUI LocalChipLabel = Txt(LocalChipTxt, "", Sans, 30, TextAlignmentOptions.Center, Hex("#D9B36C"));
            LocalChipLabel.fontStyle = FontStyles.Bold;
            RectTransform PartnerChip = NewRect("PartnerChip", Header); Place(PartnerChip, 1626, 210, 198, 64);
            Img(PartnerChip, TabIdle, Color.white, true);
            RectTransform PartnerChipTxt = NewRect("Text", PartnerChip); Stretch(PartnerChipTxt, 0, 0, 0, 0);
            TextMeshProUGUI PartnerChipLabel = Txt(PartnerChipTxt, "", Sans, 30, TextAlignmentOptions.Center, Text);
            PartnerChipLabel.fontStyle = FontStyles.Bold;

            // ---- 왼쪽: 어두운 패널 + 섹션 3개 (세로 레이아웃, 위에서부터 물약 → 장비 → 획득 아이템) ----
            RectTransform SlotPanel = NewRect("SlotPanel", Content);
            Place(SlotPanel, 96, 330, 1020, 540); // [2026-11-08 변경] 격자 4행 → 1행(10칸): 808 → 540
            Img(SlotPanel, LoadSprite(SpriteDir + "T_UI_PanelMain.png"), new Color(1f, 1f, 1f, 0.80f), true, true); // 슬롯 패널 알파 0.80 (§16)
            RectTransform Stack = NewRect("SectionStack", SlotPanel);
            Place(Stack, 36, 24, 948, 492);
            VerticalLayoutGroup Vlg = Stack.gameObject.AddComponent<VerticalLayoutGroup>();
            Vlg.spacing = 12f;
            Vlg.childAlignment = TextAnchor.UpperLeft;
            Vlg.childControlWidth = true; Vlg.childControlHeight = true;
            Vlg.childForceExpandWidth = true; Vlg.childForceExpandHeight = false;

            // 섹션 ① 물약
            RectTransform PotionHeaderRt = NewRect("PotionHeader", Stack); Fixed(PotionHeaderRt, 40);
            TextMeshProUGUI PotionHeader = Txt(PotionHeaderRt, "", Sans, 28, TextAlignmentOptions.BottomLeft, Text);
            PotionHeader.richText = true;
            RectTransform PotionList = NewRect("PotionList", Stack);
            VerticalLayoutGroup PotionVlg = PotionList.gameObject.AddComponent<VerticalLayoutGroup>();
            PotionVlg.spacing = 10f;
            PotionVlg.childAlignment = TextAnchor.UpperLeft;
            PotionVlg.childControlWidth = true; PotionVlg.childControlHeight = true;
            PotionVlg.childForceExpandWidth = true; PotionVlg.childForceExpandHeight = false;

            // 섹션 ② 장비
            RectTransform EquipHeaderRt = NewRect("EquipmentHeader", Stack); Fixed(EquipHeaderRt, 52);
            TextMeshProUGUI EquipHeader = Txt(EquipHeaderRt, "", Sans, 28, TextAlignmentOptions.BottomLeft, Text);
            EquipHeader.richText = true;
            RectTransform EquipRow = NewRect("EquipmentRow", Stack);
            GridLayoutGroup EquipGrid = EquipRow.gameObject.AddComponent<GridLayoutGroup>();
            EquipGrid.cellSize = new Vector2(462, 92);
            EquipGrid.spacing = new Vector2(24, 12);
            EquipGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            EquipGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            EquipGrid.childAlignment = TextAnchor.UpperLeft;
            EquipGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            EquipGrid.constraintCount = 2;

            // 섹션 ③ 획득 아이템 (제목 왼쪽 + N / 40 오른쪽)
            RectTransform LootHeaderRt = NewRect("LootHeader", Stack); Fixed(LootHeaderRt, 52);
            RectTransform LootTitleRt = NewRect("Title", LootHeaderRt); Stretch(LootTitleRt, 0, 0, 200, 0);
            TextMeshProUGUI LootHeader = Txt(LootTitleRt, "", Sans, 28, TextAlignmentOptions.BottomLeft, Text);
            LootHeader.richText = true;
            RectTransform SlotCountRt = NewRect("SlotCountText", LootHeaderRt); Stretch(SlotCountRt, 700, 0, 4, 0);
            TextMeshProUGUI SlotCount = Txt(SlotCountRt, "0 / 10", Sans, 26, TextAlignmentOptions.BottomRight, Muted);
            RectTransform Grid = NewRect("SlotGrid", Stack);
            GridLayoutGroup Glg = Grid.gameObject.AddComponent<GridLayoutGroup>();
            Glg.cellSize = new Vector2(80, 80);
            Glg.spacing = new Vector2(10, 10);
            Glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
            Glg.startAxis = GridLayoutGroup.Axis.Horizontal;
            Glg.childAlignment = TextAnchor.UpperLeft;
            Glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            Glg.constraintCount = 10;

            // ---- 오른쪽: 한지 상세 패널 (탭 2개: 아이템 정보 / 우리 사주) ----
            RectTransform Detail = NewRect("DetailPanel", Content);
            Place(Detail, 1140, 330, 684, 540); // [2026-11-08 변경] 왼쪽 패널과 같은 높이
            Img(Detail, LoadSprite(SpriteDir + "T_UI_Hanji.png"), new Color(1f, 1f, 1f, 0.97f), true, true); // 한지 패널 알파 0.97
            RectTransform TabRow = NewRect("DetailTabs", Detail); Place(TabRow, 16, 14, 652, 64);
            HorizontalLayoutGroup TabHlg = TabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            TabHlg.spacing = 0f;
            TabHlg.childControlWidth = true; TabHlg.childControlHeight = true;
            TabHlg.childForceExpandWidth = true; TabHlg.childForceExpandHeight = true;
            Button[] TabButtons = new Button[2];
            TextMeshProUGUI[] TabLabels = new TextMeshProUGUI[2];
            string[] TabNames = { "ItemTab", "SajuTab" };
            string[] TabTexts = { DefaultStrings.DetailTabItem, DefaultStrings.DetailTabSaju };
            for (int I = 0; I < 2; I++)
            {
                RectTransform TabRt = NewRect(TabNames[I], TabRow);
                Image TabImg = Img(TabRt, I == 0 ? TabActive : TabIdle, Color.white, true, true);
                Button B = TabRt.gameObject.AddComponent<Button>();
                StyleButton(B, TabImg);
                RectTransform LabelRt = NewRect("Label", TabRt); Stretch(LabelRt, 0, 0, 0, 0);
                TabLabels[I] = Txt(LabelRt, TabTexts[I], Sans, 30, TextAlignmentOptions.Center, I == 0 ? Hex("#241A0E") : Muted);
                TabLabels[I].fontStyle = FontStyles.Bold;
                TabButtons[I] = B;
            }

            // 페이지 ① 아이템 정보
            RectTransform ItemPage = NewRect("ItemInfoPage", Detail); Stretch(ItemPage, 0, 0, 0, 90);
            RectTransform NameRt = NewRect("ItemName", ItemPage); Place(NameRt, 44, 20, 596, 76);
            TextMeshProUGUI ItemName = Txt(NameRt, "", Serif, 56, TextAlignmentOptions.MidlineLeft, Ink);
            ItemName.fontStyle = FontStyles.Bold;
            ItemName.enableAutoSizing = true; ItemName.fontSizeMin = 32; ItemName.fontSizeMax = 56;
            RectTransform KindRt = NewRect("ItemKindTag", ItemPage); Place(KindRt, 40, 102, 220, 48);
            Img(KindRt, LoadSprite(SpriteDir + "T_UI_BrushTag.png"), Color.white, true);
            RectTransform KindTxtRt = NewRect("ItemKind", KindRt); Stretch(KindTxtRt, 0, 0, 0, 0);
            TextMeshProUGUI ItemKind = Txt(KindTxtRt, "", Sans, 26, TextAlignmentOptions.Center, Text);
            ItemKind.fontStyle = FontStyles.Bold;
            RectTransform DescRt = NewRect("ItemDescription", ItemPage); Place(DescRt, 48, 160, 588, 124);
            TextMeshProUGUI ItemDesc = Txt(DescRt, "", Sans, 30, TextAlignmentOptions.TopLeft, Ink);
            ItemDesc.textWrappingMode = TextWrappingModes.Normal;
            ItemDesc.overflowMode = TextOverflowModes.Ellipsis;
            ItemDesc.lineSpacing = 10f;
            RectTransform Div2 = NewRect("Divider2", ItemPage); Place(Div2, 40, 294, 604, 4);
            Img(Div2, Divider, new Color(Ink.r, Ink.g, Ink.b, 0.7f), false);
            RectTransform EffectRt = NewRect("ItemEffect", ItemPage); Place(EffectRt, 48, 306, 588, 52);
            RectTransform HeartRt = NewRect("Heart", EffectRt); Place(HeartRt, 0, 6, 40, 40);
            Img(HeartRt, LoadSprite(IconDir + "T_Icon_Heart.png"), Color.white, false);
            RectTransform EffTxtRt = NewRect("Text", EffectRt); Place(EffTxtRt, 56, 0, 532, 52);
            TextMeshProUGUI EffectText = Txt(EffTxtRt, "", Sans, 30, TextAlignmentOptions.MidlineLeft, Hex("#6B2A25"));
            EffectText.fontStyle = FontStyles.Bold;
            RectTransform ActRt = NewRect("ActionButton", ItemPage); Place(ActRt, 112, 360, 460, 84);
            Image ActImg = Img(ActRt, LoadSprite(SpriteDir + "T_UI_BrushButton.png"), Color.white, true, true);
            Button ActButton = ActRt.gameObject.AddComponent<Button>();
            StyleButton(ActButton, ActImg);
            RectTransform ActLblRt = NewRect("Label", ActRt); Stretch(ActLblRt, 40, 0, 40, 0);
            TextMeshProUGUI ActLabel = Txt(ActLblRt, DefaultStrings.ActionUse, Sans, 44, TextAlignmentOptions.Center, Text);
            ActLabel.fontStyle = FontStyles.Bold;

            // 페이지 ② 우리 사주 (기본 숨김, 탭으로 전환). 블록 2개: 나 / 동료 — 닉네임·오행·주스킬
            RectTransform SajuPage = NewRect("SajuPage", Detail); Stretch(SajuPage, 0, 0, 0, 90);
            TextMeshProUGUI[] MemberTexts = new TextMeshProUGUI[8];
            string[] MemberNames = { "LocalMember", "PartnerMember" };
            for (int M = 0; M < 2; M++)
            {
                float Y0 = 12f + M * 214f; // [2026-11-08 변경] 패널 540 높이에 맞춰 블록 압축
                RectTransform Block = NewRect(MemberNames[M], SajuPage); Place(Block, 0, Y0, 684, 200);
                RectTransform MTitleRt = NewRect("Title", Block); Place(MTitleRt, 48, 0, 588, 52);
                MemberTexts[M * 4] = Txt(MTitleRt, "", Serif, 36, TextAlignmentOptions.MidlineLeft, Ink);
                MemberTexts[M * 4].fontStyle = FontStyles.Bold;
                string[] LineNames = { "Nickname", "Element", "Skill" };
                for (int L = 0; L < 3; L++)
                {
                    RectTransform LineRt = NewRect(LineNames[L], Block); Place(LineRt, 56, 60 + L * 44, 580, 40);
                    MemberTexts[M * 4 + 1 + L] = Txt(LineRt, "", Sans, 28, TextAlignmentOptions.MidlineLeft, Ink);
                    MemberTexts[M * 4 + 1 + L].richText = true;
                }

                if (M == 0)
                {
                    RectTransform MDiv = NewRect("Divider", SajuPage); Place(MDiv, 40, Y0 + 204, 604, 4);
                    Img(MDiv, Divider, new Color(Ink.r, Ink.g, Ink.b, 0.7f), false);
                }
            }

            SajuPage.gameObject.SetActive(false);

            // ---- 하단 조작 안내 (구현된 키만: I, ESC) ----
            RectTransform Footer = NewRect("Footer", Content); Place(Footer, 1000, 880, 824, 46); // [2026-11-08 변경] 패널 바로 아래
            TextMeshProUGUI Controls = Txt(Footer, DefaultStrings.Controls, Sans, 28, TextAlignmentOptions.MidlineRight, Muted);
            Controls.richText = true;

            // ---- InventoryView 연결 ----
            SetRefs(View,
                ("PanelRoot", Panel.gameObject), ("FadeGroup", Fade), ("InkGroup", InkGroup), ("InkRect", Dimmer), ("ContentGroup", ContentGroup),
                ("TitleText", Title), ("LocalChipText", LocalChipLabel), ("PartnerChipText", PartnerChipLabel),
                ("PotionHeaderText", PotionHeader), ("PotionListRoot", PotionList), ("PotionRowPrefab", PotionRowPrefab),
                ("EquipmentHeaderText", EquipHeader), ("EquipmentRowRoot", EquipRow), ("EquipmentCardPrefab", EquipCardPrefab),
                ("LootHeaderText", LootHeader), ("SlotGrid", Grid), ("SlotPrefab", SlotPrefab), ("SlotCountText", SlotCount),
                ("ItemTabButton", TabButtons[0]), ("SajuTabButton", TabButtons[1]), ("ItemTabLabel", TabLabels[0]), ("SajuTabLabel", TabLabels[1]),
                ("TabIdleSprite", TabIdle), ("TabActiveSprite", TabActive), ("ItemInfoPage", ItemPage.gameObject), ("SajuPage", SajuPage.gameObject),
                ("ItemNameText", ItemName), ("ItemKindText", ItemKind), ("ItemDescriptionText", ItemDesc),
                ("ItemEffectRoot", EffectRt.gameObject), ("ItemEffectText", EffectText), ("ItemEffectIcon", HeartRt.gameObject), ("ActionButton", ActButton), ("ActionLabel", ActLabel),
                ("LocalMember.Title", MemberTexts[0]), ("LocalMember.Nickname", MemberTexts[1]), ("LocalMember.Element", MemberTexts[2]), ("LocalMember.Skill", MemberTexts[3]),
                ("PartnerMember.Title", MemberTexts[4]), ("PartnerMember.Nickname", MemberTexts[5]), ("PartnerMember.Element", MemberTexts[6]), ("PartnerMember.Skill", MemberTexts[7]),
                ("ControlsText", Controls));

            Panel.gameObject.SetActive(false);
            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(CanvasGo, CanvasPrefabPath);
            Object.DestroyImmediate(CanvasGo);
            Debug.Log("[InventoryUiPrefabBuilder] 저장: " + (Saved != null ? CanvasPrefabPath : "실패") + " (+ PF_InventoryPotionRow, PF_InventoryEquipCard)");
        }
    }
}
