using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 최종보스 넋 프리팹의 몸을 미니보스 프리팹의 몸(모델·애니메이터·상모 끈)에서 복사해 넋 재질로 바꾼다. 다시 돌려도 같은 결과.
    public static class FinalBossSpiritBuilder
    {
        private const string MenuPath = "ProjectEXO/Final Boss/Rebuild Spirits From MiniBoss Assets";
        public const string YeoryeongSpiritPath = "Assets/Prefabs/PF_FB_Spirit_Yeoryeong.prefab";
        public const string YeonhuiSpiritPath = "Assets/Prefabs/PF_FB_Spirit_Yeonhui.prefab";
        private const string MiniBoss01Path = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string MiniBoss02Path = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string MiniBoss02DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string FinalBossDataPath = "Assets/Data/Combat/DA_Enemy_FinalBoss.asset";
        private const string FinalBossFeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset";
        private const string SpiritMaterialPath = "Assets/Art/Characters/FinalBoss/Materials/M_FinalBoss_Spirit.mat";
        public const string YeonhuiKindName = "연희";
        public const string YeonhuiAttackPrefix = "FB_S02 연희 넋 ";
        // 좌우 상모(MB2_P01)는 넋 소환 거리에서 상모가 플레이어에게 닿지 않아 뺐다
        public static readonly string[] YeonhuiSourceAttacks = { "MB2_P05", "MB2_P06" };
        // 최종보스 공격력 33 ÷ 미니보스 2 공격력 30 (여령 사본과 같은 방식: 원본 배율 × 국무 공격력, 페이즈 배율 제외)
        public const float YeonhuiDamageScale = 33f / 30f;
        // 클립에 없는 미니보스 부품(천 시뮬레이션)은 넋에 넣지 않는다
        private static readonly string[] StrippedTypeNames = { "MagicaCloth", "MagicaCapsuleCollider" };

        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            Material SpiritMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpiritMaterialPath);
            RebuildBody(YeoryeongSpiritPath, MiniBoss01Path, "Yeoryeong_Body", SpiritMaterial, false);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(YeonhuiSpiritPath) == null && !AssetDatabase.CopyAsset(YeoryeongSpiritPath, YeonhuiSpiritPath))
            {
                Debug.LogError("[FinalBossSpiritBuilder] 연희 넋 프리팹을 만들 수 없습니다.");
                return;
            }

            RebuildBody(YeonhuiSpiritPath, MiniBoss02Path, "SK_MB2_Yeonhui", SpiritMaterial, true);
            AddYeonhuiAttacks();
            AssetDatabase.SaveAssets();
            Debug.Log("[FinalBossSpiritBuilder] 넋 프리팹·최종보스 데이터 갱신 완료");
        }

        private static void RebuildBody(string SpiritPath, string SourcePath, string BodyName, Material SpiritMaterial, bool bCopyWeaponAndChains)
        {
            GameObject SourceRoot = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            Transform SourceBody = SourceRoot.transform.Find(BodyName);
            GameObject Root = PrefabUtility.LoadPrefabContents(SpiritPath);
            try
            {
                for (int I = Root.transform.childCount - 1; I >= 0; I--)
                {
                    Transform Child = Root.transform.GetChild(I);
                    if (Child.GetComponent<Animator>() != null) UnityEngine.Object.DestroyImmediate(Child.gameObject);
                }

                GameObject Body = UnityEngine.Object.Instantiate(SourceBody.gameObject, Root.transform, false);
                Body.name = BodyName;
                Body.SetActive(true);
                Strip(Body);
                RemapSourceReferences(Body, SourceRoot, Root);
                ApplySpiritMaterial(Body, SpiritMaterial);

                SerializedObject Driver = new SerializedObject(Root.GetComponent<EnemyAnimatorDriver>());
                Driver.FindProperty("TargetAnimator").objectReferenceValue = Body.GetComponent<Animator>();
                Driver.ApplyModifiedPropertiesWithoutUndo();

                if (bCopyWeaponAndChains)
                {
                    CopyWeaponTrace(SourceRoot, Root);
                    CopyStrikeChains(SourceRoot, Root);
                    SetStandaloneChainMotion(Body);
                }

                PrefabUtility.SaveAsPrefabAsset(Root, SpiritPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        private static void Strip(GameObject Body)
        {
            foreach (Component Comp in Body.GetComponentsInChildren<Component>(true))
            {
                if (Comp != null && Array.IndexOf(StrippedTypeNames, Comp.GetType().Name) >= 0) UnityEngine.Object.DestroyImmediate(Comp);
            }
        }

        // 복사한 몸이 원본 보스 루트(이동·두뇌·재생기)를 가리키면 넋 루트의 같은 종류로 바꾼다. 없으면 비워 부모에서 찾게 한다
        private static void RemapSourceReferences(GameObject Body, GameObject SourceRoot, GameObject Root)
        {
            foreach (Component Comp in Body.GetComponentsInChildren<Component>(true))
            {
                if (Comp == null || Comp is Transform) continue;
                SerializedObject So = new SerializedObject(Comp);
                SerializedProperty It = So.GetIterator();
                while (It.Next(true))
                {
                    if (It.propertyType != SerializedPropertyType.ObjectReference || It.objectReferenceValue == null) continue;
                    UnityEngine.Object Target = It.objectReferenceValue;
                    GameObject TargetObject = Target is Component TargetComp ? TargetComp.gameObject : Target as GameObject;
                    if (TargetObject == null || TargetObject.transform.root.gameObject != SourceRoot) continue;

                    if (TargetObject == SourceRoot)
                    {
                        It.objectReferenceValue = Target is GameObject ? Root : Target is Component ? Root.GetComponent(Target.GetType()) : null;
                    }
                    else
                    {
                        Transform Same = FindDeep(Root.transform, TargetObject.name);
                        It.objectReferenceValue = Same == null ? null : Target is GameObject ? Same.gameObject : Target is Component ? Same.GetComponent(Target.GetType()) : null;
                    }
                }

                So.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ApplySpiritMaterial(GameObject Body, Material SpiritMaterial)
        {
            foreach (Renderer R in Body.GetComponentsInChildren<Renderer>(true))
            {
                if (R is TrailRenderer) continue;
                Material[] Materials = new Material[Mathf.Max(1, R.sharedMaterials.Length)];
                for (int I = 0; I < Materials.Length; I++) Materials[I] = SpiritMaterial;
                R.sharedMaterials = Materials;
                R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static void CopyWeaponTrace(GameObject SourceRoot, GameObject Root)
        {
            SerializedObject From = new SerializedObject(SourceRoot.GetComponent<WeaponTrace>());
            SerializedObject To = new SerializedObject(Root.GetComponent<WeaponTrace>());
            SerializedProperty It = From.GetIterator();
            It.NextVisible(true);
            while (It.NextVisible(false))
            {
                SerializedProperty Dest = To.FindProperty(It.propertyPath);
                if (Dest == null) continue;
                if (It.propertyType == SerializedPropertyType.ObjectReference)
                {
                    GameObject Target = It.objectReferenceValue is Component C ? C.gameObject : null;
                    Transform Same = Target == null ? null : Target == SourceRoot ? Root.transform : FindDeep(Root.transform, Target.name);
                    Dest.objectReferenceValue = Same;
                }
                else
                {
                    To.CopyFromSerializedProperty(It);
                }
            }

            To.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CopyStrikeChains(GameObject SourceRoot, GameObject Root)
        {
            SerializedProperty From = new SerializedObject(SourceRoot.GetComponent<EnemyAttackPlayback>()).FindProperty("StrikeChains");
            SerializedObject To = new SerializedObject(Root.GetComponent<EnemyAttackPlayback>());
            SerializedProperty Chains = To.FindProperty("StrikeChains");
            Chains.arraySize = From.arraySize;
            for (int I = 0; I < From.arraySize; I++)
            {
                UnityEngine.Object Source = From.GetArrayElementAtIndex(I).objectReferenceValue;
                Transform Same = Source != null ? FindDeep(Root.transform, Source.name) : null;
                Chains.GetArrayElementAtIndex(I).objectReferenceValue = Same != null ? Same.GetComponent<EnemyStrikeChain>() : null;
            }

            To.ApplyModifiedPropertiesWithoutUndo();
        }

        // 넋에는 두뇌가 없어 공격 전 끈 자세를 미니보스 2 평소 움직임으로 준다
        private static void SetStandaloneChainMotion(GameObject Body)
        {
            BoneChainMotionData Default = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss02DataPath).Config.ChainMotionDefault;
            foreach (BoneChainMotion Motion in Body.GetComponentsInChildren<BoneChainMotion>(true))
            {
                SerializedObject So = new SerializedObject(Motion);
                So.FindProperty("StandaloneMotion").objectReferenceValue = Default;
                So.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddYeonhuiAttacks()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(FinalBossDataPath);
            FEnemyCombatConfig Config = Data.Config;
            FEnemyCombatConfig Source = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss02DataPath).Config;
            List<FEnemyAttackDefinition> Attacks = new List<FEnemyAttackDefinition>(Config.Attacks);
            List<int> Indices = new List<int>();
            foreach (string Prefix in YeonhuiSourceAttacks)
            {
                FEnemyAttackDefinition Original = Array.Find(Source.Attacks, A => A.Name.StartsWith(Prefix));
                string CopyName = YeonhuiAttackPrefix + Original.Name;
                int Existing = Attacks.FindIndex(A => A.Name == CopyName);
                FEnemyAttackDefinition Copy = new FEnemyAttackDefinition();
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(Original), Copy);
                Copy.Name = CopyName;
                Copy.Damage = Mathf.Round(Original.Damage * YeonhuiDamageScale * 100f) / 100f;
                Copy.bIgnoresPhasePower = true;
                Copy.Weight = 0f;
                Copy.BandWeights = Array.Empty<FBossBandWeight>();
                Copy.BlocksNext = Array.Empty<int>();
                Copy.bChainsToNext = false;
                Copy.ComboStage = -1;
                Copy.MinPhase = 0;
                Copy.Kind = EBossActionKind.Attack;
                if (Existing >= 0)
                {
                    Attacks[Existing] = Copy;
                    Indices.Add(Existing);
                }
                else
                {
                    Indices.Add(Attacks.Count);
                    Attacks.Add(Copy);
                }
            }

            Config.Attacks = Attacks.ToArray();
            List<FEnemySpiritDefinition> Kinds = new List<FEnemySpiritDefinition>(Config.Spirit.Kinds);
            FEnemySpiritDefinition Kind = Kinds.Find(K => K.Name == YeonhuiKindName);
            if (Kind == null)
            {
                Kind = new FEnemySpiritDefinition { Name = YeonhuiKindName };
                Kinds.Add(Kind);
            }

            Kind.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YeonhuiSpiritPath);
            Kind.AttackIndices = Indices.ToArray();
            Config.Spirit.Kinds = Kinds.ToArray();
            EditorUtility.SetDirty(Data);
            MatchFeedbackSlots(Config.Attacks.Length);
        }

        // 넋 공격은 넋 프리팹이 재생해 국무 연출 칸을 쓰지 않는다 — 칸 수(= 행동 수)만 맞추고 비워 둔다
        private static void MatchFeedbackSlots(int Count)
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FinalBossFeedbackPath);
            SerializedObject So = new SerializedObject(Feedback);
            SerializedProperty Cues = So.FindProperty("AttackCues");
            int Old = Cues.arraySize;
            Cues.arraySize = Count;
            for (int I = Old; I < Count; I++)
            {
                SerializedProperty Slot = Cues.GetArrayElementAtIndex(I);
                SerializedProperty It = Slot.Copy();
                SerializedProperty End = Slot.GetEndProperty();
                while (It.Next(true) && !SerializedProperty.EqualContents(It, End))
                {
                    if (It.isArray && It.propertyType == SerializedPropertyType.Generic) It.arraySize = 0;
                    else if (It.propertyType == SerializedPropertyType.ObjectReference) It.objectReferenceValue = null;
                }

                Slot.FindPropertyRelative("Note").stringValue = "넋 공격 (넋 프리팹이 재생, 비움)";
            }

            So.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindDeep(Transform Parent, string Name)
        {
            if (Parent.name == Name) return Parent;
            for (int I = 0; I < Parent.childCount; I++)
            {
                Transform Found = FindDeep(Parent.GetChild(I), Name);
                if (Found != null) return Found;
            }

            return null;
        }
    }
}
