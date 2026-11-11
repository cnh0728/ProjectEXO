using System.Collections.Generic;
using System.Reflection;
using ProjectEXO.Networking;
using ProjectEXO.Networking.Flow;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-08 추가] 정식 게임 흐름 씬 빌더 (DEC-057). 메뉴 ProjectEXO/Flow/Build Game Flow Scenes.
    /// ① LV_Game_Gyeongbokgung: LV_DEV_Gyeongbokgung을 다른 이름으로 저장한 뒤 NetworkManager·NetSpikeBootstrap·CombatDebugHud·EventSystem을 지우고,
    ///    게이트를 2명 규칙으로(bAllowSoloForDebug=false), LevelEndTrigger(FinalBoss = 씬의 PF_Enemy)를 추가한다.
    /// ② LV_MainMenu: 카메라 + NetworkManager(UnityTransport, PlayerPrefab 비움, 기본 프리팹 목록) + GameFlow 루트(컨트롤러·EventSystem·Canvas UI).
    /// ③ 빌드 목록: LV_MainMenu를 0번, LV_Game을 마지막에 넣는다. ④ DA_LoadingTips가 없으면 만든다.
    /// 주의: 같은 경로의 씬을 덮어쓴다. 아트가 LV_MainMenu의 UI나 LV_Game을 손으로 고친 뒤에는 다시 실행하지 않는다 (DEV 씬·아트 씬은 수정하지 않는다).
    /// </summary>
    public static class GameFlowSceneBuilder
    {
        private const string DevScenePath = "Assets/Scenes/LV_DEV_Gyeongbokgung.unity";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string MenuScenePath = "Assets/Scenes/LV_MainMenu.unity";
        private const string TipsPath = "Assets/Data/UI/DA_LoadingTips.asset";
        private const string PlayerPrefabPath = "Assets/Prefabs/PF_Player.prefab";
        private const string FontPath = "Assets/Art/UI/Fonts/KR_Sans SDF.asset";
        // [2026-11-11 추가] 명식 입력·결과 창 (DEC-059)
        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";
        private const string SajuStatPath = "Assets/Data/Combat/DA_SajuStat.asset";
        private const string SajuPanelName = "SajuPanel";
        private const string LobbySajuTextName = "LobbySajuText";
        /// <summary>NGO가 만든 DefaultNetworkPrefabs 목록 (LV_DEV의 NetworkManager가 쓰는 것과 같다).</summary>
        private const string DefaultPrefabsListGuid = "d4fff0acca22de645ab08bd1adb51489";
        private static readonly string[] GameSceneRemovedRoots = { "NetworkManager", "NetSpikeBootstrap", "CombatDebugHud", "EventSystem" };
        private static readonly string[] DefaultTips =
        {
            "태세 게이지는 두 사람의 협동 연계가 이어질 때만 깎인다.",
            "표식은 적 하나에 한 개. 내가 새기고, 동료가 끝낸다.",
            "패링은 방어가 아니다. 맞는 순간에만 흘릴 수 있다.",
            "사주의 일간이 당신의 주특기를 정한다. 화·수·목·금·토.",
            "경복궁의 밤은 길다. 서로의 등을 지켜라."
        };

        private static readonly Color PanelColor = new Color32(0x0E, 0x0B, 0x09, 0xFF);
        private static readonly Color ButtonColor = new Color32(0x6B, 0x3A, 0x2A, 0xFF);
        private static readonly Color FieldColor = new Color32(0x2A, 0x24, 0x1F, 0xFF);
        private static readonly Color TextColor = new Color32(0xF0, 0xE6, 0xD2, 0xFF);

        [MenuItem("ProjectEXO/Flow/Build Game Flow Scenes")]
        public static void Build()
        {
            EnsureTips();
            EnsureSajuUi(); // [2026-11-11 추가]
            BuildGameScene();
            BuildMenuScene();
            UpdateBuildSettings();
            RefreshNetworkObjectHashes(GameScenePath);
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Debug.Log($"[GameFlowSceneBuilder] 완료: {MenuScenePath}, {GameScenePath}, {TipsPath}");
        }

        /// <summary>
        /// [2026-11-11 추가] 이미 있는 LV_MainMenu에 명식 입력·결과 창과 로비의 일주 표시 줄만 넣는다 (DEC-059).
        /// 씬의 나머지(컨트롤러 인스펙터 값, 손으로 고친 UI)는 건드리지 않는다. 다시 실행하면 명식 창만 새로 만든다.
        /// 전체 재생성(Build Game Flow Scenes)과 달리 LV_Game은 열지 않는다.
        /// </summary>
        [MenuItem("ProjectEXO/Flow/Add Saju Panel To Main Menu")]
        public static void AddSajuPanelToMainMenu()
        {
            EnsureSajuUi();
            Scene Scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            GameFlowView View = FindInScene<GameFlowView>(Scene);
            if (View == null)
            {
                throw new System.Exception($"{MenuScenePath}에 GameFlowView가 없다. 먼저 Build Game Flow Scenes로 씬을 만든다.");
            }

            MakeResources(out TMP_DefaultControls.Resources Res, out DefaultControls.Resources UiRes);
            SerializedObject So = new SerializedObject(View);
            InstallSajuUi(View.transform, So, Res, UiRes);
            So.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(Scene);
            EditorSceneManager.SaveScene(Scene);
            Debug.Log($"[GameFlowSceneBuilder] 명식 창 추가 완료: {MenuScenePath}, {SajuUiPath}");
        }

        private static void EnsureSajuUi()
        {
            if (AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath) != null)
            {
                return;
            }

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SajuUiPath));
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SajuUiData>(), SajuUiPath);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureTips()
        {
            if (AssetDatabase.LoadAssetAtPath<LoadingTipsData>(TipsPath) != null)
            {
                return;
            }

            LoadingTipsData Tips = ScriptableObject.CreateInstance<LoadingTipsData>();
            SerializedObject So = new SerializedObject(Tips);
            SerializedProperty Arr = So.FindProperty("Tips");
            Arr.arraySize = DefaultTips.Length;
            for (int I = 0; I < DefaultTips.Length; I++)
            {
                Arr.GetArrayElementAtIndex(I).stringValue = DefaultTips[I];
            }

            So.ApplyModifiedPropertiesWithoutUndo();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(TipsPath));
            AssetDatabase.CreateAsset(Tips, TipsPath);
            AssetDatabase.SaveAssets();
        }

        private static void BuildGameScene()
        {
            Scene Scene = EditorSceneManager.OpenScene(DevScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(Scene, GameScenePath))
            {
                throw new System.Exception("LV_Game 저장 실패: " + GameScenePath);
            }

            Scene = SceneManager.GetSceneByPath(GameScenePath);
            foreach (GameObject Root in Scene.GetRootGameObjects())
            {
                if (System.Array.IndexOf(GameSceneRemovedRoots, Root.name) >= 0)
                {
                    Object.DestroyImmediate(Root);
                }
            }

            // 정식 씬은 2명 규칙 (DEC-001). 혼자 테스트는 LV_DEV에서
            NetworkSessionGate Gate = FindInScene<NetworkSessionGate>(Scene);
            if (Gate != null)
            {
                SerializedObject GateSo = new SerializedObject(Gate);
                GateSo.FindProperty("bAllowSoloForDebug").boolValue = false;
                GateSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject TriggerGo = new GameObject("LevelEndTrigger", typeof(NetworkObject), typeof(LevelEndTrigger));
            SceneManager.MoveGameObjectToScene(TriggerGo, Scene);
            SerializedObject TriggerSo = new SerializedObject(TriggerGo.GetComponent<LevelEndTrigger>());
            TriggerSo.FindProperty("FinalBoss").objectReferenceValue = FindInScene<NetworkEnemy>(Scene);
            TriggerSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(Scene);
            EditorSceneManager.SaveScene(Scene);
        }

        private static void BuildMenuScene()
        {
            Scene Scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera Cam = Object.FindFirstObjectByType<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = PanelColor;

            GameObject ManagerGo = new GameObject("NetworkManager");
            UnityTransport Transport = ManagerGo.AddComponent<UnityTransport>();
            NetworkManager Manager = ManagerGo.AddComponent<NetworkManager>();
            Manager.NetworkConfig ??= new NetworkConfig();
            Manager.NetworkConfig.NetworkTransport = Transport;
            Manager.NetworkConfig.EnableSceneManagement = true;
            Manager.NetworkConfig.PlayerPrefab = null; // GameFlowController가 레벨 로드 후 직접 스폰
            Manager.NetworkConfig.Prefabs ??= new NetworkPrefabs();
            Manager.NetworkConfig.Prefabs.NetworkPrefabsLists ??= new List<NetworkPrefabsList>();
            // [2026-11-11 변경] NGO가 NetworkManager를 붙일 때 기본 목록을 스스로 넣는 경우가 있어 같은 목록이 두 번 들어갔다
            // (Play 때 프리팹마다 "duplicate GlobalObjectIdHash source entry" Error). 이미 있으면 넣지 않는다.
            NetworkPrefabsList DefaultList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(AssetDatabase.GUIDToAssetPath(DefaultPrefabsListGuid));
            if (!Manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(DefaultList))
            {
                Manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(DefaultList);
            }

            GameObject Root = new GameObject("GameFlow");
            GameFlowController Controller = Root.AddComponent<GameFlowController>();
            GameObject EventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EventSystemGo.transform.SetParent(Root.transform, false);
            GameFlowView View = BuildCanvas(Root.transform);

            // 씬 에셋 참조를 넣으려면 먼저 파일이 있어야 한다
            EditorSceneManager.SaveScene(Scene, MenuScenePath);

            SerializedObject So = new SerializedObject(Controller);
            So.FindProperty("Manager").objectReferenceValue = Manager;
            So.FindProperty("View").objectReferenceValue = View;
            So.FindProperty("PlayerPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponent<NetworkObject>();
            // 씬을 Single로 열고 닫는 동안 미참조 에셋이 언로드되므로(가짜 null) 에셋 참조는 여기서 다시 읽는다
            So.FindProperty("LoadingTips").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LoadingTipsData>(TipsPath);
            SetSceneEntry(So.FindProperty("MainMenuScene"), MenuScenePath);
            SetSceneEntry(So.FindProperty("GameScene"), GameScenePath);
            So.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(Scene);
            EditorSceneManager.SaveScene(Scene);
        }

        private static void SetSceneEntry(SerializedProperty Entry, string ScenePath)
        {
            Entry.FindPropertyRelative("SceneAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Entry.FindPropertyRelative("ScenePath").stringValue = ScenePath;
        }

        private static void UpdateBuildSettings()
        {
            var Scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuScenePath, true) };
            foreach (EditorBuildSettingsScene Existing in EditorBuildSettings.scenes)
            {
                if (Existing.path != MenuScenePath && Existing.path != GameScenePath)
                {
                    Scenes.Add(Existing);
                }
            }

            Scenes.Add(new EditorBuildSettingsScene(GameScenePath, true));
            EditorBuildSettings.scenes = Scenes.ToArray();
        }

        /// <summary>다른 이름으로 저장한 씬의 NetworkObject는 GlobalObjectIdHash가 옛 씬 기준이다. 다시 열어 OnValidate(internal)로 재계산하고 저장한다.</summary>
        private static void RefreshNetworkObjectHashes(string ScenePath)
        {
            Scene Scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            MethodInfo OnValidate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (NetworkObject Obj in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (Obj.gameObject.scene == Scene)
                {
                    OnValidate?.Invoke(Obj, null);
                }
            }

            EditorSceneManager.MarkSceneDirty(Scene);
            EditorSceneManager.SaveScene(Scene);
        }

        private static T FindInScene<T>(Scene Scene) where T : Component
        {
            foreach (GameObject Root in Scene.GetRootGameObjects())
            {
                T Found = Root.GetComponentInChildren<T>(true);
                if (Found != null)
                {
                    return Found;
                }
            }

            return null;
        }

        // ---------- UI ----------

        private static GameFlowView BuildCanvas(Transform Parent)
        {
            GameObject CanvasGo = new GameObject("GameFlowCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            CanvasGo.transform.SetParent(Parent, false);
            Canvas Canvas = CanvasGo.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100; // 전투 HUD·인벤토리 캔버스 위
            CanvasScaler Scaler = CanvasGo.GetComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1920f, 1080f);
            Scaler.matchWidthOrHeight = 0.5f;

            MakeResources(out TMP_DefaultControls.Resources Res, out DefaultControls.Resources UiRes);
            GameFlowView View = CanvasGo.AddComponent<GameFlowView>();
            SerializedObject So = new SerializedObject(View);

            // 메인 화면
            GameObject Main = Panel("MainMenuPanel", CanvasGo.transform);
            RectTransform MainColumn = Column(Main.transform, 520f);
            Text(MainColumn, Res, "Title", "화수목토", 72f, 110f);
            So.FindProperty("NicknameInput").objectReferenceValue = Input(MainColumn, Res, "NicknameInput", "닉네임 (비우면 자동)");
            So.FindProperty("PlayButton").objectReferenceValue = Button(MainColumn, Res, "PlayButton", "게임 시작");
            So.FindProperty("SettingsButton").objectReferenceValue = Button(MainColumn, Res, "SettingsButton", "설정");
            So.FindProperty("QuitButton").objectReferenceValue = Button(MainColumn, Res, "QuitButton", "종료");
            So.FindProperty("MainStatusText").objectReferenceValue = Text(MainColumn, Res, "MainStatusText", string.Empty, 22f, 40f);
            So.FindProperty("MainMenuPanel").objectReferenceValue = Main;

            // [2026-11-08 추가] 설정 패널: 메인 패널의 자식으로 위에 덮는다 (소리·전체 화면·해상도)
            GameObject Settings = Panel("SettingsPanel", Main.transform);
            RectTransform SettingsColumn = Column(Settings.transform, 520f);
            Text(SettingsColumn, Res, "Title", "설정", 48f, 90f);
            So.FindProperty("VolumeSlider").objectReferenceValue = LabeledSlider(SettingsColumn, Res, UiRes, "VolumeSlider", "소리 크기");
            So.FindProperty("FullscreenToggle").objectReferenceValue = Toggle(SettingsColumn, Res, UiRes, "FullscreenToggle", "전체 화면");
            So.FindProperty("ResolutionDropdown").objectReferenceValue = LabeledDropdown(SettingsColumn, Res, "ResolutionDropdown", "해상도");
            So.FindProperty("SettingsCloseButton").objectReferenceValue = Button(SettingsColumn, Res, "SettingsCloseButton", "닫기");
            So.FindProperty("SettingsPanel").objectReferenceValue = Settings;

            // 로비
            GameObject Lobby = Panel("LobbyPanel", CanvasGo.transform);
            RectTransform LobbyColumn = Column(Lobby.transform, 520f);
            Text(LobbyColumn, Res, "Title", "함께할 사람을 모으기", 48f, 90f);
            So.FindProperty("HostButton").objectReferenceValue = Button(LobbyColumn, Res, "HostButton", "방 만들기 (호스트)");
            So.FindProperty("JoinCodeInput").objectReferenceValue = Input(LobbyColumn, Res, "JoinCodeInput", "참가 코드 입력");
            So.FindProperty("JoinButton").objectReferenceValue = Button(LobbyColumn, Res, "JoinButton", "참가");
            So.FindProperty("JoinCodeText").objectReferenceValue = Text(LobbyColumn, Res, "JoinCodeText", string.Empty, 36f, 60f);
            So.FindProperty("LobbyStatusText").objectReferenceValue = Text(LobbyColumn, Res, "LobbyStatusText", string.Empty, 24f, 48f);
            So.FindProperty("StartButton").objectReferenceValue = Button(LobbyColumn, Res, "StartButton", "게임 시작");
            So.FindProperty("LeaveButton").objectReferenceValue = Button(LobbyColumn, Res, "LeaveButton", "뒤로");
            So.FindProperty("LobbyPanel").objectReferenceValue = Lobby;

            // 로딩 오버레이 (시네마틱 자리: PlayableDirector에 타임라인만 연결하면 된다)
            GameObject Loading = Panel("LoadingPanel", CanvasGo.transform);
            PlayableDirector LoadingDirector = Loading.AddComponent<PlayableDirector>();
            LoadingDirector.playOnAwake = false;
            TextMeshProUGUI LoadingTitle = Text(Loading.transform, Res, "LoadingTitle", "불러오는 중…", 40f, 60f);
            Anchor(LoadingTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 60f), Vector2.zero);
            TextMeshProUGUI Tip = Text(Loading.transform, Res, "LoadingTipText", string.Empty, 26f, 90f);
            Anchor(Tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(1400f, 90f), new Vector2(0f, 110f));
            So.FindProperty("LoadingPanel").objectReferenceValue = Loading;
            So.FindProperty("LoadingTipText").objectReferenceValue = Tip;
            So.FindProperty("LoadingCinematic").objectReferenceValue = LoadingDirector;

            // 엔딩
            GameObject Ending = Panel("EndingPanel", CanvasGo.transform);
            PlayableDirector EndingDirector = Ending.AddComponent<PlayableDirector>();
            EndingDirector.playOnAwake = false;
            RectTransform EndingColumn = Column(Ending.transform, 700f);
            Text(EndingColumn, Res, "Title", "끝", 96f, 140f);
            So.FindProperty("EndingText").objectReferenceValue = Text(EndingColumn, Res, "EndingText", "두 사람의 길은 여기서 한 번 멈춘다.", 28f, 60f);
            So.FindProperty("ReturnButton").objectReferenceValue = Button(EndingColumn, Res, "ReturnButton", "메인으로");
            So.FindProperty("EndingPanel").objectReferenceValue = Ending;
            So.FindProperty("EndingCinematic").objectReferenceValue = EndingDirector;
            So.ApplyModifiedPropertiesWithoutUndo();

            TMP_FontAsset Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            foreach (TMP_Text T in CanvasGo.GetComponentsInChildren<TMP_Text>(true))
            {
                if (Font != null)
                {
                    T.font = Font;
                }

                T.color = TextColor;
            }

            // [2026-11-11 추가] 명식 입력·결과 창 + 로비의 일주 표시 줄 (DEC-059). 위의 공통 글자색을 덮지 않도록 그 뒤에 만든다.
            InstallSajuUi(CanvasGo.transform, So, Res, UiRes);
            So.ApplyModifiedPropertiesWithoutUndo();

            Settings.SetActive(false);
            Lobby.SetActive(false);
            Loading.SetActive(false);
            Ending.SetActive(false);
            return View;
        }

        // ---------- [2026-11-11 추가] 명식 입력·결과 창 (DEC-059 ⑧) ----------
        // 색은 DA_SajuUi의 오방색 토큰에서 읽는다. 한지·먹 번짐 텍스처는 외부 에셋 없이 단색 판 + 얇은 테두리로 대신한다(임시).

        /// <summary>캔버스에 명식 창을 (다시) 만들고, 로비 패널에 일주 표시 줄이 없으면 넣은 뒤 GameFlowView에 연결한다.</summary>
        private static void InstallSajuUi(Transform Canvas, SerializedObject ViewSo, TMP_DefaultControls.Resources Res, DefaultControls.Resources UiRes)
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            TMP_FontAsset Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            Transform Old = Canvas.Find(SajuPanelName);
            if (Old != null)
            {
                Object.DestroyImmediate(Old.gameObject);
            }

            SajuSetupView Saju = BuildSajuPanel(Canvas, Res, Ui, Font);
            // 메인·로비 위, 로딩·엔딩 아래
            Transform Loading = Canvas.Find("LoadingPanel");
            if (Loading != null)
            {
                Saju.transform.SetSiblingIndex(Loading.GetSiblingIndex());
            }

            ViewSo.FindProperty("SajuSetup").objectReferenceValue = Saju;

            GameObject Lobby = ViewSo.FindProperty("LobbyPanel").objectReferenceValue as GameObject;
            Transform LobbyColumn = Lobby != null ? Lobby.transform.Find("Column") : null;
            if (LobbyColumn != null)
            {
                Transform Existing = LobbyColumn.Find(LobbySajuTextName);
                TextMeshProUGUI LobbySaju = Existing != null ? Existing.GetComponent<TextMeshProUGUI>() : Text(LobbyColumn, Res, LobbySajuTextName, string.Empty, 26f, 44f);
                LobbySaju.transform.SetSiblingIndex(Mathf.Min(1, LobbyColumn.childCount - 1)); // 제목 바로 아래
                StyleText(LobbySaju, Font, Ui.GoldYellow);
                ViewSo.FindProperty("LobbySajuText").objectReferenceValue = LobbySaju;
            }

            Saju.gameObject.SetActive(false);
        }

        private static SajuSetupView BuildSajuPanel(Transform Canvas, TMP_DefaultControls.Resources Res, SajuUiData Ui, TMP_FontAsset Font)
        {
            // 화면 전체를 덮는 먹색 배경 (뒤의 메인 화면 입력을 막는다)
            GameObject Root = Panel(SajuPanelName, Canvas);
            Root.GetComponent<Image>().color = Ui.InkBlack;
            CanvasGroup Group = Root.AddComponent<CanvasGroup>();
            AudioSource Sfx = Root.AddComponent<AudioSource>();
            Sfx.playOnAwake = false;
            SajuSetupView View = Root.AddComponent<SajuSetupView>();
            SerializedObject So = new SerializedObject(View);
            So.FindProperty("UiData").objectReferenceValue = Ui;
            So.FindProperty("SajuStat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ProjectEXO.Combat.Data.SajuStatData>(SajuStatPath);
            So.FindProperty("Group").objectReferenceValue = Group;
            So.FindProperty("Sfx").objectReferenceValue = Sfx;

            // 족자: 먹 회색 판 + 금박 테두리 + 위아래 축(軸)
            GameObject Scroll = Box("Scroll", Root.transform, Ui.InkGray, Ui.GoldYellow, 2f);
            Anchor((RectTransform)Scroll.transform, new Vector2(0.5f, 0.5f), new Vector2(1120f, 900f), Vector2.zero);
            Rod("RodTop", Scroll.transform, Ui.GoldYellow, 1f);
            Rod("RodBottom", Scroll.transform, Ui.GoldYellow, 0f);

            // ---- 입력 창 ----
            GameObject InputPage = Page("InputPage", Scroll.transform);
            RectTransform InputColumn = Column(InputPage.transform, 720f);
            So.FindProperty("InputTitleText").objectReferenceValue = StyleText(Text(InputColumn, Res, "Title", Ui.InputTitle, 52f, 96f), Font, Ui.PaperWhite);
            So.FindProperty("InputGuideText").objectReferenceValue = StyleText(Text(InputColumn, Res, "Guide", Ui.InputGuide, 24f, 96f), Font, Ui.PaperWhite);
            RectTransform DateRow = Row("DateRow", InputColumn, 64f, 10f);
            DateRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false; // 드롭다운만 늘어나고 "년/월/일" 글자는 제 너비
            So.FindProperty("YearDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "YearDropdown", 2f, Ui, Font);
            So.FindProperty("YearLabelText").objectReferenceValue = RowLabel(DateRow, Res, "YearLabel", Ui.YearLabel, Font, Ui.PaperWhite);
            So.FindProperty("MonthDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "MonthDropdown", 1f, Ui, Font);
            So.FindProperty("MonthLabelText").objectReferenceValue = RowLabel(DateRow, Res, "MonthLabel", Ui.MonthLabel, Font, Ui.PaperWhite);
            So.FindProperty("DayDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "DayDropdown", 1f, Ui, Font);
            So.FindProperty("DayLabelText").objectReferenceValue = RowLabel(DateRow, Res, "DayLabel", Ui.DayLabel, Font, Ui.PaperWhite);
            Spacer(InputColumn, 20f);
            So.FindProperty("SubmitButton").objectReferenceValue = InkButton(InputColumn, Res, "SubmitButton", Ui.SubmitLabel, Ui.SealRed, Ui.PaperWhite, Ui, Font);
            So.FindProperty("RandomButton").objectReferenceValue = InkButton(InputColumn, Res, "RandomButton", Ui.RandomLabel, Ui.InkBlack, Ui.PaperWhite, Ui, Font);
            So.FindProperty("BackButton").objectReferenceValue = InkButton(InputColumn, Res, "BackButton", Ui.BackLabel, Ui.InkBlack, Ui.PaperWhite, Ui, Font);
            So.FindProperty("InputPage").objectReferenceValue = InputPage;

            // ---- 결과 창 (기획안 9장: 일간·주스킬 → 스킬 5종 배율 → 8글자) ----
            GameObject ResultPage = Page("ResultPage", Scroll.transform);
            RectTransform ResultColumn = Column(ResultPage.transform, 1000f);
            So.FindProperty("ResultTitleText").objectReferenceValue = StyleText(Text(ResultColumn, Res, "Title", Ui.ResultTitle, 44f, 64f), Font, Ui.PaperWhite);
            So.FindProperty("DayMasterText").objectReferenceValue = StyleText(Text(ResultColumn, Res, "DayMasterText", string.Empty, 32f, 50f), Font, Ui.GoldYellow);

            So.FindProperty("SkillSectionTitleText").objectReferenceValue = StyleText(Text(ResultColumn, Res, "SkillSectionTitle", Ui.SkillSectionTitle, 22f, 30f), Font, Ui.PaperWhite);
            RectTransform SkillRow = Row("SkillRow", ResultColumn, 96f, 12f);
            SerializedProperty SkillRows = So.FindProperty("SkillRows");
            SkillRows.arraySize = 5;
            for (int I = 0; I < 5; I++)
            {
                GameObject Cell = Box("Skill" + I, SkillRow, Ui.InkBlack, Ui.PaperWhite, 1f);
                Cell.AddComponent<LayoutElement>().flexibleWidth = 1f;
                RectTransform CellColumn = Stack(Cell.transform, 2f, 6f);
                SerializedProperty RowProp = SkillRows.GetArrayElementAtIndex(I);
                RowProp.FindPropertyRelative("Name").objectReferenceValue = StyleText(Text(CellColumn, Res, "Name", string.Empty, 19f, 26f), Font, Ui.PaperWhite);
                RowProp.FindPropertyRelative("Value").objectReferenceValue = StyleText(Text(CellColumn, Res, "Value", string.Empty, 30f, 36f), Font, Ui.PaperWhite);
                RowProp.FindPropertyRelative("PrimaryMark").objectReferenceValue = StyleText(Text(CellColumn, Res, "PrimaryMark", string.Empty, 17f, 20f), Font, Ui.GoldYellow);
            }

            RectTransform PillarRow = Row("PillarRow", ResultColumn, 392f, 18f);
            SerializedProperty Pillars = So.FindProperty("Pillars");
            Pillars.arraySize = 4;
            for (int I = 0; I < 4; I++)
            {
                bool bDayPillar = I == 1; // 화면 순서 시/일/월/연 — 일주만 금박 테두리
                GameObject PillarBox = Box("Pillar" + I, PillarRow, Ui.InkBlack, bDayPillar ? Ui.GoldYellow : Ui.InkGray, bDayPillar ? 3f : 1f);
                PillarBox.AddComponent<LayoutElement>().flexibleWidth = 1f;
                RectTransform PillarColumn = Stack(PillarBox.transform, 6f, 12f);
                SerializedProperty PillarProp = Pillars.GetArrayElementAtIndex(I);
                string Title = I < Ui.PillarTitles.Length ? Ui.PillarTitles[I] : string.Empty;
                PillarProp.FindPropertyRelative("Title").objectReferenceValue = StyleText(Text(PillarColumn, Res, "Title", Title, 24f, 32f), Font, bDayPillar ? Ui.GoldYellow : Ui.PaperWhite);
                Glyph(PillarColumn, Res, "Stem", PillarProp.FindPropertyRelative("Stem"), Ui, Font);
                Glyph(PillarColumn, Res, "Branch", PillarProp.FindPropertyRelative("Branch"), Ui, Font);
                // 모든 기둥에 같은 높이의 줄을 둬 정렬을 맞추고, 일주의 것만 "본명" 표시로 쓴다
                TextMeshProUGUI Badge = StyleText(Text(PillarColumn, Res, bDayPillar ? "BirthDayPillarBadge" : "BadgeSpacer", bDayPillar ? Ui.BirthDayPillarBadge : string.Empty, 20f, 26f), Font, Ui.GoldYellow); // 작은 글자는 적색이 어두운 판에서 잘 안 보여 금색
                if (bDayPillar)
                {
                    So.FindProperty("BirthDayPillarBadge").objectReferenceValue = Badge;
                }
            }

            RectTransform ButtonRow = Row("ButtonRow", ResultColumn, 112f, 48f);
            ButtonRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Button Reinput = InkButton(ButtonRow, Res, "ReinputButton", Ui.ReinputLabel, Ui.InkBlack, Ui.PaperWhite, Ui, Font);
            Reinput.GetComponent<LayoutElement>().preferredWidth = 260f;
            // 확인 = 붉은 낙관(정사각 인장)
            Button Confirm = InkButton(ButtonRow, Res, "ConfirmButton", Ui.ConfirmLabel, Ui.SealRed, Ui.PaperWhite, Ui, Font);
            LayoutElement ConfirmLayout = Confirm.GetComponent<LayoutElement>();
            ConfirmLayout.preferredWidth = 112f;
            ConfirmLayout.preferredHeight = 112f;
            Confirm.GetComponentInChildren<TMP_Text>().fontSize = 34f;
            So.FindProperty("ReinputButton").objectReferenceValue = Reinput;
            So.FindProperty("ConfirmButton").objectReferenceValue = Confirm;
            So.FindProperty("ResultPage").objectReferenceValue = ResultPage;

            So.ApplyModifiedPropertiesWithoutUndo();
            ResultPage.SetActive(false);
            return View;
        }

        /// <summary>글자 하나: 오행 색 판(밝은 테두리 — 水의 흑색 판이 배경에 묻히지 않게) + 큰 한자, 그 아래 "한글 · 오행 이름".</summary>
        private static void Glyph(Transform Parent, TMP_DefaultControls.Resources Res, string Name, SerializedProperty Prop, SajuUiData Ui, TMP_FontAsset Font)
        {
            GameObject Plate = Box(Name + "Plate", Parent, Ui.InkGray, Ui.PaperWhite, 1.5f);
            Plate.AddComponent<LayoutElement>().preferredHeight = 108f;
            TextMeshProUGUI Hanja = StyleText(Text(Plate.transform, Res, "Hanja", string.Empty, 76f, 108f), Font, Ui.PaperWhite);
            Object.DestroyImmediate(Hanja.GetComponent<LayoutElement>());
            Stretch(Hanja.rectTransform);
            TextMeshProUGUI Reading = StyleText(Text(Parent, Res, Name + "Reading", string.Empty, 20f, 28f), Font, Ui.PaperWhite);
            Prop.FindPropertyRelative("Plate").objectReferenceValue = Plate.GetComponent<Image>();
            Prop.FindPropertyRelative("Hanja").objectReferenceValue = Hanja;
            Prop.FindPropertyRelative("Reading").objectReferenceValue = Reading;
        }

        /// <summary>단색 판 + 얇은 테두리.</summary>
        private static GameObject Box(string Name, Transform Parent, Color Fill, Color Border, float BorderWidth)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Image), typeof(Outline));
            Go.transform.SetParent(Parent, false);
            Go.GetComponent<Image>().color = Fill;
            Outline Line = Go.GetComponent<Outline>();
            Line.effectColor = Border;
            Line.effectDistance = new Vector2(BorderWidth, BorderWidth);
            Line.useGraphicAlpha = false;
            return Go;
        }

        /// <summary>족자 위아래의 축. 판보다 조금 넓은 가로 막대.</summary>
        private static void Rod(string Name, Transform Parent, Color Color, float AnchorY)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Image));
            Go.transform.SetParent(Parent, false);
            Go.GetComponent<Image>().color = Color;
            Go.GetComponent<Image>().raycastTarget = false;
            RectTransform Rt = (RectTransform)Go.transform;
            Rt.anchorMin = new Vector2(0f, AnchorY);
            Rt.anchorMax = new Vector2(1f, AnchorY);
            Rt.pivot = new Vector2(0.5f, 0.5f);
            Rt.sizeDelta = new Vector2(48f, 14f);
            Rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>부모를 가득 채우는 빈 페이지 (입력/결과 전환 단위).</summary>
        private static GameObject Page(string Name, Transform Parent)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            Stretch((RectTransform)Go.transform);
            return Go;
        }

        private static void Stretch(RectTransform Rt)
        {
            Rt.anchorMin = Vector2.zero;
            Rt.anchorMax = Vector2.one;
            Rt.offsetMin = Vector2.zero;
            Rt.offsetMax = Vector2.zero;
        }

        /// <summary>세로 열 안의 가로 줄. 자식은 같은 높이로 늘어난다.</summary>
        private static RectTransform Row(string Name, Transform Parent, float Height, float Spacing)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            Go.transform.SetParent(Parent, false);
            Go.AddComponent<LayoutElement>().preferredHeight = Height;
            HorizontalLayoutGroup Layout = Go.GetComponent<HorizontalLayoutGroup>();
            Layout.spacing = Spacing;
            Layout.childAlignment = TextAnchor.MiddleCenter;
            Layout.childControlWidth = true;
            Layout.childControlHeight = true;
            Layout.childForceExpandWidth = true;
            Layout.childForceExpandHeight = true;
            return (RectTransform)Go.transform;
        }

        /// <summary>판 안을 가득 채우는 세로 쌓기 (안쪽 여백 포함).</summary>
        private static RectTransform Stack(Transform Parent, float Spacing, float Padding)
        {
            GameObject Go = new GameObject("Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            Go.transform.SetParent(Parent, false);
            Stretch((RectTransform)Go.transform);
            VerticalLayoutGroup Layout = Go.GetComponent<VerticalLayoutGroup>();
            int Pad = Mathf.RoundToInt(Padding);
            Layout.padding = new RectOffset(Pad, Pad, Pad, Pad);
            Layout.spacing = Spacing;
            Layout.childAlignment = TextAnchor.MiddleCenter;
            Layout.childControlWidth = true;
            Layout.childControlHeight = true;
            Layout.childForceExpandWidth = true;
            Layout.childForceExpandHeight = false;
            return (RectTransform)Go.transform;
        }

        private static void Spacer(Transform Parent, float Height)
        {
            GameObject Go = new GameObject("Spacer", typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            Go.AddComponent<LayoutElement>().preferredHeight = Height;
        }

        private static TextMeshProUGUI StyleText(TextMeshProUGUI T, TMP_FontAsset Font, Color Color)
        {
            if (Font != null)
            {
                T.font = Font;
            }

            T.color = Color;
            return T;
        }

        private static TextMeshProUGUI RowLabel(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Content, TMP_FontAsset Font, Color Color)
        {
            TextMeshProUGUI T = StyleText(Text(Parent, Res, Name, Content, 28f, 64f), Font, Color);
            T.alignment = TextAlignmentOptions.MidlineLeft;
            LayoutElement Layout = T.GetComponent<LayoutElement>();
            Layout.preferredWidth = 44f;
            Layout.flexibleWidth = 0f;
            return T;
        }

        /// <summary>먹색 드롭다운. 고른 항목·올려 둔 항목은 청색(선택 상태 색).</summary>
        private static TMP_Dropdown DateDropdown(Transform Parent, TMP_DefaultControls.Resources Res, string Name, float Flex, SajuUiData Ui, TMP_FontAsset Font)
        {
            TMP_Dropdown D = Place<TMP_Dropdown>(TMP_DefaultControls.CreateDropdown(Res), Parent, Name, 64f);
            D.GetComponent<LayoutElement>().flexibleWidth = Flex;
            D.GetComponent<Image>().color = Ui.InkBlack;
            D.ClearOptions(); // 항목은 런타임에 SajuSetupView가 DA_SajuUi의 연도 범위로 채운다
            D.captionText.fontSize = 28f;
            D.itemText.fontSize = 26f;
            D.template.GetComponent<Image>().color = Ui.InkBlack;
            ColorBlock Colors = D.colors;
            Colors.highlightedColor = Ui.SelectBlue;
            Colors.selectedColor = Ui.SelectBlue;
            Colors.pressedColor = Ui.SelectBlue;
            D.colors = Colors;
            Toggle Item = D.template.GetComponentInChildren<Toggle>(true);
            if (Item != null)
            {
                ColorBlock ItemColors = Item.colors;
                ItemColors.normalColor = Ui.InkBlack;
                ItemColors.highlightedColor = Ui.SelectBlue;
                ItemColors.selectedColor = Ui.SelectBlue;
                ItemColors.pressedColor = Ui.SelectBlue;
                Item.colors = ItemColors;
                if (Item.targetGraphic is Image ItemBackground)
                {
                    ItemBackground.color = Color.white; // 색은 ColorBlock이 곱한다
                }
            }

            foreach (TMP_Text T in D.GetComponentsInChildren<TMP_Text>(true))
            {
                StyleText((TextMeshProUGUI)T, Font, Ui.PaperWhite);
            }

            return D;
        }

        /// <summary>단색 버튼 + 금박 테두리. 올려 두면 청색.</summary>
        private static Button InkButton(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Label, Color Fill, Color TextColorValue, SajuUiData Ui, TMP_FontAsset Font)
        {
            Button B = Button(Parent, Res, Name, Label);
            B.GetComponent<Image>().color = Fill;
            Outline Line = B.gameObject.AddComponent<Outline>();
            Line.effectColor = Ui.GoldYellow;
            Line.effectDistance = new Vector2(1.5f, 1.5f);
            Line.useGraphicAlpha = false;
            ColorBlock Colors = B.colors;
            Colors.highlightedColor = Color.Lerp(Color.white, Ui.SelectBlue, 0.6f);
            Colors.selectedColor = Colors.highlightedColor;
            B.colors = Colors;
            StyleText((TextMeshProUGUI)B.GetComponentInChildren<TMP_Text>(), Font, TextColorValue);
            return B;
        }

        /// <summary>TMP 컨트롤과 uGUI 컨트롤(슬라이더·토글)의 기본 스프라이트 묶음. 구조체 타입만 다르고 내용은 같아 한 번에 만든다.</summary>
        private static void MakeResources(out TMP_DefaultControls.Resources Tmp, out DefaultControls.Resources Ui)
        {
            Sprite Standard = Builtin("UI/Skin/UISprite.psd");
            Sprite Background = Builtin("UI/Skin/Background.psd");
            Sprite InputField = Builtin("UI/Skin/InputFieldBackground.psd");
            Sprite Knob = Builtin("UI/Skin/Knob.psd");
            Sprite Checkmark = Builtin("UI/Skin/Checkmark.psd");
            Sprite Dropdown = Builtin("UI/Skin/DropdownArrow.psd");
            Sprite Mask = Builtin("UI/Skin/UIMask.psd");
            Tmp = new TMP_DefaultControls.Resources { standard = Standard, background = Background, inputField = InputField, knob = Knob, checkmark = Checkmark, dropdown = Dropdown, mask = Mask };
            Ui = new DefaultControls.Resources { standard = Standard, background = Background, inputField = InputField, knob = Knob, checkmark = Checkmark, dropdown = Dropdown, mask = Mask };
        }

        private static Sprite Builtin(string Path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(Path);

        private static GameObject Panel(string Name, Transform Parent)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Image));
            Go.transform.SetParent(Parent, false);
            RectTransform Rt = (RectTransform)Go.transform;
            Rt.anchorMin = Vector2.zero;
            Rt.anchorMax = Vector2.one;
            Rt.offsetMin = Vector2.zero;
            Rt.offsetMax = Vector2.zero;
            Go.GetComponent<Image>().color = PanelColor;
            return Go;
        }

        private static RectTransform Column(Transform Parent, float Width)
        {
            GameObject Go = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            Go.transform.SetParent(Parent, false);
            RectTransform Rt = (RectTransform)Go.transform;
            Rt.anchorMin = Rt.anchorMax = Rt.pivot = new Vector2(0.5f, 0.5f);
            Rt.sizeDelta = new Vector2(Width, 0f);
            VerticalLayoutGroup Layout = Go.GetComponent<VerticalLayoutGroup>();
            Layout.spacing = 14f;
            Layout.childAlignment = TextAnchor.UpperCenter;
            Layout.childControlWidth = true;
            Layout.childControlHeight = true;
            Layout.childForceExpandWidth = true;
            Layout.childForceExpandHeight = false;
            Go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return Rt;
        }

        private static void Anchor(RectTransform Rt, Vector2 AnchorPoint, Vector2 Size, Vector2 Offset)
        {
            Rt.anchorMin = Rt.anchorMax = Rt.pivot = AnchorPoint;
            Rt.sizeDelta = Size;
            Rt.anchoredPosition = Offset;
        }

        private static T Place<T>(GameObject Go, Transform Parent, string Name, float Height) where T : Component
        {
            Go.name = Name;
            Go.transform.SetParent(Parent, false);
            Go.AddComponent<LayoutElement>().preferredHeight = Height;
            return Go.GetComponent<T>();
        }

        private static TextMeshProUGUI Text(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Content, float Size, float Height)
        {
            TextMeshProUGUI T = Place<TextMeshProUGUI>(TMP_DefaultControls.CreateText(Res), Parent, Name, Height);
            T.text = Content;
            T.fontSize = Size;
            T.alignment = TextAlignmentOptions.Center;
            T.raycastTarget = false;
            return T;
        }

        private static Button Button(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Label)
        {
            Button B = Place<Button>(TMP_DefaultControls.CreateButton(Res), Parent, Name, 64f);
            B.GetComponent<Image>().color = ButtonColor;
            TMP_Text T = B.GetComponentInChildren<TMP_Text>();
            T.text = Label;
            T.fontSize = 28f;
            return B;
        }

        private static TMP_InputField Input(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Placeholder)
        {
            TMP_InputField F = Place<TMP_InputField>(TMP_DefaultControls.CreateInputField(Res), Parent, Name, 60f);
            F.GetComponent<Image>().color = FieldColor;
            F.pointSize = 26f;
            F.characterLimit = 16;
            ((TMP_Text)F.placeholder).text = Placeholder;
            F.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            return F;
        }

        private static Slider LabeledSlider(Transform Parent, TMP_DefaultControls.Resources Res, DefaultControls.Resources UiRes, string Name, string Label)
        {
            Text(Parent, Res, Name + "Label", Label, 24f, 30f).alignment = TextAlignmentOptions.Left;
            Slider S = Place<Slider>(DefaultControls.CreateSlider(UiRes), Parent, Name, 30f);
            S.minValue = 0f;
            S.maxValue = 1f;
            S.value = 1f;
            return S;
        }

        private static TMP_Dropdown LabeledDropdown(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Label)
        {
            Text(Parent, Res, Name + "Label", Label, 24f, 30f).alignment = TextAlignmentOptions.Left;
            TMP_Dropdown D = Place<TMP_Dropdown>(TMP_DefaultControls.CreateDropdown(Res), Parent, Name, 56f);
            D.GetComponent<Image>().color = FieldColor;
            D.ClearOptions(); // 항목은 런타임에 GameFlowController가 Screen.resolutions로 채운다
            D.captionText.fontSize = 24f;
            D.itemText.fontSize = 24f;
            D.template.GetComponent<Image>().color = FieldColor;
            return D;
        }

        private static Toggle Toggle(Transform Parent, TMP_DefaultControls.Resources Res, DefaultControls.Resources UiRes, string Name, string Label)
        {
            Toggle T = Place<Toggle>(DefaultControls.CreateToggle(UiRes), Parent, Name, 36f);
            Object.DestroyImmediate(T.transform.Find("Label").gameObject); // 레거시 Text 라벨 → TMP(한글 폰트)로 교체
            TextMeshProUGUI L = Text(T.transform, Res, "Label", Label, 24f, 36f);
            Object.DestroyImmediate(L.GetComponent<LayoutElement>());
            L.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform Lr = L.rectTransform;
            Lr.anchorMin = Vector2.zero;
            Lr.anchorMax = Vector2.one;
            Lr.offsetMin = new Vector2(36f, 0f);
            Lr.offsetMax = Vector2.zero;
            return T;
        }
    }
}
