using System.Collections.Generic;
using MagicaCloth2;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 미니보스 2 상모 끈 리그: 판정 체인(코드가 돌림) + 띠 메시(체인에 스킨) + 끝 더미(MagicaCloth2, 보이는 용도).
    // 판정과 보이는 끈을 나눈 이유: 물리 끈은 피어마다 위치가 달라 판정을 붙일 수 없다 (기획 6-8, DEC-120).
    public static class SangmoRopeBuilder
    {
        private const string BuildMenu = "ProjectEXO/Enemy/상모 끈 만들기";
        private const string TestPrefabMenu = "ProjectEXO/Enemy/미니보스 2 상모 시험 프리팹 만들기";

        public const float TailClothGravity = 1f;
        public const string RootName = "Sangmo_Root";
        public const string RibbonName = "Sangmo_Ribbon";
        public const string ClothName = "Sangmo_TailCloth";

        private const string ArtFolder = "Assets/Art/Characters/MiniBoss_02";
        public const string RibbonMeshPath = ArtFolder + "/Models/SM_MB2_SangmoRibbon.asset";
        public const string RibbonMaterialPath = ArtFolder + "/Materials/M_MB2_SangmoRibbon.mat";
        public const string IdleMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_Idle.asset";
        public const string SpinMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_TestSpin.asset";
        public const string TestPrefabPath = "Assets/Prefabs/PF_MiniBoss02_RopeTest.prefab";
        private const string MannequinPath = "Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx";

        // 임시값 표: Design/Gameplay/MiniBoss02/02_Stage2_RopeRig.md
        public sealed class FSpec
        {
            public float Length = 3f;
            // 길이가 다른 끈끼리 띠 메시를 나눠 쓰면 다시 만들 때 서로의 정점을 덮어쓴다
            public string MeshPath = RibbonMeshPath;
            public float SweepStep = 0f;
            public int SweepFromSegment = 0;
            public int Segments = 8;
            public float RootRadius = 0.05f;
            public float TipRadius = 0.15f;
            // 보이는 띠 폭(반)은 판정 반지름과 따로 둔다 — 얇게 보여도 판정 난이도는 승인값 그대로
            public float RibbonRootHalfWidth = 0.025f;
            public float RibbonTipHalfWidth = 0.06f;
            public int TailSegments = 3;
            public float RootHeightAboveHead = 0.3f;
            public float BodyHeight = 2.4f;
            public float RowSpacing = 0.125f;
            public Color RibbonColor = new Color32(0xD9, 0xD2, 0xC3, 0xFF);
        }

        [MenuItem(BuildMenu)]
        private static void BuildOnSelection()
        {
            foreach (GameObject Selected in Selection.gameObjects)
            {
                string Path = AssetDatabase.GetAssetPath(Selected);
                if (string.IsNullOrEmpty(Path) || !Path.EndsWith(".prefab"))
                {
                    Debug.LogError($"[{nameof(SangmoRopeBuilder)}] 프로젝트 창에서 휴머노이드 적 프리팹을 골라 주세요: {Selected.name}", Selected);
                    continue;
                }

                GameObject Root = PrefabUtility.LoadPrefabContents(Path);
                try
                {
                    Build(Root, new FSpec(), null);
                    PrefabUtility.SaveAsPrefabAsset(Root, Path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(Root);
                }
            }
        }

        [MenuItem(TestPrefabMenu)]
        public static void CreateTestPrefab()
        {
            FSpec Spec = new FSpec();
            BoneChainMotionData Idle = EnsureIdleMotion();
            EnsureSpinMotion();

            GameObject Root = new GameObject("PF_MiniBoss02_RopeTest");
            try
            {
                GameObject ModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinPath);
                GameObject Model = (GameObject)PrefabUtility.InstantiatePrefab(ModelAsset, Root.transform);
                Model.name = "Model";
                float Height = MeasureHeight(Model);
                if (Height > 0.01f)
                {
                    Model.transform.localScale = Vector3.one * (Spec.BodyHeight / Height);
                }

                Build(Root, Spec, Idle);
                PrefabUtility.SaveAsPrefabAsset(Root, TestPrefabPath);
                Debug.Log($"[{nameof(SangmoRopeBuilder)}] {TestPrefabPath} 생성 (마네킹 키 {Spec.BodyHeight}m, 끈 {Spec.Length}m)");
            }
            finally
            {
                Object.DestroyImmediate(Root);
            }
        }

        public static BoneChainBodyFollow AddBodyFollow(GameObject Host, Animator Body)
        {
            BoneChainBodyFollow Follow = Host.GetComponent<BoneChainBodyFollow>();
            if (Follow == null) Follow = Host.AddComponent<BoneChainBodyFollow>();
            SerializedObject So = new SerializedObject(Follow);
            SetObjects(So.FindProperty("SpineBones"), HumanBones(Body, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest));
            SetObjects(So.FindProperty("HeadBones"), HumanBones(Body, HumanBodyBones.Neck, HumanBodyBones.Head));
            So.ApplyModifiedPropertiesWithoutUndo();
            return Follow;
        }

        private static Transform[] HumanBones(Animator Body, params HumanBodyBones[] Ids)
        {
            System.Collections.Generic.List<Transform> Found = new System.Collections.Generic.List<Transform>();
            foreach (HumanBodyBones Id in Ids)
            {
                Transform Bone = Body.GetBoneTransform(Id);
                if (Bone != null) Found.Add(Bone);
            }

            return Found.ToArray();
        }

        public static Transform Build(GameObject Root, FSpec Spec, BoneChainMotionData StandaloneMotion)
        {
            Animator Body = Root.GetComponentInChildren<Animator>();
            Transform Head = Body != null && Body.isHuman ? Body.GetBoneTransform(HumanBodyBones.Head) : null;
            if (Head == null)
            {
                Debug.LogError($"[{nameof(SangmoRopeBuilder)}] {Root.name}: 휴머노이드 Animator의 머리 본이 없습니다.", Root);
                return null;
            }

            Transform Old = FindDeep(Root.transform, RootName);
            if (Old != null) Object.DestroyImmediate(Old.gameObject);
            Transform OldCloth = Root.transform.Find(ClothName);
            if (OldCloth != null) Object.DestroyImmediate(OldCloth.gameObject);

            Transform Anchor = new GameObject(RootName).transform;
            Anchor.SetParent(Head, false);
            // 모델을 키 배율로 키워도 끈 길이·판정 굵기가 미터 그대로이게, 앵커에서 배율을 되돌린다
            Vector3 HeadScale = Head.lossyScale;
            Anchor.localScale = new Vector3(1f / HeadScale.x, 1f / HeadScale.y, 1f / HeadScale.z);
            Anchor.position = Head.position + Root.transform.up * Spec.RootHeightAboveHead;
            Anchor.rotation = Quaternion.LookRotation(-Root.transform.forward, Root.transform.up);

            float SegmentLength = Spec.Length / Spec.Segments;
            Transform[] Chain = new Transform[Spec.Segments + 1];
            Transform Parent = Anchor;
            for (int I = 0; I <= Spec.Segments; I++)
            {
                Chain[I] = new GameObject($"Sangmo_{I:00}").transform;
                Chain[I].SetParent(Parent, false);
                Chain[I].localPosition = I == 0 ? Vector3.zero : new Vector3(0f, 0f, SegmentLength);
                Parent = Chain[I];
            }

            Transform[] Tail = new Transform[Spec.TailSegments + 1];
            float TailStep = SegmentLength / Spec.TailSegments;
            Parent = Chain[Spec.Segments - 1];
            for (int I = 0; I <= Spec.TailSegments; I++)
            {
                Tail[I] = new GameObject($"Sangmo_Tail_{I:00}").transform;
                Tail[I].SetParent(Parent, false);
                Tail[I].localPosition = I == 0 ? Vector3.zero : new Vector3(0f, 0f, TailStep);
                Parent = Tail[I];
            }

            EnemyStrikeChain Strike = Anchor.gameObject.AddComponent<EnemyStrikeChain>();
            SerializedObject StrikeSo = new SerializedObject(Strike);
            SetObjects(StrikeSo.FindProperty("Bones"), Chain);
            StrikeSo.FindProperty("RootRadius").floatValue = Spec.RootRadius;
            StrikeSo.FindProperty("TipRadius").floatValue = Spec.TipRadius;
            StrikeSo.FindProperty("MaxSweepStep").floatValue = Spec.SweepStep;
            StrikeSo.FindProperty("SweepFromSegment").intValue = Spec.SweepFromSegment;
            StrikeSo.ApplyModifiedPropertiesWithoutUndo();

            BoneChainMotion Motion = Anchor.gameObject.AddComponent<BoneChainMotion>();
            SerializedObject MotionSo = new SerializedObject(Motion);
            SetObjects(MotionSo.FindProperty("Bones"), Chain);
            MotionSo.FindProperty("Reference").objectReferenceValue = Root.transform;
            MotionSo.FindProperty("Playback").objectReferenceValue = Root.GetComponent<EnemyAttackPlayback>();
            MotionSo.FindProperty("Brain").objectReferenceValue = Root.GetComponent<EnemyBrain>();
            MotionSo.FindProperty("AnimatorDriver").objectReferenceValue = Root.GetComponent<EnemyAnimatorDriver>();
            MotionSo.FindProperty("StandaloneMotion").objectReferenceValue = StandaloneMotion;
            MotionSo.FindProperty("BodyFollow").objectReferenceValue = AddBodyFollow(Anchor.gameObject, Body);
            MotionSo.ApplyModifiedPropertiesWithoutUndo();

            BuildRibbon(Anchor, Chain, Tail, Spec);
            BuildTailCloth(Root.transform, Tail[0]);
            RegisterStrikeChain(Root, Strike);
            AssignChainTrail(Root, Tail[Tail.Length - 1], Anchor.Find(RibbonName));
            return Anchor;
        }

        private static void AssignChainTrail(GameObject Root, Transform TipBone, Transform RibbonObject)
        {
            EnemyChainTrail Trail = Root.GetComponent<EnemyChainTrail>();
            if (Trail == null)
            {
                return;
            }

            SerializedObject TrailSo = new SerializedObject(Trail);
            TrailSo.FindProperty("Tip").objectReferenceValue = TipBone;
            TrailSo.FindProperty("Ribbon").objectReferenceValue = RibbonObject != null ? RibbonObject.GetComponent<SkinnedMeshRenderer>() : null;
            TrailSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRibbon(Transform Anchor, Transform[] Chain, Transform[] Tail, FSpec Spec)
        {
            GameObject Go = new GameObject(RibbonName);
            Go.transform.SetParent(Anchor, false);
            SkinnedMeshRenderer Renderer = Go.AddComponent<SkinnedMeshRenderer>();

            List<Transform> Bones = new List<Transform>(Chain);
            Bones.AddRange(Tail);
            int TailOffset = Chain.Length;

            Mesh RibbonMesh = BuildRibbonMesh(Spec, TailOffset);
            Matrix4x4[] BindPoses = new Matrix4x4[Bones.Count];
            for (int I = 0; I < Bones.Count; I++)
            {
                BindPoses[I] = Bones[I].worldToLocalMatrix * Go.transform.localToWorldMatrix;
            }

            RibbonMesh.bindposes = BindPoses;
            RibbonMesh = SaveAsset(RibbonMesh, Spec.MeshPath);

            Renderer.sharedMesh = RibbonMesh;
            Renderer.bones = Bones.ToArray();
            Renderer.rootBone = Chain[0];
            Renderer.sharedMaterial = EnsureRibbonMaterial(Spec.RibbonColor);
            Renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * (Spec.Length * 2f + 0.5f));
            Renderer.updateWhenOffscreen = false;
        }

        // 앵커 로컬 공간(끈이 +Z로 뻗음)에서 만든다 — 몸 높이와 무관해 다른 프리팹에도 같은 메시를 쓴다.
        public static Mesh BuildRibbonMesh(FSpec Spec, int TailBoneOffset)
        {
            float SegmentLength = Spec.Length / Spec.Segments;
            float TailStart = SegmentLength * (Spec.Segments - 1);
            float TailStep = SegmentLength / Spec.TailSegments;
            int Rows = Mathf.RoundToInt(Spec.Length / Spec.RowSpacing) + 1;

            Vector3[] Vertices = new Vector3[Rows * 2];
            Vector3[] Normals = new Vector3[Rows * 2];
            Vector2[] Uvs = new Vector2[Rows * 2];
            BoneWeight[] Weights = new BoneWeight[Rows * 2];
            int[] Triangles = new int[(Rows - 1) * 6];

            for (int R = 0; R < Rows; R++)
            {
                float Z = Mathf.Min(R * Spec.RowSpacing, Spec.Length);
                float Half = Mathf.Lerp(Spec.RibbonRootHalfWidth, Spec.RibbonTipHalfWidth, Z / Spec.Length);
                BoneWeight Weight;
                if (Z < TailStart - 1e-4f)
                {
                    float F = Z / SegmentLength;
                    int Seg = Mathf.Min(Mathf.FloorToInt(F), Spec.Segments - 2);
                    float T = F - Seg;
                    Weight = new BoneWeight { boneIndex0 = Seg, weight0 = 1f - T, boneIndex1 = Seg + 1, weight1 = T };
                }
                else
                {
                    float F = (Z - TailStart) / TailStep;
                    int Seg = Mathf.Min(Mathf.FloorToInt(F), Spec.TailSegments - 1);
                    float T = F - Seg;
                    Weight = new BoneWeight { boneIndex0 = TailBoneOffset + Seg, weight0 = 1f - T, boneIndex1 = TailBoneOffset + Seg + 1, weight1 = T };
                }

                for (int Side = 0; Side < 2; Side++)
                {
                    int V = R * 2 + Side;
                    Vertices[V] = new Vector3(Side == 0 ? -Half : Half, 0f, Z);
                    Normals[V] = Vector3.up;
                    Uvs[V] = new Vector2(Side, Z / Spec.Length);
                    Weights[V] = Weight;
                }

                if (R < Rows - 1)
                {
                    int Tri = R * 6;
                    int A = R * 2;
                    Triangles[Tri] = A;
                    Triangles[Tri + 1] = A + 2;
                    Triangles[Tri + 2] = A + 1;
                    Triangles[Tri + 3] = A + 1;
                    Triangles[Tri + 4] = A + 2;
                    Triangles[Tri + 5] = A + 3;
                }
            }

            Mesh Result = new Mesh { name = "SM_MB2_SangmoRibbon" };
            Result.vertices = Vertices;
            Result.normals = Normals;
            Result.uv = Uvs;
            Result.boneWeights = Weights;
            Result.triangles = Triangles;
            Result.RecalculateBounds();
            return Result;
        }

        private static void BuildTailCloth(Transform Root, Transform TailRoot)
        {
            GameObject Go = new GameObject(ClothName);
            Go.transform.SetParent(Root, false);
            MagicaCloth Cloth = Go.AddComponent<MagicaCloth>();
            ClothSerializeData Data = Cloth.SerializeData;
            Data.clothType = ClothProcess.ClothType.BoneCloth;
            Data.rootBones.Clear();
            Data.rootBones.Add(TailRoot);
            // 임시 흔들림 값 (MagicaCloth2 예제 BoneCloth 값, 중력만 가볍게). 정식 끈에서 Play로 다시 맞춘다
            Data.gravity = TailClothGravity;
            Data.damping.SetValue(0.05f);
            Data.colliderCollisionConstraint.mode = ColliderCollisionConstraint.Mode.None;
            EditorUtility.SetDirty(Cloth);
        }

        // 발 같은 한 점 판정: 본 하나짜리 체인 = 구. 체인 판정 부위 번호는 StrikeChains에 등록되는 순서다.
        public static EnemyStrikeChain AddPointChain(GameObject Root, HumanBodyBones BoneId, string Name, float Radius, float SweepStep = 0f)
        {
            Animator Body = Root.GetComponentInChildren<Animator>();
            Transform Bone = Body != null && Body.isHuman ? Body.GetBoneTransform(BoneId) : null;
            if (Bone == null)
            {
                Debug.LogError($"[{nameof(SangmoRopeBuilder)}] {Root.name}: 휴머노이드 본 {BoneId}이 없습니다.", Root);
                return null;
            }

            Transform Old = FindDeep(Root.transform, Name);
            if (Old != null) Object.DestroyImmediate(Old.gameObject);

            Transform Point = new GameObject(Name).transform;
            Point.SetParent(Bone, false);
            EnemyStrikeChain Strike = Point.gameObject.AddComponent<EnemyStrikeChain>();
            SerializedObject So = new SerializedObject(Strike);
            SetObjects(So.FindProperty("Bones"), new[] { Point });
            So.FindProperty("RootRadius").floatValue = Radius;
            So.FindProperty("TipRadius").floatValue = Radius;
            So.FindProperty("MaxSweepStep").floatValue = SweepStep;
            So.ApplyModifiedPropertiesWithoutUndo();
            RegisterStrikeChain(Root, Strike);
            return Strike;
        }

        private static void RegisterStrikeChain(GameObject Root, EnemyStrikeChain Strike)
        {
            EnemyAttackPlayback Playback = Root.GetComponent<EnemyAttackPlayback>();
            if (Playback == null)
            {
                return;
            }

            SerializedObject So = new SerializedObject(Playback);
            SerializedProperty Chains = So.FindProperty("StrikeChains");
            for (int I = 0; I < Chains.arraySize; I++)
            {
                if (Chains.GetArrayElementAtIndex(I).objectReferenceValue == null)
                {
                    Chains.GetArrayElementAtIndex(I).objectReferenceValue = Strike;
                    So.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }

            Chains.arraySize++;
            Chains.GetArrayElementAtIndex(Chains.arraySize - 1).objectReferenceValue = Strike;
            So.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material EnsureRibbonMaterial(Color BaseColor)
        {
            Material Existing = AssetDatabase.LoadAssetAtPath<Material>(RibbonMaterialPath);
            if (Existing != null)
            {
                return Existing;
            }

            Material Created = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_MB2_SangmoRibbon" };
            Created.SetColor("_BaseColor", BaseColor);
            Created.SetFloat("_Smoothness", 0.1f);
            // 끈이 돌며 뒷면이 보이므로 양면
            Created.SetFloat("_Cull", 0f);
            Created.doubleSidedGI = true;
            AssetDatabase.CreateAsset(Created, RibbonMaterialPath);
            return Created;
        }

        public static BoneChainMotionData EnsureIdleMotion()
        {
            BoneChainMotionData Data = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(IdleMotionPath);
            if (Data != null)
            {
                return Data;
            }

            Data = ScriptableObject.CreateInstance<BoneChainMotionData>();
            FillIdle(Data);
            AssetDatabase.CreateAsset(Data, IdleMotionPath);
            return Data;
        }

        // 전투 전 소고 동작(A_MB2_PreFight, 4박 2.4초)과 길이를 맞춘다. 끈이 머리 위에서 엇갈리고 양옆 아래로 고리를 그리는 누운 8자 —
        // 치는 박(0초 왼쪽, 1.2초 오른쪽)에 치는 쪽 아래를 지난다. 팔에 닿지 않게 몸 뒤쪽으로 기울여 돈다 (AI 제안값)
        public static void FillIdle(BoneChainMotionData Data)
        {
            const float Seconds = 2.4f;
            const int Steps = 24;
            const float CrossUp = 0.45f, LobeSwing = 0.55f, LobeDrop = 1.05f, Back = -0.3f, StartPhase = 60f; // 끝이 뿌리보다 늦게 오는 만큼 앞당긴 값 — 0초에 끈 끝이 왼쪽 아래
            Keyframe[] AngleKeys = new Keyframe[Steps + 1];
            Keyframe[] LiftKeys = new Keyframe[Steps + 1];
            for (int I = 0; I <= Steps; I++)
            {
                float Phase = (StartPhase + 360f * I / Steps) * Mathf.Deg2Rad;
                Vector3 Direction = new Vector3(Mathf.Sin(Phase), CrossUp + LobeSwing * Mathf.Sin(2f * Phase) - LobeDrop * Mathf.Sin(Phase) * Mathf.Sin(Phase), Back).normalized;
                float Angle = Mathf.Atan2(Direction.x, Direction.z) * Mathf.Rad2Deg;
                AngleKeys[I] = new Keyframe(Seconds * I / Steps, Angle < 0f ? Angle + 360f : Angle);
                LiftKeys[I] = new Keyframe(Seconds * I / Steps, Mathf.Asin(Direction.y) * Mathf.Rad2Deg);
            }

            Data.Duration = Seconds;
            Data.bLoop = true;
            Data.BlendSeconds = 0.3f;
            Data.Angle = Smoothed(AngleKeys);
            Data.Lift = Smoothed(LiftKeys);
            Data.Bank = AnimationCurve.Constant(0f, Seconds, 0f);
            Data.AngleLag = AnimationCurve.Constant(0f, Seconds, 0f);
            Data.Droop = AnimationCurve.Constant(0f, Seconds, 1.5f);
            Data.SlackDroop = 8f;
            Data.TautSpeed = 360f;
            Data.TimeLag = AnimationCurve.Constant(0f, Seconds, 0.07f);
            ApplyArcWave(Data, CalmWaveAmplitude, CalmWaveSpeed);
            Data.Follow = new FChainBodyFollowConfig { HeadTilt = 14f, HeadTurn = 10f, HeadLead = 30f, SpineLean = 4f, SpineLead = 20f };
        }

        // 시각용 임시값 (기획에 없음, 2026-12-12 개발자 승인)
        public const float CalmWaveAmplitude = 5f;
        public const float CalmWaveSpeed = 1.2f;
        public const float WaveLengthSegments = 4f;

        // 지연을 앞쪽에서 빨리 쌓아 뿌리~중간이 휘게 한다 — 고르게 쌓으면 회전이 빠를 때 끝이 갈고리로 말린다
        public static void ApplyArcWave(BoneChainMotionData Data, float Amplitude, float Speed)
        {
            Data.LagProfile = new AnimationCurve(new Keyframe(0f, 0f, 0f, 1.7f), new Keyframe(0.6f, 0.86f, 0.9f, 0.9f), new Keyframe(1f, 1f, 0f, 0f));
            Data.WaveAmplitude = Amplitude;
            Data.WaveLength = WaveLengthSegments;
            Data.WaveSpeed = Speed;
            Data.WaveShape = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.55f, 1f), new Keyframe(1f, 0.4f));
        }

        private static AnimationCurve Smoothed(Keyframe[] Keys)
        {
            AnimationCurve Curve = new AnimationCurve(Keys);
            for (int I = 0; I < Keys.Length; I++)
            {
                Curve.SmoothTangents(I, 0f);
            }

            return Curve;
        }

        public static BoneChainMotionData EnsureSpinMotion()
        {
            BoneChainMotionData Data = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(SpinMotionPath);
            if (Data != null)
            {
                return Data;
            }

            Data = ScriptableObject.CreateInstance<BoneChainMotionData>();
            Data.Duration = 1f;
            Data.bLoop = true;
            Data.Angle = AnimationCurve.Linear(0f, 0f, 1f, 360f);
            Data.Bank = AnimationCurve.Constant(0f, 1f, 0f);
            Data.Lift = AnimationCurve.Constant(0f, 1f, 0f);
            Data.AngleLag = AnimationCurve.Constant(0f, 1f, 10f);
            Data.Droop = AnimationCurve.Constant(0f, 1f, 0f);
            AssetDatabase.CreateAsset(Data, SpinMotionPath);
            return Data;
        }

        private static Mesh SaveAsset(Mesh Created, string Path)
        {
            Mesh Existing = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
            if (Existing == null)
            {
                AssetDatabase.CreateAsset(Created, Path);
                return Created;
            }

            EditorUtility.CopySerialized(Created, Existing);
            Object.DestroyImmediate(Created);
            EditorUtility.SetDirty(Existing);
            return Existing;
        }

        private static float MeasureHeight(GameObject Model)
        {
            Renderer[] Renderers = Model.GetComponentsInChildren<Renderer>();
            if (Renderers.Length == 0)
            {
                return 0f;
            }

            Bounds Total = Renderers[0].bounds;
            for (int I = 1; I < Renderers.Length; I++)
            {
                Total.Encapsulate(Renderers[I].bounds);
            }

            return Total.size.y;
        }

        private static void SetObjects(SerializedProperty Array, Transform[] Values)
        {
            Array.arraySize = Values.Length;
            for (int I = 0; I < Values.Length; I++)
            {
                Array.GetArrayElementAtIndex(I).objectReferenceValue = Values[I];
            }
        }

        private static Transform FindDeep(Transform Parent, string Name)
        {
            if (Parent.name == Name)
            {
                return Parent;
            }

            for (int I = 0; I < Parent.childCount; I++)
            {
                Transform Found = FindDeep(Parent.GetChild(I), Name);
                if (Found != null)
                {
                    return Found;
                }
            }

            return null;
        }
    }
}
