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

        [Test]
        public void MusaBow_PlayerBowSlot_UsesSkinnedMusaMeshReachingStringAnchors()
        {
            GameObject Player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Player.prefab");
            SerializedProperty Slots = new SerializedObject(Player.GetComponentInChildren<PlayerEquipment>(true)).FindProperty("Slots");
            GameObject Bow = null;
            for (int I = 0; I < Slots.arraySize; I++)
            {
                if (Slots.GetArrayElementAtIndex(I).FindPropertyRelative("Name").stringValue == "Bow")
                {
                    Bow = (GameObject)Slots.GetArrayElementAtIndex(I).FindPropertyRelative("Prefab").objectReferenceValue;
                }
            }
            Assert.IsNotNull(Bow, "player bow slot");
            Assert.AreEqual("PF_Weapon_Bow_Musa", Bow.name);
            Assert.AreEqual("PF_Weapon_Bow_Archer", PrefabUtility.GetCorrespondingObjectFromSource(Bow).name, "variant of the archer bow");

            GameObject Instance = Object.Instantiate(Bow);
            try
            {
                SkinnedMeshRenderer Skin = Instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual("Bow_Musa", Skin.sharedMesh.name);
                Assert.AreEqual("M_Bow_Musa", Skin.sharedMaterial.name);
                Assert.AreEqual(Skin.bones.Length, Skin.sharedMesh.bindposes.Length);
                foreach (Transform Bone in Skin.bones)
                {
                    Assert.IsTrue(Bone != null && Bone.IsChildOf(Instance.transform), "bones belong to the bow rig");
                }

                // FBX 메시는 Bow_Root 크기 1에서 바인딩돼 원본 정점이 프리팹 좌표가 아니다: 구운 자세로 잰다.
                // 무사 활 시위 홈은 활 끝보다 약 2cm 안쪽이라 끝 정점이 아니라 마커에 가장 가까운 정점을 본다.
                Mesh Baked = new Mesh();
                Skin.BakeMesh(Baked, true);
                Vector3[] Vertices = Baked.vertices;
                Object.DestroyImmediate(Baked);

                SerializedObject Rig = new SerializedObject(Instance.GetComponent<BowRig>());
                foreach (string Anchor in new[] { "TopAnchor", "BottomAnchor" })
                {
                    Vector3 Marker = ((Transform)Rig.FindProperty(Anchor).objectReferenceValue).position;
                    float Nearest = float.MaxValue;
                    foreach (Vector3 V in Vertices)
                    {
                        Nearest = Mathf.Min(Nearest, Vector3.Distance(Skin.transform.TransformPoint(V), Marker));
                    }
                    Assert.Less(Nearest, 0.01f, Anchor + " on the bow mesh");
                }
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }
    }
}
