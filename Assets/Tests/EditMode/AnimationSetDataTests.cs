using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-03 추가] 데이터 ↔ 에셋 어긋남 검증 (DEC-026·027).
    /// 애니메이션 세트(DA_AnimSet_*)의 클립이 컨트롤러 상태 Motion과 같은지, AC_Player 트리거·상태가 <see cref="EPlayerAnimAction"/> 이름과 같은지,
    /// 무기 프리팹·PF_Player 참조가 비어 있지 않은지를 Play 없이 확인한다.
    /// </summary>
    public sealed class AnimationSetDataTests
    {
        private const string PlayerControllerPath = "Assets/Animation/Player/AC_Player.controller";
        private const string PlayerPrefabPath = "Assets/Prefabs/PF_Player.prefab";

        private static AnimatorController LoadPlayerController()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            Assert.IsNotNull(Controller, PlayerControllerPath);
            return Controller;
        }

        private static IEnumerable<EPlayerAnimAction> AllActions()
        {
            foreach (EPlayerAnimAction Action in Enum.GetValues(typeof(EPlayerAnimAction)))
            {
                if (Action != EPlayerAnimAction.None) yield return Action;
            }
        }

        private static List<T> LoadAll<T>(string Filter) where T : UnityEngine.Object
        {
            List<T> Result = new List<T>();
            foreach (string Guid in AssetDatabase.FindAssets(Filter, new[] { "Assets" }))
            {
                T Asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Asset != null) Result.Add(Asset);
            }

            return Result;
        }

        private static AnimatorState FindState(AnimatorController Controller, string Name)
        {
            foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
            {
                if (Child.state.name == Name) return Child.state;
            }

            return null;
        }

        [Test]
        public void PlayerController_EveryAnimAction_HasTriggerAndState()
        {
            AnimatorController Controller = LoadPlayerController();
            foreach (EPlayerAnimAction Action in AllActions())
            {
                string Name = Action.ToString();
                bool bHasTrigger = Array.Exists(Controller.parameters, P => P.name == Name && P.type == AnimatorControllerParameterType.Trigger);
                Assert.IsTrue(bHasTrigger, $"AC_Player에 트리거 '{Name}'가 없습니다.");
                Assert.IsNotNull(FindState(Controller, Name), $"AC_Player에 상태 '{Name}'가 없습니다.");
            }
        }

        [Test]
        public void AnimationSets_EachEntry_ClipMatchesControllerState()
        {
            AnimatorController BaseController = LoadPlayerController();
            List<PlayerAnimationSetData> Sets = LoadAll<PlayerAnimationSetData>("t:PlayerAnimationSetData");
            Assert.IsNotEmpty(Sets, "DA_AnimSet_* 에셋이 하나도 없습니다.");

            foreach (PlayerAnimationSetData Set in Sets)
            {
                // 컨트롤러는 AC_Player 또는 AC_Player 기반 Override여야 파라미터가 같아 NetworkAnimator가 동기화된다
                AnimatorOverrideController Override = Set.Controller as AnimatorOverrideController;
                if (Set.Controller != null)
                {
                    RuntimeAnimatorController Base = Override != null ? Override.runtimeAnimatorController : Set.Controller;
                    Assert.AreEqual(BaseController, Base, $"{Set.name}: 컨트롤러가 AC_Player 기반이 아닙니다.");
                }

                foreach (FActionAnimation Entry in Set.ActionAnimations)
                {
                    Assert.IsNotNull(Entry, $"{Set.name}: 빈 항목");
                    Assert.AreNotEqual(EPlayerAnimAction.None, Entry.Action, $"{Set.name}: Action이 None");
                    Assert.IsNotNull(Entry.Clip, $"{Set.name}/{Entry.Action}: Clip이 비었습니다.");
                    Assert.Greater(Entry.RootMotionScale, 0f, $"{Set.name}/{Entry.Action}: RootMotionScale은 0보다 커야 합니다.");

                    AnimatorState State = FindState(BaseController, Entry.Action.ToString());
                    Assert.IsNotNull(State, $"{Set.name}/{Entry.Action}: AC_Player 상태 없음");
                    AnimationClip Played = State.motion as AnimationClip;
                    if (Override != null && Played != null && Override[Played] != null)
                    {
                        Played = Override[Played];
                    }

                    Assert.AreEqual(Entry.Clip, Played, $"{Set.name}/{Entry.Action}: 세트 클립과 컨트롤러 상태 클립이 다릅니다 (길이 보정이 어긋남).");
                }
            }
        }

        [Test]
        public void WeaponPrefabs_WithDefinition_HaveDataAndOffHandMarkers()
        {
            foreach (GameObject Prefab in LoadAll<GameObject>("PF_Weapon_ t:Prefab"))
            {
                WeaponDefinition Definition = Prefab.GetComponent<WeaponDefinition>();
                if (Definition == null)
                {
                    continue; // 왼손 시각용 프리팹 등
                }

                if (Definition.OffHand != null)
                {
                    bool bHasBase = false, bHasTip = false;
                    foreach (Transform Child in Definition.OffHand.GetComponentsInChildren<Transform>(true))
                    {
                        bHasBase |= Child.name == "BladeBase";
                        bHasTip |= Child.name == "BladeTip";
                    }

                    Assert.IsTrue(bHasBase && bHasTip, $"{Prefab.name}: 왼손 프리팹에 BladeBase/BladeTip 마커가 없습니다.");
                }

                if (Definition.Type == EWeaponType.Melee)
                {
                    SerializedProperty Data = new SerializedObject(Definition).FindProperty("Data");
                    Assert.IsNotNull(Data != null ? Data.objectReferenceValue : null, $"{Prefab.name}: 수치 에셋(DA_Weapon_*)이 비었습니다.");
                }
            }
        }

        [Test]
        public void PlayerPrefab_AnimationAndEquipmentReferences_AreSet()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(Prefab, PlayerPrefabPath);

            SerializedObject Driver = new SerializedObject(Prefab.GetComponent<PlayerAnimatorDriver>());
            Assert.IsNotNull(Driver.FindProperty("DefaultAnimationSet").objectReferenceValue, "PlayerAnimatorDriver.DefaultAnimationSet");
            Assert.IsNotNull(Driver.FindProperty("RootMotionRelay").objectReferenceValue, "PlayerAnimatorDriver.RootMotionRelay");

            Animator Animator = Prefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(Animator.GetComponent<AnimatorRootMotionRelay>(), "Animator 오브젝트에 AnimatorRootMotionRelay가 없습니다.");

            SerializedObject Equipment = new SerializedObject(Prefab.GetComponent<PlayerEquipment>());
            SerializedProperty Slots = Equipment.FindProperty("Slots");
            bool bAnyOffHand = false;
            for (int I = 0; I < Slots.arraySize; I++)
            {
                GameObject Weapon = Slots.GetArrayElementAtIndex(I).FindPropertyRelative("Prefab").objectReferenceValue as GameObject;
                Assert.IsNotNull(Weapon, $"PlayerEquipment.Slots[{I}].Prefab");
                WeaponDefinition Definition = Weapon.GetComponent<WeaponDefinition>();
                Assert.IsNotNull(Definition, $"{Weapon.name}: WeaponDefinition 없음");
                bAnyOffHand |= Definition.OffHand != null;
            }

            if (bAnyOffHand)
            {
                Assert.IsNotNull(Equipment.FindProperty("OffHandSocket").objectReferenceValue, "왼손 무기가 있는데 PlayerEquipment.OffHandSocket이 비었습니다.");
            }
        }
    }
}
