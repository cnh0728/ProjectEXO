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
    // 미니보스 2(상모 화랭이) 데이터·컨트롤러·프리팹(정식 모델)을 한 번에 만든다. 이미 있는 에셋은 건드리지 않아 손으로 고친 값이 보존된다.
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
        public const float FootChainRadius = 0.15f;
        public const float FootSweepStep = 0.2f;
        // 기획 3m는 키 2.4m 모델 기준이다. 키 4.5m 모델 앵커(지면 4.15m)에서 3m 끈은 서 있는 플레이어에 닿지 않는다 (DEC-143)
        public const float RopeLength = 4.5f;
        public const float RopeSweepStep = 0.3f;
        public const int RopeSweepFromSegment = 4;
        public const string BossRibbonMeshPath = "Assets/Art/Characters/MiniBoss_02/Models/SM_MB2_SangmoRibbon_Boss.asset";

        public static SangmoRopeBuilder.FSpec RopeSpec()
        {
            return new SangmoRopeBuilder.FSpec
            {
                Length = RopeLength,
                MeshPath = BossRibbonMeshPath,
                SweepStep = RopeSweepStep,
                SweepFromSegment = RopeSweepFromSegment,
            };
        }

        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            BoneChainMotionData Idle = SangmoRopeBuilder.EnsureIdleMotion();
            EnsureMotions(out BoneChainMotionData Walk, out BoneChainMotionData Side, out BoneChainMotionData Low, out BoneChainMotionData Spin, out BoneChainMotionData Jump);
            EnemyCombatData Data = EnsureCombatData(Idle, Walk, new[] { Side, Low, Spin, Jump });
            AnimatorController Controller = EnsureController(Data.Config.Attacks);
            EnemyFeedbackData Feedback = EnsureFeedback(Data.Config.Attacks.Length);
            BossHealthBarData HealthBar = EnsureHealthBar();
            AssetDatabase.SaveAssets();

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                BuildPrefab(Data, Controller, Feedback, HealthBar);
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

            RefillRibbon(new SangmoRopeBuilder.FSpec());
            RefillRibbon(RopeSpec());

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

        // 뼈·정점 구성은 그대로라 정점 위치만 바꾼다 (바인드 포즈·스킨 가중치 유지). CopySerialized는 기존 메시 에셋에 반영되지 않았다
        private static void RefillRibbon(SangmoRopeBuilder.FSpec Spec)
        {
            Mesh Ribbon = AssetDatabase.LoadAssetAtPath<Mesh>(Spec.MeshPath);
            if (Ribbon == null)
            {
                return;
            }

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
                Debug.LogError($"[{nameof(MiniBoss02Builder)}] 띠 정점 수가 달라 {Spec.MeshPath}를 바꾸지 않았습니다. 프리팹에서 상모 끈을 다시 만드세요 ({Fresh.vertexCount} ≠ {Ribbon.vertexCount})");
            }

            Object.DestroyImmediate(Fresh);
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

        private static void BuildPrefab(EnemyCombatData Data, AnimatorController Controller, EnemyFeedbackData Feedback, BossHealthBarData HealthBar)
        {
            GameObject BasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(BasePrefab);
            try
            {
                Instance.name = "PF_Enemy_MiniBoss02";
                Instance.GetComponentInChildren<Animator>().runtimeAnimatorController = Controller;
                SetField(Instance.GetComponent<EnemyBrain>(), "Data", Data);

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

            Debug.Log(MiniBoss02ModelSwap.Apply(PrefabPath));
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
