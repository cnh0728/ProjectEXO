---
name: hero-asset-swap
description: VARCO 3D로 만든 비무장 캐릭터 FBX와 검 FBX를 ProjectEXO에 들여와 PF_Player 모델과 PF_Weapon_Sword 메시를 교체하고 참조를 다시 연결한 뒤 /combat-smoke 로 검증한다. 파일이 지정 경로에 놓인 뒤 개발자가 호출한다.
---

# /hero-asset-swap — 비무장 캐릭터·검 에셋 교체

전제: 개발자가 VARCO 웹 에디터(https://3d.varco.ai, 플로우 `09c5103c-2f2d-4f31-81e5-9803aaa42785`)에서 내려받아 아래에 둔다. 없으면 어디에 둬야 하는지 알려 주고 중단한다.
- 리그된 캐릭터 FBX (Rig 노드 `e0e661ad…`, task `2c8e6e8d-847f-44ea-82a7-162ec6a02c70`) → `Assets/Art/Characters/Hero/Models/SK_Hero_Unarmed.fbx`
- 검 FBX (Generate3D 노드 `19624d18…`, task `8913ef0e-5031-466f-9e90-817b9b361d12`) → `Assets/Art/Weapons/Sword/SM_Sword_Hwando.fbx` (`Assets/Art/Weapons/` 폴더는 이 명령 호출로 승인된 것으로 본다)
- 텍스처가 별도 PNG로 오면 각 FBX 옆 `Textures/`에.

배경: 현재 `SK_Hero.fbx`는 검이 몸 앞에 박힌 단일 메시(검 정점이 Head·RightUpLeg 본에 가중)라 임포트 설정으로 뗄 수 없다 (`Docs/AI/Design/Gameplay/Combat_Spike.md` §8).

## 절차 (모두 Unity MCP `execute_code action:"execute"`, CodeDom C# 6)
1. **임포트 설정** — `ModelImporter`로 캐릭터: `animationType=Human`, `avatarSetup=CreateFromThisModel`, `materialImportMode=ImportViaMaterialDescription`, 머티리얼·텍스처 추출(`ExtractTextures` → `Assets/Art/Characters/Hero/Textures/`, 머티리얼 `M_Hero_Unarmed`은 URP Lit), `isReadable=false`. 검: Generic(`None`), 스케일 확인(VARCO는 1m 정규화 — 칼 길이가 약 1.0m가 되도록 `globalScale` 조정, 기존 프리미티브 검은 칼날 0.92m).
2. **Humanoid 매핑 검증** — `Avatar.isHuman`, `HumanBone` 중 `RightHand`·`RightLowerArm`이 매핑됐는지. 실패하면 중단하고 보고.
3. **PF_Player 모델 교체** — `PrefabUtility.LoadPrefabContents("Assets/Prefabs/PF_Player.prefab")`:
   - 기존 자식 `SK_Hero`(모델 프리팹 인스턴스) 제거, 새 FBX를 자식으로 인스턴스(`PrefabUtility.InstantiatePrefab` + SetParent), 이름 `SK_Hero_Unarmed`, 로컬 스케일 **1.75**(기존과 동일, 모델이 1m 정규화라면).
   - `Animator.runtimeAnimatorController = AC_Player`, `avatar`는 새 FBX 아바타. `applyRootMotion=false`.
   - `NetworkAnimator.Animator` → 새 Animator. `PlayerAnimatorDriver`의 Animator 참조(있으면) → 새 Animator.
   - `PlayerEquipment.HandSocket` → 새 모델의 `RightHand` 본, `ForeArmReference` → `RightForeArm`(이름은 리그마다 다르므로 `Animator.GetBoneTransform(HumanBodyBones.RightHand/RightLowerArm)`로 찾아 그 Transform을 넣는다).
   - `WeaponTrace.BladeBase` → RightHand, `BladeDirectionReference` → RightForeArm (`BladeTip`은 장착 시 무기 마커로 덮인다).
   - `Hurtbox`·`CharacterController` 높이는 새 모델 바운드(`SkinnedMeshRenderer.bounds`)로 확인만.
   - `PrefabUtility.SaveAsPrefabAsset`.
4. **PF_Weapon_Sword 교체** — 프리팹 내용 로드: 프리미티브 `Blade`/`Guard`/`Grip` 삭제, 검 FBX 메시를 자식으로 넣고(머티리얼 포함), 칼날이 **+Y**를 보게 회전(필요하면 `LocalEulerOffset`), 손잡이 중앙이 원점. 자식 마커 `BladeBase`(손잡이 위 칼날 시작, y≈0.03)·`BladeTip`(칼끝)을 메시 바운드로 재배치. `MeleeWeaponDefinition`은 그대로 둔다. 저장.
5. **장착 축 재도출** — Play 없이: 새 모델을 T포즈(아바타 기본)로 두고 `HandSocket.InverseTransformDirection(손→팔뚝 방향의 반대 = 손이 뻗는 방향)`을 구해 `PF_Player`의 `PlayerEquipment.Slots[0].HandLocalBladeAxis`에 넣는다(활 슬롯도 동일). 이전 값 `(-0.043,-0.290,-0.956)`은 옛 리그 기준이라 쓰지 않는다. `WeaponTrace.ForwardAssistLength`는 **0**으로(실제 메시 기준 판정). 적중이 안 나면 0.3씩 올리며 보고.
6. **적 프리팹** — `PF_Enemy`도 같은 모델을 쓰므로(`M_Hero_Enemy` 틴트) 3번과 같은 절차로 교체.
7. **검증** — `refresh_unity` 후 콘솔 Error 0, EditMode `run_tests` 전부 PASS, 프리팹 직렬화 참조 null 없음(`SerializedObject`로 HandSocket/ForeArm/BladeBase/Animator 확인). 그 다음 `/combat-smoke solo` 실행(이 명령 호출이 그 1회 Play 승인). 기대값은 `/combat-smoke`와 같고, 추가로 "보조 캡슐 0에서 적중"을 확인한다.
8. **문서** — `Combat_Spike.md` §4(에셋 표)·§5(장착 축)·§6(검증)·§8(미해결에서 제거)·변경 이력, `DECISIONS.md`에 에셋 교체 기록, 옛 `SK_Hero.fbx`는 삭제하지 말고 "교체됨, 참조 없음"으로 남겨 개발자가 UVCS에서 정리하게 한다.

## 보고
변경 파일·프리팹, 재도출한 `HandLocalBladeAxis`, `ForwardAssistLength` 값, 스모크 결과 표, NOT RUN(2인·클립 교체), UVCS 상태.
