using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-07 추가] 시스템 씬(예: LV_DEV_Gyeongbokgung)에 아트 씬(예: LV_ART_Gyeongbokgung)을 Additive로 붙인다 (DEC-049).
    /// 아트 씬을 복사하지 않고 그대로 불러오므로 아트 수정이 개발 씬에 자동 반영된다.
    /// - 모든 피어가 각자 로컬로 로드한다. 네트워크를 모른다. NGO 클라이언트 동기화 모드(Additive)는 Networking 쪽이 맡는다.
    /// - <see cref="ActiveSceneIndex"/>의 씬을 활성 씬으로 만든다. 안개·앰비언트·스카이박스는 활성 씬의 설정만 적용되기 때문이다.
    /// - 아트 씬의 미리보기용 Camera·AudioListener는 런타임에만 끈다 (아트 씬 파일은 수정하지 않는다).
    /// - 에디터에서 이미 열려 있는 씬은 다시 로드하지 않는다. 에디터에서 시스템 씬을 열면 아트 씬을 함께 연다 (<see cref="LevelSceneLoaderEditorHook"/>).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LevelSceneLoader : MonoBehaviour
    {
        [Serializable]
        public struct FLevelSceneEntry
        {
            /// <summary>에디터 전용 직접 참조 (SceneAsset). 빌드에서는 null이 되고 <see cref="ScenePath"/>만 쓴다. OnValidate가 경로를 맞춘다.</summary>
            public UnityEngine.Object SceneAsset;
            /// <summary>런타임 로드 경로 (빌드 목록에 있어야 한다). 손으로 고치지 않는다 — SceneAsset에서 자동 갱신.</summary>
            public string ScenePath;
        }

        [Tooltip("Additive로 함께 불러올 씬 (아트·조명 씬). 빌드 설정 목록에 있어야 한다.")]
        [SerializeField] private FLevelSceneEntry[] AdditiveScenes = Array.Empty<FLevelSceneEntry>();

        [Tooltip("로드 후 활성 씬으로 만들 항목 번호 (조명·안개·스카이박스의 출처). -1이면 활성 씬을 바꾸지 않는다.")]
        [SerializeField] private int ActiveSceneIndex = 0;

        [Tooltip("불러온 씬 안의 Camera·AudioListener를 런타임에 끈다 (아트 미리보기 카메라와 플레이 카메라 중복 방지).")]
        [SerializeField] private bool bDisableCamerasInLoadedScenes = true;

        private int PendingCount;
        private bool bApplied;

        /// <summary>모든 Additive 씬이 로드되고 활성 씬·카메라 처리가 끝났는가. 세션 시작(Host/Join)은 이 값이 true일 때만 해야 한다.</summary>
        public bool bIsReady { get; private set; }

        public int AdditiveSceneCount => AdditiveScenes != null ? AdditiveScenes.Length : 0;

        public string GetScenePath(int Index) => AdditiveScenes[Index].ScenePath;

        // [2026-11-14 추가] DEC-065: 로더가 겹쳐 있을 때(LV_DEV 로더 → LV_Game → 그 안의 로더 → 아트 씬) 세션 시작은 "전부 준비됨"을 봐야 한다.
        // 불러온 씬 안의 로더는 그 씬이 로드되는 순간 Awake에서 등록되므로, 바깥 로더가 준비된 뒤 안쪽 로더를 놓치는 빈틈이 없다.
        private static readonly System.Collections.Generic.List<LevelSceneLoader> Loaders = new System.Collections.Generic.List<LevelSceneLoader>(2);

        /// <summary>살아 있는 모든 로더가 준비됐는가 (로더가 없으면 true). 세션 시작(Host/Join) 조건으로 쓴다.</summary>
        public static bool bAllReady
        {
            get
            {
                for (int I = 0; I < Loaders.Count; I++)
                {
                    if (Loaders[I] != null && !Loaders[I].bIsReady)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private void Awake()
        {
            Loaders.Add(this);
            if (AdditiveScenes == null || AdditiveScenes.Length == 0)
            {
                bIsReady = true;
                return;
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;

            for (int I = 0; I < AdditiveScenes.Length; I++)
            {
                string Path = AdditiveScenes[I].ScenePath;
                if (string.IsNullOrEmpty(Path))
                {
                    Debug.LogError($"[LevelSceneLoader] AdditiveScenes[{I}] 경로가 비어 있다 ({name}).", this);
                    continue;
                }

                if (CountLoadedCopies(Path) > 0)
                {
                    continue; // 에디터에서 이미 열려 있음 (멀티 씬 편집)
                }

                // [2026-11-07 변경] 에디터 멀티 씬으로 Play에 들어가면 이 Awake 시점에 아트 씬이 아직 로드 중일 수 있다.
                // 그때 또 LoadSceneAsync를 부르면 아트 씬이 두 번 열려 끄지 못한 미리보기 카메라(탑뷰)가 화면을 덮는다 → 로드를 기다리기만 한다.
                PendingCount++;
                if (!SceneManager.GetSceneByPath(Path).IsValid())
                {
                    SceneManager.LoadSceneAsync(Path, LoadSceneMode.Additive);
                }
            }

            TryApply();
        }

        private void OnDestroy()
        {
            Loaders.Remove(this);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private int FindEntryIndex(string ScenePath)
        {
            for (int I = 0; I < AdditiveScenes.Length; I++)
            {
                if (AdditiveScenes[I].ScenePath == ScenePath) return I;
            }

            return -1;
        }

        private static int CountLoadedCopies(string ScenePath)
        {
            int Count = 0;
            for (int I = 0; I < SceneManager.sceneCount; I++)
            {
                Scene S = SceneManager.GetSceneAt(I);
                if (S.isLoaded && S.path == ScenePath) Count++;
            }

            return Count;
        }

        // [2026-11-07 변경] 준비 후에도 구독을 유지한다: 어떤 경로로든 아트 씬이 다시 로드되면 그 씬의 카메라도 끄고,
        // 같은 씬이 두 벌 열리면 나중 것을 내린다 (지오메트리·콜라이더·카메라 중복 방지).
        private void HandleSceneLoaded(Scene LoadedScene, LoadSceneMode Mode)
        {
            int Entry = FindEntryIndex(LoadedScene.path);
            if (Entry < 0)
            {
                return;
            }

            if (CountLoadedCopies(LoadedScene.path) > 1)
            {
                Debug.LogWarning($"[LevelSceneLoader] {LoadedScene.path}가 두 번 로드되어 나중 것을 내린다.", this);
                if (bDisableCamerasInLoadedScenes) DisableCameras(LoadedScene);
                SceneManager.UnloadSceneAsync(LoadedScene);
            }
            else if (bApplied)
            {
                ApplyToScene(Entry, LoadedScene);
            }

            if (!bApplied)
            {
                PendingCount--;
                TryApply();
            }
        }

        private void TryApply()
        {
            if (bApplied || PendingCount > 0)
            {
                return;
            }

            bApplied = true;

            for (int I = 0; I < AdditiveScenes.Length; I++)
            {
                Scene Loaded = SceneManager.GetSceneByPath(AdditiveScenes[I].ScenePath);
                if (Loaded.isLoaded)
                {
                    ApplyToScene(I, Loaded);
                }
            }

            bIsReady = true;
        }

        private void ApplyToScene(int Entry, Scene Loaded)
        {
            if (bDisableCamerasInLoadedScenes)
            {
                DisableCameras(Loaded);
            }

            if (Entry == ActiveSceneIndex)
            {
                SceneManager.SetActiveScene(Loaded);
            }
        }

        private static void DisableCameras(Scene InScene)
        {
            GameObject[] Roots = InScene.GetRootGameObjects();
            for (int R = 0; R < Roots.Length; R++)
            {
                Camera[] Cameras = Roots[R].GetComponentsInChildren<Camera>(true);
                for (int C = 0; C < Cameras.Length; C++)
                {
                    Cameras[C].enabled = false;
                }

                AudioListener[] Listeners = Roots[R].GetComponentsInChildren<AudioListener>(true);
                for (int L = 0; L < Listeners.Length; L++)
                {
                    Listeners[L].enabled = false;
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (AdditiveScenes == null)
            {
                return;
            }

            for (int I = 0; I < AdditiveScenes.Length; I++)
            {
                if (AdditiveScenes[I].SceneAsset is UnityEditor.SceneAsset)
                {
                    AdditiveScenes[I].ScenePath = UnityEditor.AssetDatabase.GetAssetPath(AdditiveScenes[I].SceneAsset);
                }
                else if (AdditiveScenes[I].SceneAsset != null)
                {
                    Debug.LogError($"[LevelSceneLoader] AdditiveScenes[{I}]에는 씬 에셋만 넣을 수 있다.", this);
                    AdditiveScenes[I].SceneAsset = null;
                }
            }
        }
#endif
    }

#if UNITY_EDITOR
    /// <summary>
    /// [2026-11-07 추가] 에디터에서 LevelSceneLoader가 있는 씬을 열면 지정된 아트 씬을 Additive로 함께 연다 (DEC-049 ④).
    /// 활성 씬은 열린 시스템 씬 그대로 둔다 — 아트 씬이 활성이면 새로 만든 오브젝트가 아트 씬에 들어가 팀원 작업 씬이 바뀌기 때문.
    /// </summary>
    [UnityEditor.InitializeOnLoad]
    internal static class LevelSceneLoaderEditorHook
    {
        static LevelSceneLoaderEditorHook()
        {
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened -= HandleSceneOpened;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += HandleSceneOpened;
        }

        private static void HandleSceneOpened(Scene OpenedScene, UnityEditor.SceneManagement.OpenSceneMode Mode)
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.BuildPipeline.isBuildingPlayer)
            {
                return;
            }

            GameObject[] Roots = OpenedScene.GetRootGameObjects();
            for (int R = 0; R < Roots.Length; R++)
            {
                LevelSceneLoader Loader = Roots[R].GetComponentInChildren<LevelSceneLoader>(true);
                if (Loader == null)
                {
                    continue;
                }

                for (int I = 0; I < Loader.AdditiveSceneCount; I++)
                {
                    string Path = Loader.GetScenePath(I);
                    if (string.IsNullOrEmpty(Path) || SceneManager.GetSceneByPath(Path).isLoaded)
                    {
                        continue;
                    }

                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                }

                return;
            }
        }
    }
#endif
}
