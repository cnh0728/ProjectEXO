---
name: hero-asset-swap
description: 개발자가 넣은 리그된 비무장 캐릭터 FBX(SK_Hero_Unarmed.fbx)로 PF_Player·PF_Enemy 모델을 교체하고 손 소켓·애니메이터 참조를 다시 연결한 뒤 SK_Hero.fbx를 삭제하고 /combat-smoke 로 검증한다. 파일이 지정 경로에 놓인 뒤 개발자가 호출한다.
---

# /hero-asset-swap — 비무장 캐릭터 모델 교체

[2026-11-03 변경] 무기는 이미 쌍검(`PF_Weapon_DualBlade` + `_OffHand`, DEC-026)으로 교체됐다. 이 명령은 **캐릭터 모델만** 바꾸고, 끝나면 `SK_Hero.fbx`를 지운다(개발자 지시 2026-11-03). 하드코딩 금지 원칙(DEC-027)에 따라 본은 이름이 아니라 `Animator.GetBoneTransform(HumanBodyBones.*)`로 찾는다.

## 이력
- 2026-11-04: 이 절차로 `SK_Hero` → `Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx`(UE4 마네킹) 교체·삭제 완료 (DEC-028). 다시 모델을 바꿀 때는 "새 모델 경로"를 그 FBX로 읽고, 교체 대상은 지금 모델(`SK_Mannequin`)로 읽는다. 참조 재연결은 옛 모델 하위 Transform을 가리키는 모든 직렬화 참조를 `HumanBodyBones` 대응으로 옮기는 방식(2026-11-04 실행 기록: 15개), 장착 축은 손가락 본(`*LittleProximal→*IndexProximal`) 계산(`Combat_Spike.md` §5).

## 전제
- 개발자가 리그된 비무장 캐릭터 FBX를 `Assets/Art/Characters/Hero/Models/SK_Hero_Unarmed.fbx`(또는 개발자가 지정한 경로)에 둔다. 출처 후보: VARCO 플로우 `09c5103c-2f2d-4f31-81e5-9803aaa42785`의 Rig 노드 `e0e661ad…`(task `2c8e6e8d-847f-44ea-82a7-162ec6a02c70`, humanoid). 텍스처가 따로 오면 `Assets/Art/Characters/Hero/Textures/`에.
- 파일이 없으면 위 경로를 알려 주고 중단한다. `Assets/Art/Test_Character.fbx`는 리그 없는 정적 메시라 쓸 수 없다.
- 배경: 현재 `SK_Hero.fbx`는 검이 몸 앞에 박힌 단일 메시라 떼어 낼 수 없다 (`Docs/AI/Design/Gameplay/Combat_Spike.md` §8).

## 절차 (Unity MCP `execute_code action:"execute"`, CodeDom C# 6)
1. **임포트 설정** — `ModelImporter`: `animationType=Human`, `avatarSetup=CreateFromThisModel`, `materialImportMode=ImportViaMaterialDescription`, 텍스처 추출(`Assets/Art/Characters/Hero/Textures/`), 머티리얼 `M_Hero_Unarmed`(URP Lit), `isReadable=false`. 키가 약 1m로 정규화돼 있으면 프리팹 로컬 스케일 1.75를 유지한다.
2. **Humanoid 매핑 검증** — `Avatar.isHuman`, `RightHand`·`RightLowerArm`·`LeftHand`·`LeftLowerArm`이 매핑됐는지. 실패하면 중단하고 보고.
3. **PF_Player 모델 교체** — `PrefabUtility.LoadPrefabContents("Assets/Prefabs/PF_Player.prefab")`:
   - 기존 자식 `SK_Hero` 제거, 새 FBX를 `PrefabUtility.InstantiatePrefab` + SetParent로 넣고 이름 `SK_Hero_Unarmed`, 로컬 스케일 1.75.
   - 새 모델 오브젝트에 `Animator`(`runtimeAnimatorController=AC_Player`, 새 아바타, `applyRootMotion=true`), `AnimatorRootMotionRelay`, `FeedbackAnimEventReceiver`를 둔다(기존 SK_Hero와 같은 구성, DEC-025).
   - 다시 연결: `NetworkAnimator.Animator`, `PlayerAnimatorDriver.TargetAnimator`·`RootMotionRelay`, `PlayerEquipment.HandSocket`=RightHand·`ForeArmReference`=RightLowerArm·`OffHandSocket`=LeftHand·`OffHandForeArmReference`=LeftLowerArm, `WeaponTrace.BladeBase`=RightHand·`BladeDirectionReference`=RightLowerArm. 그 밖에 옛 모델 Transform을 가리키던 참조가 있는지 `SerializedObject`로 훑어 모두 옮긴다.
   - `Hurtbox`·`CharacterController` 높이는 새 모델 바운드로 확인만.
   - `PrefabUtility.SaveAsPrefabAsset`.
4. **장착 축 재도출** — 새 모델을 아바타 기본 자세로 두고 손이 뻗는 방향을 `HandSocket.InverseTransformDirection`으로 구해 `PlayerEquipment.Slots[*].HandLocalBladeAxis`에 넣는다(왼손은 `OffHandLocalBladeAxis`). 옛 값 `(-0.043,-0.290,-0.956)`은 SK_Hero·SwordSlash 기준이라 쓰지 않는다. `WeaponTrace.ForwardAssistLength`는 0으로 두고 적중이 안 나면 0.3씩 올리며 보고.
5. **PF_Enemy** — 같은 모델을 쓰므로 3번과 같이 교체(머티리얼은 붉은 톤 `M_Hero_Enemy` 계열, `AnimatorRootMotionRelay`는 넣지 않음 — 적 루트 모션 끔, DEC-025).
6. **씬 참조** — `LV_NetSpike.unity`에서 `SK_Hero` GUID를 참조하는 곳이 남았는지 확인하고 프리팹 쪽으로 정리.
7. **SK_Hero 삭제** — `SK_Hero.fbx`의 GUID가 `Assets/`(단, 저장소 밖인 `_Test/` 제외)와 `ProjectSettings/`에서 더 이상 참조되지 않음을 확인한 뒤 `manage_asset action:"delete"`로 지운다. 옛 텍스처·머티리얼(`T_Hero_*`, `M_Hero.mat`)이 참조 없음이 되면 보고만 하고 지우지 않는다.
8. **검증** — `refresh_unity` 후 콘솔 Error 0, EditMode `run_tests` 전부 PASS(`AnimationSetDataTests` 포함), 프리팹 직렬화 참조 null 없음. 그 다음 `/combat-smoke solo`(이 명령 호출이 그 1회 Play 승인). 기대값은 `/combat-smoke`와 같고, 추가로 "보조 캡슐 0에서 적중", 쌍검이 양손에 보이는지, 공격·회피 루트 이동이 벽을 뚫지 않는지 확인한다.
9. **문서** — `Combat_Spike.md` §4(에셋 표)·§5(장착 축)·§6(검증)·§8(미해결에서 제거)·변경 이력, `DECISIONS.md`에 교체 기록.

## 보고
변경 파일·프리팹, 재도출한 `HandLocalBladeAxis`/`OffHandLocalBladeAxis`, `ForwardAssistLength` 값, 삭제한 파일, 스모크 결과 표, NOT RUN(2인), UVCS 상태.
