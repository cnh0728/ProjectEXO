using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02BoundsTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string IntroStatePrefix = "MB2_Intro";
        private const int SamplesPerState = 40;
        private const float ToleranceMeters = 0.05f;

        private static bool IsBodyMesh(SkinnedMeshRenderer Mesh)
        {
            // 경계 상자가 애니메이션으로 움직이지 않는 뼈에 묶인 메시만 — 상모 끈은 머리 뼈를 따라간다
            return Mesh.rootBone != null && Mesh.rootBone.name == "Root";
        }

        [Test]
        public void CombatStates_KeepEveryBodyMeshInsideItsBounds()
        {
            GameObject Instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            Instance.hideFlags = HideFlags.HideAndDontSave;
            Mesh Baked = new Mesh();
            try
            {
                Animator Body = Instance.GetComponentsInChildren<Animator>(false).First(A => A.isHuman);
                Body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Body.Rebind();
                SkinnedMeshRenderer[] Meshes = Instance.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(IsBodyMesh).ToArray();
                Assert.IsNotEmpty(Meshes);
                AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(Body.runtimeAnimatorController));
                List<Vector3> Vertices = new List<Vector3>();

                foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
                {
                    string State = Child.state.name;
                    if (State.StartsWith(IntroStatePrefix)) continue; // 컷씬 클립은 몸을 멀리 옮겨 BossIntroBoundsKeeper가 맡는다

                    for (int K = 0; K <= SamplesPerState; K++)
                    {
                        Body.Play(State, 0, Mathf.Min(0.999f, (float)K / SamplesPerState));
                        Body.Update(0f);
                        foreach (SkinnedMeshRenderer Target in Meshes)
                        {
                            Target.BakeMesh(Baked, true);
                            Baked.GetVertices(Vertices);
                            Matrix4x4 ToRoot = Target.rootBone.worldToLocalMatrix * Target.transform.localToWorldMatrix;
                            Bounds Local = Target.localBounds;
                            float Scale = Target.rootBone.lossyScale.x;
                            float Worst = 0f;
                            for (int V = 0; V < Vertices.Count; V += 2)
                            {
                                Worst = Mathf.Max(Worst, Mathf.Sqrt(Local.SqrDistance(ToRoot.MultiplyPoint3x4(Vertices[V]))) * Scale);
                            }

                            Assert.LessOrEqual(Worst, ToleranceMeters, $"{State} {K}/{SamplesPerState}: {Target.name}가 경계 상자 밖으로 {Worst:F2}m 나간다 — 화면 가장자리에서 이 메시만 사라진다");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(Instance);
                Object.DestroyImmediate(Baked);
            }
        }

        [Test]
        public void IntroBoundsKeeper_HoldsEveryBodyMesh()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BossIntroBoundsKeeper Keeper = Prefab.GetComponent<BossIntroBoundsKeeper>();
            Assert.IsNotNull(Keeper, "컷씬 클립은 몸을 루트에서 6m 넘게 옮긴다 — 경계를 맞춰 줄 컴포넌트가 없으면 옷만 사라진다");
            SkinnedMeshRenderer[] Held = Enumerable.Range(0, Keeper.MeshCount).Select(Keeper.GetMesh).ToArray();
            foreach (SkinnedMeshRenderer Mesh in Prefab.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(IsBodyMesh))
            {
                CollectionAssert.Contains(Held, Mesh, Mesh.name);
                Assert.IsFalse(Mesh.updateWhenOffscreen, Mesh.name + ": 평소에는 꺼 둔다 (컷씬 동안만 켠다)");
            }
        }
    }
}
