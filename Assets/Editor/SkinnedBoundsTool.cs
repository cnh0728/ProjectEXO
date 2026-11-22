using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static class SkinnedBoundsTool
    {
        private const string MenuPath = "ProjectEXO/Enemy/렌더러 화면 범위 맞추기 (선택한 프리팹)";
        private const float Margin = 1.15f;

        [MenuItem(MenuPath)]
        private static void ApplyToSelection()
        {
            foreach (GameObject Selected in Selection.gameObjects)
            {
                string Path = AssetDatabase.GetAssetPath(Selected);
                if (string.IsNullOrEmpty(Path) || !Path.EndsWith(".prefab"))
                {
                    Debug.LogError($"[{nameof(SkinnedBoundsTool)}] 프로젝트 창에서 캐릭터 프리팹을 골라 주세요: {Selected.name}", Selected);
                    continue;
                }

                GameObject Root = PrefabUtility.LoadPrefabContents(Path);
                try
                {
                    var Log = new System.Text.StringBuilder();
                    foreach (Animator Model in Root.GetComponentsInChildren<Animator>(false))
                    {
                        if (Model.avatar != null && Model.avatar.isHuman) Log.AppendLine(Fit(Model));
                    }

                    PrefabUtility.SaveAsPrefabAsset(Root, Path);
                    Debug.Log(Log.ToString(), AssetDatabase.LoadAssetAtPath<GameObject>(Path));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(Root);
                }
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool CanApplyToSelection()
        {
            return Selection.activeGameObject != null;
        }

        public static float ReachFrom(Transform Origin, Transform Model)
        {
            float Reach = 0f;
            foreach (Transform Bone in Model.GetComponentsInChildren<Transform>(true))
            {
                Reach = Mathf.Max(Reach, Origin.InverseTransformPoint(Bone.position).magnitude);
            }

            return Reach;
        }

        public static string Fit(Animator Model)
        {
            int Count = 0;
            float Largest = 0f;
            foreach (SkinnedMeshRenderer Renderer in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform Origin = Renderer.rootBone != null ? Renderer.rootBone : Renderer.transform;
                float Half = ReachFrom(Origin, Model.transform) * Margin;
                Renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * (Half * 2f));
                Largest = Mathf.Max(Largest, Half);
                Count++;
            }

            return $"[{nameof(SkinnedBoundsTool)}] {Model.name}: 렌더러 {Count}개, 화면 범위 반 길이 최대 {Largest:F2} (뼈 기준 로컬)";
        }
    }
}
