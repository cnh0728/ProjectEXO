using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 생성 무기 메시: 다시 내보내거나 프리팹을 스크립트로 고친 뒤 Play에서야 드러나는 누락(빈 메시·재질, 본과 어긋난 스킨)을 막는다.
    public sealed class WeaponArtTests
    {
        private const string LongbowPath = "Assets/Prefabs/Weapons/PF_Weapon_Bow_Longbow.prefab";

        [Test]
        public void Mob01_Hwando_IsInRightHandWithMeshAndMaterial()
        {
            GameObject Mob = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Enemy_Mob01.prefab");
            Animator Model = Mob.transform.Find("SK_Mob01").GetComponent<Animator>();
            Transform Prop = Model.GetBoneTransform(HumanBodyBones.RightHand).Find("Prop_Hwando");
            Assert.IsNotNull(Prop);
            MeshRenderer Renderer = Prop.GetComponentInChildren<MeshRenderer>();
            Assert.IsTrue(Renderer != null && Renderer.sharedMaterial != null && Renderer.sharedMaterial.name == "M_Sword_Hwando");
            Assert.IsNotNull(Renderer.GetComponent<MeshFilter>().sharedMesh);
        }

        [Test]
        public void Longbow_SkinnedMesh_UsesBowRigBonesAndReachesStringAnchors()
        {
            GameObject Bow = AssetDatabase.LoadAssetAtPath<GameObject>(LongbowPath);
            Assert.AreEqual("PF_Weapon_Bow_Archer", PrefabUtility.GetCorrespondingObjectFromSource(Bow).name, "variant of the archer bow");
            SkinnedMeshRenderer Skin = Bow.GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh Mesh = Skin.sharedMesh;
            Assert.AreEqual(Skin.bones.Length, Mesh.bindposes.Length);
            foreach (BoneWeight Weight in Mesh.boneWeights)
            {
                Assert.Less(Mathf.Max(Weight.boneIndex0, Weight.boneIndex1, Weight.boneIndex2, Weight.boneIndex3), Skin.bones.Length);
            }

            SerializedObject Rig = new SerializedObject(Bow.GetComponent<BowRig>());
            var Bones = new System.Collections.Generic.List<Transform>(Skin.bones);
            foreach (string Chain in new[] { "UpperLimbBones", "LowerLimbBones" })
            {
                SerializedProperty List = Rig.FindProperty(Chain);
                for (int I = 0; I < List.arraySize; I++)
                {
                    Assert.IsTrue(Bones.Contains((Transform)List.GetArrayElementAtIndex(I).objectReferenceValue), Chain + " bone skinned");
                }
            }

            // 시위(LineRenderer)는 마커 사이를 잇는다: 메시 끝이 마커에서 떨어지면 시위가 허공에 뜬다
            Vector3[] Vertices = Mesh.vertices;
            Vector3 Top = Vertices[0], Bottom = Vertices[0];
            foreach (Vector3 V in Vertices)
            {
                if (V.y > Top.y) Top = V;
                if (V.y < Bottom.y) Bottom = V;
            }

            Transform Root = Bow.transform;
            Vector3 TopAnchor = Root.InverseTransformPoint(((Transform)Rig.FindProperty("TopAnchor").objectReferenceValue).position);
            Vector3 BottomAnchor = Root.InverseTransformPoint(((Transform)Rig.FindProperty("BottomAnchor").objectReferenceValue).position);
            Assert.Less(Vector3.Distance(Top, TopAnchor), 0.04f, "top tip");
            Assert.Less(Vector3.Distance(Bottom, BottomAnchor), 0.04f, "bottom tip");
        }
    }
}
