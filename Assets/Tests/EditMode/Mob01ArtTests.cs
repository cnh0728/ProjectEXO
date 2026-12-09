using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 금군 모델·천 물리: 생성 모델을 다시 내보내거나 프리팹을 스크립트로 고친 뒤 Play에서야 드러나는 누락을 막는다.
    public sealed class Mob01ArtTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_Mob01.prefab";

        private static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        [Test]
        public void Model_HumanoidAnimator_IsDrivenByEnemyComponents()
        {
            Animator Model = Prefab.transform.Find("SK_Mob01").GetComponent<Animator>();
            Assert.IsTrue(Model.avatar != null && Model.avatar.isHuman);
            Assert.IsNotNull(Model.runtimeAnimatorController);
            Assert.AreSame(Model, new SerializedObject(Prefab.GetComponent<EnemyAnimatorDriver>()).FindProperty("TargetAnimator").objectReferenceValue);
            Assert.IsNull(Prefab.transform.Find("SK_Mannequin"));
        }

        [Test]
        public void Cloth_MeshClothAndFeatherSpring_HaveReadableInputsAndInitCache()
        {
            int MeshCloths = 0, Springs = 0;
            foreach (MagicaCloth2.MagicaCloth Cloth in Prefab.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
            {
                MagicaCloth2.ClothSerializeData Data = Cloth.SerializeData;
                // 캐시가 없으면 이 프리팹을 둔 씬이 열릴 때 MC2가 씬에 오버라이드로 써 넣는다 (DEC-115)
                Assert.IsTrue(Cloth.GetSerializeData2().initData.HasData(), Cloth.name + " init cache");
                if (Data.clothType == MagicaCloth2.ClothProcess.ClothType.MeshCloth)
                {
                    MeshCloths++;
                    var Skinned = Data.sourceRenderers[0] as SkinnedMeshRenderer;
                    Assert.IsTrue(Skinned != null && Skinned.sharedMesh.isReadable, Cloth.name + " mesh Read/Write");
                    Texture2D Map = Data.paintMaps[0];
                    Assert.IsTrue(Map != null && Map.isReadable && Map.mipmapCount == 1, Cloth.name + " paint map");
                    Assert.Greater(Data.colliderCollisionConstraint.colliderList.Count, 0, Cloth.name);
                    Assert.IsFalse(Data.colliderCollisionConstraint.colliderList.Contains(null), Cloth.name);
                }
                else
                {
                    Springs++;
                    Assert.AreEqual(MagicaCloth2.ClothProcess.ClothType.BoneSpring, Data.clothType, Cloth.name);
                    Assert.AreEqual(2, Data.rootBones.Count, Cloth.name);
                    foreach (Transform Root in Data.rootBones)
                    {
                        Assert.IsTrue(Root != null && Root.childCount > 0, Cloth.name + " feather chain");
                    }
                }
            }

            Assert.AreEqual(1, MeshCloths);
            Assert.AreEqual(1, Springs);
        }

        [Test]
        public void MultiHitAttacks_Mob01Data_PlayMatchingMultiHitClip()
        {
            var Controller = (UnityEditor.Animations.AnimatorController)Prefab.transform.Find("SK_Mob01").GetComponent<Animator>().runtimeAnimatorController;
            var Data = AssetDatabase.LoadAssetAtPath<ProjectEXO.Combat.Data.EnemyCombatData>("Assets/Data/Combat/DA_Enemy_Mob01.asset");
            foreach (ProjectEXO.Combat.Data.FEnemyAttackDefinition A in Data.Config.Attacks)
            {
                if (A.Hits < 2) continue;
                // 3연타 공격이 1타 클립(Attack0)을 재생하던 문제 재발 방지
                Assert.IsNotNull(A.Clip, A.Name);
                Assert.IsTrue(A.bUsesHitStartTimes, A.Name + ": 타격 시점이 클립에 맞춰져 있어야 한다");
                Assert.Less(A.GetHitStart(A.Hits - 1), A.Clip.length, A.Name);
                Motion StateMotion = null;
                foreach (UnityEditor.Animations.ChildAnimatorState S in Controller.layers[0].stateMachine.states)
                {
                    if (S.state.name == A.AnimatorTrigger) StateMotion = S.state.motion;
                }

                Assert.AreSame(A.Clip, StateMotion, A.Name + ": 상태 '" + A.AnimatorTrigger + "'의 클립");
            }
        }
    }
}
