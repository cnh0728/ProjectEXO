using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 미니보스 2 프리팹의 몸을 정식 모델로 바꾼다. 프리팹을 지우지 않아 GUID·두뇌·체력바 연결이 그대로 남는다.
    public static class MiniBoss02ModelSwap
    {
        private const string MenuPath = "ProjectEXO/Enemy/미니보스 2 정식 모델로 교체";

        public const string ModelPath = "Assets/Art/Characters/MiniBoss_02/Models/SK_MB2_Yeonhui.fbx";
        public const string BodyMaterialPath = "Assets/Art/Characters/MiniBoss_02/Materials/M_MB2_Yeonhui.mat";
        public const string MouthMaterialPath = "Assets/Art/Characters/MiniBoss_02/Materials/M_MB2_MouthInner.mat";

        // 소켓은 Blender에서 소품 메시 끝에 붙인 뼈다. 모델을 바꾸면 소켓도 같이 따라온다.
        public const string ChaeBaseSocket = "Socket_Chae_Base";
        public const string ChaeTipSocket = "Socket_Chae_Tip";
        public const string SogoEdgeASocket = "Socket_Sogo_EdgeA";
        public const string SogoEdgeBSocket = "Socket_Sogo_EdgeB";

        [MenuItem(MenuPath)]
        public static void ApplyMenu()
        {
            Debug.Log(Apply(MiniBoss02Builder.PrefabPath), AssetDatabase.LoadAssetAtPath<GameObject>(MiniBoss02Builder.PrefabPath));
        }

        public static string Apply(string PrefabPath)
        {
            GameObject ModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Material BodyMat = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
            Material MouthMat = AssetDatabase.LoadAssetAtPath<Material>(MouthMaterialPath);
            if (ModelAsset == null || BodyMat == null || MouthMat == null)
            {
                return $"[{nameof(MiniBoss02ModelSwap)}] 모델·재질을 찾지 못했습니다: {ModelPath}";
            }

            GameObject Root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                EnemyAnimatorDriver Driver = Root.GetComponent<EnemyAnimatorDriver>();
                Animator Old = Driver.Animator;
                bool bAlreadySwapped = Old != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(Old.gameObject) == ModelAsset;
                GameObject ModelGo = bAlreadySwapped ? Old.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(ModelAsset, Root.transform);
                ModelGo.name = ModelAsset.name;
                Animator Model = ModelGo.GetComponent<Animator>();
                if (Model == null)
                {
                    Model = ModelGo.AddComponent<Animator>();
                }

                if (Old != null && !bAlreadySwapped)
                {
                    ModelGo.transform.SetLocalPositionAndRotation(Old.transform.localPosition, Old.transform.localRotation);
                    Model.runtimeAnimatorController = Old.runtimeAnimatorController;
                    Model.applyRootMotion = Old.applyRootMotion;
                    Model.cullingMode = Old.cullingMode;
                    Model.updateMode = Old.updateMode;
                    RemoveAddedChildren(Old.transform);
                    // 옛 몸은 PF_Enemy에서 물려받아 변형 프리팹에서 지울 수 없다. 꺼 두면 그리기·애니메이션 비용이 없다.
                    Old.gameObject.SetActive(false);
                    // 키는 아래 EnemyBodyScaleTool이 BodyHeight에 맞춘다
                    ModelGo.transform.localScale = Vector3.one;
                }

                Model.avatar = AvatarOf(ModelPath);
                CopyBodyComponents(Root, Model);

                SkinnedMeshRenderer Body = ModelGo.GetComponentInChildren<SkinnedMeshRenderer>();
                Body.sharedMaterials = new[] { BodyMat, MouthMat };

                SetField(Driver, "TargetAnimator", Model);
                Component NetAnimator = Root.GetComponent("NetworkAnimator");
                if (NetAnimator != null)
                {
                    SetField(NetAnimator, "m_Animator", Model);
                }

                EnemyWeakPoint Weak = Root.GetComponentInChildren<EnemyWeakPoint>(true);
                if (Weak != null)
                {
                    SetField(Weak, "BodyAnimator", Model);
                    SerializedObject WeakSo = new SerializedObject(Weak);
                    SerializedProperty Glow = WeakSo.FindProperty("GlowTargets");
                    Glow.arraySize = 1;
                    Glow.GetArrayElementAtIndex(0).objectReferenceValue = Body;
                    WeakSo.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }

            return $"[{nameof(MiniBoss02ModelSwap)}] {PrefabPath} 정식 모델로 교체\n" + EnemyBodyScaleTool.Apply(PrefabPath) + RebuildAttachments(PrefabPath);
        }

        // 키를 맞춘 뒤에 만든다: 끈 앵커는 머리 배율을 되돌려 길이를 미터로 고정하고, 칼날 길이는 소켓 간 실제 거리라 배율이 정해진 다음이어야 한다
        private static string RebuildAttachments(string PrefabPath)
        {
            GameObject Root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Animator Model = Root.GetComponent<EnemyAnimatorDriver>().Animator;
                string Missing = WireSockets(Root, Model);
                if (Missing != null)
                {
                    return $"소켓 뼈가 없습니다: {Missing}. 끈·판정 체인을 다시 만들지 않았습니다.";
                }

                SkinnedMeshRenderer Body = Model.GetComponentInChildren<SkinnedMeshRenderer>();
                ClearStrikeChains(Root);
                SangmoRopeBuilder.FSpec Rope = new SangmoRopeBuilder.FSpec();
                Rope.RootHeightAboveHead = MeasureCrownTop(Body) - Model.GetBoneTransform(HumanBodyBones.Head).position.y;
                SangmoRopeBuilder.Build(Root, Rope, null);
                SangmoRopeBuilder.AddPointChain(Root, HumanBodyBones.LeftFoot, MiniBoss02Builder.FootChainLeftName, MiniBoss02Builder.FootChainRadius);
                SangmoRopeBuilder.AddPointChain(Root, HumanBodyBones.RightFoot, MiniBoss02Builder.FootChainRightName, MiniBoss02Builder.FootChainRadius);
                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
                return $"\n끈 앵커 머리 위 {Rope.RootHeightAboveHead:F2}m, 칼날 길이 {Vector3.Distance(FindDeep(Model.transform, ChaeBaseSocket).position, FindDeep(Model.transform, ChaeTipSocket).position):F3}m";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        private static string WireSockets(GameObject Root, Animator Model)
        {
            Transform ChaeBase = FindDeep(Model.transform, ChaeBaseSocket);
            Transform ChaeTip = FindDeep(Model.transform, ChaeTipSocket);
            Transform SogoA = FindDeep(Model.transform, SogoEdgeASocket);
            Transform SogoB = FindDeep(Model.transform, SogoEdgeBSocket);
            if (ChaeBase == null || ChaeTip == null || SogoA == null || SogoB == null)
            {
                return $"{ChaeBaseSocket}/{ChaeTipSocket}/{SogoEdgeASocket}/{SogoEdgeBSocket}";
            }

            WeaponTrace Trace = Root.GetComponentInChildren<WeaponTrace>();
            SetField(Trace, "BladeBase", ChaeBase);
            SetField(Trace, "BladeTip", ChaeTip);
            SetField(Trace, "OffHandBladeBase", SogoA);
            SetField(Trace, "OffHandBladeTip", SogoB);
            SetField(Trace, "BladeDirectionReference", Model.GetBoneTransform(HumanBodyBones.RightLowerArm));
            SerializedObject TraceSo = new SerializedObject(Trace);
            TraceSo.FindProperty("BladeLength").floatValue = Vector3.Distance(ChaeBase.position, ChaeTip.position);
            TraceSo.ApplyModifiedPropertiesWithoutUndo();
            return null;
        }

        // 클립의 애니메이션 이벤트(Footstep 등)는 Animator와 같은 오브젝트의 컴포넌트가 받는다. 꺼 둔 옛 몸에 붙은 것을 새 몸에 옮긴다.
        private static void CopyBodyComponents(GameObject Root, Animator Model)
        {
            foreach (Animator Retired in Root.GetComponentsInChildren<Animator>(true))
            {
                if (Retired == Model || Retired.transform.parent != Root.transform)
                {
                    continue;
                }

                foreach (Component Source in Retired.GetComponents<Component>())
                {
                    if (Source == null || Source is Transform || Source is Animator || Model.GetComponent(Source.GetType()) != null)
                    {
                        continue;
                    }

                    UnityEditorInternal.ComponentUtility.CopyComponent(Source);
                    UnityEditorInternal.ComponentUtility.PasteComponentAsNew(Model.gameObject);
                }
            }
        }

        // 옛 몸 뼈에 붙였던 소품·끈·발 체인(변형에서 추가한 것)만 지운다
        private static void RemoveAddedChildren(Transform OldModel)
        {
            foreach (Transform Child in OldModel.GetComponentsInChildren<Transform>(true))
            {
                if (Child != null && Child != OldModel && PrefabUtility.IsAddedGameObjectOverride(Child.gameObject))
                {
                    Object.DestroyImmediate(Child.gameObject);
                }
            }
        }

        // 체인 순서(0 끈, 1·2 발)를 데이터의 ChainParts 번호와 맞추려고 비운 뒤 다시 채운다
        private static void ClearStrikeChains(GameObject Root)
        {
            EnemyAttackPlayback Playback = Root.GetComponent<EnemyAttackPlayback>();
            SerializedObject So = new SerializedObject(Playback);
            SerializedProperty Chains = So.FindProperty("StrikeChains");
            for (int I = 0; I < Chains.arraySize; I++)
            {
                Chains.GetArrayElementAtIndex(I).objectReferenceValue = null;
            }

            So.ApplyModifiedPropertiesWithoutUndo();
        }

        // 상모 끈은 전립 꼭대기에서 나온다. 모델마다 모자 높이가 달라 메시에서 잰다(깃털이 비켜 있어 몸 중심축 근처만 본다).
        private static float MeasureCrownTop(SkinnedMeshRenderer Body)
        {
            const float AxisRadius = 0.06f;
            Mesh Baked = new Mesh();
            try
            {
                // BakeMesh는 렌더러 배율까지 구워 주므로 회전·위치만 더한다
                Body.BakeMesh(Baked);
                Transform Space = Body.transform;
                Vector3 Center = Space.root.position;
                float Top = float.MinValue;
                foreach (Vector3 Local in Baked.vertices)
                {
                    Vector3 P = Space.position + Space.rotation * Local;
                    if (new Vector2(P.x - Center.x, P.z - Center.z).sqrMagnitude < AxisRadius * AxisRadius)
                    {
                        Top = Mathf.Max(Top, P.y);
                    }
                }

                return Top;
            }
            finally
            {
                Object.DestroyImmediate(Baked);
            }
        }

        private static Avatar AvatarOf(string Path)
        {
            foreach (Object Asset in AssetDatabase.LoadAllAssetsAtPath(Path))
            {
                if (Asset is Avatar Found)
                {
                    return Found;
                }
            }

            return null;
        }

        private static Transform FindDeep(Transform Parent, string Name)
        {
            foreach (Transform Child in Parent.GetComponentsInChildren<Transform>(true))
            {
                if (Child.name == Name)
                {
                    return Child;
                }
            }

            return null;
        }

        private static void SetField(Object Target, string Field, Object Value)
        {
            SerializedObject So = new SerializedObject(Target);
            SerializedProperty Prop = So.FindProperty(Field);
            if (Prop == null)
            {
                Debug.LogError($"[{nameof(MiniBoss02ModelSwap)}] {Target.GetType().Name}.{Field} 필드를 찾지 못했습니다");
                return;
            }

            Prop.objectReferenceValue = Value;
            So.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
