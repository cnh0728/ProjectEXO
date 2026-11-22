using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static class EnemyBodyScaleTool
    {
        private const string MenuPath = "ProjectEXO/Enemy/몸 크기 맞추기";
        private const float Tolerance = 0.001f;

        [MenuItem(MenuPath)]
        private static void ApplyToSelection()
        {
            foreach (GameObject Selected in Selection.gameObjects)
            {
                string Path = AssetDatabase.GetAssetPath(Selected);
                if (string.IsNullOrEmpty(Path) || !Path.EndsWith(".prefab"))
                {
                    Debug.LogError($"[{nameof(EnemyBodyScaleTool)}] 프로젝트 창에서 적 프리팹을 골라 주세요: {Selected.name}", Selected);
                    continue;
                }

                Debug.Log(Apply(Path), AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool CanApplyToSelection()
        {
            return Selection.activeGameObject != null;
        }

        public static float MeasureAuthoredHeight(Animator Model)
        {
            GameObject Source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(Model.gameObject);
            if (Source == null || Source == Model.gameObject)
            {
                Source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(Model.avatar));
            }

            float Top = 0f;
            foreach (SkinnedMeshRenderer Renderer in Source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Top = Mathf.Max(Top, Renderer.bounds.max.y);
            }

            return Top;
        }

        public static float MeasureWalkClipSpeed(Animator Model, AnimationClip Clip, float ModelScale)
        {
            GameObject Source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(Model.avatar));
            GameObject Instance = Object.Instantiate(Source);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Clip.SampleAnimation(Instance, 0f);
                Vector3 Start = Instance.transform.position;
                Clip.SampleAnimation(Instance, Clip.length);
                return (Instance.transform.position - Start).z * ModelScale / Clip.length;
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        public static string Apply(string PrefabPath)
        {
            StringBuilder Log = new StringBuilder($"[{nameof(EnemyBodyScaleTool)}] {PrefabPath}\n");
            GameObject Root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                EnemyAnimatorDriver Driver = Root.GetComponent<EnemyAnimatorDriver>();
                EnemyBrain Brain = Root.GetComponent<EnemyBrain>();
                EnemyCombatData Data = Brain != null ? new SerializedObject(Brain).FindProperty("Data").objectReferenceValue as EnemyCombatData : null;
                if (Driver == null || Driver.Animator == null || Data == null)
                {
                    return Log.Append("적 프리팹이 아니거나 모델·데이터 참조가 비어 있습니다.").ToString();
                }

                float Height = Data.Config.BodyHeight;
                if (Height <= 0f)
                {
                    return Log.Append("BodyHeight가 0이라 프리팹 값을 그대로 둡니다.").ToString();
                }

                Animator Model = Driver.Animator;
                float Authored = MeasureAuthoredHeight(Model);
                float Current = Model.transform.lossyScale.y * Authored;
                float K = Height / Current;
                Log.Append($"키 {Current:F3} → {Height:F3}m (×{K:F4})\n");
                if (Mathf.Abs(K - 1f) < Tolerance)
                {
                    return Log.Append("이미 맞습니다.").ToString();
                }

                Model.transform.localScale *= K;
                Log.Append($"모델 배율 → {Model.transform.localScale.x:F5}\n");

                CharacterController Controller = Root.GetComponent<CharacterController>();
                if (Controller != null)
                {
                    Controller.radius *= K;
                    Controller.height *= K;
                    Controller.center *= K;
                    Log.Append($"이동 캡슐 반지름 {Controller.radius:F3} 높이 {Controller.height:F3}\n");
                }

                foreach (Hurtbox Box in Root.GetComponentsInChildren<Hurtbox>(false))
                {
                    if (Box.TryGetComponent(out CapsuleCollider Capsule))
                    {
                        Capsule.radius *= K;
                        Capsule.height *= K;
                        Capsule.center *= K;
                        Log.Append($"피격 캡슐 {Box.name} 반지름 {Capsule.radius:F3} 높이 {Capsule.height:F3}\n");
                    }
                }

                LockOnTarget Lock = Root.GetComponent<LockOnTarget>();
                if (Lock != null)
                {
                    SerializedObject LockObject = new SerializedObject(Lock);
                    SerializedProperty Aim = LockObject.FindProperty("AimHeight");
                    Aim.floatValue *= K;
                    LockObject.ApplyModifiedPropertiesWithoutUndo();
                    Log.Append($"락온 높이 {Aim.floatValue:F3}\n");
                }

                SerializedObject DataObject = new SerializedObject(Data);
                SerializedProperty Warning = DataObject.FindProperty("Values.UnparryableWarningHeight");
                Warning.floatValue *= K;
                DataObject.ApplyModifiedPropertiesWithoutUndo();
                Log.Append($"반격 불가 경고 높이 {Warning.floatValue:F3}\n");

                EnemyFeedbackPlayer Feedback = Root.GetComponent<EnemyFeedbackPlayer>();
                if (Feedback != null && Feedback.FeedbackData != null)
                {
                    Log.Append($"연출 위치 {ScaleFeedbackAnchors(Feedback.FeedbackData, K)}개\n");
                }

                BossIntroCameraDirector Camera = Root.GetComponent<BossIntroCameraDirector>();
                BossIntroCameraData CameraData = Camera != null ? new SerializedObject(Camera).FindProperty("Data").objectReferenceValue as BossIntroCameraData : null;
                if (CameraData != null)
                {
                    Log.Append($"컷씬 카메라 컷 {ScaleCameraShots(CameraData, K)}개\n");
                }

                Log.Append(RecalculateWalkPlayback(Model, Data.Config));

                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
                AssetDatabase.SaveAssets();
                return Log.ToString();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        private static int ScaleFeedbackAnchors(EnemyFeedbackData FeedbackData, float K)
        {
            SerializedObject FeedbackObject = new SerializedObject(FeedbackData);
            SerializedProperty Iterator = FeedbackObject.GetIterator();
            int Count = 0;
            while (Iterator.Next(true))
            {
                if (Iterator.name != "bScaleWithBody" || Iterator.propertyType != SerializedPropertyType.Boolean || !Iterator.boolValue)
                {
                    continue;
                }

                string AnchorPath = Iterator.propertyPath.Substring(0, Iterator.propertyPath.Length - "bScaleWithBody".Length);
                SerializedProperty Offset = FeedbackObject.FindProperty(AnchorPath + "Offset");
                Offset.vector3Value *= K;
                Count++;
            }

            FeedbackObject.ApplyModifiedPropertiesWithoutUndo();
            return Count;
        }

        private static int ScaleCameraShots(BossIntroCameraData CameraData, float K)
        {
            SerializedObject CameraObject = new SerializedObject(CameraData);
            SerializedProperty Shots = CameraObject.FindProperty("Config.Shots");
            for (int I = 0; I < Shots.arraySize; I++)
            {
                SerializedProperty Shot = Shots.GetArrayElementAtIndex(I);
                Shot.FindPropertyRelative("LookOffset").vector3Value *= K;
                Shot.FindPropertyRelative("ScanFromOffset").vector3Value *= K;
                if (!Shot.FindPropertyRelative("bPlayerShoulder").boolValue)
                {
                    Shot.FindPropertyRelative("StartDistance").floatValue *= K;
                    Shot.FindPropertyRelative("EndDistance").floatValue *= K;
                }
            }

            CameraObject.ApplyModifiedPropertiesWithoutUndo();
            return Shots.arraySize;
        }

        private static string RecalculateWalkPlayback(Animator Model, FEnemyCombatConfig Config)
        {
            AnimatorController Controller = Model.runtimeAnimatorController as AnimatorController;
            BlendTree Tree = Controller != null ? Controller.layers[0].stateMachine.defaultState.motion as BlendTree : null;
            if (Tree == null || !Config.bUsesBossRules || Config.MoveSpeed <= 0f)
            {
                return "걷기 재생 속도: 대상 없음\n";
            }

            float WalkThreshold = Config.Boss.WalkSpeed / Config.MoveSpeed;
            ChildMotion[] Children = Tree.children;
            int Walk = -1;
            for (int I = 0; I < Children.Length; I++)
            {
                if (Walk < 0 || Mathf.Abs(Children[I].threshold - WalkThreshold) < Mathf.Abs(Children[Walk].threshold - WalkThreshold))
                {
                    Walk = I;
                }
            }

            AnimationClip Clip = Children[Walk].motion as AnimationClip;
            float NativeSpeed = Clip != null ? MeasureWalkClipSpeed(Model, Clip, Model.transform.lossyScale.y) : 0f;
            if (NativeSpeed <= 0f)
            {
                return "걷기 재생 속도: 걷기 클립이 앞으로 가지 않아 그대로 둡니다\n";
            }

            float Before = Children[Walk].timeScale;
            Children[Walk].timeScale = Mathf.Round(Config.Boss.WalkSpeed / NativeSpeed * 100f) / 100f;
            Tree.children = Children;
            EditorUtility.SetDirty(Tree);
            EditorUtility.SetDirty(Controller);
            return $"걷기 재생 속도 {Before:F2} → {Children[Walk].timeScale:F2}배\n";
        }
    }
}
