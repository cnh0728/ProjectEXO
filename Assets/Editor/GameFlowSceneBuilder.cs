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
            BuildGameScene();
            BuildMenuScene();
            UpdateBuildSettings();
            RefreshNetworkObjectHashes(GameScenePath);
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Debug.Log($"[GameFlowSceneBuilder] 완료: {MenuScenePath}, {GameScenePath}, {TipsPath}");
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
            Manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(
                AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(AssetDatabase.GUIDToAssetPath(DefaultPrefabsListGuid)));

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

            Settings.SetActive(false);
            Lobby.SetActive(false);
            Loading.SetActive(false);
            Ending.SetActive(false);
            return View;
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
