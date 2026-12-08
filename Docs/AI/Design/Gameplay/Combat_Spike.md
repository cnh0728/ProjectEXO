---
id: DESIGN-GAMEPLAY-002
area: gameplay
type: feature
status: implemented, 1인 Play 스모크 PASS, 2인 Multiplayer Play Mode NOT RUN
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/DamageFormula.cs
  - Assets/Scripts/Combat/Core/EPlayerSkill.cs
  - Assets/Scripts/Combat/Core/EEnemyState.cs
  - Assets/Scripts/Combat/Core/EIncomingAttackResult.cs
  - Assets/Scripts/Gameplay/Combat/FPlayerCombatConfig.cs
  - Assets/Scripts/Gameplay/Combat/IWeaponStrategy.cs
  - Assets/Scripts/Gameplay/Combat/WeaponDefinition.cs
  - Assets/Scripts/Gameplay/Combat/MeleeWeaponDefinition.cs
  - Assets/Scripts/Gameplay/Combat/MeleeWeaponStrategy.cs
  - Assets/Scripts/Gameplay/Combat/FMeleeWeaponConfig.cs
  - Assets/Scripts/Gameplay/Combat/RangedWeaponDefinition.cs
  - Assets/Scripts/Gameplay/Combat/RangedWeaponStrategy.cs
  - Assets/Scripts/Gameplay/Combat/FRangedWeaponConfig.cs
  - Assets/Scripts/Gameplay/Combat/PlayerEquipment.cs
  - Assets/Prefabs/Weapons/PF_Weapon_Sword.prefab
  - Assets/Prefabs/Weapons/PF_Weapon_Bow.prefab
  - Assets/Tests/EditMode/WeaponStrategyTests.cs
  - Assets/Scripts/Gameplay/Combat/WeaponTrace.cs
  - Assets/Scripts/Gameplay/Combat/Hurtbox.cs
  - Assets/Scripts/Gameplay/Combat/LockOnTargeting.cs
  - Assets/Scripts/Gameplay/Player/PlayerCombatController.cs
  - Assets/Scripts/Gameplay/Player/PlayerAnimatorDriver.cs
  - Assets/Scripts/Gameplay/Enemy/EnemyBrain.cs
  - Assets/Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs
  - Assets/Scripts/Gameplay/Enemy/FEnemyCombatConfig.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/NetworkEnemy.cs
  - Assets/Scripts/Networking/CombatMessages.cs
  - Assets/Prefabs/PF_Player.prefab
  - Assets/Prefabs/PF_Enemy.prefab
  - Assets/Animation/Player/AC_Player.controller
  - Assets/Animation/Enemy/AC_Enemy.controller
related_decisions: [DEC-001, DEC-002, DEC-003, DEC-004, DEC-006, DEC-007, DEC-009, DEC-010, DEC-011, DEC-012, DEC-014]
last_verified: 2026-10-30
read_when:
  - "플레이어 전투 상태기계(공격·강공격·회피·패링·피격), 검 판정, 락온을 수정할 때"
  - "새 무기 종류를 추가하거나 무기별 공격 입력(탭/홀드·충전·발사)을 바꿀 때 (IWeaponStrategy / WeaponDefinition)"
  - "적 AI·적 공격 재생·피해 보고 흐름을 수정할 때"
  - "애니메이션 클립을 교체·추가할 때 (VARCO 3D 클립 임포트 절차)"
  - "Phase B 규칙 코어(표식·태세·그로기)를 붙일 때"
---

# 전투 스파이크: 플레이어 기본 전투 + 적 허수아비 + 피해 흐름

## 1. 목적
`NetSpike_SessionMovement.md`(2인 세션·이동 동기화) 위에 **"제대로 된 전투로 보이는" 최소 전투 루프**를 세운다:
Humanoid 모델이 검을 휘두르고, 검이 적에게 닿으면 피해가 들어가고, 적은 예고 동작 후 공격하며, 플레이어는 패링·회피로 대응한다.
`Combat_Player.md`의 규칙 중 **HP 피해 계산(§7.1), 스킬 입력 구조(§3), 패링 불가 공격(§3), 판정 분리(Networking/README §3)** 를 구현했고,
표식·태세·그로기·사주(§4·§5·§7.2)는 Phase B(규칙 코어)에서 붙인다. 모든 수치는 `[임시]`(§9)이며 설정 클래스에만 있다.

## 2. 조작 (DEC-009 → DEC-010으로 개정)
| 입력 | 동작 | 비고 |
|---|---|---|
| WASD | 이동 (달리기 없음) | 락온 중에는 대상을 바라본 채 스트레이프 |
| Space | 점프 | 행동 중에는 불가. [2026-11-07, DEC-051] 기력 `JumpStaminaCost`(10) 소모, 부족하면 점프 안 됨 |
| LMB 짧게 (< 0.25s) | 일반공격 3연타. **공격 중에는 입력을 받지 않고**, 후딜이 끝난 뒤 0.4s 안에 다시 누르면 다음 타 (DEC-012) | 마지막 타 = 표식 조건. 근거리 장비 |
| LMB 홀드 (근거리) | 강공격 충전 → 놓으면 발동 (1.0s 이상 = 완전 충전) | 완전 충전 = 표식 조건 |
| LMB 홀드 (원거리) | 활 당기기 → 놓으면 발사. **한조식: 홀드 시간에 따라 속도·비거리·배율** (최소 20%~100%) | 당기는 동안 이동 가능. **원거리 장비 중에는 락온 불가 — 카메라 전방으로 직접 조준**(DEC-012). 표식 조건(발화)은 Phase B |
| RMB | 패링 (0.2s 판정 창) → 성공 시 반격 자동 발동 | 패링 불가 공격이면 기력만 소모하고 그대로 맞음. 원거리 장비 중에도 가능 |
| Shift | 회피 (이동 방향, 무입력 시 뒤로) 무적 0.05~0.35s | 회피 중 LMB → 회피공격(근거리), 정밀 회피(0.25s 안) 시 표식 조건 |
| T | 락온 토글: **카메라 전방 ±60° 안 가장 가까운** 적에게 **캐릭터 방향 고정** (20m 안) | 다시 누르면 해제. 잡은 뒤 다른 적이 가까워져도 바꾸지 않음. **잡은 적이 죽으면 시야각 안 다음 가까운 적으로 자동 전환, 없으면 해제**(DEC-011). 25m 밖이면 해제. **카메라는 자유** |
| E | 줍기 (근처 2m 안 소모품·장비) | 재화는 1.5m 안에서 **자동 흡수**. 장비(활)를 주우면 무기 슬롯 2 해금 |
| R | 소모품 사용 (회복약 +40 HP [임시]) | 슬롯 1종, 최대 5개 [임시]. 행동 중이 아닐 때 |
| (키 없음) | 무기 전환은 인벤토리에서 무기 카드 클릭(2026-12-04, 1/2 디버그 키 제거) | 행동 중이 아닐 때만. 모든 피어에 동기화 |
| Esc / 클릭 | 커서 해제 / 잠금 | 디버그 패널 밖 클릭 |

입력 에셋: `Assets/InputSystem_Actions.inputactions` Player 맵 — `Attack`(LMB) `Parry`(RMB, 게임패드 LB) `Dodge`(LeftShift, B) `LockOn`(T, R3) `Previous`/`Next`(1/2 바인딩은 남아 있으나 코드가 읽지 않음). `Sprint`·`HeavyAttack` 액션은 제거.

## 3. 구조와 책임
```
Combat.Core (순수 C#)      Gameplay (네트워크 모름)                                   Networking (NGO)
 EPlayerSkill               PlayerCombatController  상태기계·기력·판정 창·적중/피격 이벤트     NetworkPlayer   소유자 Tick, 보고 RPC, HP(NetworkVariable)
 EEnemyState                PlayerMotor             이동·점프·대시·조준 회전                    NetworkEnemy    호스트 소유 HP/태세/상태, 공격 전파, 보고 처리
 EIncomingAttackResult      PlayerAnimatorDriver    파라미터·트리거(ActionSpeed로 길이 맞춤)       CombatMessages  FMeleeHitReportMessage / FIncomingAttackReportMessage
 ECombatTeam                WeaponTrace / Hurtbox   무기 마커(BladeBase→BladeTip) 캡슐 겹침, 인스턴스당 1회   NetworkAnimatorTriggerSink
 PlayerEquipment         손 소켓에 무기 프리팹 장착, 프리팹의 WeaponDefinition 노출   (EquippedSlot NetworkVariable, 소유자 쓰기)
 WeaponDefinition        무기 프리팹 컴포넌트: 종류·[임시] 수치·전략 생성·배율 답변   (호스트 배율 계산도 복제된 장비 정의 사용)
  ├ MeleeWeaponDefinition  FMeleeWeaponConfig → MeleeWeaponStrategy (탭=연타, 홀드=강공격 충전)
  └ RangedWeaponDefinition FRangedWeaponConfig + 투사체 프리팹 → RangedWeaponStrategy (누름=당김, 놓음=발사)
 IWeaponStrategy         Idle/Charging에서 공격 입력 해석 → FWeaponRequest(충전 시작 / FActionSpec 재생)
 IWeaponHost             컨트롤러가 전략에 빌려주는 서비스 (기력·인스턴스 ID·조준·투사체 발사)
 Projectile              한조식 투사체: 포물선·스피어캐스트, 발사자만 판정        (FireProjectileRpc: 다른 피어 연출 복제)
 WorldItem               월드 아이템 정의·반경·레지스트리 (재화 자동흡수/E 줍기)     NetworkWorldItem: 호스트가 거리 검증 → 인벤토리 반영 → 디스폰
                                                                                  NetworkPlayer: Currency/ConsumableCount/UnlockedWeaponMask (호스트 쓰기)
 DamageFormula              LockOnTargeting/Target  락온 선택·유지                              CombatDebugHud  임시 IMGUI (HP·기력·상태·오행·표식, 부활·적 리셋)
 CoopMarkRules/EnemyRuleState  (Phase B) 표식·태세·그로기 — 호스트 NetworkEnemy가 ServerApplyMeleeHit/ServerTickRules에서 호출
 MarkCooldownTracker/EmberTracker  플레이어별 표식 쿨타임(세션 공유) / 원거리 불씨·발화 틱               NetworkEnemy.MarkOwner (표시용), NetworkPlayer.ElementValue (오행, 소유자 쓰기)
 SajuRules/ParryRules/PostureFormula  일간→오행→주스킬·피해 보정 / 패링·회피 판정 / 태세 감소량
                            EnemyBrain              호스트 전용 결정: 추적, 공격 선택(휘두르기/잡기 교대)
                            EnemyAttackPlayback     모든 피어 재생: 예고→활성(궤적)→후딜
                            EnemyAnimatorDriver, FPlayerCombatConfig, FEnemyCombatConfig ([임시] 수치)
```
**무기 전략 (DEC-014, 2026-10-30):** 컨트롤러는 무기 종류로 분기하지 않는다. `PlayerEquipment.Equipped` → 프리팹의 `WeaponDefinition.CreateStrategy()` → 컨트롤러가 `IWeaponStrategy`를 교체(`SyncStrategy`). Idle에서는 `TickIdle`, `Charging`에서는 `TickCharge`가 `FWeaponRequest`를 돌려주고, 컨트롤러는 `BeginCharge`면 `Charging` 상태로, `BeginAction`이면 공통 액션 실행기(`BeginAction(FActionSpec)`: 윈드업→활성(궤적 창)→후딜)로 넘긴다. 반격·회피공격도 같은 `FActionSpec`을 쓴다. 락온 허용·회피공격 허용·충전 중 이동/조준 방향 보기는 전략의 속성(`bAllowsLockOn` 등)으로 묻는다. 새 무기 = `WeaponDefinition` 파생 + 전략 클래스 + 프리팹에 부착.

의존 방향은 그대로다 (Core ← Gameplay ← Networking). Gameplay가 NGO를 알지 않도록 트리거는 `IAnimatorTriggerSink`로 내보내고 Networking이 `NetworkAnimator.SetTrigger` 구현을 끼운다.

### 데이터 흐름 (Networking/README §3 판정 분리안 구현)
| 흐름 | 누가 | 무엇을 |
|---|---|---|
| 내 공격 적중 | 공격자 클라이언트 | 활성 구간에 `WeaponTrace`가 적 `Hurtbox`에 닿음 → `FMeleeHitEvent`(인스턴스 ID, 스킬, 타 번호, 표식 조건) → `NetworkPlayer.ReportMeleeHitRpc` (SendTo.Server) |
| 원거리 발사 | 발사자 클라이언트 | 홀드 비율로 속도·배율 결정 → 로컬 `Projectile`(판정 O) + `FireProjectileRpc`(다른 피어 연출용 복제, 판정 X). 적중 시 `ChargePercent`를 담아 같은 적중 보고 경로 |
| **[2026-11-04 변경, DEC-023]** 아래 줍기/사용 행의 `NetworkPlayer.ServerReceiveItem`·`UseConsumableRpc`·플레이어별 NetworkVariable은 폐기됨 → 줍기는 `NetworkWorldItem` → `PartyInventory.ServerTryAdd`(공유), 사용은 `NetworkPlayer.UseItemRpc(ItemId)`. 자세히: `Inventory_Shared.md` §14 | | |
| 아이템 줍기/흡수 | 플레이어 → 호스트 | E: `NetworkWorldItem.RequestPickupRpc`(요청자 거리 검증) / 재화: 호스트가 매 틱 거리 검사 → `NetworkPlayer.ServerReceiveItem` → NetworkVariable 갱신 → 디스폰. R: `UseConsumableRpc` → 호스트가 HP 회복 |
| 피해 반영 | 호스트 | `NetworkEnemy.ServerApplyMeleeHit`: (공격자, 인스턴스) 중복 제거 → 배율은 **호스트가 가진 설정**에서 → `DamageFormula.ComputeHpDamage` → `Health` NetworkVariable |
| 적 공격 시작 | 호스트 → 모두 | `EnemyBrain.AttackRequested` → `PlayAttackRpc(index, instanceId)` → 각 피어가 수신 시점부터 재생 (시간 보정 없음) |
| 피격·패링·회피 | 피해자 클라이언트 | 적 `WeaponTrace`가 내 `Hurtbox`에 닿음 → `PlayerCombatController.JudgeIncoming`(회피 무적 → 패링 창+패링 가능 → 피격) → 로컬 연출 즉시 → `ReportIncomingAttackRpc` |
| 결과 반영 | 호스트 | (피해자, 인스턴스) 중복 제거, 최근 16개 공격만 유효(늦은 보고 폐기) → 피격: `NetworkPlayer.ServerApplyDamage` / 패링: 적 경직 `StaggerRpc` |

보고에는 피해량이 없다. 피해량과 적 공격 데이터는 호스트 쪽 설정으로만 계산한다.

## 4. 에셋
| 에셋 | 내용 |
|---|---|
| ~~`Assets/Art/Characters/Hero/Models/SK_Hero.fbx`~~ → `Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx` | **2026-11-04 교체·삭제 (DEC-028, 개발자 지시).** 플레이어·적 모델 = UE4 마네킹(팀원 cs:15·16, Humanoid 52본, 정점 2.3만, 키 1.83m, 프리팹 스케일 1). 적은 붉은 톤 `Mannequin/Materials/M_Mannequin_Body_Enemy.mat`(M_Mannequin_Body 복사 + `M_Hero_Enemy` 색). 씬 `LV_NetSpike`에 따로 놓여 있던 `SK_Hero` 모델 인스턴스(Animator만, 참조 없음)도 제거. 옛 `T_Hero_*`·`M_Hero.mat`·`M_Hero_Enemy.mat`은 참조 없음으로 남겨 둠 |
| ~~`.../Models/A_Hero_SwordSlash.fbx`~~ | **2026-11-03 삭제 (DEC-026)**. 모든 상태가 쌍검 클립(`DualBlade/`)으로 바뀌었다 |
| `.../Textures/T_Hero_BaseColor.png`, `T_Hero_Normal.png`, `Materials/M_Hero.mat`, `M_Hero_Enemy.mat`(붉은 톤) | 이동·생성 |
| `Assets/Animation/Player/AC_Player.controller` | 파라미터 Speed, bIsGrounded, ActionSpeed, 트리거 Attack1/2/3·Heavy·Dodge·Parry·Hit·Death(= `EPlayerAnimAction` 이름, 테스트로 검증). Locomotion(블렌드 트리)·Airborne·동작 상태 (Any State → 트리거, 종료 시 Locomotion). [2026-11-03] Motion = 쌍검 클립(아래 표), Idle/Run timeScale 1로 복구 |
| `Assets/Animation/Enemy/AC_Enemy.controller` | Speed, ActionSpeed, bGroggy, 트리거 Attack0/Attack1/Hit/Death, Groggy 상태. [2026-11-03] Motion = 쌍검 클립(Idle·Run_Front·Combo_01_1·Combo_04·Hit_Body_Front·Dead_02·Stun), 루트 모션 끔. `DA_Enemy_TrainingBoss` 공격은 `Clip` 직접 참조 |
| `Assets/Prefabs/Weapons/PF_Weapon_DualBlade.prefab`, `PF_Weapon_DualBlade_OffHand.prefab`, `PF_Weapon_Bow.prefab`, `PF_Projectile_Arrow.prefab` | [2026-11-03] 쌍검(DEC-026): 오른손 = `PF_Weapon_DualBlade`(`MeleeWeaponDefinition` → `DA_Weapon_DualBlade`·`DA_AnimSet_DualBlade`·왼손 `PF_Weapon_DualBlade_OffHand`), 둘 다 `SM_Sword_DualBlade` 메시(원본 축척 1:1, 칼 길이 0.28m) + `BladeBase`(y 0.029)/`BladeTip`(y 0.256) 마커, 원점 = 손잡이 중앙. 메시 폭 분석으로 코등이·손잡이 쪽을 찾아 칼날을 +Y로 돌렸다. 활은 `Muzzle` 마커·기본 애니메이션 세트. 프리미티브 `PF_Weapon_Sword`는 삭제. 캐릭터 모델에 구워진 검과 겹쳐 보이는 것은 SK_Hero 교체 전까지의 임시 상태 |
| `Assets/Prefabs/Items/PF_Item_Currency.prefab`(엽전 10, 자동 흡수), `PF_Item_Potion.prefab`(회복약 +40), `PF_Item_Bow.prefab`(활 → 무기 슬롯 2 해금) | `WorldItem` + `NetworkWorldItem` + 트리거 구. `LV_NetSpike`에 엽전 3·회복약 1·활 1 배치. **플레이어는 검만 들고 시작**하며 활은 월드에서 E로 주워야 2번 슬롯이 열린다 |
| `Assets/Prefabs/PF_Player.prefab` | CharacterController(1.8/0.35) · NetworkObject · NetworkTransform(Owner) · NetworkAnimator(Owner, 자식 Animator 참조) · Motor · InputReader · AnimatorDriver(`DefaultAnimationSet`=DA_AnimSet_DualBlade) · CombatController · LockOnTargeting · WeaponTrace · PlayerEquipment(슬롯 0 DualBlade·1 Bow, `OffHandSocket`=LeftHand) · NetworkPlayer(`TintRenderers`·`ElementTint`=DA_ElementTint). 자식 `SK_Hero_Musa`(2026-12-09 마네킹에서 교체, Humanoid, 스케일 1, Animator `applyRootMotion=true` + `AnimatorRootMotionRelay` + `FeedbackAnimEventReceiver` + `FootWaterEmitter`) · `Hurtbox`(트리거 캡슐). 머리 위 `TeamMarker`는 삭제하고 옷 색을 사주 오행으로 물들여 구분한다 — 쥐는 값·색 규칙은 `Player_MusaModel.md` (DEC-173) |
| `Assets/Prefabs/PF_Enemy.prefab` | CharacterController · NetworkObject · NetworkTransform(**Server**) · NetworkAnimator(Server) · EnemyAnimatorDriver · WeaponTrace(Enemy) · EnemyAttackPlayback · EnemyBrain · LockOnTarget · NetworkEnemy. 자식 `SK_Mannequin`(M_Mannequin_Body_Enemy, 루트 모션 끔) · `Hurtbox` |
| `Assets/Scenes/LV_NetSpike.unity` | `PF_Enemy` 인씬 배치 (0, 0.05, 8), `CombatDebugHud` 추가. `DefaultNetworkPrefabs`에 PF_Enemy 등록 |

### 애니메이션 클립 상태 (2026-11-03 갱신, DEC-025·026)
플레이어·적 상태가 모두 **쌍검 세트**(`Assets/Art/Animation/Hero/Clips/DualBlade/`)를 쓴다. 클립 길이 보정과 루트 모션은 `Assets/Data/Combat/DA_AnimSet_DualBlade.asset`(`PlayerAnimationSetData`)이 정한다. 컨트롤러 상태 Motion과 세트 클립이 같은지는 `AnimationSetDataTests`가 검사한다.

| 상태 (트리거) | 클립 (`A_Hero_DualBlade_` 생략) | 루트 모션 (세트 데이터) |
|---|---|---|
| Locomotion (Speed 0→1) | Idle → Run_Front | 제자리 클립 |
| Airborne | Jump | 해당 없음 (코드 점프) |
| Attack1 / Attack2 / Attack3 | Combo_01_1 / _2 / _3 | 켬 ×1 |
| Heavy | Combo_04 | 켬 ×1 |
| Dodge | Roll_Front | 켬 ×0.74 (클립 4.07m → DodgeDistance 3m 근사) |
| Parry | Defence_01 | 켬 ×1 (0.01m) |
| Hit | Hit_Body_Front | 끔 |
| Death | Dead_02 | 끔 |

반격(Counter)은 Attack3, 회피공격은 Attack1 동작을 재사용한다(별도 트리거 없음). 락온 스트레이프·방향별 구르기·패링→카운터 합성 클립은 아직 연결하지 않았다(§8).

VARCO 플로우 `09c5103c…`의 생성 클립 10개(`A_Hero_Idle` 등)는 쌍검 세트로 대체되어 더 이상 받지 않아도 된다.

**쌍검 애니메이션 세트 (2026-11-03 추가, 아트 담당 요청, UVCS cs:14 체크인):** 언리얼 `Orientalism Dual Blade Anim Set`을 위 규칙에 맞춰 넣었다. 같은 날 위 표대로 AC_Player/AC_Enemy에 연결했다(DEC-026).
- 위치: `Assets/Art/Animation/Hero/Clips/DualBlade/{Locomotion,Attack,Defence,ParryCounter,Dodge,HitReact,Down,Death,Equip,Pose}/A_Hero_DualBlade_<동작>` — FBX 119(메시 없는 애니 전용, 개당 약 0.6MB, 합계 약 75MB) + 패링→카운터 합성 `.anim` 9. 클립 이름 = 파일 이름.
- 임포트: Humanoid, `avatarSetup=CopyFromOther` → 공용 아바타 `DualBlade/AV_DualBlade_Humanoid.asset`(UE4 마네킹 리그 기준). [2026-11-04] 같은 리그인 SK_Mannequin 아바타로 재생된다(리타겟 오차 없음).
- 루트: 루프 이동(Idle·Strafe·Run_Front·LieDown_Idle·Stun·Pose) = 제자리, 그 외 = XZ 루트 모션(회전·높이는 포즈에 굽힘). 루트 이동 사용은 DEC-025(상태별 선택)으로 결정됐다.
- 무기: `Assets/Art/Weapons/Sword/SM_Sword_DualBlade.fbx`, `Materials/M_Sword_DualBlade.mat`(URP Lit), `Textures/T_Sword_DualBlade_D.tga`. `PF_Weapon_DualBlade`(+`_OffHand`)로 연결(DEC-026). 2026-11-03 블렌더로 재출력(`.meta`·GUID 유지): 언리얼에서 3배로 키워 쓰던 메시라 3배를 굽고, **칼날 +Y·손잡이 중앙 원점·루트 회전 0** (`/hero-asset-swap` 4단계 기준). 길이 0.84m, 칼날 시작 y≈0.12(`BladeBase`), 칼끝 y≈0.77(`BladeTip`), 휘어진 도라 칼끝이 x≈-0.09로 치우침, 칼날 면의 법선은 ±Z(코등이 포함 최대 두께 3cm). 배치 검사로 확인.
- 검 없는 테스트 캐릭터 (2026-11-03 추가, 개발팀 요청 — `SK_Hero`는 검이 메시에 붙어 있어 새 검과 겹침): `Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx`(UE4 마네킹, Humanoid `CreateFromThisModel` — 쌍검 클립의 원본 리그라 리타겟 오차 없음), `Materials/M_Mannequin_Body`·`M_Mannequin_ChestLogo`(URP Lit), `Textures/T_Mannequin_N`·`_AO`·`_Logo_N`. 언리얼 원본 FBX는 루트에 축 변환(X 270°)이 남아 헷갈려서, 블렌더에서 Y-up·미터 단위로 다시 내보내 교체했다(2026-11-03, `.meta`·GUID 유지, 아바타 재생성 52본). 이제 루트 회전 0·크기 1(키 1.83m)로 그대로 서고, 쌍검 Idle·Combo 재생 중에도 서 있음·발 바닥 0m를 배치 검사로 확인했다. 계층: `root`(본) + `SK_Mannequin`(메시). 손 본 축은 언리얼 리그 그대로라 `HandLocalBladeAxis`는 이 모델 기준으로 다시 뽑아야 한다. **Epic 콘텐츠라 라이선스 미확인**(`RISKS.md` R-001) — 테스트용, 출시 전 교체 전제.
- 전체 목록(클립 128개 이름·길이·루트·이동량, 상태별 후보): [`Hero_DualBlade_Clips.md`](Hero_DualBlade_Clips.md). 원본·영상: 노션 "Orientalism Dual Blade 애니메이션 리스트"(파일 이름 동일).
- 검증(배치 모드, Play 없음): 아바타 valid·human PASS, 클립 128/128 Humanoid·이름 일치 PASS, 무기 머티리얼·텍스처 PASS, SK_Hero에 4개 클립 샘플링(NaN 없음, 손·발 이동 정상) PASS. 리타겟 경고는 본 위치 오차 1~3mm 수준(정상). Game View 재생은 NOT RUN.

**궁수(Archer) 애니메이션 세트 (2026-11-04 추가, 아트 담당 요청):** 언리얼 `Frank RPG Archer`(UE5.8에서 루트모션 버전으로 내보냄)를 위 규칙에 맞춰 넣었다. 코드·프리팹·컨트롤러 변경 없음(아직 어느 상태에도 연결 안 함). Epic 마네킹 버전(`SK_Frank_Archer_Mannequin`)은 의도적으로 제외.
- 위치: `Assets/Art/Animation/Hero/Clips/Archer/{Locomotion 27, Attack 24, Dodge 4, HitReact 4, Down 3, Defence 2, Equip 2, Death 1}/A_Hero_Archer_<동작>.fbx` — 67개(메시 없는 애니 전용, 합계 약 69MB). 클립 이름 = 파일 이름. 원본 이름↔새 이름 표는 아트 담당 로컬 `rename_map.txt`(`분류|원본|새이름`).
- 캐릭터: `Assets/Art/Characters/Archer/Models/SK_Archer.fbx`(Humanoid `CreateFromThisModel`, 키 1.81m, 루트 회전 0) — 메시를 머티리얼별로 3개로 나눔: `SK_Archer_Body`(몸·얼굴·부속), **`SK_Archer_Bow`(활·화살통, 따로 끄고 켤 수 있음)**, `SK_Archer_ArrowFX`(화살 발광). 머티리얼 `Assets/Art/Characters/Archer/Materials/M_Archer_{Body,BodyParts,Face,Bow,ArrowFX}.mat`(URP Lit, 원본이 단색이라 색만 지정). 계층: `root`(본) + 메시 3개.
- 축 처리: 언리얼 원본은 축 변환·cm 스케일(0.01)이 `root`(아마추어) 쪽에 키로 들어 있어, 그대로 쓰면 Humanoid 몸 높이가 틀어졌다(원래 루트 기준이면 대기에서 발이 ~20cm 뜸, 무게중심 기준이면 ~1m 가라앉음). 그래서 모델과 애니메이션 **둘 다 블렌더 4.4로 Y-up·미터 단위로 다시 내보냈다**(스케일 적용 + 뼈 이동 키도 0.01배, 루트 이동 키는 유지, `.meta`·GUID 유지). 변환 전후 골반·발·머리·왼손 위치 오차 0(67/67).
- 임포트: Humanoid, `CopyFromOther` → 공용 아바타 `Archer/AV_Archer_Humanoid.asset`(Y-up `SK_Archer` 아바타로 내용 교체, GUID 유지). **`preserveHierarchy=true` 필수** — 애니 FBX는 최상위 노드가 `root` 하나뿐이라 끄면 유니티가 접어 버려 아바타 계층(`root/pelvis`)과 안 맞고 클립이 0개가 된다.
- 마스크: `Assets/Art/Animation/Hero/Masks/AM_Archer_WithProps.mask`(99개 트랜스폼 전부 켬, Y-up 계층으로 재생성) — 활(`Bow_Root`)·활시위·화살·화살통·머리카락 같은 비인간 뼈 곡선을 살린다. 이게 없으면 활이 손에서 1.25m 떨어져 뜬다.
- 루트: 쌍검과 같은 정책 — `keepOriginal*`=true, 회전·높이는 포즈에 굽힘(`lockRootRotation`·`lockRootHeightY`). 이름에 Idle/Walk/Run/Knockdown_Loop/Guard가 있고 Jump/Step이 아니면 루프+제자리(`lockRootPositionXZ`), 그 외는 XZ 루트 모션.
- 검증(열린 에디터에서 MCP로 샘플링, Play 없음): 클립 67/67 Humanoid·이름 일치·가져오기 에러 0, 67/67에 활 곡선 PASS. 원본(블렌더) 대비 `SK_Archer` 값 — Idle 골반 0.912/0.912, 발끝 0.050/0.051 · Walk 골반 0.975/0.975 · Evade_F 10프레임 골반 0.256/0.255(몸이 내려감) · Draw 골반 0.958/0.958, 활↔왼손 0.104·0.059·0.326 원본과 동일 PASS. `SK_Hero`(원래 키가 작은 모델, 골반 0.53)에도 비례로 적용(발 바닥 ≈0.01, 구르기 때 골반 0.49→0.14) PASS. Game View 재생은 NOT RUN.
- **라이선스 미확인**(`RISKS.md` R-001).
- [2026-11-06 추가] DEC-044: **상하체 분리·방향별 이동.** AC_Player에 `UpperBody` 레이어(마스크 `AM_Player_UpperBody`)와 `Charge` 상태(재생 위치 = `ChargeTime`)를 넣고, Locomotion을 2D 블렌드(`MoveX`·`MoveY`, 걷기 4·달리기 8방향)로 바꿨다. 충전 자세는 `DA_AnimSet_*`의 Charge 항목(클립·시작·끝 위치)이 정하고, 비어 있으면 상체 레이어를 켜지 않는다. 활은 `Combo01_01` 0~0.31(당기기 끝). 쌍검은 충전 자세 없음, 이동은 쌍검 스트레이프 클립. 알려진 한계: 발사(Attack1)는 `Combo01_01`을 처음부터 다시 재생하므로 당긴 자세 → 0.08초 재당김 → 발사로 보일 수 있다(발사 시작 위치 데이터화는 미결). 마스크에 Body(허리)를 켜 두어 상체가 비틀리며, 뛸 때 다리가 같이 돌아가 보이면 마스크에서 Body를 끈다.
- [2026-11-06 변경] DEC-045: DEC-044의 결함 수정. 상체 레이어는 평소 가중치 0이고 충전 중에만 드라이버가 1로 섞는다(빈 상태·`bIsCharging` 삭제). 충전 자세는 시작·끝만 `NetworkPlayer.ChargePoseSync`로 보내고 각 피어가 진행한다(`ChargeTime`은 NetworkAnimator 동기화 제외). 옆·뒷걸음 블렌드는 락온·조준 중에만, 걷기 링 삭제. 활은 `FWeaponSlot.MainHand = Left`(왼손)로 장착.
- [2026-11-06 변경] DEC-046: 쌍검 달리기 클립 8개 Bake Into Pose(XZ) 해제(루프 튐), 활 충전 척추 조준 보정, 활 = `PF_Weapon_Bow_Archer`(아처 스킨 메시, 클립이 Bow_Root를 직접 움직임, `WeaponDefinition.AnimatedBones`), 시위 `BowString`. 충전 동기화 전·후: 메시지 36 → 11, 페이로드 397 → 155 B (충전 1회, `ChargeSyncBandwidthBenchmarkTests`).
- [2026-11-06 변경] DEC-047: 패링은 전방 `ParryFrontArcDegrees`(기본 60°) 안 공격만. 활 `BowRig`: 크기 0.6배, 시위는 손이 시위를 넘어 당길 때부터 V자로 휨, 당김 깊이만큼 날개 본 추가 굽힘(최대 20°). 줍기 아이템 활 교체.
- [2026-11-07 변경] DEC-048: 활 당기기 = 오른팔 2본 IK(`TwoBoneIK`). 충전 0~40%: 클립이 활을 들어 올리고 손은 일자 시위의 오늬 점으로, 40~100%: 활 고정·손이 얼굴 옆 고정점까지 당겨 시위 V자·날개 휨(당김 깊이로만). 데이터: `BowRig`(GrabPortion·NockHeightOffset·AnchorBone/Offset·DrawCurve·bIgnoreClipLimbBend), `FChargeAnimation.PoseCompleteRatio`.
- [2026-11-06 추가] DEC-043: **활 무기에 연결함.** `AC_Player_Bow.overrideController`(AC_Player 기반, 상태 11개 클립 전부 궁수 클립) + `DA_AnimSet_Bow` → `PF_Weapon_Bow.AnimationSetData`. 상태별 클립: Locomotion `Idle`/`Run01`, Airborne `Jump_ZeroHeight`, Attack1(발사·회피공격) `Combo01_01`, Attack2 `Combo01_02`(활은 안 씀), Attack3(반격) `Combo01_03`(루트 ×1·적 앞 정지), Heavy `Combo04_01`(활은 안 씀), Dodge `Evade_F`(루트 ×0.92), Parry `Block`, Hit `Hit01`, Death `Die`. 주의: ① 궁수 클립은 **왼손에 활**을 드는데 `PF_Weapon_Bow`는 지금 오른손(주 무기 소켓)에 붙는다 — 손 위치가 어긋나 보일 수 있다(Play 확인 필요). ② AC_Player에 조준(당기기 유지) 상태가 없어 충전 중에는 Locomotion이 재생된다. 조준 자세를 넣으려면 상태·트리거(`EPlayerAnimAction`)·NetworkAnimator 파라미터 추가가 필요하다(미결).
**검(Sword Animations) 세트 — 일반몹 금군(Mob01)용 (2026-11-17 추가, 아트 담당 요청):** 언리얼 `Sword_Animations`(몬스터 기획안 4-1의 Sword Animations Pack, Studio9CG — 원본은 아트 담당 언리얼 프로젝트 `notsleep`)에서 **몬스터 기획안 4-3·4-7(Mob01)에 쓰는 클립만** 골라 넣었다. 코드·프리팹·컨트롤러 변경 없음(아직 어느 상태에도 연결 안 함).
- 위치: `Assets/Art/Animation/Mob_01/Clips/Sword/{Attack 13, Locomotion 16, Defence 5, HitReact 14, Death 4, Equip 1, ParryCounter 1}/A_Hero_Sword_<동작>.fbx` — 56개(메시 없는 애니 전용, 합계 약 50MB; [2026-11-17 추가] 걷기 7개 — 전투 옆걸음 `Walk_Combat_Loop_F_L_90·F_R_90`, 뒷걸음 `Walk_Combat_Loop_B_180`, 가드 걸음 `Walk_Block_Loop_F_0·B_180·F_L_90·F_R_90`(기획에 없던 동작, 개발 요청 대비). 설정은 `Walk_Combat_Loop_F_0`과 동일(루프·제자리), 골반 높이가 블렌더 원본과 5mm 이내; [2026-11-17 추가] 피격 17개(공중 피격 제외: `Hit_F·B·L·R`, `Hit_Combat_L·R`, `Hit_Large_*` 8방향·전투, 사망 `Hit_Death`·`Hit_Large_Death`·`Hit_Large_Combat_Death`) — 설정은 `Hit_Combat_F`·`Hit_Combat_Death`와 동일, 시작·끝 골반 높이가 블렌더 원본과 같음; [2026-11-17 추가] `ParryCounter/A_Hero_Sword_Parry_Counter_Attack` — 이 팩의 유일한 패링 반격 클립, 1.85초·60fps, 루트 XZ 이동, 설정은 같은 세트 공격 클립과 동일, SK_Mannequin 샘플링 골반 높이가 블렌더 원본과 1mm 이내). 클립 이름 = 파일 이름(원본 이름에서 `_Seq`·`_RM` 제거).
- 기획 대응(후보, 최종 선택은 아트·기획): A01 기본 베기 = `Combo_Attack_01_01`/`03_01`/`04_01` 중 / A02 = `Combo_Attack_Wave_05_01~03`(+`_All`, 3타까지라 4타 제외) / A03 = `Combo_Attack_02_01~03`(+`_All`) / **A04 돌진 베기 = `Run_Attack_01`**(오른손이 0.86m 아래로 안 내려감, 루트 이동 5.0m) / **A05 돌진 내려찍기 = `Run_Attack_02`**(오른손이 0.60초에 0.20m까지 내려감, 이동 3.9m) — 둘 다 기획의 최대 6m 이내 / Guard = `Block_Start`·`Block_Loop`·`Block_End`·`Block_Hit`, GuardBreak = `Block_Hit_Break`(1.02초 → 기획 0.8초로 속도 조정 필요) / Hit = `Hit_Combat_F`·`_B`(0.85초) / Flinch = 별도 클립 없음(Hit 클립을 상체 마스크로 겹치는 방안) / Death = `Hit_Combat_Death` / Idle·Idle_Combat / Walk(정찰) = `Walk_Loop_F_0` / Run(추적) = `Run_Combat_Loop_F_0` / Alert(칼 고쳐 쥠) = `Idle_To_Idle_Combat` / R04 돌아서기 = `Turn_Combat_90_L/R`·`180_L/R`. **팩에 없음**: Bow(동시 절 국궁-배-흥-평신), BackstabDeath(후보: 팩의 처형당하는 쪽 `Execution_Target_01~03`, 아직 안 넣음).
- 제외: 나머지 약 360개(공중 피격·공중 콤보·처형·구르기·회피·점프·8방향 걷기/달리기 등)와 같은 동작의 제자리(IP) 중복 153개. 변환본 전체(420개)는 아트 담당 로컬 `G:\Backup_pj\UE_Export\Sword_Animations\anim_yup\` + 이름 표 `D:\Work\Unity\UE_Import_Test\Captures\sword_fix\rename_map.txt`(`분류|원본|새이름`)에 있어 필요하면 같은 설정으로 추가하면 된다. [2026-11-17 변경, 아트 담당 요청] 데모 검 메시는 테스트용으로 넣음: `Assets/Art/Weapons/Sword/SM_Sword_Long.fbx`(길이 1.96m, 손잡이 중앙 원점·칼날 +Y·루트 회전 0 — 쌍검 검과 같은 규칙, 임포트 설정도 `SM_Sword_DualBlade`와 동일) + `Materials/M_Sword_Long.mat`(URP Lit 회색 금속, 원본에 텍스처 없음). 기획 환도(75cm)보다 훨씬 길어 최종 무기는 아님.
- [2026-11-17 추가] 검 붙이는 위치(소켓): 원본 팩 스켈레톤에는 표준 마네킹에 없는 `weapon_r`(hand_r 자식, 검이 붙는 뼈)·`sword_holder`(pelvis 자식, 칼집) 뼈가 있고 클립이 이 뼈를 움직인다. 프로젝트 `SK_Mannequin`에는 두 뼈가 없어서 아래 고정 오프셋으로 대신한다(유니티 로컬 좌표, `SM_Sword_Long`의 원점 = 손잡이 중앙 기준).
  - 손에 든 상태: 부모 `hand_r`(RightHand), 위치 `(0.1131, -0.0470, -0.0709)`, 회전 `(270.31, 179.88, 0.12)`(쿼터니언 `(0, 0.7090, 0.7052, 0)`). 원본 검(`weapon_r`에 붙인 UE 메시)과 꼭짓점 평균 2mm 차이, `SK_Mannequin` 휴머노이드로 `Idle_Combat`·`Combo_Attack_02_All` 재생 시 원본 대비 칼끝 최대 1.1cm·손잡이 최대 5mm 차이.
  - 칼집 상태: 부모 `pelvis`(Hips), 위치 `(-0.1611, -0.2506, -0.1562)`, 회전 `(2.13, 192.63, 21.75)`. `Idle` 기준 원본 대비 칼끝 최대 4mm. 칼이 등 뒤에 비스듬히 걸림(손잡이 높이 약 1.15m).
  - 클립별: 손에 든 상태 43개, 칼집 상태 12개(`Idle`, `Walk_Loop_F_0`, 비전투 피격 `Hit_F·B·L·R`, `Hit_Large_F·B·L·R`, `Hit_Death`, `Hit_Large_Death`), `Idle_To_Idle_Combat`은 0.82초에 칼집→손. 칼집 오프셋은 `Idle`에서만 검증(다른 칼집 클립은 같은 `sword_holder` 기준이라 같을 것으로 추정, 미검증).
  - 프리팹·컨트롤러 연결과 칼집↔손 전환(애니메이션 이벤트 등)은 개발 담당. 데모 캐릭터는 Epic UE4 마네킹이라 제외(프로젝트에 이미 `SK_Mannequin` 있음).
- 리그: UE4 마네킹 스켈레톤 = 지금 게임 캐릭터 `SK_Mannequin`과 같은 리그. 궁수와 같은 방식으로 **블렌더 4.4에서 Y-up·미터로 재출력**(cm 스케일 적용 + 뼈 이동 키 0.01배, 루트 이동 키 유지, 변환 전후 골반·발·머리·오른손 오차 0, 420/420). 돌아서기·빠른 달리기 시작 등 25개는 루트 회전 키가 있어 회전 키를 그대로 살렸다.
- 임포트: Humanoid, `CopyFromOther` → 공용 아바타 `Sword/AV_Sword_Humanoid.asset`(Y-up `SK_Mannequin` 아바타 복사, 52본). 쌍검 `AV_DualBlade_Humanoid`는 언리얼 원본 축(루트 X 270°) 기준이라 재사용하지 않았고, 출시 전 교체 예정인 `SK_Mannequin.fbx`에 직접 묶이지 않게 따로 뒀다. `preserveHierarchy=true`, 머티리얼 가져오기 끔. 마스크 없음(무기·소품 뼈 없음).
- 루트: `keepOriginal*`=true, 높이는 포즈에 굽힘. 이름에 `_Loop`가 있거나 Idle/Idle_Combat이면 루프+제자리(XZ 굽힘), 그 외는 XZ 루트 모션. 회전은 포즈에 굽히되 **`Turn` 클립만 회전을 루트 모션으로**(90°/180° 그대로 나옴).
- 검증(열린 에디터에서 MCP로 `SK_Mannequin`에 PlayableGraph 샘플링, Play 없음): 클립 31/31 Humanoid·아바타·이름 일치 PASS, 아바타 valid PASS. 블렌더 원본 대비 같은 프레임 골반·발 높이 — Idle 골반 0.932/0.932·발 0.029/0.029, Combo_Attack_01_01 10프레임 골반 0.866/0.867·발 0.413/0.414, Run_Attack_02 0.374/0.374, Hit_Combat_Death 마지막 0.136/0.136, Block_Loop 0.737/0.737 등 오차 ≤5mm PASS. Turn 루트 회전 −90.5°/180.4° PASS. Game View 재생·적 프리팹 연결은 NOT RUN.
- **라이선스 미확인**(`RISKS.md` R-001 ④).
- 폴더 구조: [2026-11-17 변경, 아트 담당 요청] 애니메이션 세트를 `Art/Characters/Hero/Models/<세트>/`에서 기존 아트 규칙(`Assets/Art/Animation/README.md`, cs:25)의 **`Assets/Art/Animation/<대상>/Clips/<세트>/<분류>/`**로 옮겼다 — 쌍검·궁수 = `Hero/Clips/DualBlade`·`Hero/Clips/Archer`, 검(금군) = `Mob_01/Clips/Sword`, 궁수 마스크 = `Hero/Masks/AM_Archer_WithProps.mask`, 아바타 `AV_*`는 각 세트 폴더. 에디터 안 `AssetDatabase.MoveAsset`이라 GUID 유지. 캐릭터 메시는 그대로 `Art/Characters/<캐릭터>/`. 파일·클립 이름(`A_Hero_<세트>_*`)은 README 이름 규칙(`A_<대상>_<동작>`)과 다르지만 클립 이름 비교 테스트·참조 보호를 위해 바꾸지 않았다(미결). 이동 전후 클립 참조 수 동일(AC_Player 21·AC_Player_Bow 39·AC_Enemy 7·DA_AnimSet_Bow/DualBlade 각 10·DA_Enemy_MiniBoss01/TrainingBoss 각 2, 끊긴 참조 0), 궁수 클립 마스크 연결 67/67, EditMode 478/478 PASS. 새 세트도 이 규칙으로 넣는다.

## 5. 설계 근거·주의
- **활 전투 확장 (DEC-033, 2026-11-04):** ① 당기는 중 회피·패링은 `PlayerCombatController.TickCharge`가 전략의 `bCanDodgeWhileCharging`/`bCanParryWhileCharging`(활 데이터 true, 근거리 false)을 보고 받아들이며, `Strategy.CancelPending()`으로 충전을 버린다(다음 공격은 처음부터 당김, 이미 쓴 활 기력은 돌려주지 않음). ② 활 반격 배율은 `RangedWeaponDefinition`이 답한다(0.8). `NetworkEnemy.ResolveMotionMultiplier`는 이제 무기 정의를 먼저 묻고, 근거리 정의는 반격·회피공격에 false라 검 반격(1.2)은 이전과 같다. 활로 때리는 판정은 활 프리팹에 칼날 마커가 없어 기존 손 + 정면 1.1m 근사 캡슐. ③ 흔들림: `RangedWeaponStrategy.TryGetAimSway` → `NetworkPlayer` → `ThirdPersonFollowCamera.SetAiming(aim, 진폭, 주파수)`. 카메라는 진폭을 부드럽게 따라가며 펄린 노이즈를 피치·요에 더하고(입력 각에는 누적하지 않음), 조준 지점 레이가 카메라 정면이므로 실제 발사 방향이 흔들린다. ④ 발사 계산은 `ComputeLaunch` 하나로 묶었다. ~~낙차 예측 조준선(`ProjectileTrajectory`, `TryGetLaunchPreview`)~~은 DEC-035로 제거 — 조준선은 화면 중앙 점 하나. ⑤ 투사체는 원래부터 중력 포물선(즉시 판정 레이 아님). 지형에 맞으면 `Projectile.StickSeconds`(3초) 동안 꽂힌 채 남는다(적에 맞으면 즉시 사라짐). ⑥ 화살 모델: VARCO 플로우 `09c5103c…` 노드 `ed27dd53…`(이미지) → `b15f7b05…`(Generate3D, task `1eada330-9317-4df2-ba93-718d8a38b12b`, 3000tri) → `Assets/Art/Weapons/Bow/SM_Arrow_Hwasal.fbx` + `Textures/base_color·normal` + `Materials/M_Arrow_Hwasal`. `PF_Projectile_Arrow`의 원기둥을 이 메시로 교체(촉 −Y→+Z, 0.8m, 촉 끝 원점). ⑦ 활시위 소리: `EFeedbackCue.BowDraw`, `PlayerFeedbackPlayer`가 충전 진입 시 `Combat.ActiveChargeCue` 재생·충전 이탈 시 `StopCue`(정지는 로컬만, 다른 피어는 짧은 소리를 끝까지). 클립은 비어 있음.
- **줍기 강조 [임시] (DEC-034, 2026-11-04):** `NetworkPlayer`(소유자)가 `NearbyPickup`이 바뀔 때마다 이전 아이템 강조를 끄고 새 아이템에 `PickupHighlight`를 붙여 켠다. 껍데기 테두리 방식이라 오목한 메시는 테두리가 고르지 않을 수 있다(정식 이펙트로 교체 전제).
- **활 조준 — 어깨 너머 줌 (DEC-032, 2026-11-04):** 활을 든 채 좌클릭을 누르고 있으면(충전) `PlayerCombatController.bIsAiming`이 켜지고, 소유자 `NetworkPlayer`가 매 프레임 `ThirdPersonFollowCamera.SetAiming`으로 카메라를 조준 시점(거리 1.8m·오른쪽 어깨 0.55m·FOV 40·감도 ×0.6)으로 섞는다. 조준 중에는 피치 범위가 넓어지고(−60~60°) 카메라 추적 지연이 줄어 조준선이 흔들리지 않는다. 발사 방향은 카메라 정면이 아니라 **활 위치 → 조준 지점**(`ThirdPersonFollowCamera.TryGetAimPoint`: 화면 중앙 레이가 처음 닿는 곳, 자기 몸·카메라와 캐릭터 사이 물체·피격 영역이 아닌 트리거는 무시)이라 어깨 너머 시점에서도 조준선과 착탄점이 맞는다(중력 낙하는 그대로, 먼 거리에서는 조준선보다 아래로 떨어짐). 캐릭터는 기존대로 조준 방향(카메라 yaw)을 보고 당기며 이동할 수 있다. 조준 시점·조준선은 로컬 전용이고 발사·적중·복제는 기존 경로 그대로. 카메라 수치는 `Assets/Data/Camera/DA_PlayerCamera.asset`(일반 시점 값은 이전 씬 값과 동일). **알려진 문제:** 활 전용 애니메이션 세트가 없어 발사 뒤 RangedRelease에서 쌍검 1타 동작·루트 이동이 재생된다(활 세트 추가 시 해결).
- **정면은 정지, 사선만 슬라이드 (DEC-031, 2026-11-04):** DEC-030의 벽 슬라이드만으로는 공격 클립의 작은 옆 성분 때문에 연타 중 적 둘레를 돌았다(시나리오 20 FAIL 2회째). `RootMotionLimiter.LimitTowardTarget`은 이동 방향과 적 방향 사이 각이 `RootMotionHeadOnAngle`(DA_PlayerCombat, 30°) 이내면 이동량 **전체**를 줄여 정지 거리(0.9m)에서 멈추고(옆 성분도 0), 그보다 비스듬하면 적 방향 성분만 덜어 비껴 지나간다. 공격·패링·회피 모두 같은 규칙(동작 데이터 `bStopAtTarget`).
- **적 앞 정지 → 벽 슬라이드 + 회피 포함 (DEC-030, 2026-11-04):** 개발자 지시로 ① 회피도 적에 막히게(`DA_AnimSet_DualBlade` Dodge `bStopAtTarget=true`), ② 정지 방식을 "이동량 전체 축소(그 자리 정지)"에서 **벽 슬라이드**(`RootMotionLimiter.SlideAroundTarget`: 정지 거리 안으로 들어가는 적 방향 성분만 덜고 옆 성분 유지 → 사선이면 비껴 지나감)로 바꿨다. 원뿔 반각 값(`RootMotionStopHalfAngle`)은 없앴다(벽은 모든 방향에서 막음). 회피는 방향을 `DodgeDirection`으로 바꾼 **뒤** 정지를 적용하도록 순서를 고쳤다(이전 순서는 정지 결과를 덮어써 회피에 효과가 없었다). **알려진 문제(시나리오 20 FAIL 2회째):** 공격 클립 루트 이동에 옆 성분이 조금 섞여 있어, 락온 없이 적에 붙어 연타하면 벽을 따라 적 둘레를 돈다(1타 뒤 적 각도 0°→−20°, 2타 뒤 −103°, 거리 0.90 유지) → 적이 옆·뒤로 가면 이후 공격은 허공으로 전진. 대응은 개발자 결정 대기(§8).
- **정지 대상 탐색 방식 검토 → 물리 쿼리 유지 (DEC-040, 2026-11-04, 롤백):** `LimitRootMotionNearTargets`의 `Physics.OverlapSphereNonAlloc`(마스크 `~0`, 트리거 포함 → `TryGetComponent<Hurtbox>`로 거름)을 ① 활성 `Hurtbox` 진영별 레지스트리 평면 순회(A안)와 ② 균일 격자(B안, 셀 2m·3×3 질의, 테스트 전용 프로토타입)로 바꾸는 안을 구현·측정한 뒤 **개발자 결정으로 롤백**했다. 코드는 체크인된 상태와 동일(주석 2줄만 추가), 레지스트리·테스트·벤치마크 파일은 삭제(체크인된 적 없음). **측정(EditMode 벤치마크, Ryzen 5 7500F, 호출 2만 회 평균, 반경 1.5m 안 적 3·동료 1·자기 2·비대상 트리거 3·바닥 1, 세 방식 찾은 대상 수 동일 3/3, GC 모두 0B, 단위 µs/호출):**
  | 적 수 | 현행 OverlapSphere | A 레지스트리 순회 | B 격자 질의만 | B 격자+밀어넣기 갱신 | B 격자+끌어오기 갱신 |
  |---|---|---|---|---|---|
  | 3 | 1.87 | 0.33 | 0.40 | 0.59 | 0.76 |
  | 10 | 2.03 | 0.71 | 0.40 | 0.84 | 1.25 |
  | 30 | 2.31 | 1.82 | 0.52 | 1.79 | 2.71 |
  | 40 | 1.89 | 2.51 | 0.47 | 1.99 | 3.37 |
  | 100 | 1.88 | 5.85 | 0.66 | 4.48 | 7.84 |

  해석: A는 항목당 약 0.057µs(대부분 `Transform.position` 네이티브 호출)가 쌓여 30~40개에서 물리 쿼리와 교차한다. B는 질의만은 수에 무관하지만 움직이는 적의 셀 갱신이 O(N)이라, 질의자가 플레이어 1명뿐인 지금 구조에서는 30개에서 A와 같고 40개에서 0.5µs 앞서는 정도이며 100개에서도 물리 쿼리보다 느리다(끌어오기 갱신은 모든 구간에서 A보다 느림). 호출이 프레임당 1회라 어느 쪽이든 프레임 예산의 0.05% 이하. **다시 검토할 조건:** 질의자가 많아질 때(적마다 주변 탐색, 소프트 타기팅 등 한 프레임에 질의 수십 회) — 그때는 격자 + 엔티티에 셀 인덱스를 직접 저장하는 밀어넣기 갱신으로 구현한다. (이전 기록: 에디터 Play 측정 1.9µs vs 목록 3개 0.18µs.)
- **루트 모션 적 앞 정지 (DEC-029, 2026-11-04):** 동작 데이터 `FActionAnimation.bStopAtTarget`이 켜진 루트 이동(쌍검: Attack1~3·Heavy·Parry 켬, Dodge 끔 — 회피는 적을 지나 빠져나갈 수 있어야 함)은 매 프레임 `PlayerCombatController.LimitRootMotionNearTargets`가 주변 다른 진영 `Hurtbox`를 `OverlapSphereNonAlloc`(버퍼 16, 할당 없음)으로 찾고, 순수 함수 `RootMotionLimiter.ClampTowardTarget`으로 이동량을 줄인다. 이동 방향 원뿔(반각 60°) 안의 대상과 수평 중심 거리가 `RootMotionStopDistance`(0.9m)보다 가까워지지 않게 **방향은 유지하고 크기만** 줄이므로, 정지 거리에 닿은 뒤에는 옆으로 미끄러져 지나치지 않는다(시나리오 20 FAIL 원인 제거). 수치는 `DA_PlayerCombat`(`RootMotionStopDistance`·`RootMotionStopHalfAngle`·`RootMotionStopSearchMargin`). 거리 0.9m는 양쪽 캡슐 반경 합 0.7m + 여유이며, 칼 길이 0.84m로 이 거리에서 닿는다(10 시나리오는 1.3m에서 적중).
- **마네킹 장착 축 (2026-11-04, DEC-028):** 손 축을 클립 자세에서 역산하던 방식 대신 **손가락 본으로 계산**한다(리그가 바뀌어도 같은 방법). 손잡이 축 = 새끼 첫마디 → 검지 첫마디(`HumanBodyBones.*LittleProximal → *IndexProximal`, 칼날은 검지 쪽), 날 방향 = 팔뚝 연장(앞), 손잡이 중심 = 손목→손가락 마디 중점의 75%. 결과(바인드 자세 기준): 오른손 `HandLocalBladeAxis=(0.274,0.071,0.959)`, `LocalEulerOffset=(0,17.3,0)`, `LocalPositionOffset=(0.082,0.013,0.018)` / 왼손 `(-0.274,-0.071,-0.959)`, `(0,194.6,0)`, `(0.082,0.013,-0.018)`. 활 슬롯도 같은 값. 옛 SK_Hero 값 `(-0.043,-0.290,-0.956)`은 폐기. `PlayerEquipment.Mount`는 손 로컬 축이 있으면 회전 전체를 손 본 기준으로 고정한다(이전에는 칼날 축 둘레 비틀림이 장착 순간 자세에 따라 달라졌음). **눈으로 쥔 모양은 확인 안 함**(왼손 칼날이 Idle에서 거의 수평으로 바깥을 향함 — 쌍검 역수/정수 파지 의도 확인 필요).
- **쌍검 메시 재출력 반영 (2026-11-04):** 팀원 cs:16에서 `SM_Sword_DualBlade`가 칼날 +Y·손잡이 중앙 원점·0.84m로 재출력돼, 전날 넣은 `PF_Weapon_DualBlade(_OffHand)`의 Mesh 회전(90°)·오프셋을 0으로 되돌리고 `BladeBase`(0,0.12,0)·`BladeTip`(−0.088,0.774,0, 메시 최상단 정점)을 다시 잡았다.
- **상태별 루트 모션 (DEC-025, 2026-11-03):** 이동 주체는 계속 `PlayerMotor`(CharacterController)다. 모델 Animator 오브젝트의 `AnimatorRootMotionRelay`가 `OnAnimatorMove`로 수평 이동량만 모으고(그래서 Animator가 모델을 직접 옮기지 않음), 소유자의 `PlayerCombatController.TickMotor`가 **현재 동작(`CurrentAnim`)의 세트 데이터가 루트 모션을 켠 경우에만** 배율을 곱해 `FMotorInput.RootMotionDelta`로 넘긴다. 쓰지 않는 프레임에도 꺼내 버려 다음 동작에 오래된 이동량이 섞이지 않는다. Idle·충전 중에는 항상 코드 이동. 원격 피어는 꺼내지 않으므로 움직이지 않고 NetworkTransform 위치를 따른다(이중 이동 없음). ActionSpeed로 클립을 빨리 돌려도 클립 전체가 상태 시간 안에 재생되므로 이동 거리는 클립 거리 × 배율로 일정하다. 회피는 몸이 회피 방향으로 도는 동안 클립이 정면으로 미는 문제를 피하려고 이동량의 크기만 쓰고 방향은 `DodgeDirection`이다. 피격·사망은 밀려남·날아감(최대 4m대)이 벽을 통과할 위험이 있어 꺼 두었다.
- **무기별 애니메이션 세트 (DEC-026, 2026-11-03):** 이전에는 `PlayerAnimatorDriver.ActionClips`에 클립 이름이 하드코딩돼 이름 매칭으로 길이를 찾았다. 이제 무기 프리팹의 `WeaponDefinition.AnimationSet`(`DA_AnimSet_*`)이 컨트롤러·동작별 클립 참조·루트 모션을 가지고, 장착(`PlayerEquipment.Equipped`, 모든 피어) 때 드라이버가 적용한다. 세트가 없는 무기(활)는 드라이버의 `DefaultAnimationSet`. 트리거 이름은 `EPlayerAnimAction` 이름(Core로 이동)에서 만든다. **양손검을 붙이는 방법:** AC_Player 기반 `AnimatorOverrideController`(예: `AOC_Player_Greatsword`) + `DA_AnimSet_Greatsword` + `DA_Weapon_Greatsword` + `PF_Weapon_Greatsword`(OffHand 비움) — 코드 수정 없음. 다른 파라미터를 가진 컨트롤러는 NetworkAnimator 동기화가 깨지므로 금지(테스트가 막음).
- **왼손 무기 (DEC-026):** `WeaponDefinition.OffHand` 프리팹을 `PlayerEquipment.OffHandSocket`(LeftHand)에 오른손과 같은 정렬 코드(`Mount`)로 붙인다. 슬롯의 `OffHandLocal*` 값으로 보정한다(지금은 0 = (왼손−왼팔뚝) 방향). 왼손 칼날 마커는 `WeaponTrace.ConfigureOffHandBlade`로 넘겨 같은 공격 창에서 함께 검사하며, 한 창에서 한 대상은 한 번만 맞는다.
- **검 궤적:** 플레이어는 장착한 무기 프리팹의 `BladeBase→BladeTip` 선분을 쓴다(실제 보이는 검 위치). 단 생성 클립 SwordSlash는 팔을 앞으로 뻗지 않아(샘플링: 칼끝이 루트 기준 전방 0.6m까지만 나감) 실제 궤적만으로는 1m 밖의 적을 맞힐 수 없었다(스모크에서 확인). 그래서 **임시로 칼날 밑동에서 캐릭터 정면으로 1.1m 보조 캡슐**(`WeaponTrace.ForwardAssistLength`)을 함께 검사한다. **제대로 된 공격 클립이 오면 0으로 내린다.** [2026-11-03] 쌍검 클립이 연결됐지만 Play로 리치를 확인하지 않아 값은 그대로 두었다(§8). 적은 아직 구워진 검이라 손 본 + 정면 근사다.
- **검 장착 축:** 메시의 검 정점이 손 본에 가중돼 있지 않아 메시에서 축을 뽑을 수 없었다. 가드 자세(클립 n=0.7)에서 칼날이 정면·약간 위를 보도록 손 로컬 축 `(-0.043, -0.290, -0.956)`을 역산해 슬롯 `HandLocalBladeAxis`에 넣었다. 무기 없는 모델·새 클립이 오면 같은 방법으로 다시 뽑는다.
- **락온(DEC-011·012):** 시야각(카메라 전방 ±60°) 안 가장 가까운 적. 대상이 죽으면 시야각 안 다음 적으로 자동 전환, 없으면 해제. 거리 이탈은 해제만. 원거리 무기로 바꾸면 해제되고 T는 무시된다.
- **전략 패턴·수치 위치(DEC-014):** 이전에는 `PlayerCombatController.TickIdle`이 `WeaponType == Ranged`로 분기하고 `HeavyCharge`/`RangedCharge` 상태를 따로 가졌다(하드코딩). 이제 무기 프리팹의 `WeaponDefinition`이 전략과 수치를 든다(B안: 슬롯 enum 팩토리 A안보다 변경 범위는 크지만 "장비가 공격을 결정"이 프리팹 교체만으로 성립하고 Phase C의 `DA_Weapon` SO로 가기 쉬움). 일반·강공격·원거리 수치는 `FPlayerCombatConfig`에서 `FMeleeWeaponConfig`/`FRangedWeaponConfig`로 옮겼고 `PF_Player`의 기존 직렬화 값은 코드 기본값과 같아 손실 없음(YAML 확인). 호스트의 배율 계산(`NetworkEnemy.ResolveMotionMultiplier`)은 반격·회피공격만 플레이어 설정에서, 나머지는 공격자의 복제된 장비 정의에서 받는다 — 클라이언트가 보낸 값이 아니라 호스트가 가진 프리팹 값이므로 판정 분리 원칙(README §3)은 유지된다. 전략은 순수 C#이라 EditMode로 검증한다(`WeaponStrategyTests`). 슬롯의 `Type` 필드는 출처를 하나로 두기 위해 제거했다.
- **행동 중 입력(DEC-012):** 공격 진행 중에는 어떤 스킬 입력도 받지 않는다(이전의 연타 버퍼는 "첫 타 도중 다음 타가 예약되는" 느낌을 줘 제거). 패링·회피로 후딜을 끊을지는 미정이라 `FPlayerCombatConfig.bAllowDodgeCancelInRecovery / bAllowParryCancelInRecovery`(기본 꺼짐)로 후딜 구간 캔슬 경로만 두었다.
  - [2026-11-06 추가] DEC-042: **연타 후딜 캔슬.** `FMeleeWeaponConfig.LightComboCancelDelay`(초, 기본 [임시] 0.1, 음수 끔)를 `BuildLightSpec`이 1·2타 `FActionSpec.bCanChainCancel/ChainCancelDelay`로 싣는다. `TickAction`은 경과 ≥ 선딜+판정+지연에서 공격 입력이 오면 `OnActionFinished`(연타 유예 설정) → 같은 입력으로 `TickIdle`을 부른다. 다음 타는 기존처럼 탭(놓을 때) 판정으로 나가고, 홀드면 강공격 충전이 시작된다. 패링 캔슬 판정이 먼저다.
  - [2026-11-06 변경] DEC-041: **패링 캔슬은 무기별 데이터로 결정됨.** `FMeleeWeaponConfig`/`FRangedWeaponConfig`의 `bCanParryCancelInRecovery`(기본 켜짐)·`bCanParryCancelDuringAttack`(기본 꺼짐)를 `IWeaponStrategy`가 노출하고, `PlayerCombatController.TickAction`이 `ParryRules.CanParryCancelAction(경과, 선딜+판정, 후딜 허용, 전 구간 허용)`으로 판정한다. 대상 상태는 `TickAction`을 타는 전부(일반·강·반격·회피공격·발사). 캔슬하면 `Weapon.EndWindow()` → `Strategy.CancelPending()` → `EnterParry`. `OnActionFinished`를 거치지 않으므로 연타 유예가 설정되지 않아 다음 공격은 1타부터 다시 시작한다(추론, Play 확인 필요). `FPlayerCombatConfig.bAllowParryCancelInRecovery`는 제거했다(회피 플래그는 유지·미결). 활 발사(`RangedRelease`)는 선딜·판정 0이라 시작부터 후딜.
- **아이템(DEC-011):** 인벤토리는 호스트 소유 NetworkVariable(재화·소모품 개수·해금 무기 비트마스크). 줍기는 호스트가 요청자 거리를 검증(허용치 1m)하고, 재화는 호스트가 매 틱 거리 검사로 자동 흡수한다. 소모품은 한 종류·최대 5개 [임시], 회복량은 마지막에 주운 아이템 기준. 아이템 정의는 Phase C에서 ScriptableObject로.
- **장비 분리(DEC-010):** 캐릭터와 무기를 분리하기 위해 `PlayerEquipment`가 손 소켓에 무기 프리팹을 붙인다. 생성 리그마다 손 본 축이 달라 장착 순간의 (손−팔뚝) 방향을 칼날 +Y로 삼고, 모델 확대(1.75배)를 상쇄해 무기는 미터 단위로 보이게 한다. 손 모델이 바뀌면 슬롯의 오프셋만 조정한다. 무기 없는 캐릭터는 개발자가 VARCO로 재생성해 제공한다.
- **원거리(한조식):** 당긴 비율 r(최소 0.2)로 속도 18→45 m/s, 배율 0.25→0.6을 보간한다. 중력 포물선이라 비거리가 홀드에 따라 달라진다. 발사자가 스피어캐스트로 판정하고 다른 피어에는 같은 초기 속도의 연출용 복제만 보낸다(위치는 결정적 적분이라 거의 같다). 락온 중에는 대상 조준점으로, 아니면 카메라 전방으로 쏜다.
- **클립 길이 보정:** 생성 클립 길이는 제각각이고 전투 타이밍은 설정값(초)이므로, 상태 속도 배수 `ActionSpeed = 클립 길이 ÷ (준비+활성+후딜)`로 맞춘다. NetworkAnimator가 float 파라미터를 동기화하므로 원격도 같은 속도다.
- **트리거 동기화:** NGO는 트리거를 `NetworkAnimator.SetTrigger`로만 보낸다. Gameplay는 `IAnimatorTriggerSink`로 요청만 하고 Networking이 구현을 끼운다.
- **판정은 각자 화면:** 적 공격 재생은 모든 피어에서 수신 시점부터 돌고, 맞은 쪽이 판정한다. 호스트는 결과만 받아 중복·지연 보고를 거른다. 같은 프레임에 패링 보고 → 호스트 `Cancel`이 일어나 재생 중 참조가 끊길 수 있어 `EnemyAttackPlayback.Tick`에 재확인을 넣었다 (스모크에서 발견·수정).
- **HP 소유:** 플레이어 HP도 호스트가 쓴다. 소유자는 값이 0이 되면 사망 연출, 0→양수면 부활(디버그) 처리.
- **배율의 출처:** 강공격 "완전 충전"은 공격자가 보고한 `bMarkCondition`으로 구분한다. 2인 협동 PvE라 수용하되 부정 보고 위험은 README §3에 기록된 대로 낮은 우선순위.
- **적 AI:** 추적 → 사거리 안 쿨타임마다 휘두르기(패링 가능)/잡기(패링 불가) 교대. 애니메이션은 제자리, 이동은 CharacterController만. 플레이어 사망 시 가장 가까운 생존 플레이어로 대상 변경.
- **성능:** [2026-11-04] SK_Mannequin은 정점 2.3만 개로 해결. (이전 기록) SK_Hero는 정점 34만 개. 플레이어 2 + 적 1이면 100만 정점이 스킨된다. 개발자가 리토폴로지(1~3만)로 줄이는 것을 권한다 (VARCO Remesh는 FREE에서 막힘).

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| DEC-060 가드·패링 강화 (2026-11-13): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 343/343 (새 `ParryRulesTests` 4: 가드 판정 우선순위·범위·가드 불가, 기력 충분/부족 시 피해 나누기, 브레이크 경직 비례·최소·최대 / `AnimationSetDataTests`에 `bIsGuarding` 검사) |
| DEC-060 1인 스모크 (2026-11-13, 개발자 답변 "AI가 1인 스모크 실행" = 1회 Play 승인, `LV_NetSpike`) — 41 가드 (새 스크립트) | PASS (후방 HP 제외) | ① 가드 직후 0.07s 적중 → `Parried`, 상태 Guard 유지, `emp=True`, HP 100, 기력 85(입력 15) ② 0.55s 적중 → `Guarded`, 기력 85→45(20×2), HP 100 ③ 떼면 Idle ④ 다음 1타 `emp=True` → 적 피해 **90.0**(=80×1.2×반격 명식 0.938), `MarkPlaced`(반격 표식 조건), 강화 소모 ⑤ 기력 10에 20 피해 → `Guarded` → HP 100→**85**(호스트 계산), 기력 0, HitStun 0.75s 뒤에도 유지·0.95s 뒤 Idle ⑥ 후방 공격 → `Hit`·HitStun ⑦ 잡기(패링 창 안) → `Hit`, HP −35. Animator: 가드 → `Guard`, 떼면 `Locomotion` |
| 〃 41-⑥ 후방 공격 HP | NOT RUN (주입 한계) | 판정·경직은 맞으나 HP 미감소 — 시나리오가 만든 가짜 공격자 오브젝트에 NetworkObject가 없어 `NetworkPlayer.OnIncomingAttackJudged`가 보고를 생략. 실제 적 공격은 적 루트가 공격자라 해당 없음 |
| 〃 40 연출 (FTraceHit 인자 갱신) | PASS | Jump·AttackHit(−64.3)·**ParrySuccess → state Guard emp=True**(이전 Counter)·PerfectDodge·ItemUse 큐·사운드·이펙트, 3.8s 뒤 강화 만료 `emp=False` |
| 〃 10 검 | PASS | 300→235.7→163.3→58.8 (64.3/72.4/104.5), 충전→HeavyAttack, 회피공격 |
| 〃 11 활 | **FAIL (스크립트 결함, 수정 후 재실행 PASS)** | 강공격 285.8 PASS. `EquippedSlot=1` 뒤에도 `MeleeWeaponStrategy` 유지 → 활 구간 미실행. 원인 확인: 스크립트가 활 보유 없이 슬롯 값만 써서 호스트 `ServerValidateEquip`이 되돌림(콘솔 Warning "보유하지 않은 무기 슬롯 1" 2건 = 11·20). 게임 코드 결함 아님. 스크립트 11·20·30 수정(인벤토리 추가 + `TryEquipSlot`), 재실행 NOT RUN |
| 〃 20 Phase B 1인 | PASS (활 구간 제외) | `MarkPlaced cd=7.7`·`IgnoredCooldown`·6s 만료·`CoopCompleted`→`Groggy`·복구 동작. 태세 수치는 DEC-051(단독 적중 그로기 축적) 이후 값이라 스킬 문서 기대표와 다름. 활 3발은 11과 같은 이유로 검으로 나감 |
| 〃 종료 | PASS | 콘솔 Error 0, 씬 더티 없음, Player 2 미실행 |
| DEC-060 스크립트 수정 후 재실행 (2026-11-13, 개발자 답변 "AI가 재실행" = 1회 Play 승인) — 11 활 | PASS | `equip bow ->True`, `RangedWeaponStrategy canLock=False`, 강공격 285.8, `FIRE v=31.5`·`ch=50` 적중(남은 14.3 → 0), 활 회피공격, `equip sword ->True` `canLock=True` |
| 〃 20 활 구간 | PASS | `bow ->True`, 활 3발 직접 피해 59.7(=32×1.867) → `ign=True MarkPlaced cd=7.2`, 틱 37.3×5, 활 회피공격. 앞부분(표식·쿨타임·협동·그로기)은 첫 실행과 같음 |
| 〃 강화 화살 (즉석 주입) | PASS (설계 확인 필요) | 활 장착 → 가드 직후 적중 `Parried` `emp=True` → 다음 화살 `emp=True` 피해 **47.8**(=42.5×1.2×반격 명식 0.938) `MarkPlaced` / 그다음 화살 `emp=False` 79.3(=42.5×원거리 1.867) `IgnoredNotQualified`. 강화 화살이 일반 화살보다 약함 — 사주 보정이 원거리(1.867) 대신 반격(0.938)으로 바뀌기 때문(DEC-060 "반격 역할 승계"의 결과) |
| 〃 종료 | PASS | 콘솔 Error 0, 장비 되돌림 Warning 0, 씬 더티 없음 |
| DEC-040 탐색 방식 검토·롤백 (2026-11-04): 컴파일·EditMode | PASS | 롤백 후 콘솔 Error 0, EditMode 164/164 (검토 중 추가했던 `HurtboxRegistryTests` 5·`RootMotionStopQueryBenchmarkTests` 1은 파일과 함께 삭제). `Hurtbox.cs`는 서버 cs와 동일, `PlayerCombatController.cs`는 검토 주석 2줄만 차이 |
| DEC-040 전·후 벤치마크 (EditMode, 호출 2만 회 평균, 2회차에 40개·B안 격자 열 추가) | PASS (기록 보존) | 표는 §5. 원본 `Temp/RootMotionStopQueryBenchmark.txt`(로컬). 벤치마크 테스트 파일은 롤백과 함께 삭제돼 재측정하려면 §5 조건으로 다시 작성해야 한다 |
| DEC-037 차징 게이지·활시위 소리 (2026-11-04): 컴파일·EditMode·큐 데이터 | PASS | 콘솔 Error 0, EditMode 164/164, `DA_PlayerFeedbackCues` Cue 6 Clips = `VARCO_Bow_draw_1`(0.81초) |
| DEC-037 Play (게이지 축소·완충 시 숨김, 당김 시작 시 소리·회피/패링/발사 시 정지) | NOT RUN | Play 진입 승인 필요 |
| DEC-035 조준점 롤백 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 164/164 (낙차 예측 테스트 1개는 기능과 함께 삭제) |
| DEC-033·034 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 165/165 (새 4: 흔들림은 완충+0.3초 전 없음·이후 램프, 낙차 예측 = 실제 발사 속도, 활만 충전 중 방어 허용·충전 큐 BowDraw, 활 반격 0.8 < 검 1.2·검은 플레이어 설정 사용) |
| DEC-033·034: Play (당기는 중 회피·패링 후 재충전, 활 반격 피해, 흔들림 체감·조준점 이동, 낙차 마커 정확도, 화살 모델·꽂힘, 줍기 테두리) | NOT RUN | Play 진입 승인 대기 |
| DEC-032 활 조준 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 161/161 (새 `WeaponStrategyTests.Ranged_ReleaseWithAimPoint_FiresFromOriginTowardAimPoint`: 조준 지점이 있으면 카메라 방향이 아니라 발사 위치→조준 지점으로 발사) |
| DEC-032: Play (조준 시점 전환·조준선 표시·조준선 지점 착탄·이동하며 조준) | NOT RUN | Play 진입 승인 대기 |
| DEC-031 정면 정지·사선 슬라이드 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 129/129 (`RootMotionLimiterTests` 6: 먼 대상 유지·정면 정지 거리에서 멈춤·**20° 비스듬히 벽에 닿으면 옆 성분까지 0**·45° 사선이면 슬라이드·뒤 대상 무시·높이 무시) |
| DEC-031 `/combat-smoke solo` (2026-11-04, 개발자 지시 "스모크 ㄱㄱ" = 1회 Play 승인, MPPM Player 2 접속 중 clients=2) — 10 검·11 활·40 연출 | PASS | 10: 80/90/130·충전→강공격·회피공격. 11: 강공격 250·FIRE 31.5·`ch=50` 적중·락온 규칙. 40: 큐 5종. 콘솔 Error 0, 씬 더티 없음 |
| 〃 20 Phase B 1인 (개발자 지시로 시나리오 수정: 적 HP 5000 고정·시작 시 락온) | **PASS (⑦ 제외)** | ① 3타 `MarkPlaced cd=7.7` ② 쿨타임 중 3타 모두 적중 → `IgnoredCooldown` ③ 6초 뒤 만료 ④ 가짜 표식+완충 ×4 → 250씩, 태세 75→50→25→0 → `Groggy` ⑤ 그로기 1타 120 ⑥ 8초 뒤 100·Normal ⑧ 활 회피공격. 연타 중 적과 거리 0.90~0.98 유지(정면 정지 동작 확인) |
| 〃 20-⑦ 활 3발 발화 | **FAIL (1회)** | 1·2발 38.4 적중, 3발째 미적중 → 발화 없음. 진단: 출발점은 적 몸 밖. 활은 전용 애니메이션 세트가 없어 쌍검 기본 세트를 쓰고, 발사 동작(Attack1 = Combo_01_1)의 루트 이동이 매 발 옆으로 밀어(출발점 z 0.44→0.51→0.61) 락온 없는 활의 조준이 적 중심에서 벗어남. 대응(활 세트 = 루트 모션 끔) 개발자 결정 대기 |
| DEC-030 벽 슬라이드·회피 정지 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 129/129 (`RootMotionLimiterTests` 6개를 슬라이드 기준으로 교체: 먼 대상 유지·정면 정지 거리에서 멈춤·정면 벽에서 0·사선 벽에서 옆 성분 유지·뒤 대상 무시·높이 무시) |
| DEC-030 `/combat-smoke solo` 재실행 (2026-11-04, 개발자 지시 = 1회 Play 승인; MPPM Player 2가 이미 접속돼 clients=2라 주입 대상을 `LocalClient.PlayerObject`로 고정) — 10 검 | PASS | 80/90/130, 연타 중 적과 거리 **0.90 유지**(정지 동작 확인), 적 사망 뒤에는 피격 영역이 꺼져 막지 않음, 충전→강공격, 회피공격 |
| 〃 11 활 | PASS | 강공격 250, 활 `canLock=False`, FIRE 31.5, `ch=50` 적중, 회피공격, 검 복귀 `canLock=True` |
| 〃 20 Phase B 1인 | **FAIL (2회째)** | 1차 3타 `MarkPlaced cd=7.6`·만료 정상, 2차부터 적중 0, 거리 1.10→4.68→…→25.56. 진단: 벽 슬라이드로 적 둘레를 돎(§5). 규칙(2회 실패 중단)에 따라 수정 보류 |
| 〃 40 연출 | PASS | Jump·AttackHit·ParrySuccess→Counter·PerfectDodge·ItemUse 큐·사운드·이펙트 |
| 〃 종료 | PASS | 콘솔 Error 0, 씬 더티 없음 |
| DEC-029 적 앞 정지 (2026-11-04): 컴파일·EditMode | PASS | 콘솔 Error 0, EditMode 129/129 (새 `RootMotionLimiterTests` 6: 먼 대상 유지·정지 거리에서 정확히 멈춤·정지 거리 안에서 0(옆 미끄러짐 없음)·뒤 대상 무시·원뿔 밖 무시·높이 무시) |
| DEC-029: `/combat-smoke solo` 재실행 (시나리오 20 재검증) | NOT RUN | Play 진입 승인 대기 |
| DEC-028 마네킹 교체 (2026-11-04): 컴파일·EditMode·참조 | PASS | 콘솔 Error 0, EditMode 123/123, PF_Player·PF_Enemy 끊긴 참조 0(교체 시 옛 모델 Transform을 가리키던 참조 15개를 Humanoid 본 대응으로 재연결) |
| DEC-028 `/combat-smoke solo` (2026-11-04, 개발자 지시 "AI가 1인스모크까지" = 1회 Play 승인) — 시나리오 10 검 | PASS | `ForwardAssistLength=0`(보조 캡슐 없음)으로 1.3m에서 80/90/130 적중(300→220→130→0), 1타 중 클릭 무시, 3타 `m=True`, 3타 뒤 클릭 → 1타, `Charging→HeavyAttack`, 회피 중 클릭 → `DodgeAttack`. 실제 칼날 궤적만으로 적중 |
| 〃 시나리오 11 활 | PASS | 락온 → 완충 강공격 250(300→50), 활 `RangedWeaponStrategy canLock=False`, `FIRE v=31.5`, `ch=50` 적중 → 0, 활 회피공격, 검 복귀 `canLock=True` |
| 〃 시나리오 20 Phase B 1인 | **FAIL** | 1차 3타 표식 `MarkPlaced cd=7.6`·6초 뒤 만료까지는 기대대로. 이후 적중 0 — 플레이어-적 거리가 1.30→1.96→6.85→…→27.95m로 벌어짐. 진단: 공격 루트 이동(1타 1.48m, 클립 평균 속도 +Z = 방향 정상)이 락온 없이 연속되면 적 캡슐 옆으로 미끄러져 지나친 뒤 계속 전진. 적 앞 1.3m 단타는 0.77m에서 충돌로 멈춤(정상), 동작 뒤 잔여 미끄러짐 0. 코드 결함이 아니라 루트 모션 설계 선택(목표 근처 정지) 문제라 재시도하지 않고 개발자 결정 대기 |
| 〃 시나리오 40 연출 | PASS | Jump·AttackHit(−80)·ParrySuccess→Counter(120)·PerfectDodge·ItemUse(물약 2→1, HP 45−40+30=35) 큐·사운드·이펙트 모두 발생 |
| 〃 종료 | PASS | 콘솔 Error 0, 종료 후 씬 더티 없음, Player 2 미실행 |
| DEC-025·026·027 (2026-11-03): 컴파일 | PASS | 콘솔 Error 0 |
| DEC-025·026·027: EditMode 전체 | PASS 123/123 | `run_tests` (기존 119 + 새 `AnimationSetDataTests` 4: AC_Player 트리거·상태 = 열거 이름, 세트 클립 = 상태 Motion·배율>0, 무기 프리팹 수치·왼손 마커, PF_Player 세트·릴레이·왼손 소켓 참조) |
| DEC-025·026: Play (루트 이동 체감·쌍검 장착 위치·왼손 칼날 판정·2인 동기화) | NOT RUN | Play 진입 승인 없음. 개발자 체크리스트는 결과 보고에 첨부 |
| 컴파일 | PASS | 콘솔 Error 0 (스모크 중 NRE 1건 발견 → 수정 후 0) |
| EditMode (AssemblyLayout 6 + DamageFormula 8 + WeaponStrategy 14 + Phase B 규칙 코어 50) | PASS 78/78 | `run_tests` (2026-10-31, Phase B 이후). 콘솔 Error 0 |
| Phase B 호스트 연결 1인 스모크 (2026-10-31, 개발자 승인 5회차, 협동 완성은 호스트 규칙 상태에 가짜 플레이어 표식을 직접 넣어 검증) | PASS (부분) | 오행 `Earth`·주스킬 `Ranged` 동기화. 검 3타(m=True) → `MarkPlaced`, `MarkOwner=0`, 태세 100 유지, 쿨타임 7.6s. 쿨타임 중 3타 → `IgnoredCooldown`(표식 유지). 6초 뒤 표식 만료 `MarkOwner=-1`, 쿨타임은 계속. 가짜 표식 + 완충 강공격(ch=100) ×4 → `CoopCompleted` 태세 100→75→50→25→0 → `Groggy`(행동 정지). 그로기 중 1타 피해 120(=80×1.5, 상태 배율 적용). 8초 뒤 `Normal`·태세 100 복구. 활 3발(20%) → 호스트 `EmberTracker` 발화(`ign=True`), 클라이언트 보고 m=False여도 호스트가 `MarkPlaced` 처리, 직접 피해 38.4(=100×0.32×1.2 토 특화), 틱 24/s×5. 활 회피 중 클릭 → `DodgeAttack`. 콘솔 Error 0, 종료 후 씬 더티 없음. 미확인: 실제 2인 협동(완성자 쿨타임 비소모·두 명 주스킬 보너스 37.5)·클라이언트 화면의 HUD 표식 표시 |
| Phase B 2인 협동 (2026-10-31, 개발자 지시 "너가 2인테스트 진행", MPPM Player 2 클론 + 부트스트랩 태그 자동 Host/Join, 게스트 적중은 호스트 수신 경로 `ServerApplyMeleeHit(게스트 NetworkPlayer, 메시지)`로 직접 투입) | PASS (게스트 화면 표시는 NOT RUN) | 2/2 시작, 게스트 오행 `Metal`/주스킬 `Counter`가 NetworkVariable로 복제. 게스트 반격 → 피해 144(금 특화), `MarkPlaced mark=1 cdG=7.5`. 호스트 3타(비주스킬) 완성 → 태세 100→68.75(시작자 보너스만), `cdH=0`(완성은 쿨타임 비소모). 게스트 표식(주스킬) → 호스트 활 3발 발화(호스트 주스킬) 완성 → −37.5(둘 다 보너스), `ign=True`, 틱 24. 2차: 게스트 표식 → 호스트 완성 → 태세 0 → `Groggy`(brain=Groggy), 그로기 중 게스트 보고 → `IgnoredGroggy`(쿨타임은 계속 감소), 8초 뒤 `Normal`·100, 호스트 표식(`cdH=7.4`) → 게스트가 `cdG=1.0` 남은 채 완성 → `CoopCompleted` −31.25. 콘솔 Error 0, 종료 후 씬 더티 없음. 1차 패스에서 3번째 연타가 직전 3타 후딜(0.6s)에 걸려 무시된 건 주입 타이밍 문제(스크립트 수정) |
| Phase C 이후 `/combat-smoke solo` (2026-11-01, 개발자 명령 호출 = 1회 승인) | PASS | 시나리오 10(검)·11(활)·20(Phase B 1인) 로그가 Phase C 이전과 동일: 80/90/130, Charging→HeavyAttack 250, FIRE 31.5, 발화 틱 24×5, 가짜 표식 협동 4회→Groggy→복구 등. 활 50% 적중 피해는 51(=42.5×1.2, 호스트 토 특화)로 기대표를 정정. 수치가 DA_ 에셋에서 읽히는 상태에서 동작 확인. 콘솔 Error 0, 종료 후 씬 더티 없음. 발견: 메인 `AutoHost` 태그로 호스트가 먼저 뜨면 solo 게이트가 재평가되지 않아 스크립트 00에 `Refresh()` 호출 추가. 코드 변경 없음 |
| Phase C 데이터 분리 (컴파일·EditMode·프리팹 참조) | PASS | 콘솔 Error 0, EditMode 78/78. `PF_Player`/`PF_Enemy`/`PF_Weapon_Sword`/`PF_Weapon_Bow`의 `Data`가 DA_ 에셋을 가리키고 값이 이전과 동일(StopDistance 1.3 포함)함을 재로드로 확인. Play 동작 동일성은 NOT RUN (`/combat-smoke solo`) |
| Phase B 2인 — 게스트 화면(표식 HUD·그로기 연출·화살 복제) | NOT RUN | 클론 에디터 화면은 AI가 볼 수 없음. 개발자가 Player 2 창(Ctrl+F10)에서 확인 |
| 프리팹 직렬화 참조 (Animator·Weapon·Hurtbox·Targeting·NetAnimator 등) | PASS | YAML 확인 |
| 1인 호스트 Play 스모크 (2026-10-30, 개발자 Play 승인 범위에서 MCP로 입력 주입) | PASS | 호스트 시작·플레이어(Humanoid)·적 스폰, 적이 플레이어까지 추적 후 1.8m에서 정지, 일반공격 1타 적중 → 적 HP 300→220(80=100×0.8), 적 휘두르기/잡기 공격 → 플레이어 HP 100→65→0, 디버그 부활 → 100, **패링 창 안 입력 → `Parried` → 반격 자동 → 적 HP 220→100(120=100×1.2)**, **정면 회피 무적 → `Dodged, precise=True`, HP 유지**, 락온 토글 ON, 전 구간 Error 0(수정 전 NRE 1건 제외), 종료 후 씬 더티 없음 |
| 2인 Multiplayer Play Mode (적중·피격이 상대 화면에서도 보이는가) | NOT RUN | 개발자 체크리스트 §7 |
| DEC-010 개정분 1인 호스트 스모크 (2026-10-30, 개발자 승인 1회) | PASS (부분) | 검 프리팹이 오른손에 붙고 스케일 보정됨(칼날 0.92m). **좌클릭 연타 3회(같은 프레임 press+release, 0.18s 간격) → 상태 전이 `LightAttack → LightAttack(버퍼) → Idle`, HeavyCharge 없음** — 연타가 강공격으로 가지 않음을 로그로 확인. 2 키 활 교체 → 당기기 → 최소 충전 발사(속도 23.4 = 18→45의 20%) → 화살 적중 → 호스트 피해 32(=100×0.32) → 적 HP 300→268. 락온 토글 ON. 콘솔 Error 0 |
| 검 궤적만으로 근접 적중 (보조 캡슐 없이) | FAIL → 보조 캡슐 추가 | 같은 스모크에서 1.5m 거리 일반공격 2회 모두 미적중(적 HP 300 유지). 원인은 생성 클립의 팔 리치(§5). `ForwardAssistLength=1.1` 추가 후 재검증은 NOT RUN |
| 검 장착 축·보조 캡슐 적용 후 근접 적중 (2026-10-30, 개발자 승인 2회차 1인 스모크) | PASS | 적을 그로기로 멈춘 뒤 1.3m에서 2타 → 적중 2회(80·90), 적 HP 300→130. 적이 공격 중일 때는 피격 경직에 막혀 입력이 들어가지 않았음(정상) |
| 아이템 (같은 스모크) | PASS | 활 해금 전 2번 슬롯 전환 거부 → 회복약 E 줍기 → `소모품 1`, 활 E 줍기 → `mask=3`, 2번 슬롯 전환 성공(Ranged), 엽전 1.5m 접근 → 자동 흡수 `재화 10`, 월드 아이템 5→2. 피해 50 후 R → HP 50→90, 소모품 0 |
| 락온 시야각·해제 (같은 스모크) | PASS | 적 반대쪽을 보며 T → 락온 안 걸림, 적을 보며 T → 걸림. 락온 중 적 사망 → 해제(다른 적 없음). 플레이어 사망 → 해제. 콘솔 Error 0 |
| 락온 **자동 전환**(다음 적) | NOT RUN | 씬에 적이 하나라 확인 불가. 적 2기 배치 후 검증 |
| DEC-012 (2026-10-30, 개발자 승인 3회차 1인 스모크) | PASS | 연타: 1타 중 클릭 2회 → 무시(상태 LightAttack 유지), 후딜 종료 0.14s 뒤 클릭 → 2타. 캔슬 플래그 off: 후딜 중 회피 입력 무시 / on: 후딜 중 회피 → `Dodge`. 활 장착 → 다음 틱에 락온 해제, 활 상태 T → 안 걸림, 검 복귀 후 T → 걸림. 적중 4회로 적 HP 300→0. 콘솔 Error 0 |
| DEC-014 전략 리팩터 (컴파일·프리팹) | PASS | 콘솔 Error 0. `PF_Weapon_Sword`에 `MeleeWeaponDefinition`, `PF_Weapon_Bow`에 `RangedWeaponDefinition`(+`PF_Projectile_Arrow` 참조) 부착 후 재로드로 수치 확인(검 2.5·3연타, 활 18~45) |
| DEC-014 전략 단위 (탭→1타, 홀드→충전, 완충→표식 100%, 유예 안 재입력→2타/3타 표식/유예 후 1타, 기력 부족, 취소, 원거리 선불 기력·최소 20%·완충 100%·정책) | PASS 14/14 | `WeaponStrategyTests` |
| DEC-014 이후 Play 동작 동일성 (2026-10-30, 개발자 승인 4회차 1인 스모크, 소유자 Update를 끄고 `Combat.Tick`에 홀드 입력 직접 주입) | PASS | 장착 즉시 `MeleeWeaponStrategy` 연결. **검:** 탭 → 1타(80), 1타 중 클릭 무시, 유예 안 재클릭 → 2타(90) → 3타(130, `m=True`), 3타 뒤 클릭 → 1타부터. 홀드 0.25s → `Charging`, 0.8s에 비율 0.80, 1.3s 놓음 → `HeavyAttack` `m=True ch=100` → 피해 250(300→50). 락온 T → 걸림. 회피 중 클릭 → `DodgeAttack`. **활 교체:** `RangedWeaponStrategy`, `bCanLockOn=False`, 락온 즉시 해제. 누름 즉시 `Charging`, 0.5s 놓음 → 발사 속도 31.6(=18→45의 50%) → 화살 적중 `ch=50` → 피해 42.5(=100×0.425). 활로 회피 중 클릭 → 회피공격 없이 `Idle`. **검 복귀:** `MeleeWeaponStrategy`, 락온 가능. 콘솔 Error 0, 종료 후 씬 더티 없음. 참고: 회피 뒤 캐릭터가 적 반대쪽(180°)을 보면 캐릭터 전방 기준 토글은 시야각에 막히고, 적 방향으로 토글하면 걸림(DEC-011 그대로) |
| 2인에서 아이템 디스폰·활 교체 동기화 | NOT RUN | 개발자 체크리스트 §7 7-1 |
| 강공격 충전·회피공격·3연타 체인·락온 카메라 체감 | NOT RUN (코드 경로만) | 개발자 수동 |

## 7. 개발자 테스트 체크리스트 (Multiplayer Play Mode, Direct)
1. `LV_NetSpike` Play → Host, Player 2 창에서 Join (`2/2 Started`). 적(붉은 Hero)이 가까운 플레이어에게 걸어온다. 손에 임시 검 프리팹이 붙어 있는가(구워진 검과 겹침은 정상).
2. LMB 짧게 3연타: 우상단 HUD의 적 HP가 80/90/130씩 준다. 상대 화면에서도 휘두르는 동작과 HP 감소가 보이는가.
3. LMB 1초 이상 홀드 후 놓기: HUD `충전 100%` → 250 피해. 0.25~1s 홀드면 100.
4. 적이 팔을 들면(예고 0.8s) RMB: 성공 시 상태 `Counter`, 적이 경직(Hit 동작)되고 120 피해. 잡기(두 손 공격, 1.1s 예고)는 패링이 통하지 않고 35 피해.
5. 적 공격 직전 Shift: 피해 없음. 회피 중 LMB → 회피공격.
6. T 락온: HUD `락온 ON`, 캐릭터가 적을 바라본 채 WASD로 스트레이프. 카메라는 마우스로 자유롭게. 다시 T로 해제, 적이 죽으면 자동 해제.
6-1. 2 키로 활 교체(상대 화면에서도 활로 바뀌는가) → LMB 홀드 길이에 따라 화살이 더 빠르고 멀리 날아가고(포물선) 적중 시 25~60 피해. 상대 화면에도 화살이 보이는가. 1 키로 검 복귀.
7. 사망 시 HUD `부활 (디버그)`, 적 HP 0이면 `적 리셋 (디버그)`. [2026-11-13 추가] 커서가 잠겨 있어도 **F5**로 모든 적 부활(리셋, 에디터·개발 빌드 전용, `CombatDebugHud.ReviveEnemiesKey`).
7-1. **아이템**: 노란 구(엽전) 근처 1.5m 안에 가면 자동으로 사라지고 HUD `재화`가 10씩 오른다. 붉은 캡슐(회복약) 근처에서 HUD `[E] 줍기`가 뜨고 E → `소모품 1개`. HP가 깎인 뒤 R → +40. 활(4, 0.7, 0) 근처에서 E → HUD `활: 해금`, 그 전에는 2 키가 먹지 않는다. 상대 화면에서도 아이템이 사라지는가.
7-2. **락온 자동 전환**: 적이 하나뿐이라 지금은 "적이 죽으면 락온 해제"만 확인 가능. `적 리셋` 후 다시 T. 카메라를 적 반대쪽으로 돌린 채 T를 누르면 락온이 걸리지 않아야 한다(시야각 ±60°).
8. 이상 시 콘솔 Error를 알려 주면 된다. 1인 테스트는 `NetworkSessionGate.bAllowSoloForDebug`(커밋 금지).

10-0. **자동 스모크:** `/combat-smoke solo|coop|all` — 절차·스크립트·기대값은 `.claude/skills/combat-smoke/`. 2인은 MPPM Player 2를 띄우고 부트스트랩 태그 `AutoHost`(메인)/`AutoJoin`(Player 2)으로 자동 접속한다 (`NetworkSpikeBootstrap.Start`). 에셋 교체는 `/hero-asset-swap`.
11. **사망·부활·체크포인트 (2인, DEC-018):** `Respawn_Checkpoint.md` §7 참고 — 한 명 사망 → 동료가 3m 안 4초 → 제자리 부활(HP 50, 물약 5). 둘 다 사망 → 3초 뒤 체크포인트 재시작(적 초기화). 훈련용 보스 처치 → `체크포인트: 1`.
10. **Phase B 규칙 (2인 필요):** 호스트(토/원거리)와 게스트(금/반격)로 접속. HUD에 `오행`·`주스킬`이 보이는가. 한 명이 검 3타(마지막 타) 적중 → HUD `표식: P{id}`, 태세 그대로. 다른 한 명이 6초 안에 마지막 타·완충 강공격·패링 후 반격·정밀 회피 공격 중 하나를 적중 → 표식 사라지고 태세 100→75(두 사람 다 주스킬이면 62.5). 같은 사람이 다시 치면 8초 쿨타임(호스트 HUD에 남은 초) 동안 표식이 안 새겨짐. 태세 0 → 적이 그로기(행동 정지, 피해 1.5배) 8초 뒤 태세 100으로 복구. 활로 같은 적에 3발 → HUD `발화 중`, 1초마다 HP 24씩(토 특화) 감소. 활 장비 중 회피 직후 클릭 → 회피공격이 나가는가. 콘솔 Error 0.
9. **DEC-014 리팩터 동작 동일성:** 검으로 탭 3연타(후딜 뒤 유예 안 재입력), 홀드 강공격(충전 HUD %), 활로 당기기·발사·화살 적중 피해, 활 장착 시 락온 해제·T 무시, 회피 직후 공격(검만 회피공격), 2에서 다른 피어 화면의 화살 연출. 콘솔 Error 0.

## 8. 미해결·다음 단계
- ~~**[2026-11-03] SK_Hero 교체**~~: 2026-11-04 SK_Mannequin으로 교체·삭제 완료(DEC-028).
- **[2026-11-04] 루트 모션 목표 근처 정지:** DEC-029(정지) → DEC-030(벽 슬라이드·회피 포함) → DEC-031(정면 정지·사선 슬라이드). 시나리오 20 Play 재검증 대기. 남은 선택지: 공격 시작 시 가까운 적으로 회전(소프트 타기팅)은 미채택.
- **[2026-11-04] 활 애니메이션 세트 없음:** 활은 쌍검 기본 세트를 그대로 써서 발사 때 쌍검 1타 동작·루트 이동이 재생된다(시나리오 20-⑦ FAIL 원인 추정). 제안: `DA_AnimSet_Bow`(AC_Player 그대로, 모든 동작 루트 모션 끔)를 만들어 `PF_Weapon_Bow`에 연결 — 데이터만 추가. 활 전용 클립이 오면 그 세트에 Override 컨트롤러를 붙인다.
- **[2026-11-04] 활시위 소리 클립 없음 (DEC-033):** VARCO 3D에는 소리 생성이 없다. VARCO Sound 웹에서 생성해 `DA_PlayerFeedbackCues`의 `BowDraw`(Cue 6) 항목 `Clips`에 넣으면 바로 재생된다. 제안 프롬프트: "traditional wooden bow string being slowly drawn, creaking wood and taut string tension, 1 second, close-up, no release, no voice".
- **[2026-11-04] 쥔 모양 육안 확인:** 손가락 본 기반 장착 축은 수치로만 확인. 왼손 칼날 방향(역수 파지 여부)·손잡이 위치를 Game View로 확인 필요. 적은 무기 메시 없이 손 본 + 정면 근사 판정(맨손으로 보임).
- **[2026-11-03] 쌍검 Play 검증·조정 (NOT RUN):** 루트 이동 거리·배율(회피 ×0.74), 쌍검 손 위치·방향(`HandLocalBladeAxis`는 옛 SwordSlash 가드 자세 기준), 왼손 칼날 방향, `ForwardAssistLength` 0 가능 여부, 칼 길이 0.28m가 의도인지(원본 축척 1:1).
- **[2026-11-03] 아직 연결 안 한 쌍검 클립:** 락온 스트레이프(2D 블렌드 트리·이동 방향 파라미터 필요), 방향별 구르기, 반격 전용 트리거(ParryCounter 합성 클립), 다운·기상. 추가 시 `EPlayerAnimAction`·AC_Player 상태·세트 항목을 함께 늘린다(테스트가 어긋남을 잡는다).
- ~~**클립 다운로드** (VARCO 한도 초과)~~: 쌍검 세트로 대체(2026-11-03).
- **비무장 캐릭터·검 에셋 교체 (2026-10-30, 개발자 지시 "VARCO로 검 없는 캐릭터와 검을 따로 생성")**: 현재 `SK_Hero.fbx`는 검이 몸 앞에 가로로 박힌 단일 메시(연결 요소 분석: 본체 342,500정점 1덩어리, 검 정점은 Head·RightUpLeg 본에 가중)라 임포트 설정으로는 뗄 수 없다. VARCO 플로우 `09c5103c-2f2d-4f31-81e5-9803aaa42785`에 생성 완료(440포인트): ① 기존 캐릭터 이미지에서 검을 지운 T포즈 이미지(EditImage `59945d1b…`) → Generate3D `4becf6ea…`(task `970d6f22-c487-4594-bd96-b72ef0679c72`) → Rig humanoid `e0e661ad…`(task `2c8e6e8d-847f-44ea-82a7-162ec6a02c70`), ② 검 단독 이미지(GenerateImage `6a83429b…`) → Generate3D `19624d18…`(task `8913ef0e-5031-466f-9e90-817b9b361d12`). FREE 플랜이라 MCP 경로 3D 다운로드(fbx/glb)는 "Download limit reached or plan unavailable"로 막힘 → 웹 에디터(3d.varco.ai)에서 내려받아야 한다. 받은 뒤 절차: 리그 FBX → `Assets/Art/Characters/Hero/Models/SK_Hero_Unarmed.fbx`(Humanoid, 머티리얼·텍스처 추출은 §4 절차), 검 FBX → `Assets/Art/Weapons/Sword/`(새 폴더, 승인 필요) → `PF_Player`의 `SK_Hero` 자식을 새 모델로 교체(1.75배, Animator 아바타·`AC_Player`, `NetworkAnimator.Animator`, `PlayerEquipment.HandSocket/ForeArmReference`, `WeaponTrace.BladeBase/BladeDirectionReference`를 새 `RightHand`/`RightForeArm`로 재연결) → `PF_Weapon_Sword`의 프리미티브(Blade/Guard/Grip)를 검 메시로 바꾸고 `BladeBase`/`BladeTip` 마커를 메시 길이에 맞춰 재배치, `HandLocalBladeAxis`와 `ForwardAssistLength` 재도출(새 리그는 손 본 축이 다를 수 있음).
- **Phase B 규칙 코어 (2026-10-31 구현 완료):** `Combat.Core`의 `CoopMarkRules`·`EnemyRuleState`·`MarkCooldownTracker`·`EmberTracker`·`SajuRules`·`ParryRules`·`PostureFormula`·`FCoopRuleConfig`를 `NetworkEnemy`가 호출. EditMode 17항목 PASS. Play·2인 검증 NOT RUN. 남은 것: §5.2 협동 특화 효과(수치 미정), 표식·발화 연출, 클라이언트 HUD의 쿨타임 표시(지금은 호스트만).
- **Phase C (2026-11-01 구현 완료, DEC-017):** 수치 클래스 4개(`FPlayerCombatConfig`·`FEnemyCombatConfig`·`FMeleeWeaponConfig`·`FRangedWeaponConfig`)를 `Assets/Scripts/Combat/Data/`(`ProjectEXO.Combat.Data`)로 옮기고 ScriptableObject 래퍼 `PlayerCombatData`·`EnemyCombatData`·`MeleeWeaponData`·`RangedWeaponData`를 추가했다. 에셋은 `Assets/Data/Combat/DA_PlayerCombat`·`DA_Enemy_TrainingBoss`(StopDistance 1.3)·`DA_Weapon_Sword`·`DA_Weapon_Bow`. `PlayerCombatController`·`EnemyBrain`·`MeleeWeaponDefinition`·`RangedWeaponDefinition`의 인라인 설정 필드는 제거하고 `Data` 참조로 바꿨다(에셋이 비면 코드 기본값 + Error 로그). `FCoopRuleConfig`는 `FEnemyCombatConfig.Rules`에 중첩된 채 적 에셋 안에 있다(보스/잡몹별로 다르게 둘 수 있음). Networking asmdef에 `ProjectEXO.Combat.Data` 참조 추가. 남은 것: 기획자 입력용 인스펙터 정리, 적 종류별 에셋 추가.
- **미정 규칙:** 플레이어 사망·부활(지금은 디버그 버튼), 적 공격 피해(20/35는 임시로 과함), 강공격 충전 중 이동 가능 여부, 공격 후딜 회피 캔슬, 원거리 무기.
- **연출:** 히트스톱·이펙트·사운드 없음. 적 경직 애니메이션은 Hit 자리 표시자.

## 변경 이력
- 2026-11-17: 데모 검 메시 `SM_Sword_Long`(1.96m)·`M_Sword_Long`을 `Art/Weapons/Sword/`에 추가(테스트용). 프리팹 연결 없음.
- 2026-11-17: 검(Mob01) 세트에 걷기 7개 추가(전투 옆걸음 2·뒷걸음 1·가드 걸음 4, Locomotion 16, 총 56개). 코드·프리팹·컨트롤러 변경 없음, Play NOT RUN.
- 2026-11-17: 검(Mob01) 세트에 피격 17개 추가(공중 피격 제외, HitReact 14·Death 4, 총 49개). 코드·프리팹·컨트롤러 변경 없음, Play NOT RUN.
- 2026-11-17: 검(Mob01) 세트에 패링 반격 클립 1개 추가(`Mob_01/Clips/Sword/ParryCounter/`, 32개). 코드·프리팹·컨트롤러 변경 없음, Play NOT RUN.
- 2026-11-17: 애니메이션 세트 3개를 `Art/Characters/Hero/Models/`에서 기존 아트 폴더 규칙 `Art/Animation/<대상>/Clips/<세트>/`로 이동(쌍검·궁수 → Hero, 검 → Mob_01, 궁수 마스크 → Hero/Masks; GUID 유지, 끊긴 참조 0, EditMode 478/478 PASS). 문서 현재 경로 갱신(이력 줄은 그대로).
- 2026-11-17: §4에 검(Sword Animations) 세트 추가 — 금군(Mob01) 기획에 쓰는 클립 31개만 Y-up 변환 후 임포트(`Hero/Models/Sword/`, `AV_Sword_Humanoid`). 코드·프리팹 변경 없음, Play NOT RUN.
- 2026-11-13: 디버그 적 부활 키 F5(`CombatDebugHud`, 모든 적 리셋 RPC) 추가, HUD 조작 안내에 가드 반영. DEC-062 훈련 보스 시험용 Arrow 공격·원거리 패링 시 적 경직 없음.
- 2026-11-13: 스모크 11·20 활 구간 FAIL 원인 = 스크립트의 슬롯 직접 쓰기(공유 인벤토리 보유 검증이 되돌림). 스크립트 11·20·30 장착 단계를 인벤토리 추가 + `TryEquipSlot`으로 수정, 재실행 11·20 PASS. 강화 화살 피해가 일반 화살보다 낮게 나오는 설계 문제 확인 → 개발자 결정: 강화 공격 사주 보정 = 원래 스킬·반격 중 큰 쪽(`NetworkEnemy.ServerApplyMeleeHit`), EditMode 343/343 PASS, Play 재확인 NOT RUN
- 2026-11-13 (DEC-060): 가드 추가·패링 자동 반격 제거(다음 공격 강화). 1인 스모크 41(가드)·40·10 PASS, 11·20 활 구간은 장비 교체가 되돌려져 FAIL(무관 추정). 스모크 스크립트 40 `FTraceHit` 인자 갱신, 41 추가
- 2026-11-11 (DEC-059): 스킬 피해 보정이 주스킬 +20%에서 명식의 스킬 5종 배율로 바뀜. 1인 호스트 Play PASS(`LV_NetSpike`, 개발자 승인 1회) — 상세 `Saju_StatContribution.md` §8.5. `/combat-smoke` 11·20의 활 구간은 활을 보유하지 않아 장착이 호스트에서 되돌려지므로(DEC-054) 지금 스크립트로는 검증되지 않는다(스크립트 갱신 필요, 이번 변경과 무관). 2인 MPPM Play PASS(호스트에서 읽은 값 — 게스트 명식 도착·배율·게스트 반격 200.76, §8.6), 게스트 화면 NOT RUN.
- 2026-11-06 (DEC-044): AC_Player 상체 레이어(충전 자세)·2D 방향별 이동 블렌드, 활 충전 자세·스트레이프 클립 연결. EditMode 179/179 PASS(신규 6건), Play NOT RUN.
- 2026-11-06 (DEC-045): 상체 레이어 가중치 방식, 충전 시작/끝 이벤트 동기화, 이동 방향값 조건화·걷기 링 삭제, 활 왼손 장착. EditMode 180/180 PASS(신규 1건, 2건 기대값 변경), Play NOT RUN.
- 2026-11-06 (DEC-046): 쌍검 이동 클립 임포트 수정, 조준 보정, 아처 활 메시·시위, 네트워크 벤치마크. EditMode 185/185 PASS(신규: 벤치마크 3·무기 본 2), Play NOT RUN.
- 2026-11-06 (DEC-047): 패링 방향 제한, BowRig(크기·시위 잡기·날개 휨), PF_Item_Bow 표시 교체. EditMode 193/193 PASS(신규: 패링 범위 8), Play NOT RUN. 큐브 활 삭제는 개발자 몫.
- 2026-11-07 (DEC-048): 활 당기는 손 IK, 클립 자세 완료 비율, 클립 날개 굽힘 무시. EditMode 197/197 PASS(신규 4: TwoBoneIKTests), Play NOT RUN.
- 2026-11-06 (DEC-042·043): 연타 후딜 캔슬 수치 `LightComboCancelDelay` 추가, 활 무기에 궁수 애니메이션 세트(`DA_AnimSet_Bow`, `AC_Player_Bow`) 연결. EditMode 173/173 PASS(신규 3건), Play NOT RUN.
- 2026-11-06 (DEC-041): 공격 중 패링 캔슬을 무기별 플래그로 구현(기본 후딜만, 전 구간은 플래그). 반격·회피공격·활 발사 포함. 플레이어 공통 패링 캔슬 플래그 제거. EditMode 170/170 PASS(신규 6건), Play NOT RUN.
- 2026-11-04 (DEC-040, 롤백): 적 앞 정지 대상 탐색을 피격 영역 레지스트리 순회(A)·균일 격자(B)로 바꾸는 안을 구현·벤치마크(적 3~100개)한 뒤 개발자 결정으로 `Physics.OverlapSphereNonAlloc` 유지. 추가했던 `HurtboxRegistry.cs`·`HurtboxRegistryTests.cs`·`RootMotionStopQueryBenchmarkTests.cs` 삭제, `Hurtbox.cs` 원복. 측정 표는 §5에 보존. EditMode 164/164. 최적화 전·후 보고 규칙 DEC-039는 유지.
- 2026-11-04: 궁수 애니메이션 세트 67개·`SK_Archer`(활 메시 분리)·공용 아바타·마스크를 §4 규칙대로 추가(`Art/Characters/Hero/Models/Archer/`, `Art/Characters/Archer/`). 모델·애니 모두 블렌더로 Y-up 재출력해 몸 높이 문제 해결. 코드·프리팹·컨트롤러 변경 없음, 체크인 전.
- 2026-11-04 (DEC-037): 활 조준점에 차징 게이지 원 추가(`Design/UI/Combat_HUD.md`), `BowDraw` 큐에 VARCO Sound 활시위 클립 연결(`Feedback_Cues.md`). EditMode 164/164, Play NOT RUN.
- 2026-11-04 (DEC-035): 개발자 테스트 피드백으로 조준선을 점 하나로 되돌리고 낙차 예측(마커·낙차선·`ProjectileTrajectory`·`TryGetLaunchPreview`) 삭제. EditMode 164/164.
- 2026-11-04 (DEC-033·034): 활 당기는 중 회피·패링(충전 버림), 활 반격 0.8, 완충 후 장력 흔들림, 낙차 예측 조준선, 화살 지형 꽂힘, VARCO 화살 모델, 활시위 큐 자리, 줍기 테두리 [임시]. EditMode 165/165, Play NOT RUN.
- 2026-11-04 (DEC-032): 활 어깨 너머 조준(카메라 `PlayerCameraData`/`DA_PlayerCamera`, `SetAiming`·`TryGetAimPoint`, `FCombatInput.AimPoint`, `bIsAiming`), HUD 조준선 `AimCrosshair`. EditMode 161/161, Play NOT RUN.
- 2026-11-04: `/combat-smoke solo` 재실행 — 시나리오 20 수정(적 HP 5000·시작 시 락온, 개발자 지시), 10·11·20 스크립트가 호스트 자신의 플레이어를 고르도록 수정. 20은 ⑦(활 발화) 외 PASS, ⑦ FAIL(활이 쌍검 루트 이동 사용). 코드 변경 없음.
- 2026-11-04 (DEC-031): 적 앞 정지를 "정면 정지·사선 슬라이드"로 변경(`RootMotionHeadOnAngle` 30°). 결정 로그를 카테고리 파일(`Docs/AI/Decisions/`)로 분리하면서 로컬 결정 DEC-023~028을 DEC-025~030으로 재번호(서버 cs:17의 DEC-023·024와 충돌 회피). EditMode 129/129, Play NOT RUN.
- 2026-11-04 (DEC-030): 적 앞 정지를 벽 슬라이드로 변경·회피 포함·원뿔 반각 삭제·회피 정지 적용 순서 수정. `/combat-smoke solo` 10·11·40 PASS, 20 FAIL 2회째(적 둘레 회전) → 결정 대기. 오버랩 비용 측정 기록.
- 2026-11-04 (DEC-029): 루트 모션 적 앞 정지(`RootMotionLimiter`, `LimitRootMotionNearTargets`, `FActionAnimation.bStopAtTarget`, `DA_PlayerCombat` 정지 수치 3개). EditMode 129/129 PASS, Play 재검증 NOT RUN.
- 2026-11-04 (DEC-028): SK_Hero → SK_Mannequin 교체(PF_Player·PF_Enemy, 참조 15개 재연결, 적 붉은 톤 머티리얼), SK_Hero.fbx·씬의 SK_Hero 인스턴스 삭제, 손가락 본 기반 장착 축·`Mount` 손 기준 고정, 쌍검 메시 재출력 반영, `ForwardAssistLength` 1.1→0. 팀원 cs:15·16의 이 문서 변경을 로컬 수정본에 병합. `/combat-smoke solo`: 10·11·40 PASS, 20 FAIL(루트 모션 목표 지나침).
- 2026-11-03 (3차, DEC-025·026·027): 상태별 루트 모션(`AnimatorRootMotionRelay`), 무기별 애니메이션 세트(`PlayerAnimationSetData`, `DA_AnimSet_DualBlade`), 왼손 무기(`OffHandSocket`·`ConfigureOffHandBlade`), AC_Player/AC_Enemy 쌍검 클립 연결, `PF_Weapon_DualBlade`(+OffHand)·`DA_Weapon_DualBlade`로 교체, `PF_Weapon_Sword`·`A_Hero_SwordSlash.fbx` 삭제, 적 공격 클립 직접 참조. EditMode 123/123 PASS, Play NOT RUN.
- 2026-11-03 (2차): 쌍검 세트 체크인(cs:14) 반영, 클립 카탈로그 `Hero_DualBlade_Clips.md` 링크 추가.
- 2026-11-03: 쌍검 애니메이션 세트 128개·공용 아바타·쌍검 무기 메시를 §4 규칙대로 추가(`Art/Characters/Hero/Models/DualBlade/`, `Art/Weapons/Sword/`). 코드·프리팹·컨트롤러 변경 없음, 체크인 전.
- 2026-11-01 (18차): 사망·부활·체크포인트 2인 스모크 PASS (`Respawn_Checkpoint.md` §6). MPPM 클론이 메인의 Play에 동기화되지 않은 경우가 있어 클론 인스턴스에서 직접 Play를 시작하는 절차를 `/combat-smoke`에 추가.
- 2026-11-01 (17차, DEC-018): 사망·부활·체크포인트 구현(`Respawn_Checkpoint.md`). `NetworkPlayer`에 RespawnPosition·ReviveProgress, `NetworkEnemy.CheckpointIndexOnDeath`, 씬에 `PartyRespawnManager`·체크포인트 2개. 디버그 부활 버튼은 체크포인트 경로로. EditMode 90/90. Play NOT RUN.
- 2026-11-01 (16차): UVCS cs:7 Checkin "전투 수치를 ScriptableObject 에셋으로 분리" (개발자 승인, 작업 내용을 풀어 쓴 한국어 코멘트, UTF-8 BOM). 제외: `Assets/_Test`, URP 자동 마이그레이션 파일 2개.
- 2026-11-01 (15차): Phase C 이후 `/combat-smoke solo` PASS. 스킬 기대표(활 피해 51)·스크립트 00(게이트 Refresh) 수정.
- 2026-11-01 (14차, Phase C): 수치 클래스를 Combat.Data로 이동 + ScriptableObject 래퍼·DA_ 에셋 4개, 프리팹 참조 교체. 컴파일 Error 0, EditMode 78/78. Play 재검증 NOT RUN.
- 2026-10-31 (13차): UVCS cs:6 Checkin "Add: Combat foundation + Phase B rule core (DEC-009~016)" (개발자 승인). 제외: `Assets/_Test`, URP 자동 마이그레이션 파일(`Mobile_RPAsset.asset`, `URPProjectSettings.asset`).
- 2026-10-31 (12차): 2인 협동 스모크(MPPM 클론 자동 접속) PASS. `NetworkSpikeBootstrap`에 MPPM 태그 자동 Host/Join 추가, `/combat-smoke`·`/hero-asset-swap` 스킬 작성, 명령 호출 = 1회 Play 승인 규칙(CLAUDE.md §5).
- 2026-10-31 (11차): Phase B 1인 스모크(승인) PASS(부분) 기록.
- 2026-10-31 (10차, Phase B): 규칙 코어 호스트 연결, `FEnemyCombatConfig.Rules`(그로기·상태 배율 필드 이동), `NetworkPlayer.ElementValue`, HUD 오행·표식 표시, `ParryRules`로 판정 위임, 원거리 회피공격 허용. EditMode 78/78.
- 2026-10-30 (9차): 비무장 캐릭터·검 VARCO 생성 완료(다운로드는 웹 에디터 필요). 교체 절차를 §8에 기록. 코드·프리팹 변경 없음.
- 2026-10-30 (8차): DEC-014 리팩터 1인 스모크(승인) PASS 기록 — 리팩터 전과 같은 수치·상태 전이.
- 2026-10-30 (7차, DEC-014): 무기 전략 패턴 도입. `IWeaponStrategy`/`IWeaponHost`/`FActionSpec`, `WeaponDefinition`(Melee/Ranged) + 무기별 설정 분리, 컨트롤러의 근/원거리 분기 제거(`Charging` 단일 상태), 호스트 배율을 장비 정의에서 해석, 무기 프리팹에 정의 부착, EditMode 14개 추가(28/28). Play 재검증 NOT RUN.
- 2026-10-30 (6차): DEC-012 1인 스모크(승인) PASS 기록.
- 2026-10-30 (5차, DEC-012): 원거리 장비 중 락온 불가·자동 해제, 공격 중 입력 버퍼 제거, 패링·회피 후딜 캔슬 플래그(기본 꺼짐). Play 검증 NOT RUN.
- 2026-10-30 (4차): 승인 2회차 1인 스모크 — 근접 적중(보조 캡슐) PASS, 아이템 전 경로 PASS, 락온 시야각·사망 시 해제 PASS. 자동 전환은 적 2기 필요(NOT RUN).
- 2026-10-30 (3차, DEC-011): 1인 스모크(승인) 결과 기록 — 연타→강공격 아님 확인, 활 발사·적중 PASS, 검 궤적 단독 적중 FAIL → 보조 캡슐·장착 축 추가. 락온 시야각·자동 전환, 아이템(E 줍기/R 사용/재화 자동 흡수/장비 해금) 추가. 재검증 NOT RUN.
- 2026-10-30 (2차, DEC-010): 조작 개정(좌클릭 탭/홀드, 우클릭 패링, T 락온), 락온을 캐릭터 방향 고정+카메라 자유로 변경, 장비 시스템·임시 무기 프리팹·한조식 투사체 추가. Play Mode 미실행(NOT RUN).
- 2026-10-30: 초기 작성. 에셋 이동(DEC-009), 입력 액션, 전투 상태기계·검 판정·락온, 적 AI·공격 재생, 보고 RPC, 프리팹·컨트롤러·씬, 1인 스모크 PASS, NRE 1건 수정.

## 2026-11-21 변경 — 쌍검 강공격 충전 자세 (개발자 지시)
- **클립:** `A_Hero_DualBlade_Combo_04`(30fps, 60프레임)를 커브 복제로 나눔 — `_Windup`(0~9프레임, 0.30s) · `_Release`(10~59프레임, 1.67s). 원본 FBX는 그대로. 위치 `Assets/Art/Animation/Hero/Clips/DualBlade/Attack/`.
- **연결:** `AC_Player` Heavy 상태 = Release, UpperBody Charge 상태 = Windup(자리표시 클립 대신). `AC_Player_Bow` Override는 새 키로 다시 매핑(Windup→Archer_Combo01_01, Release→Archer_Combo04_01, 활 동작 변화 없음). `Any→Heavy` 전환 0.05→0.2초(하체가 걷기에서 공격 자세로 섞여 넘어감). `DA_AnimSet_DualBlade` Heavy = Release, 충전 클립 = Windup(0~1), 섞임 0.2/0.2초, 숨쉬기 폭 0.2·주기 2.2초.
- **동작:** 충전 중 하체는 진행 중이던 이동 애니메이션 그대로, 상체(마스크 `AM_Player_UpperBody`)만 충전 비율 = Windup 위치(0%=0프레임, 100%=9프레임). 완충 뒤 `FChargeAnimation.EvaluateHold`가 끝 위치에서 폭만큼 앞쪽으로 갔다 오는 코사인 흔들림(숨쉬기). 상체 레이어 가중치는 선형 진행값에 smoothstep을 씌워 적용(활 포함 공통 — 시작·끝이 부드러움).
- **규칙 변경:** 완충 전에 놓으면 공격 없이 `EWeaponRequestKind.EndCharge` → Idle, 스태미나 소모 없음(이전: 약한 강공격). 칼에서 `HeavyStaminaCost`·`HeavyMultiplier`는 더 쓰지 않는다. 완충인데 스태미나 부족이면 이전대로 전부 소모 + 약한 강공격. 충전 중 이동 = 입력 × `FMeleeWeaponConfig.ChargeMoveSpeedScale`(쌍검 0.4, 0이면 이동 불가), 활은 1. `HeavyWindup` 0.2→0(준비 동작을 충전 중에 미리 하므로 놓자마자 판정, Release 재생 속도 1.75배로 이전과 같음).
- **변경 파일:** `PlayerAnimationSetData.cs`, `FMeleeWeaponConfig.cs`, `IWeaponStrategy.cs`, `MeleeWeaponStrategy.cs`, `RangedWeaponStrategy.cs`, `PlayerCombatController.cs`, `PlayerAnimatorDriver.cs`, `AC_Player.controller`, `AC_Player_Bow.overrideController`, `DA_AnimSet_DualBlade.asset`, `DA_AnimSet_Bow.asset`(숨쉬기 0), `DA_Weapon_DualBlade.asset`, 새 클립 2개, `WeaponStrategyTests.cs`, `AnimationSetDataTests.cs`.
- **검증:** 컴파일 Error 0, EditMode 621/621 PASS(새 테스트 4개, 바뀐 규칙에 맞춰 기대값 수정 2개). Play·2인 NOT RUN.
- **미해결 위험:** 공격 전환 0.2초 동안 걷는 팔이 약하게 비칠 수 있음, 상체 마스크의 몸통에 골반 회전이 포함되는지 미확인(상하체 비틀림), 걸으며 충전 시 이동 방향으로 몸이 돎(락온이 아니면), 덜 찬 상태 취소 시 상체 0.2초 복귀.
