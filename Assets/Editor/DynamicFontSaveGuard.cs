using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-04 추가] Dynamic TMP 폰트(KR_Sans SDF / KR_Serif SDF)의 "Play 중 자동 변경"이 파일로 저장되어 UVCS 체크인에 섞이는 것을 막는다.
    /// 배경: Dynamic 아틀라스는 Play 중(또는 에디터에서 새 한글 문구를 미리볼 때) 필요한 글리프를 즉석에서 추가하고, 에디터가 그 변경을
    /// 약 8MB짜리 에셋으로 다시 저장해 "Checked-out (changed)"로 뜬다. 실제로 필요한 글리프 변경이 아닌 소음이다.
    /// 동작: 에디터가 에셋을 저장하려 할 때(<c>OnWillSaveAssets</c>) <see cref="FontDir"/> 아래 Dynamic TMP 폰트 에셋을 저장 목록에서 뺀다.
    /// 파일은 그대로이고 메모리의 동적 글리프만 남으며(에디터를 다시 열면 사라짐), 버전 관리에서 에셋을 제외하거나 삭제하지 않는다.
    /// 의도적으로 글리프를 추가해 저장할 때는 메뉴 "ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)"를 쓴다 (한 번만 통과시킨다).
    /// 끄기: 메뉴 "ProjectEXO/UI/Dynamic Font Save Guard" 체크 해제 (EditorPrefs, 개인 설정).
    /// 주의: 메모리의 에셋을 Resources.UnloadAsset 등으로 내려 변경을 버리지 않는다 — 프리팹·씬의 폰트 참조가 끊긴다 (시도했다가 확인됨).
    /// [나중에] UI 문구가 안정되면 "Static 폰트 + Dynamic Fallback" 구조로 전환한다 — Docs/AI/Design/Gameplay/Inventory_Shared.md §20 참고.
    /// 전환 후에는 Static 에셋이 글리프를 고정으로 갖고 Dynamic 에셋만 이 가드의 대상이므로 코드 변경은 필요 없다.
    /// </summary>
    public static class DynamicFontSaveGuard
    {
        public const string FontDir = "Assets/Art/UI/Fonts/";
        private const string PrefKey = "ProjectEXO.DynamicFontGuard.Enabled";
        private const string MenuToggle = "ProjectEXO/UI/Dynamic Font Save Guard";
        private const string MenuSave = "ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)";

        private static bool bAllowOnce;
        private static readonly HashSet<string> LoggedPaths = new HashSet<string>();

        public static bool bEnabled => EditorPrefs.GetBool(PrefKey, true);

        /// <summary>이 경로가 가드 대상(폴더 안의 Dynamic TMP 폰트 에셋)인가.</summary>
        public static bool IsGuardedFont(string Path)
        {
            if (!Path.StartsWith(FontDir) || !Path.EndsWith(".asset"))
            {
                return false;
            }

            TMP_FontAsset Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Path);
            return Font != null && Font.atlasPopulationMode == AtlasPopulationMode.Dynamic;
        }

        /// <summary>저장 직전에 호출된다 (AssetModificationProcessor가 위임).</summary>
        public static string[] FilterSavePaths(string[] Paths)
        {
            if (!bEnabled || bAllowOnce)
            {
                return Paths;
            }

            List<string> Allowed = new List<string>(Paths.Length);
            foreach (string Path in Paths)
            {
                if (IsGuardedFont(Path))
                {
                    if (LoggedPaths.Add(Path))
                    {
                        Debug.Log($"[DynamicFontGuard] Dynamic 폰트 에셋 자동 저장을 건너뜁니다 (파일 유지): {Path}. 의도한 글리프 추가라면 메뉴 'ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)'.");
                    }

                    continue;
                }

                Allowed.Add(Path);
            }

            return Allowed.ToArray();
        }

        [MenuItem(MenuToggle)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PrefKey, !bEnabled);
        }

        [MenuItem(MenuToggle, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuToggle, bEnabled);
            return true;
        }

        /// <summary>가드를 한 번만 통과시켜 폰트 에셋을 실제로 저장한다 (의도적 글리프 추가·재생성 후).</summary>
        [MenuItem(MenuSave)]
        public static void SaveDeliberate()
        {
            bAllowOnce = true;
            try
            {
                int Count = 0;
                foreach (string Guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontDir.TrimEnd('/') }))
                {
                    string Path = AssetDatabase.GUIDToAssetPath(Guid);
                    TMP_FontAsset Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Path);
                    if (Font != null && EditorUtility.IsDirty(Font))
                    {
                        AssetDatabase.SaveAssetIfDirty(Font);
                        Count++;
                    }
                }

                Debug.Log($"[DynamicFontGuard] Dynamic 폰트 에셋 {Count}개를 저장했습니다 (의도적 저장).");
            }
            finally
            {
                bAllowOnce = false;
                LoggedPaths.Clear();
            }
        }
    }

    /// <summary>Unity가 저장 직전에 부르는 훅. 실제 판단은 <see cref="DynamicFontSaveGuard"/>가 한다.</summary>
    public class DynamicFontAssetSaveProcessor : AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] Paths)
        {
            return DynamicFontSaveGuard.FilterSavePaths(Paths);
        }
    }
}
