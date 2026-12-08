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

        private const string UpperBodyLayerName = PlayerAnimatorDriver.UpperBodyLayerName;
        private const string ChargeStateName = "Charge";

        private static AnimatorControllerLayer FindLayer(AnimatorController Controller, string Name)
        {
            foreach (AnimatorControllerLayer Layer in Controller.layers)
            {
                if (Layer.name == Name) return Layer;
            }

            return null;
        }

        private static AnimatorState FindStateIn(AnimatorStateMachine Machine, string Name)
        {
            foreach (ChildAnimatorState Child in Machine.states)
            {
                if (Child.state.name == Name) return Child.state;
            }

            return null;
        }

        [Test]
        public void ChargeAnimation_Evaluate_MapsRatioIntoClipRange()
        {
            FChargeAnimation Charge = new FChargeAnimation { StartNormalizedTime = 0.1f, EndNormalizedTime = 0.3f };
            Assert.That(Charge.Evaluate(0f), Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(Charge.Evaluate(0.5f), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(Charge.Evaluate(1f), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(Charge.Evaluate(2f), Is.EqualTo(0.3f).Within(0.0001f), "완충 뒤에는 끝 프레임에 멈춘다");
            Assert.That(Charge.bHasPose, Is.False, "클립이 없으면 충전 자세 없음");
        }

        [Test]
        public void ChargeAnimation_EvaluateHold_SwaysBackFromEndAndReturns()
        {
            FChargeAnimation Charge = new FChargeAnimation { StartNormalizedTime = 0f, EndNormalizedTime = 1f, HoldSwayNormalized = 0.2f, HoldSwayPeriodSeconds = 2f };
            Assert.That(Charge.EvaluateHold(0f), Is.EqualTo(1f).Within(0.0001f), "완충 순간은 끝 위치에서 시작한다");
            Assert.That(Charge.EvaluateHold(1f), Is.EqualTo(0.8f).Within(0.0001f), "반 주기에 가장 멀리 되돌아간다");
            Assert.That(Charge.EvaluateHold(2f), Is.EqualTo(1f).Within(0.0001f), "한 주기 뒤 끝 위치로 돌아온다");
            Charge.HoldSwayNormalized = 0f;
            Assert.That(Charge.EvaluateHold(1f), Is.EqualTo(1f).Within(0.0001f), "폭 0이면 흔들지 않는다");
        }

        [Test]
        public void ChargePose_SecondsSinceFullCharge_CountsFromFullRatio()
        {
            FChargePoseState Pose = new FChargePoseState { bCharging = true, FullChargeSeconds = 1f, StartRatio = 0.25f };
            Assert.That(PlayerAnimatorDriver.SecondsSinceFullCharge(Pose, 0.75f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(PlayerAnimatorDriver.SecondsSinceFullCharge(Pose, 1.75f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void ChargePose_EvaluateRatio_UsesElapsedAndStartRatio()
        {
            FChargePoseState Pose = new FChargePoseState { bCharging = true, FullChargeSeconds = 2f, StartRatio = 0.25f };
            Assert.That(PlayerAnimatorDriver.EvaluateChargeRatio(Pose, 0f), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(PlayerAnimatorDriver.EvaluateChargeRatio(Pose, 1f), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(PlayerAnimatorDriver.EvaluateChargeRatio(Pose, 5f), Is.EqualTo(1f).Within(0.0001f), "완충 뒤에는 1에 멈춘다");
            Assert.That(PlayerAnimatorDriver.EvaluateChargeRatio(default, 1f), Is.EqualTo(0f), "충전 중이 아니면 0");
            Pose.FullChargeSeconds = 0f;
            Assert.That(PlayerAnimatorDriver.EvaluateChargeRatio(Pose, 0f), Is.EqualTo(1f), "완충 시간이 0이면 바로 완충");
        }

        [Test]
        public void PlayerController_DriverParameters_Exist()
        {
            AnimatorController Controller = LoadPlayerController();
            string[] Floats = { PlayerAnimatorDriver.MoveXParameter, PlayerAnimatorDriver.MoveYParameter, PlayerAnimatorDriver.ChargeTimeParameter, PlayerAnimatorDriver.GuardPoseTimeParameter };
            foreach (string Name in Floats)
            {
                Assert.IsTrue(Array.Exists(Controller.parameters, P => P.name == Name && P.type == AnimatorControllerParameterType.Float), $"AC_Player에 Float '{Name}'가 없습니다.");
            }

            Assert.IsTrue(Array.Exists(Controller.parameters, P => P.name == PlayerAnimatorDriver.GuardingParameter && P.type == AnimatorControllerParameterType.Bool), $"AC_Player에 Bool '{PlayerAnimatorDriver.GuardingParameter}'가 없습니다.");

            Assert.IsFalse(Array.Exists(Controller.parameters, P => P.name == "bIsCharging"), "DEC-045로 없앤 'bIsCharging' 파라미터가 남아 있습니다 (NetworkAnimator가 매 틱 보낸다).");
        }

        [Test]
        public void PlayerController_GuardState_IsTimeDrivenByGuardPoseTime()
        {
            AnimatorState Guard = FindState(LoadPlayerController(), EPlayerAnimAction.Guard.ToString());
            Assert.IsNotNull(Guard, "AC_Player에 Guard 상태가 없습니다.");
            Assert.IsTrue(Guard.timeParameterActive, "Guard 상태는 GuardPoseTime으로 재생 위치를 정해야 합니다.");
            Assert.AreEqual(PlayerAnimatorDriver.GuardPoseTimeParameter, Guard.timeParameter);
        }

        [Test]
        public void PlayerController_GuardReactLayer_MasksArmsAndHasGuardHitState()
        {
            AnimatorController Controller = LoadPlayerController();
            AnimatorControllerLayer Layer = FindLayer(Controller, PlayerAnimatorDriver.GuardReactLayerName);
            Assert.IsNotNull(Layer, "AC_Player에 GuardReact 레이어가 없습니다.");
            Assert.AreEqual(0f, Layer.defaultWeight, "GuardReact 기본 가중치는 0 (드라이버가 반동 중에만 올린다).");
            Assert.IsNotNull(Layer.avatarMask, "GuardReact 레이어에 마스크가 없습니다.");
            Assert.IsFalse(Layer.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), "팔은 가드 자세를 유지해야 합니다.");
            Assert.IsFalse(Layer.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm), "팔은 가드 자세를 유지해야 합니다.");
            Assert.IsTrue(Layer.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body), "몸통은 반동 클립을 따라야 합니다.");

            AnimatorState Hit = FindStateIn(Layer.stateMachine, PlayerAnimatorDriver.GuardHitTrigger);
            Assert.IsNotNull(Hit, "GuardReact 레이어에 GuardHit 상태가 없습니다.");
            Assert.IsNotNull(Hit.motion as AnimationClip, "GuardHit 상태에 클립이 없습니다.");
            Assert.IsTrue(Array.Exists(Controller.parameters, P => P.name == PlayerAnimatorDriver.GuardHitTrigger && P.type == AnimatorControllerParameterType.Trigger));
            Assert.IsTrue(Array.Exists(Controller.parameters, P => P.name == PlayerAnimatorDriver.StunnedParameter && P.type == AnimatorControllerParameterType.Bool));

            AnimatorState Break = FindState(Controller, EPlayerAnimAction.GuardBreak.ToString());
            foreach (AnimatorStateTransition Transition in Break.transitions)
            {
                Assert.IsFalse(Transition.hasExitTime, "GuardBreak는 시간으로 빠지지 않고 bIsStunned가 꺼질 때 빠져야 합니다.");
                Assert.IsTrue(Array.Exists(Transition.conditions, C => C.parameter == PlayerAnimatorDriver.StunnedParameter && C.mode == AnimatorConditionMode.IfNot));
            }
        }

        [Test]
        public void MeleeGuardPose_WithHandOffset_KeepsBladesAwayFromHead()
        {
            const float MinHeadClearance = 0.15f;
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            UnityEngine.SceneManagement.Scene Preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            GameObject Player = (GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
            try
            {
                PlayerEquipment Equipment = Player.GetComponentInChildren<PlayerEquipment>();
                Assert.IsTrue(Equipment.Equip(0), "슬롯 0(근접 무기) 장착 실패");
                PlayerAnimationSetData Set = Equipment.CurrentDefinition != null ? Equipment.CurrentDefinition.AnimationSet : null;
                Assert.IsNotNull(Set, "근접 무기에 애니메이션 세트가 없습니다.");
                Assert.IsTrue(Set.TryGet(EPlayerAnimAction.Guard, out FActionAnimation GuardEntry) && GuardEntry.Clip != null, $"{Set.name}: Guard 클립 없음");

                Animator Anim = Player.GetComponentInChildren<Animator>();
                GuardEntry.Clip.SampleAnimation(Anim.gameObject, GuardEntry.Clip.length * Set.GuardPoseTime);
                Vector3 Offset = Anim.transform.TransformVector(Set.GuardHandOffsetLocal);
                Transform RightHand = Anim.GetBoneTransform(HumanBodyBones.RightHand);
                Transform LeftHand = Anim.GetBoneTransform(HumanBodyBones.LeftHand);
                TwoBoneIK.Solve(Anim.GetBoneTransform(HumanBodyBones.RightUpperArm), Anim.GetBoneTransform(HumanBodyBones.RightLowerArm), RightHand, RightHand.position + Offset, 1f);
                TwoBoneIK.Solve(Anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), Anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), LeftHand, LeftHand.position + Offset, 1f);

                Vector3 Head = Anim.GetBoneTransform(HumanBodyBones.Head).position;
                Transform[] All = Player.GetComponentsInChildren<Transform>(true);
                List<Transform> Bases = new List<Transform>();
                List<Transform> Tips = new List<Transform>();
                foreach (Transform T in All)
                {
                    if (T.name == "BladeBase") Bases.Add(T);
                    if (T.name == "BladeTip") Tips.Add(T);
                }

                Assert.IsNotEmpty(Tips, "칼날 마커(BladeBase/BladeTip)가 없습니다.");
                for (int I = 0; I < Mathf.Min(Bases.Count, Tips.Count); I++)
                {
                    Vector3 A = Bases[I].position;
                    Vector3 Ab = Tips[I].position - A;
                    float K = Mathf.Clamp01(Vector3.Dot(Head - A, Ab) / Ab.sqrMagnitude);
                    float Distance = Vector3.Distance(Head, A + Ab * K);
                    Assert.GreaterOrEqual(Distance, MinHeadClearance, $"{Set.name}: 가드 자세에서 칼날 {I}이 머리에 {Distance:F2}m까지 붙습니다. GuardHandOffset의 z(앞)를 늘리세요.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Player);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        [Test]
        public void PlayerController_Locomotion_IsDirectional2DBlend()
        {
            AnimatorState Locomotion = FindState(LoadPlayerController(), "Locomotion");
            Assert.IsNotNull(Locomotion);
            BlendTree Tree = Locomotion.motion as BlendTree;
            Assert.IsNotNull(Tree, "Locomotion은 블렌드 트리여야 합니다.");
            Assert.AreEqual(BlendTreeType.FreeformDirectional2D, Tree.blendType);
            Assert.AreEqual(PlayerAnimatorDriver.MoveXParameter, Tree.blendParameter);
            Assert.AreEqual(PlayerAnimatorDriver.MoveYParameter, Tree.blendParameterY);
            foreach (ChildMotion Child in Tree.children)
            {
                Assert.IsNotNull(Child.motion, "이동 블렌드에 빈 클립이 있습니다.");
            }
        }

        [Test]
        public void PlayerController_EachClip_UsedOnce()
        {
            AnimatorController Controller = LoadPlayerController();
            HashSet<AnimationClip> Seen = new HashSet<AnimationClip>();
            foreach (AnimationClip Clip in Controller.animationClips)
            {
                Assert.IsTrue(Seen.Add(Clip), $"AC_Player에서 클립 '{Clip.name}'을 두 곳 이상이 씁니다.");
            }
        }

        [Test]
        public void PlayerController_UpperBodyLayer_HasMaskAndTimeDrivenChargeState()
        {
            AnimatorControllerLayer Layer = FindLayer(LoadPlayerController(), UpperBodyLayerName);
            Assert.IsNotNull(Layer, "AC_Player에 UpperBody 레이어가 없습니다.");
            Assert.IsNotNull(Layer.avatarMask, "상체 레이어에 Avatar Mask가 없습니다 (하체까지 덮어씀).");
            Assert.IsFalse(Layer.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), "상체 마스크가 다리를 포함합니다.");
            Assert.IsFalse(Layer.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg), "상체 마스크가 다리를 포함합니다.");
            Assert.AreEqual(0f, Layer.defaultWeight, "상체 레이어 기본 가중치는 0이어야 평소 동작을 덮지 않습니다.");
            Assert.AreEqual(1, Layer.stateMachine.states.Length, "상체 레이어에는 Charge 상태 하나만 둡니다 (빈 상태 금지).");

            AnimatorState Charge = FindStateIn(Layer.stateMachine, ChargeStateName);
            Assert.IsNotNull(Charge, "상체 레이어에 Charge 상태가 없습니다.");
            Assert.AreEqual(Charge, Layer.stateMachine.defaultState, "Charge가 상체 레이어 기본 상태여야 합니다.");
            Assert.IsNotNull(Charge.motion as AnimationClip, "Charge 상태에 자리표시 클립이 없습니다 (Override로 바꿀 수 없음).");
            Assert.IsTrue(Charge.timeParameterActive, "Charge 상태는 ChargeTime으로 재생 위치를 정해야 합니다.");
            Assert.AreEqual(PlayerAnimatorDriver.ChargeTimeParameter, Charge.timeParameter);
        }

        [Test]
        public void AnimationSets_ChargePose_MatchesOverrideAndRangeIsValid()
        {
            AnimatorControllerLayer Layer = FindLayer(LoadPlayerController(), UpperBodyLayerName);
            Assert.IsNotNull(Layer);
            AnimationClip BaseChargeClip = FindStateIn(Layer.stateMachine, ChargeStateName).motion as AnimationClip;

            foreach (PlayerAnimationSetData Set in LoadAll<PlayerAnimationSetData>("t:PlayerAnimationSetData"))
            {
                FChargeAnimation Charge = Set.Charge;
                if (Charge == null || !Charge.bHasPose)
                {
                    continue;
                }

                Assert.LessOrEqual(Charge.StartNormalizedTime, Charge.EndNormalizedTime, $"{Set.name}: 충전 시작 위치가 끝보다 뒤입니다.");
                AnimatorOverrideController Override = Set.Controller as AnimatorOverrideController;
                AnimationClip Played = Override != null ? Override[BaseChargeClip] : BaseChargeClip;
                Assert.AreEqual(Charge.Clip, Played, $"{Set.name}: 세트 충전 클립과 컨트롤러 Charge 클립이 다릅니다.");
            }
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
                    Assert.IsTrue(Entry.TrailStart >= 0f && Entry.TrailStart < Entry.TrailEnd && Entry.TrailEnd <= 1f,
                        $"{Set.name}/{Entry.Action}: 트레일 구간은 0 ≤ TrailStart < TrailEnd ≤ 1 이어야 합니다 ({Entry.TrailStart}~{Entry.TrailEnd}).");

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
        public void AnimationSets_RootMotionDodge_ClipMovesSoDistanceCanBeNormalized()
        {
            foreach (PlayerAnimationSetData Set in LoadAll<PlayerAnimationSetData>("t:PlayerAnimationSetData"))
            {
                if (!Set.TryGet(EPlayerAnimAction.Dodge, out FActionAnimation Dodge) || !Dodge.bUseRootMotion)
                {
                    continue;
                }

                Assert.Greater(Dodge.PlanarRootDistance, 0.5f,
                    $"{Set.name}: 루트 모션 회피 클립 {Dodge.Clip?.name}이 거의 움직이지 않아 DodgeDistance에 맞출 수 없습니다.");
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
                    continue;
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
