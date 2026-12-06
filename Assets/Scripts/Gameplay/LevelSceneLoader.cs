using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Gameplay
{
    // Art scenes load locally on every peer instead of being copied, so art edits reach the dev scene untouched (DEC-049).
    [DefaultExecutionOrder(-1000)]
    public sealed class LevelSceneLoader : MonoBehaviour
    {
        [Serializable]
        public struct FLevelSceneEntry
        {
            public UnityEngine.Object SceneAsset;
            // Builds lose the SceneAsset, so OnValidate keeps this path in step with it.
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
        private AsyncOperation[] LoadOps = Array.Empty<AsyncOperation>();

        public bool bIsReady { get; private set; }

        // AsyncOperation.progress stops at 0.9 until activation; scenes already open count as loaded.
        public float Progress
        {
            get
            {
                if (bIsReady || LoadOps.Length == 0) return 1f;
                float Sum = 0f;
                for (int I = 0; I < LoadOps.Length; I++)
                {
                    Sum += LoadOps[I] == null || LoadOps[I].isDone ? 1f : Mathf.Clamp01(LoadOps[I].progress / 0.9f);
                }

                return Sum / LoadOps.Length;
            }
        }

        public static float AllProgress
        {
            get
            {
                float Sum = 0f;
                int Count = 0;
                for (int I = 0; I < Loaders.Count; I++)
                {
                    if (Loaders[I] == null) continue;
                    Sum += Loaders[I].Progress;
                    Count++;
                }

                return Count == 0 ? 1f : Sum / Count;
            }
        }

        public int AdditiveSceneCount => AdditiveScenes != null ? AdditiveScenes.Length : 0;

        public string GetScenePath(int Index) => AdditiveScenes[Index].ScenePath;

        // Nested loaders (LV_DEV → LV_Game → art, DEC-065) register in Awake as their scene loads, so "all ready" has no gap.
        private static readonly System.Collections.Generic.List<LevelSceneLoader> Loaders = new System.Collections.Generic.List<LevelSceneLoader>(2);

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
            LoadOps = new AsyncOperation[AdditiveScenes.Length];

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
                    continue; // already open for multi-scene editing
                }

                // Entering Play with multi-scene editing may still be loading the art scene; a second load would leave its top-down preview camera on.
                PendingCount++;
                if (!SceneManager.GetSceneByPath(Path).IsValid())
                {
                    LoadOps[I] = SceneManager.LoadSceneAsync(Path, LoadSceneMode.Additive);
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

        // Stays subscribed after ready: a reloaded art scene still needs its cameras off, and a duplicate copy would double colliders.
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
    // The opened system scene stays active; an active art scene would receive new objects and change a teammate's file.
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
