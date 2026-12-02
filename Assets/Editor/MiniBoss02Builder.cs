using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 미니보스 2(상모 화랭이) 데이터·컨트롤러·임시 아트·프리팹을 한 번에 만든다. 이미 있는 에셋은 건드리지 않아 손으로 고친 값이 보존된다.
    public static partial class MiniBoss02Builder
    {
        private const string MenuPath = "ProjectEXO/Enemy/미니보스 2 데이터·프리팹 만들기";
        private const string RefillRopeMenuPath = "ProjectEXO/Enemy/미니보스 2 상모 움직임·띠 다시 넣기";

        public const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string MiniBoss01DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        public const string WalkMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_Walk.asset";
        public const string SideMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_P01.asset";
        public const string LowMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_P02.asset";
        public const string SpinMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_P03.asset";
        public const string JumpMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_P04.asset";
        public const string ControllerPath = "Assets/Art/Animation/MiniBoss_02/Controllers/AC_Enemy_MiniBoss02.controller";
        private const string BaseControllerPath = "Assets/Animation/Enemy/AC_Enemy.controller";
        public const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string MiniBoss01FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        public const string HealthBarPath = "Assets/Data/UI/DA_BossHealthBar_MiniBoss02.asset";
        private const string FinalBossHealthBarPath = "Assets/Data/UI/DA_BossHealthBar_FinalBoss.asset";
        public const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string BasePrefabPath = "Assets/Prefabs/PF_Enemy.prefab";
        private const string MaterialFolder = "Assets/Art/Characters/MiniBoss_02/Materials";

        public const string FootChainLeftName = "MB2_FootChain_L";
        public const string FootChainRightName = "MB2_FootChain_R";
        private const float FootChainRadius = 0.15f;
        private const float ChaeLength = 0.6f;
        private const float SogoDiameter = 0.4f;

        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            BoneChainMotionData Idle = SangmoRopeBuilder.EnsureIdleMotion();
            EnsureMotions(out BoneChainMotionData Walk, out BoneChainMotionData Side, out BoneChainMotionData Low, out BoneChainMotionData Spin, out BoneChainMotionData Jump);
            EnemyCombatData Data = EnsureCombatData(Idle, Walk, new[] { Side, Low, Spin, Jump });
            AnimatorController Controller = EnsureController(Data.Config.Attacks);
            EnemyFeedbackData Feedback = EnsureFeedback(Data.Config.Attacks.Length);
            BossHealthBarData HealthBar = EnsureHealthBar();
            Material White = EnsureMaterial("M_MB2_White", new Color32(0xD9, 0xD2, 0xC3, 0xFF));
            Material Yellow = EnsureMaterial("M_MB2_Yellow", new Color32(0x9C, 0x82, 0x40, 0xFF));
            Material Ink = EnsureMaterial("M_MB2_Ink", new Color32(0x2B, 0x26, 0x26, 0xFF));
            Material Brass = EnsureMaterial("M_MB2_Brass", new Color32(0x8A, 0x6A, 0x35, 0xFF));
            AssetDatabase.SaveAssets();

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                BuildPrefab(Data, Controller, Feedback, HealthBar, White, Yellow, Ink, Brass);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(MiniBoss02Builder)}] 완료: {PrefabPath}");
        }

        // 이미 있는 상모 에셋에 도구의 현재 값을 덮어쓴다 — 손으로 고친 곡선은 사라지므로 메뉴로만 실행한다.
        [MenuItem(RefillRopeMenuPath)]
        public static void RefillRope()
        {
            Refill(SangmoRopeBuilder.IdleMotionPath, SangmoRopeBuilder.FillIdle);
            Refill(WalkMotionPath, FillWalk);
            Refill(SideMotionPath, FillSide);
            Refill(LowMotionPath, FillLow);
            Refill(SpinMotionPath, FillSpin);
            Refill(JumpMotionPath, FillJump);

            // 뼈·정점 구성은 그대로라 정점 위치만 바꾼다 (바인드 포즈·스킨 가중치 유지). CopySerialized는 기존 메시 에셋에 반영되지 않았다
            Mesh Ribbon = AssetDatabase.LoadAssetAtPath<Mesh>(SangmoRopeBuilder.RibbonMeshPath);
            SangmoRopeBuilder.FSpec Spec = new SangmoRopeBuilder.FSpec();
            Mesh Fresh = SangmoRopeBuilder.BuildRibbonMesh(Spec, Spec.Segments + 1);
            if (Fresh.vertexCount == Ribbon.vertexCount)
            {
                Ribbon.vertices = Fresh.vertices;
                Ribbon.RecalculateNormals();
                Ribbon.RecalculateBounds();
                EditorUtility.SetDirty(Ribbon);
            }
            else
            {
                Debug.LogError($"[{nameof(MiniBoss02Builder)}] 띠 정점 수가 달라 메시를 바꾸지 않았습니다. 프리팹에서 상모 끈을 다시 만드세요 ({Fresh.vertexCount} ≠ {Ribbon.vertexCount})");
            }

            Object.DestroyImmediate(Fresh);

            foreach (string Path in new[] { PrefabPath, SangmoRopeBuilder.TestPrefabPath })
            {
                GameObject Root = PrefabUtility.LoadPrefabContents(Path);
                try
                {
                    foreach (MagicaCloth2.MagicaCloth Cloth in Root.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
                    {
                        Cloth.SerializeData.gravity = SangmoRopeBuilder.TailClothGravity;
                    }

                    PrefabUtility.SaveAsPrefabAsset(Root, Path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(Root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(MiniBoss02Builder)}] 상모 움직임·띠 다시 넣기 완료");
        }

        private static void Refill(string Path, System.Action<BoneChainMotionData> Fill)
        {
            BoneChainMotionData Data = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(Path);
            if (Data == null)
            {
                Debug.LogError($"[{nameof(MiniBoss02Builder)}] 움직임 에셋이 없습니다: {Path}");
                return;
            }

            Fill(Data);
            EditorUtility.SetDirty(Data);
        }

        private static AnimatorController EnsureController(FEnemyAttackDefinition[] Attacks)
        {
            AnimatorController Existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (Existing != null)
            {
                return Existing;
            }

            AssetDatabase.CopyAsset(BaseControllerPath, ControllerPath);
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            AnimatorState Locomotion = Machine.defaultState;

            foreach (FEnemyAttackDefinition Attack in Attacks)
            {
                if (Attack == null || string.IsNullOrEmpty(Attack.AnimatorTrigger))
                {
                    continue;
                }

                Controller.AddParameter(Attack.AnimatorTrigger, AnimatorControllerParameterType.Trigger);
                AnimatorState State = Machine.AddState(Attack.AnimatorTrigger);
                State.motion = Attack.Clip;
                State.speedParameterActive = true;
                State.speedParameter = "ActionSpeed";

                AnimatorStateTransition Exit = State.AddTransition(Locomotion);
                Exit.hasExitTime = true;
                Exit.exitTime = 0.95f;
                Exit.duration = 0.1f;

                AnimatorStateTransition Enter = Machine.AddAnyStateTransition(State);
                Enter.AddCondition(AnimatorConditionMode.If, 0f, Attack.AnimatorTrigger);
                Enter.duration = 0.05f;
                Enter.hasExitTime = false;
                Enter.canTransitionToSelf = false;
            }

            EditorUtility.SetDirty(Controller);
            return Controller;
        }

        private static EnemyFeedbackData EnsureFeedback(int AttackCount)
        {
            EnemyFeedbackData Existing = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            if (Existing != null)
            {
                return Existing;
            }

            // 미니보스 1 연출에서 보스 공통(페이즈 전환·광폭)만 남긴다 — 가면·몹 소환 같은 미니보스 1 고유 연출은 뺀다
            AssetDatabase.CopyAsset(MiniBoss01FeedbackPath, FeedbackPath);
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            List<FEnemyOneShotCue> OneShots = new List<FEnemyOneShotCue>();
            foreach (FEnemyOneShotCue Cue in Data.OneShots)
            {
                if (Cue != null && (Cue.Cue == EEnemyCue.PhaseChangeStart || Cue.Cue == EEnemyCue.PhaseChangeEnd))
                {
                    OneShots.Add(Cue);
                }
            }

            List<FEnemySustainCue> Sustains = new List<FEnemySustainCue>();
            foreach (FEnemySustainCue Cue in Data.Sustains)
            {
                if (Cue != null && (Cue.Sustain == EEnemySustain.PhaseChange || Cue.Sustain == EEnemySustain.Enraged))
                {
                    Sustains.Add(Cue);
                }
            }

            Data.OneShots = OneShots.ToArray();
            Data.Sustains = Sustains.ToArray();
            Data.AttackCues = new FEnemyAttackCueSet[AttackCount];
            for (int I = 0; I < AttackCount; I++)
            {
                Data.AttackCues[I] = new FEnemyAttackCueSet();
            }

            EditorUtility.SetDirty(Data);
            return Data;
        }

        private static BossHealthBarData EnsureHealthBar()
        {
            BossHealthBarData Existing = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(HealthBarPath);
            if (Existing != null)
            {
                return Existing;
            }

            AssetDatabase.CopyAsset(FinalBossHealthBarPath, HealthBarPath);
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(HealthBarPath);
            Data.DisplayName = "상모 화랭이";
            Data.Subtitle = "";
            EditorUtility.SetDirty(Data);
            return Data;
        }

        private static Material EnsureMaterial(string Name, Color BaseColor)
        {
            string Path = $"{MaterialFolder}/{Name}.mat";
            Material Existing = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (Existing != null)
            {
                return Existing;
            }

            Material Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Mat.SetColor("_BaseColor", BaseColor);
            Mat.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(Mat, Path);
            return Mat;
        }

        private static void BuildPrefab(EnemyCombatData Data, AnimatorController Controller, EnemyFeedbackData Feedback, BossHealthBarData HealthBar, Material White, Material Yellow, Material Ink, Material Brass)
        {
            GameObject BasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(BasePrefab);
            try
            {
                Instance.name = "PF_Enemy_MiniBoss02";
                Instance.GetComponentInChildren<Animator>().runtimeAnimatorController = Controller;
                SetField(Instance.GetComponent<EnemyBrain>(), "Data", Data);

                SkinnedMeshRenderer Body = Instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Material[] Mats = Body.sharedMaterials;
                Mats[0] = White;
                if (Mats.Length > 1)
                {
                    Mats[1] = Ink;
                }

                Body.sharedMaterials = Mats;

                EnemyFeedbackPlayer FeedbackPlayer = Instance.AddComponent<EnemyFeedbackPlayer>();
                SetField(FeedbackPlayer, "Data", Feedback);
                SetField(FeedbackPlayer, "Playback", Instance.GetComponent<EnemyAttackPlayback>());
                SetField(FeedbackPlayer, "Brain", Instance.GetComponent<EnemyBrain>());
                SetField(FeedbackPlayer, "AnimatorDriver", Instance.GetComponent<EnemyAnimatorDriver>());

                BossHealthBarSource HealthSource = Instance.AddComponent<BossHealthBarSource>();
                SetField(HealthSource, "Data", HealthBar);
                SetField(HealthSource, "Enemy", Instance.GetComponent<ProjectEXO.Networking.NetworkEnemy>());

                PrefabUtility.SaveAsPrefabAsset(Instance, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }

            EnemyBodyScaleTool.Apply(PrefabPath);

            GameObject Root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Animator Model = Root.GetComponentInChildren<Animator>();
                AddProps(Root, Model, White, Yellow, Ink, Brass);
                SangmoRopeBuilder.Build(Root, new SangmoRopeBuilder.FSpec(), null);
                SangmoRopeBuilder.AddPointChain(Root, HumanBodyBones.LeftFoot, FootChainLeftName, FootChainRadius);
                SangmoRopeBuilder.AddPointChain(Root, HumanBodyBones.RightFoot, FootChainRightName, FootChainRadius);
                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        // 임시 소품: 전립·채·소고. 충돌체를 두지 않는다 — 판정은 WeaponTrace·상모 체인이 맡는다.
        private static void AddProps(GameObject Root, Animator Model, Material White, Material Yellow, Material Ink, Material Brass)
        {
            Transform Head = Model.GetBoneTransform(HumanBodyBones.Head);
            Transform HandR = Model.GetBoneTransform(HumanBodyBones.RightHand);
            Transform ArmR = Model.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform HandL = Model.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform ArmL = Model.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            float BodyScale = Model.transform.lossyScale.y;

            Transform Hat = new GameObject("MB2_Jeonrip").transform;
            Hat.SetParent(Head, false);
            Hat.position = Head.position + Vector3.up * 0.2f * BodyScale;
            Hat.rotation = Quaternion.identity;
            AddPrimitive(Hat, "Brim", PrimitiveType.Cylinder, Hat.position, Quaternion.identity, new Vector3(0.5f, 0.015f, 0.5f) * BodyScale, Ink, true);
            AddPrimitive(Hat, "Crown", PrimitiveType.Cylinder, Hat.position + Vector3.up * 0.06f * BodyScale, Quaternion.identity, new Vector3(0.2f, 0.06f, 0.2f) * BodyScale, Ink, true);

            Vector3 ChaeDir = (HandR.position - ArmR.position).normalized;
            Transform ChaeBase = new GameObject("Chae_Base").transform;
            ChaeBase.SetParent(HandR, false);
            ChaeBase.position = HandR.position;
            Transform ChaeTip = new GameObject("Chae_Tip").transform;
            ChaeTip.SetParent(HandR, false);
            ChaeTip.position = HandR.position + ChaeDir * ChaeLength * BodyScale;
            AddPrimitive(HandR, "MB2_Chae", PrimitiveType.Cylinder, (ChaeBase.position + ChaeTip.position) * 0.5f, Quaternion.FromToRotation(Vector3.up, ChaeDir), new Vector3(0.03f, ChaeLength * 0.5f, 0.03f) * BodyScale, Yellow, true);

            Vector3 SogoNormal = (HandL.position - ArmL.position).normalized;
            Vector3 SogoAcross = Vector3.Cross(SogoNormal, Vector3.up).normalized;
            if (SogoAcross.sqrMagnitude < 0.01f)
            {
                SogoAcross = Vector3.right;
            }

            float SogoRadius = SogoDiameter * 0.5f * BodyScale;
            Vector3 SogoCenter = HandL.position + SogoNormal * SogoRadius;
            AddPrimitive(HandL, "MB2_Sogo", PrimitiveType.Cylinder, SogoCenter, Quaternion.FromToRotation(Vector3.up, Vector3.Cross(SogoAcross, SogoNormal)), new Vector3(SogoDiameter, 0.04f, SogoDiameter) * BodyScale, Brass, true);
            Transform SogoA = new GameObject("Sogo_EdgeA").transform;
            SogoA.SetParent(HandL, false);
            SogoA.position = SogoCenter + SogoAcross * SogoRadius;
            Transform SogoB = new GameObject("Sogo_EdgeB").transform;
            SogoB.SetParent(HandL, false);
            SogoB.position = SogoCenter - SogoAcross * SogoRadius;

            WeaponTrace Trace = Root.GetComponentInChildren<WeaponTrace>();
            SetField(Trace, "BladeBase", ChaeBase);
            SetField(Trace, "BladeTip", ChaeTip);
            SetField(Trace, "OffHandBladeBase", SogoA);
            SetField(Trace, "OffHandBladeTip", SogoB);
            SetField(Trace, "BladeDirectionReference", ArmR);
            SerializedObject TraceSo = new SerializedObject(Trace);
            TraceSo.FindProperty("BladeLength").floatValue = ChaeLength;
            TraceSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddPrimitive(Transform Parent, string Name, PrimitiveType Type, Vector3 Position, Quaternion Rotation, Vector3 WorldScale, Material Mat, bool bWorldPosition = false)
        {
            GameObject Go = GameObject.CreatePrimitive(Type);
            Go.name = Name;
            Object.DestroyImmediate(Go.GetComponent<Collider>());
            Go.transform.SetParent(Parent, false);
            if (bWorldPosition)
            {
                Go.transform.SetPositionAndRotation(Position, Rotation);
            }
            else
            {
                Go.transform.localPosition = Position;
                Go.transform.rotation = Parent.rotation * Rotation;
            }

            Vector3 ParentScale = Parent.lossyScale;
            Go.transform.localScale = new Vector3(WorldScale.x / ParentScale.x, WorldScale.y / ParentScale.y, WorldScale.z / ParentScale.z);
            Go.GetComponent<MeshRenderer>().sharedMaterial = Mat;
        }

        private static void SetField(Object Target, string Field, Object Value)
        {
            SerializedObject So = new SerializedObject(Target);
            SerializedProperty Prop = So.FindProperty(Field);
            if (Prop == null)
            {
                Debug.LogError($"[{nameof(MiniBoss02Builder)}] {Target.GetType().Name}.{Field} 필드를 찾지 못했습니다");
                return;
            }

            Prop.objectReferenceValue = Value;
            So.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
