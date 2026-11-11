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
            // [2026-11-11 추가] 물결 수면 테셀레이션 (기본 켬은 GameFlowController가 PlayerPrefs 기본값으로 정한다)
            So.FindProperty("WaterTessellationToggle").objectReferenceValue = Toggle(SettingsColumn, Res, UiRes, "WaterTessellationToggle", "물결 수면 입체 표현 (테셀레이션)");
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
        // [2026-11-11 변경] 개발자 시안 톤으로 다시 구성: 왼쪽 정렬 제목·얇은 구분선·여백, 왼쪽 명식표(일주 기둥 강조) + 오른쪽 배율 목록, 어두운 판 위의 색 글자.
        // 배칭(DEC-058 방식): 이미지는 전부 SA_UI_Inventory 아틀라스에 이미 들어 있는 스프라이트만 쓰고(스프라이트 없는 Image·uGUI 기본 스프라이트·Outline 없음),
        // 글꼴은 KR_Serif 하나만 쓴다 → 텍스처 1장 + 폰트 머티리얼 1개. 외부 에셋 추가 없음. 색은 DA_SajuUi의 토큰에서 읽는다.

        private const string SerifFontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";
        private const string UiSpriteFolder = "Assets/Art/UI/Sprites/";
        // 아래 스프라이트는 모두 SA_UI_Inventory에 패킹돼 있다 (UI_Batching.md). 다른 텍스처를 섞으면 배치가 끊긴다.
        private const string PanelSpriteName = "T_UI_PanelMain";   // 금박 모서리의 먹빛 판 (화면 바탕·일주 기둥)
        private const string CellSpriteName = "T_UI_Slot";         // 어두운 칸 (기둥·배율 줄·드롭다운·보조 버튼)
        private const string BrushSpriteName = "T_UI_BrushButton"; // 붉은 붓 자국 (확인·고한다)
        private const string TagSpriteName = "T_UI_BrushTag";      // 작은 붓 자국 (일주 꼬리표)
        private const string LineSpriteName = "T_UI_Divider";      // 흰 선 (구분선, 색을 입혀 쓴다)
        private const string FrameSpriteName = "T_UI_SlotSelected"; // 테두리만 있는 판 (단색 #D9B36C, 색을 입혀 일주 강조 테두리로 쓴다)
        // [2026-11-11 추가] 금색 UI 포인트를 쓰지 않는다 (개발자 지시). 인벤토리용 스프라이트에는 금빛이 구워져 있으므로 곱하는 색으로 중화한다.
        // 곱셈이라 밝게는 못 만들고, 목표색 ÷ 구워진 색(1을 넘으면 1)만 가능하다. 아래 두 색은 스프라이트 픽셀을 실제로 읽은 값이다.
        /// <summary>T_UI_Slot의 테두리 색 (#5E4E33). 이 색이 테두리·구분선 색(#4A443B)에 가깝게 되도록 곱한다 → 약 #4A4433.</summary>
        private static readonly Color CellBorderBaked = new Color32(0x5E, 0x4E, 0x33, 0xFF);
        private static readonly Color CellBorderTarget = new Color32(0x4A, 0x44, 0x3B, 0xFF);
        // 목표색을 그대로 맞추면(0.79, 0.87, 1.0) 판의 먹빛 바탕까지 푸르게 떠 보인다 (렌더로 확인). 파랑 쪽을 덜 살려 테두리 약 #4A422F, 바탕은 무채색에 가깝게 둔다.
        private static readonly Color CellTint = Color.Lerp(TintToward(CellBorderTarget, CellBorderBaked), new Color(0.79f, 0.79f, 0.79f, 1f), 0.45f);
        /// <summary>T_UI_SlotSelected의 단색 (#D9B36C).</summary>
        private static readonly Color FrameBaked = new Color32(0xD9, 0xB3, 0x6C, 0xFF);
        // 올려 둠·누름 표시는 색을 입히지 않고 어둡게만 한다 (청색은 예전 木 색과 같은 계열이라 오행 색과 헷갈린다)
        private static readonly Color HoverTint = new Color(0.82f, 0.82f, 0.82f, 1f);
        private static readonly Color PressedTint = new Color(0.62f, 0.62f, 0.62f, 1f);
        private const float BackdropOverscan = 64f;

        private static Color TintToward(Color Target, Color Baked)
        {
            return new Color(Mathf.Clamp01(Target.r / Baked.r), Mathf.Clamp01(Target.g / Baked.g), Mathf.Clamp01(Target.b / Baked.b), 1f);
        }

        private static Color FrameTintFor(Color Target) => TintToward(Target, FrameBaked);
        private const float SajuFrameWidth = 1680f;
        private const float SajuFrameHeight = 940f;
        // 페이지 내용이 실제로 차지하는 크기 (가운데 정렬 기준)
        private const float InputContentWidth = 900f;
        private const float InputContentHeight = 520f;
        // [2026-11-11 변경] 결과 창 = 기둥 묶음(880) + 간격 + 차트 묶음(620), 아래에 하단 묶음(요약 띠·버튼, 가운데). 좁은 화면 배치는 BuildSajuPanel 끝에서 계산한다.
        private const float PillarBlockWidth = 880f;
        private const float ChartBlockWidth = 620f;
        private const float ResultBlockHeight = 524f;
        private const float FooterBlockHeight = 224f;
        private const float ResultWideWidth = 1560f;
        private const float ResultWideHeight = 924f;
        private const string SajuStatPath = "Assets/Data/Combat/DA_SajuStat.asset";
        private const string SolidSpriteName = "T_UI_GaugeCell";    // 가운데가 불투명한 밝은 단색 (레이더 차트의 '흰 텍스처' 대용)

        /// <summary>캔버스에 명식 창을 (다시) 만들고, 로비 패널에 일주 표시 줄이 없으면 넣은 뒤 GameFlowView에 연결한다.</summary>
        private static void InstallSajuUi(Transform Canvas, SerializedObject ViewSo, TMP_DefaultControls.Resources Res, DefaultControls.Resources UiRes)
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            TMP_FontAsset Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            TMP_FontAsset SerifFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SerifFontPath);

            Transform Old = Canvas.Find(SajuPanelName);
            if (Old != null)
            {
                Object.DestroyImmediate(Old.gameObject);
            }

            SajuSetupView Saju = BuildSajuPanel(Canvas, Res, Ui, SerifFont != null ? SerifFont : Font);
            // 메인·로비 위, 로딩·엔딩 아래
            Transform Loading = Canvas.Find("LoadingPanel");
            if (Loading != null)
            {
                Saju.transform.SetSiblingIndex(Loading.GetSiblingIndex());
            }

            ViewSo.FindProperty("SajuSetup").objectReferenceValue = Saju;

            GameObject Lobby = ViewSo.FindProperty("LobbyPanel").objectReferenceValue as GameObject;
            Transform LobbyColumn = Lobby != null ? Lobby.transform.Find("Column") : null;
            // [2026-11-11 변경] 로비의 "나의 일주 …" 줄은 없앴다 (개발자 지시). 예전에 넣어 둔 줄이 씬에 남아 있으면 지운다 —
            // 로비 열은 세로 레이아웃 그룹이라 줄이 빠지면 제목과 "방 만들기" 사이는 다른 항목과 같은 간격으로 저절로 맞춰진다.
            Transform OldLobbySaju = LobbyColumn != null ? LobbyColumn.Find(LobbySajuTextName) : null;
            if (OldLobbySaju != null)
            {
                Object.DestroyImmediate(OldLobbySaju.gameObject);
            }

            Saju.gameObject.SetActive(false);
        }

        private static SajuSetupView BuildSajuPanel(Transform Canvas, TMP_DefaultControls.Resources Res, SajuUiData Ui, TMP_FontAsset Font)
        {
            // 화면 전체를 덮는 먹빛 판 (뒤의 메인 화면 입력을 막는다). 9-slice라 금박 모서리가 화면 네 귀에 놓인다.
            GameObject Root = Panel(SajuPanelName, Canvas);
            Image RootImage = Root.GetComponent<Image>();
            // [2026-11-11 변경] 금색 UI 포인트를 쓰지 않는다 (개발자 지시): 바탕 스프라이트의 금박 모서리·테두리(9-slice 가장자리 48)가
            // 화면 밖으로 나가도록 바탕 그림만 화면보다 크게 그린다. 입력을 막는 영역(Root)은 화면 크기 그대로다.
            RootImage.sprite = null;
            RootImage.color = Color.clear;
            Image Backdrop = Plate("Backdrop", Root.transform, PanelSpriteName, Color.white);
            Stretch(Backdrop.rectTransform);
            Backdrop.rectTransform.offsetMin = new Vector2(-BackdropOverscan, -BackdropOverscan);
            Backdrop.rectTransform.offsetMax = new Vector2(BackdropOverscan, BackdropOverscan);
            CanvasGroup Group = Root.AddComponent<CanvasGroup>();
            AudioSource Sfx = Root.AddComponent<AudioSource>();
            Sfx.playOnAwake = false;
            SajuSetupView View = Root.AddComponent<SajuSetupView>();
            SerializedObject So = new SerializedObject(View);
            So.FindProperty("UiData").objectReferenceValue = Ui;
            So.FindProperty("SajuStat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ProjectEXO.Combat.Data.SajuStatData>(SajuStatPath);
            So.FindProperty("Group").objectReferenceValue = Group;
            So.FindProperty("Sfx").objectReferenceValue = Sfx;

            // 내용은 화면 가운데의 고정 크기 틀 안에 놓는다 (16:9가 아니어도 틀째로 가운데에 남는다)
            GameObject Frame = new GameObject("Frame", typeof(RectTransform));
            Frame.transform.SetParent(Root.transform, false);
            Anchor((RectTransform)Frame.transform, new Vector2(0.5f, 0.5f), new Vector2(SajuFrameWidth, SajuFrameHeight), Vector2.zero);

            // ---- 입력 창 ----
            // [2026-11-11 변경] 페이지마다 내용 크기만큼의 컨테이너(앵커·피벗 0.5, 0.5)를 두고 그 안에 놓는다 — 내용이 왼쪽 위로 치우치지 않고 화면 가운데에 온다 (개발자 지시).
            // 컨테이너 안의 배치·간격은 그대로이고, 해상도가 바뀌어도 CanvasScaler(1920×1080 기준)와 함께 가운데에 남는다.
            GameObject InputPage = Page("InputPage", Frame.transform, InputContentWidth, InputContentHeight);
            SajuHeader(InputPage.transform, Res, Ui, Font, Ui.InputEyebrow, Ui.InputTitle, So.FindProperty("InputEyebrowText"), So.FindProperty("InputTitleText"));
            TextMeshProUGUI Guide = SajuLabel(InputPage.transform, Res, "Guide", Ui.InputGuide, 28f, Ui.BodyText, Font, TextAlignmentOptions.TopLeft);
            TopLeft(Guide.rectTransform, 0f, 172f, InputContentWidth, 90f);
            So.FindProperty("InputGuideText").objectReferenceValue = Guide;

            RectTransform DateRow = Row("DateRow", InputPage.transform, 76f, 12f);
            DateRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false; // 드롭다운만 늘어나고 "년/월/일" 글자는 제 너비
            TopLeft(DateRow, 0f, 292f, 780f, 76f);
            So.FindProperty("YearDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "YearDropdown", 2f, Ui, Font);
            So.FindProperty("YearLabelText").objectReferenceValue = RowLabel(DateRow, Res, "YearLabel", Ui.YearLabel, Font, Ui.BodyText);
            So.FindProperty("MonthDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "MonthDropdown", 1f, Ui, Font);
            So.FindProperty("MonthLabelText").objectReferenceValue = RowLabel(DateRow, Res, "MonthLabel", Ui.MonthLabel, Font, Ui.BodyText);
            So.FindProperty("DayDropdown").objectReferenceValue = DateDropdown(DateRow, Res, "DayDropdown", 1f, Ui, Font);
            So.FindProperty("DayLabelText").objectReferenceValue = RowLabel(DateRow, Res, "DayLabel", Ui.DayLabel, Font, Ui.BodyText);

            Button Submit = SpriteButton(InputPage.transform, Res, "SubmitButton", Ui.SubmitLabel, BrushSpriteName, 34f, Ui, Font);
            TopLeft((RectTransform)Submit.transform, 0f, 418f, 340f, 100f);
            Button RandomButton = SpriteButton(InputPage.transform, Res, "RandomButton", Ui.RandomLabel, CellSpriteName, 28f, Ui, Font);
            TopLeft((RectTransform)RandomButton.transform, 364f, 432f, 300f, 72f);
            Button Back = SpriteButton(InputPage.transform, Res, "BackButton", Ui.BackLabel, CellSpriteName, 28f, Ui, Font);
            TopLeft((RectTransform)Back.transform, 680f, 432f, 220f, 72f);
            So.FindProperty("SubmitButton").objectReferenceValue = Submit;
            So.FindProperty("RandomButton").objectReferenceValue = RandomButton;
            So.FindProperty("BackButton").objectReferenceValue = Back;
            So.FindProperty("InputPage").objectReferenceValue = InputPage;

            // ---- 결과 창: 왼쪽 명식표 + 오른쪽 오행 분포 차트, 아래 가운데에 일간·주스킬 요약과 버튼 ----
            // [2026-11-11 변경] 오행 분포 레이더 차트 추가 (개발자 지시). 기둥은 왼쪽으로 옮기고 차트를 오른쪽에 둔다. 요약 띠와 버튼은 화면에서의 위치 그대로(가운데).
            // 내용을 묶음 세 개(기둥·차트·하단)로 나누고 묶음마다 넓은 화면/좁은 화면 자리를 SajuSetupView에 넘긴다 — 좁으면 차트가 기둥 아래로 내려간다.
            GameObject ResultPage = Page("ResultPage", Frame.transform, ResultWideWidth, ResultWideHeight);
            SajuHeader(ResultPage.transform, Res, Ui, Font, Ui.ResultEyebrow, Ui.ResultTitle, So.FindProperty("ResultEyebrowText"), So.FindProperty("ResultTitleText"));

            // -- 기둥 묶음 --
            RectTransform PillarBlock = Block("PillarBlock", ResultPage.transform, PillarBlockWidth, ResultBlockHeight);
            TextMeshProUGUI PillarSection = SajuLabel(PillarBlock, Res, "PillarSectionTitle", Ui.PillarSectionTitle, 22f, Ui.BodyText, Font, TextAlignmentOptions.Left);
            TopLeft(PillarSection.rectTransform, 0f, 0f, 400f, 30f);
            So.FindProperty("PillarSectionTitleText").objectReferenceValue = PillarSection;

            // 화면 순서 시/일/월/연. 일주만 더 크고 높게, 금박 모서리 판 + 꼬리표.
            const float PillarTop = 46f;
            const float DayHeight = 470f;
            const float SideHeight = 380f;
            float[] PillarX = { 0f, 210f, 480f, 690f };
            float[] PillarWidth = { 190f, 250f, 190f, 190f };
            SerializedProperty Pillars = So.FindProperty("Pillars");
            Pillars.arraySize = 4;
            for (int I = 0; I < 4; I++)
            {
                bool bDayPillar = I == 1;
                float Height = bDayPillar ? DayHeight : SideHeight;
                Image Card = Plate("Pillar" + I, PillarBlock, CellSpriteName, CellTint);
                TopLeft(Card.rectTransform, PillarX[I], PillarTop + (DayHeight - Height) * 0.5f, PillarWidth[I], Height);
                if (bDayPillar)
                {
                    // 일주 강조: 금박 모서리 판 대신 인장 적색 테두리 (금색은 土 색과 헷갈려 쓰지 않는다)
                    Image DayFrame = Plate("DayFrame", Card.transform, FrameSpriteName, FrameTintFor(Ui.SealRed));
                    Stretch(DayFrame.rectTransform);
                }

                RectTransform CardStack = Stack(Card.transform, 2f, 16f);
                if (bDayPillar)
                {
                    CardStack.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(16, 16, 40, 24); // 위쪽은 꼬리표 자리
                }

                SerializedProperty PillarProp = Pillars.GetArrayElementAtIndex(I);
                string Title = I < Ui.PillarTitles.Length ? Ui.PillarTitles[I] : string.Empty;
                PillarProp.FindPropertyRelative("Title").objectReferenceValue = StyleText(Text(CardStack, Res, "Title", Title, 20f, 30f), Font, Ui.BodyText);
                Glyph(CardStack, Res, "Stem", PillarProp.FindPropertyRelative("Stem"), Ui, Font, bDayPillar);
                Glyph(CardStack, Res, "Branch", PillarProp.FindPropertyRelative("Branch"), Ui, Font, bDayPillar);
            }

            // 일주 꼬리표: 기둥 위 가장자리에 걸친 붓 자국. 생년월일에서 온 일주면 "본명" 문구가 들어간다.
            Image Tag = Plate("DayPillarTag", PillarBlock, TagSpriteName, Color.white);
            TopLeft(Tag.rectTransform, PillarX[1] - 10f, PillarTop - 28f, PillarWidth[1] + 20f, 56f);
            TextMeshProUGUI TagText = SajuLabel(Tag.transform, Res, "Text", Ui.DayPillarTag, 20f, Ui.TitleText, Font, TextAlignmentOptions.Center);
            Stretch(TagText.rectTransform);
            So.FindProperty("DayPillarTagText").objectReferenceValue = TagText;

            // -- 차트 묶음: 오행 분포 레이더 + 축 라벨(오행·대응 스킬·글자 수 / 배율). 범례는 없다 (결핍은 축 라벨의 회색으로만) --
            RectTransform ChartBlock = Block("ChartBlock", ResultPage.transform, ChartBlockWidth, ResultBlockHeight);
            TextMeshProUGUI ChartSection = SajuLabel(ChartBlock, Res, "ChartSectionTitle", Ui.ChartSectionTitle, 22f, Ui.BodyText, Font, TextAlignmentOptions.Left);
            TopLeft(ChartSection.rectTransform, 0f, 0f, 400f, 30f);
            So.FindProperty("ChartSectionTitleText").objectReferenceValue = ChartSection;

            const float RadarRadius = 150f;
            Vector2 RadarCenter = new Vector2(ChartBlockWidth * 0.5f, 268f); // 묶음 왼쪽 위 기준, Y는 아래로
            GameObject RadarGo = new GameObject("Radar", typeof(RectTransform), typeof(CanvasRenderer), typeof(RadarChartGraphic));
            RadarGo.transform.SetParent(ChartBlock, false);
            TopLeft((RectTransform)RadarGo.transform, RadarCenter.x - RadarRadius, RadarCenter.y - RadarRadius, RadarRadius * 2f, RadarRadius * 2f);
            RadarChartGraphic Radar = RadarGo.GetComponent<RadarChartGraphic>();
            Radar.raycastTarget = false;
            SerializedObject RadarSo = new SerializedObject(Radar);
            // 차트 색은 정점 색으로 넣고 텍스처는 아틀라스의 불투명한 한 점만 쓴다 → 주변 이미지와 같은 배치
            RadarSo.FindProperty("AtlasSprite").objectReferenceValue = UiSprite(SolidSpriteName);
            RadarSo.FindProperty("GridColor").colorValue = Ui.LineColor;
            RadarSo.ApplyModifiedPropertiesWithoutUndo();
            So.FindProperty("Radar").objectReferenceValue = Radar;

            const float AxisLabelWidth = 250f;
            const float AxisLabelGap = 20f;
            SerializedProperty AxisLabels = So.FindProperty("AxisLabels");
            AxisLabels.arraySize = RadarChartGraphic.AxisCount;
            for (int I = 0; I < RadarChartGraphic.AxisCount; I++)
            {
                Vector2 Direction = RadarChartGraphic.AxisDirection(I);
                Vector2 Tip = new Vector2(RadarCenter.x + Direction.x * (RadarRadius + AxisLabelGap), RadarCenter.y - Direction.y * (RadarRadius + AxisLabelGap));
                // 위쪽 축은 라벨을 가운데 정렬로 위에, 오른쪽 축은 왼쪽 정렬로 오른쪽에, 왼쪽 축은 오른쪽 정렬로 왼쪽에 둔다
                TextAlignmentOptions Alignment = Direction.x > 0.1f ? TextAlignmentOptions.Left : Direction.x < -0.1f ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                float X = Direction.x > 0.1f ? Tip.x : Direction.x < -0.1f ? Tip.x - AxisLabelWidth : Tip.x - AxisLabelWidth * 0.5f;
                float Y = Mathf.Abs(Direction.x) > 0.1f ? Tip.y - 28f : Tip.y - 58f;
                TextMeshProUGUI AxisName = SajuLabel(ChartBlock, Res, "Axis" + I + "Name", string.Empty, 22f, Ui.TitleText, Font, Alignment);
                TopLeft(AxisName.rectTransform, X, Y, AxisLabelWidth, 30f);
                TextMeshProUGUI AxisMultiplier = SajuLabel(ChartBlock, Res, "Axis" + I + "Multiplier", string.Empty, 19f, Ui.TitleText, Font, Alignment);
                TopLeft(AxisMultiplier.rectTransform, X, Y + 30f, AxisLabelWidth, 26f);
                SerializedProperty AxisProp = AxisLabels.GetArrayElementAtIndex(I);
                AxisProp.FindPropertyRelative("Name").objectReferenceValue = AxisName;
                AxisProp.FindPropertyRelative("Multiplier").objectReferenceValue = AxisMultiplier;
            }

            // -- 하단 묶음: 일간·주스킬 요약 띠 + 버튼 --
            RectTransform FooterBlock = Block("FooterBlock", ResultPage.transform, PillarBlockWidth, FooterBlockHeight);
            Image Summary = Plate("DayMasterStrip", FooterBlock, CellSpriteName, CellTint);
            TopLeft(Summary.rectTransform, 0f, 0f, PillarBlockWidth, 100f);
            TextMeshProUGUI Chip = SajuLabel(Summary.transform, Res, "DayMasterChip", string.Empty, 52f, Ui.TitleText, Font, TextAlignmentOptions.Center);
            TopLeft(Chip.rectTransform, 20f, 14f, 72f, 72f);
            TextMeshProUGUI DayMaster = SajuLabel(Summary.transform, Res, "DayMasterText", string.Empty, 28f, Ui.BodyText, Font, TextAlignmentOptions.Left);
            TopLeft(DayMaster.rectTransform, 112f, 14f, 750f, 72f);
            So.FindProperty("DayMasterChipText").objectReferenceValue = Chip;
            So.FindProperty("DayMasterText").objectReferenceValue = DayMaster;

            // 확인 = 붉은 붓 자국(낙관 자리)을 가운데에, 다시 입력 = 어두운 칸을 오른쪽 끝에 작게 (개발자 지시)
            Button Confirm = SpriteButton(FooterBlock, Res, "ConfirmButton", Ui.ConfirmLabel, BrushSpriteName, 34f, Ui, Font);
            TopLeft((RectTransform)Confirm.transform, 0f, 124f, 330f, 100f);
            ((RectTransform)Confirm.transform).pivot = new Vector2(0.5f, 0.5f); // 도장 연출이 가운데에서 커졌다 줄어들게
            ((RectTransform)Confirm.transform).anchoredPosition = new Vector2(PillarBlockWidth * 0.5f, -174f);
            Button Reinput = SpriteButton(FooterBlock, Res, "ReinputButton", Ui.ReinputLabel, CellSpriteName, 20f, Ui, Font);
            TopLeft((RectTransform)Reinput.transform, PillarBlockWidth - 150f, 150f, 150f, 48f);
            So.FindProperty("ReinputButton").objectReferenceValue = Reinput;
            So.FindProperty("ConfirmButton").objectReferenceValue = Confirm;
            So.FindProperty("ResultPage").objectReferenceValue = ResultPage;

            // 넓은 화면: 기둥 왼쪽 · 차트 오른쪽 · 하단은 가운데. 좁은 화면: 기둥 → 차트 → 하단을 세로로 쌓는다.
            const float BlocksTop = 160f;
            const float NarrowGap = 10f;
            So.FindProperty("ResultPageRect").objectReferenceValue = (RectTransform)ResultPage.transform;
            So.FindProperty("WidePageSize").vector2Value = new Vector2(ResultWideWidth, ResultWideHeight);
            So.FindProperty("NarrowPageSize").vector2Value = new Vector2(PillarBlockWidth, BlocksTop + ResultBlockHeight * 2f + NarrowGap * 2f + FooterBlockHeight);
            So.FindProperty("NarrowBelowCanvasWidth").floatValue = ResultWideWidth + 120f;
            SerializedProperty Blocks = So.FindProperty("ResultBlocks");
            Blocks.arraySize = 3;
            SetResultBlock(Blocks.GetArrayElementAtIndex(0), PillarBlock, new Vector2(0f, BlocksTop), new Vector2(0f, BlocksTop));
            SetResultBlock(Blocks.GetArrayElementAtIndex(1), ChartBlock,
                new Vector2(ResultWideWidth - ChartBlockWidth, BlocksTop),
                new Vector2((PillarBlockWidth - ChartBlockWidth) * 0.5f, BlocksTop + ResultBlockHeight + NarrowGap));
            SetResultBlock(Blocks.GetArrayElementAtIndex(2), FooterBlock,
                new Vector2((ResultWideWidth - PillarBlockWidth) * 0.5f, ResultWideHeight - FooterBlockHeight),
                new Vector2(0f, BlocksTop + ResultBlockHeight * 2f + NarrowGap * 2f));

            So.ApplyModifiedPropertiesWithoutUndo();
            ResultPage.SetActive(false);
            return View;
        }

        /// <summary>[2026-11-11 추가] 결과 창 묶음 하나 (페이지 왼쪽 위 기준으로 놓는 빈 컨테이너). 자리는 SajuSetupView가 화면 너비에 따라 정한다.</summary>
        private static RectTransform Block(string Name, Transform Parent, float Width, float Height)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            RectTransform Rt = (RectTransform)Go.transform;
            TopLeft(Rt, 0f, 0f, Width, Height);
            return Rt;
        }

        /// <summary>묶음의 넓은 화면/좁은 화면 자리 (TopLeft와 같은 기준: Y는 아래로 갈수록 커진다).</summary>
        private static void SetResultBlock(SerializedProperty Prop, RectTransform Root, Vector2 Wide, Vector2 Narrow)
        {
            Prop.FindPropertyRelative("Root").objectReferenceValue = Root;
            Prop.FindPropertyRelative("WidePosition").vector2Value = new Vector2(Wide.x, -Wide.y);
            Prop.FindPropertyRelative("NarrowPosition").vector2Value = new Vector2(Narrow.x, -Narrow.y);
            Root.anchoredPosition = new Vector2(Wide.x, -Wide.y);
        }

        /// <summary>페이지 머리: 작은 금색 글자 + 큰 제목 + 얇은 구분선 (왼쪽 정렬).</summary>
        private static void SajuHeader(Transform Page, TMP_DefaultControls.Resources Res, SajuUiData Ui, TMP_FontAsset Font, string Eyebrow, string Title,
            SerializedProperty EyebrowProp, SerializedProperty TitleProp)
        {
            TextMeshProUGUI EyebrowText = SajuLabel(Page, Res, "Eyebrow", Eyebrow, 22f, Ui.BodyText, Font, TextAlignmentOptions.Left);
            TopLeft(EyebrowText.rectTransform, 0f, 0f, 800f, 32f);
            TextMeshProUGUI TitleText = SajuLabel(Page, Res, "Title", Title, 60f, Ui.TitleText, Font, TextAlignmentOptions.Left);
            TopLeft(TitleText.rectTransform, 0f, 38f, 880f, 84f);
            Image Divider = Plate("Divider", Page, LineSpriteName, Ui.LineColor);
            RectTransform Rt = Divider.rectTransform;
            Rt.anchorMin = new Vector2(0f, 1f);
            Rt.anchorMax = new Vector2(1f, 1f);
            Rt.pivot = new Vector2(0.5f, 1f);
            Rt.sizeDelta = new Vector2(0f, 2f);
            Rt.anchoredPosition = new Vector2(0f, -138f);
            EyebrowProp.objectReferenceValue = EyebrowText;
            TitleProp.objectReferenceValue = TitleText;
        }

        /// <summary>글자 하나: 오행 색의 큰 한자 + 그 아래 "한글 · 오행 이름" (색은 런타임에 SajuSetupView가 입힌다).</summary>
        private static void Glyph(Transform Parent, TMP_DefaultControls.Resources Res, string Name, SerializedProperty Prop, SajuUiData Ui, TMP_FontAsset Font, bool bLarge)
        {
            TextMeshProUGUI Hanja = StyleText(Text(Parent, Res, Name + "Hanja", string.Empty, bLarge ? 124f : 84f, bLarge ? 150f : 110f), Font, Ui.TitleText);
            TextMeshProUGUI Reading = StyleText(Text(Parent, Res, Name + "Reading", string.Empty, 20f, 30f), Font, Ui.TitleText);
            Prop.FindPropertyRelative("Hanja").objectReferenceValue = Hanja;
            Prop.FindPropertyRelative("Reading").objectReferenceValue = Reading;
        }

        private static Sprite UiSprite(string Name)
        {
            Sprite Result = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteFolder + Name + ".png");
            if (Result == null)
            {
                throw new System.Exception($"UI 스프라이트가 없다: {UiSpriteFolder}{Name}.png");
            }

            return Result;
        }

        /// <summary>아틀라스 스프라이트 판. 9-slice 테두리가 있으면 Sliced. 입력을 받지 않는다.</summary>
        private static Image Plate(string Name, Transform Parent, string SpriteName, Color Tint)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Image));
            Go.transform.SetParent(Parent, false);
            Image Result = Go.GetComponent<Image>();
            Result.sprite = UiSprite(SpriteName);
            Result.type = Result.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            Result.color = Tint;
            Result.raycastTarget = false;
            return Result;
        }

        /// <summary>부모의 왼쪽 위를 기준으로 놓는다 (Y는 아래로 갈수록 커진다).</summary>
        private static void TopLeft(RectTransform Rt, float X, float Y, float Width, float Height)
        {
            Rt.anchorMin = Rt.anchorMax = Rt.pivot = new Vector2(0f, 1f);
            Rt.sizeDelta = new Vector2(Width, Height);
            Rt.anchoredPosition = new Vector2(X, -Y);
        }

        /// <summary>레이아웃 그룹 밖에 직접 놓는 글자.</summary>
        private static TextMeshProUGUI SajuLabel(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Content, float Size, Color Color, TMP_FontAsset Font, TextAlignmentOptions Alignment)
        {
            TextMeshProUGUI T = StyleText(Text(Parent, Res, Name, Content, Size, Size), Font, Color);
            Object.DestroyImmediate(T.GetComponent<LayoutElement>());
            T.alignment = Alignment;
            T.textWrappingMode = TextWrappingModes.NoWrap;
            T.overflowMode = TextOverflowModes.Overflow;
            return T;
        }

        /// <summary>내용 크기만큼의 페이지 컨테이너 (입력/결과 전환 단위). 부모 가운데에 놓인다 — 앵커·피벗 (0.5, 0.5).</summary>
        private static GameObject Page(string Name, Transform Parent, float Width, float Height)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            Anchor((RectTransform)Go.transform, new Vector2(0.5f, 0.5f), new Vector2(Width, Height), Vector2.zero);
            return Go;
        }

        private static void Stretch(RectTransform Rt)
        {
            Rt.anchorMin = Vector2.zero;
            Rt.anchorMax = Vector2.one;
            Rt.pivot = new Vector2(0.5f, 0.5f);
            Rt.offsetMin = Vector2.zero;
            Rt.offsetMax = Vector2.zero;
        }

        /// <summary>가로 줄. 자식은 같은 높이로 늘어난다.</summary>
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
            TextMeshProUGUI T = StyleText(Text(Parent, Res, Name, Content, 30f, 76f), Font, Color);
            T.alignment = TextAlignmentOptions.MidlineLeft;
            LayoutElement Layout = T.GetComponent<LayoutElement>();
            Layout.preferredWidth = 48f;
            Layout.flexibleWidth = 0f;
            return T;
        }

        /// <summary>
        /// 어두운 칸 모양의 드롭다운. 닫힌 상태에서 그려지는 것은 칸(아틀라스) + 글자뿐이다 — uGUI 기본 화살표 이미지는 텍스처가 달라 배치를 끊으므로 글자로 바꿨다.
        /// 펼친 목록(Template)은 열려 있는 동안만 그려지고 스크롤 마스크를 쓰므로 그때는 배치가 늘어난다.
        /// </summary>
        private static TMP_Dropdown DateDropdown(Transform Parent, TMP_DefaultControls.Resources Res, string Name, float Flex, SajuUiData Ui, TMP_FontAsset Font)
        {
            TMP_Dropdown D = Place<TMP_Dropdown>(TMP_DefaultControls.CreateDropdown(Res), Parent, Name, 76f);
            D.GetComponent<LayoutElement>().flexibleWidth = Flex;
            Image Background = D.GetComponent<Image>();
            Background.sprite = UiSprite(CellSpriteName);
            Background.type = Image.Type.Sliced;
            Background.color = CellTint;
            D.ClearOptions(); // 항목은 런타임에 SajuSetupView가 채운다 (연도는 현재 연도 → DA_SajuUi.MinYear 최신순)
            D.captionText.fontSize = 32f;
            D.captionText.margin = new Vector4(12f, 0f, 36f, 0f);
            D.itemText.fontSize = 28f;

            Transform Arrow = D.transform.Find("Arrow");
            if (Arrow != null)
            {
                RectTransform ArrowRect = (RectTransform)Arrow;
                Vector2 Min = ArrowRect.anchorMin, Max = ArrowRect.anchorMax, Pivot = ArrowRect.pivot, Pos = ArrowRect.anchoredPosition;
                Object.DestroyImmediate(Arrow.gameObject);
                const string ArrowGlyph = "▼";
                if (Font != null && Font.sourceFontFile != null && Font.sourceFontFile.HasCharacter(ArrowGlyph[0]))
                {
                    TextMeshProUGUI ArrowText = SajuLabel(D.transform, Res, "Arrow", ArrowGlyph, 16f, Ui.BodyText, Font, TextAlignmentOptions.Center);
                    RectTransform Rt = ArrowText.rectTransform;
                    Rt.anchorMin = Min;
                    Rt.anchorMax = Max;
                    Rt.pivot = Pivot;
                    Rt.sizeDelta = new Vector2(24f, 24f);
                    Rt.anchoredPosition = Pos;
                }
            }

            // [2026-11-11 추가] 펼친 목록: uGUI 기본값은 항목 높이 20이라 28pt 글자가 겹쳐 보였고 스크롤바가 흰색이었다 (Play 확인에서 발견).
            // 항목 높이를 글자에 맞추고 스크롤바를 먹빛·금색으로 바꾼다.
            const float ItemHeight = 46f;
            D.template.sizeDelta = new Vector2(D.template.sizeDelta.x, ItemHeight * 7f);
            Transform ItemTransform = D.template.Find("Viewport/Content/Item");
            if (ItemTransform != null)
            {
                RectTransform ItemRect = (RectTransform)ItemTransform;
                ItemRect.sizeDelta = new Vector2(ItemRect.sizeDelta.x, ItemHeight);
                RectTransform ContentRect = (RectTransform)ItemTransform.parent;
                ContentRect.sizeDelta = new Vector2(ContentRect.sizeDelta.x, ItemHeight); // 런타임에 항목 수만큼 늘어난다
                Transform Checkmark = ItemTransform.Find("Item Checkmark");
                if (Checkmark != null && Checkmark.TryGetComponent(out Image CheckImage))
                {
                    CheckImage.color = Ui.BodyText;
                }
            }

            Transform ScrollbarTransform = D.template.Find("Scrollbar");
            if (ScrollbarTransform != null)
            {
                if (ScrollbarTransform.TryGetComponent(out Image ScrollbarBackground)) ScrollbarBackground.color = Ui.InkBlack;
                Transform Handle = ScrollbarTransform.Find("Sliding Area/Handle");
                if (Handle != null && Handle.TryGetComponent(out Image HandleImage)) HandleImage.color = Ui.BodyText;
                RectTransform ScrollbarRect = (RectTransform)ScrollbarTransform;
                ScrollbarRect.sizeDelta = new Vector2(12f, ScrollbarRect.sizeDelta.y);
            }

            // [2026-11-11 추가] 펼칠 때 고른 항목(연도 기본값 2000 등)이 보이도록 스크롤 위치를 맞춘다. 목록은 Template의 복제본이라 컴포넌트도 따라간다.
            D.template.gameObject.AddComponent<DropdownScrollToSelected>();

            Image TemplateBackground = D.template.GetComponent<Image>();
            TemplateBackground.sprite = UiSprite(CellSpriteName);
            TemplateBackground.type = Image.Type.Sliced;
            TemplateBackground.color = CellTint;
            ColorBlock Colors = D.colors;
            Colors.highlightedColor = HoverTint;
            Colors.selectedColor = HoverTint;
            Colors.pressedColor = PressedTint;
            D.colors = Colors;
            Toggle Item = D.template.GetComponentInChildren<Toggle>(true);
            if (Item != null)
            {
                ColorBlock ItemColors = Item.colors;
                ItemColors.normalColor = Ui.InkBlack;
                ItemColors.highlightedColor = Ui.LineColor;
                ItemColors.selectedColor = Ui.LineColor;
                ItemColors.pressedColor = Ui.LineColor;
                Item.colors = ItemColors;
                if (Item.targetGraphic is Image ItemBackground)
                {
                    ItemBackground.color = Color.white; // 색은 ColorBlock이 곱한다
                }
            }

            foreach (TMP_Text T in D.GetComponentsInChildren<TMP_Text>(true))
            {
                if (T.name != "Arrow")
                {
                    StyleText((TextMeshProUGUI)T, Font, Ui.TitleText);
                }
            }

            return D;
        }

        /// <summary>아틀라스 스프라이트 버튼 (붉은 붓 자국 = 주 버튼, 어두운 칸 = 보조 버튼). 올려 두면 청색 기운.</summary>
        private static Button SpriteButton(Transform Parent, TMP_DefaultControls.Resources Res, string Name, string Label, string SpriteName, float FontSize, SajuUiData Ui, TMP_FontAsset Font)
        {
            GameObject Go = TMP_DefaultControls.CreateButton(Res);
            Go.name = Name;
            Go.transform.SetParent(Parent, false);
            Button B = Go.GetComponent<Button>();
            Image Background = Go.GetComponent<Image>();
            Background.sprite = UiSprite(SpriteName);
            Background.type = Background.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            Background.color = SpriteName == CellSpriteName ? CellTint : Color.white;
            ColorBlock Colors = B.colors;
            Colors.highlightedColor = HoverTint;
            Colors.selectedColor = HoverTint;
            Colors.pressedColor = PressedTint;
            B.colors = Colors;
            TextMeshProUGUI T = (TextMeshProUGUI)B.GetComponentInChildren<TMP_Text>();
            T.text = Label;
            T.fontSize = FontSize;
            StyleText(T, Font, Ui.TitleText);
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
