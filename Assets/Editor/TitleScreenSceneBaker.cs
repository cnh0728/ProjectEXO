using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectEXO.EditorTools
{
    // Play 전 미리보기가 실제 시작 화면과 같도록 런타임 배치를 씬에 저장한다. DA_StartFlowUi·DA_UiCommon을 바꾸거나 메뉴 씬을 다시 만든 뒤 실행한다.
    public static class TitleScreenSceneBaker
    {
        private const string MenuScenePath = "Assets/Scenes/LV_MainMenu.unity";

        [MenuItem("ProjectEXO/Flow/Apply Title Layout To Main Menu")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError($"{nameof(TitleScreenSceneBaker)}: stop Play Mode first.");
                return;
            }

            Scene Menu = SceneManager.GetSceneByPath(MenuScenePath);
            if (!Menu.isLoaded)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            }

            GameFlowView View = null;
            foreach (GameObject Root in Menu.GetRootGameObjects())
            {
                View = Root.GetComponentInChildren<GameFlowView>(true);
                if (View != null) break;
            }

            if (View == null)
            {
                Debug.LogError($"{nameof(TitleScreenSceneBaker)}: no {nameof(GameFlowView)} in {MenuScenePath}.");
                return;
            }

            SerializedObject So = new SerializedObject(View);
            GameObject Panel = Ref<GameObject>(So, "MainMenuPanel");
            StartFlowUiData Data = Ref<StartFlowUiData>(So, "StartFlowUi");
            UiCommonData Common = Ref<UiCommonData>(So, "UiCommon");
            TMP_FontAsset Font = Ref<TMP_FontAsset>(So, "ButtonFont");
            TMP_Text Status = Ref<TMP_Text>(So, "MainStatusText");
            Button[] Buttons = { Ref<Button>(So, "PlayButton"), Ref<Button>(So, "SettingsButton"), Ref<Button>(So, "QuitButton") };
            if (Panel == null || Data == null || Common == null || Status == null || System.Array.IndexOf(Buttons, null) >= 0)
            {
                Debug.LogError($"{nameof(TitleScreenSceneBaker)}: {nameof(GameFlowView)} has missing references; the scene was not changed.", View);
                return;
            }

            foreach (Button Target in Buttons) UiWidgets.StyleButton01(Target, Common, Font);
            TitleScreenView.ApplyLayout((RectTransform)Panel.transform, Data, Common, Buttons, (RectTransform)Status.transform);
            GameFlowView.MoveNicknameToLobby(Ref<TMP_InputField>(So, "NicknameInput"), Ref<Button>(So, "HostButton"));

            Transform OldColumn = Panel.transform.Find("Column");
            if (OldColumn != null)
            {
                Transform OldTitle = OldColumn.Find("Title");
                if (OldTitle != null) Object.DestroyImmediate(OldTitle.gameObject);
                if (OldColumn.childCount == 0) Object.DestroyImmediate(OldColumn.gameObject);
                else Debug.LogWarning($"{nameof(TitleScreenSceneBaker)}: the old column still has children and was kept.", OldColumn);
            }

            EditorSceneManager.MarkSceneDirty(Menu);
            EditorSceneManager.SaveScene(Menu);
            Debug.Log($"{nameof(TitleScreenSceneBaker)}: title layout saved to {MenuScenePath}.");
        }

        private static T Ref<T>(SerializedObject So, string Name) where T : Object
        {
            return So.FindProperty(Name).objectReferenceValue as T;
        }
    }
}
