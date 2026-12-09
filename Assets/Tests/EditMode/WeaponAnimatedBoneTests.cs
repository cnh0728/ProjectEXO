using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeaponAnimatedBoneTests
    {
        private static IEnumerable<WeaponDefinition> LoadWeaponDefinitions()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Weapons" }))
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Guid));
                WeaponDefinition Definition = Prefab != null ? Prefab.GetComponent<WeaponDefinition>() : null;
                if (Definition != null) yield return Definition;
            }
        }

        [Test]
        public void WeaponPrefabs_AnimatedBones_AreAnimatedBySetClips()
        {
            foreach (WeaponDefinition Definition in LoadWeaponDefinitions())
            {
                if (!Definition.bHasAnimatedBones)
                {
                    continue;
                }

                Assert.IsNotNull(Definition.AnimationSet, $"{Definition.name}: 무기 본을 쓰려면 애니메이션 세트가 있어야 합니다.");
                AnimationClip Probe = Definition.AnimationSet.Charge != null && Definition.AnimationSet.Charge.bHasPose
                    ? Definition.AnimationSet.Charge.Clip
                    : Definition.AnimationSet.ActionAnimations.Length > 0 ? Definition.AnimationSet.ActionAnimations[0].Clip : null;
                Assert.IsNotNull(Probe, $"{Definition.name}: 검사할 클립이 없습니다.");

                HashSet<string> Leaves = new HashSet<string>();
                foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(Probe))
                {
                    int Slash = Binding.path.LastIndexOf('/');
                    Leaves.Add(Slash >= 0 ? Binding.path.Substring(Slash + 1) : Binding.path);
                }

                foreach (FAnimatedWeaponBone Entry in Definition.AnimatedWeaponBones)
                {
                    Assert.IsNotNull(Entry.Bone, $"{Definition.name}: 비어 있는 무기 본 항목이 있습니다.");
                    Assert.IsTrue(Leaves.Contains(Entry.Bone.name), $"{Definition.name}: '{Entry.Bone.name}'을 움직이는 커브가 '{Probe.name}'에 없습니다 (이름 불일치 → 무기가 손에 붙지 않음).");
                }
            }
        }

        // 클립 커브는 전체 경로로 묶이므로, 플레이어 모델 뼈 경로와 다르면 클립이 무기 본을 못 움직인다 (무사 모델 교체 때 활이 73° 틀어진 원인)
        [Test]
        public void WeaponPrefabs_AnimatedBones_BoundOnPlayerModelOrHaveLocalPose()
        {
            Animator Model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Player.prefab").GetComponentInChildren<Animator>(true);
            foreach (WeaponDefinition Definition in LoadWeaponDefinitions())
            {
                if (!Definition.bHasAnimatedBones || Definition.AnimationSet == null || Definition.AnimationSet.Charge == null || Definition.AnimationSet.Charge.Clip == null)
                {
                    continue;
                }

                HashSet<string> Paths = new HashSet<string>();
                foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(Definition.AnimationSet.Charge.Clip))
                {
                    Paths.Add(Binding.path);
                }

                foreach (FAnimatedWeaponBone Entry in Definition.AnimatedWeaponBones)
                {
                    Transform Parent = Model.GetBoneTransform(Entry.Parent);
                    Assert.IsNotNull(Parent, $"{Definition.name}: 플레이어 모델에 {Entry.Parent} 본이 없습니다.");
                    string Path = AnimationUtility.CalculateTransformPath(Parent, Model.transform) + "/" + Entry.Bone.name;
                    Assert.IsTrue(Paths.Contains(Path) || Entry.bUseLocalPose, $"{Definition.name}: '{Path}'를 클립이 움직이지 않는데 고정 위치·각도(bUseLocalPose)도 꺼져 있습니다.");
                }
            }
        }

        [Test]
        public void WeaponPrefabs_BowString_HasBothAnchors()
        {
            foreach (WeaponDefinition Definition in LoadWeaponDefinitions())
            {
                BowRig String = Definition.GetComponent<BowRig>();
                if (String == null)
                {
                    continue;
                }

                SerializedObject Serialized = new SerializedObject(String);
                Assert.IsNotNull(Serialized.FindProperty("TopAnchor").objectReferenceValue, $"{Definition.name}: 시위 TopAnchor가 비어 있습니다.");
                Assert.IsNotNull(Serialized.FindProperty("BottomAnchor").objectReferenceValue, $"{Definition.name}: 시위 BottomAnchor가 비어 있습니다.");
                Assert.IsNotNull(Definition.GetComponent<LineRenderer>(), $"{Definition.name}: 시위 LineRenderer가 없습니다.");
            }
        }
    }
}
