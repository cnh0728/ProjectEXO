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
| Space | 점프 | 행동 중에는 불가 |
| LMB 짧게 (< 0.25s) | 일반공격 3연타. **공격 중에는 입력을 받지 않고**, 후딜이 끝난 뒤 0.4s 안에 다시 누르면 다음 타 (DEC-012) | 마지막 타 = 표식 조건. 근거리 장비 |
| LMB 홀드 (근거리) | 강공격 충전 → 놓으면 발동 (1.0s 이상 = 완전 충전) | 완전 충전 = 표식 조건 |
| LMB 홀드 (원거리) | 활 당기기 → 놓으면 발사. **한조식: 홀드 시간에 따라 속도·비거리·배율** (최소 20%~100%) | 당기는 동안 이동 가능. **원거리 장비 중에는 락온 불가 — 카메라 전방으로 직접 조준**(DEC-012). 표식 조건(발화)은 Phase B |
| RMB | 패링 (0.2s 판정 창) → 성공 시 반격 자동 발동 | 패링 불가 공격이면 기력만 소모하고 그대로 맞음. 원거리 장비 중에도 가능 |
| Shift | 회피 (이동 방향, 무입력 시 뒤로) 무적 0.05~0.35s | 회피 중 LMB → 회피공격(근거리), 정밀 회피(0.25s 안) 시 표식 조건 |
| T | 락온 토글: **카메라 전방 ±60° 안 가장 가까운** 적에게 **캐릭터 방향 고정** (20m 안) | 다시 누르면 해제. 잡은 뒤 다른 적이 가까워져도 바꾸지 않음. **잡은 적이 죽으면 시야각 안 다음 가까운 적으로 자동 전환, 없으면 해제**(DEC-011). 25m 밖이면 해제. **카메라는 자유** |
| E | 줍기 (근처 2m 안 소모품·장비) | 재화는 1.5m 안에서 **자동 흡수**. 장비(활)를 주우면 무기 슬롯 2 해금 |
| R | 소모품 사용 (회복약 +40 HP [임시]) | 슬롯 1종, 최대 5개 [임시]. 행동 중이 아닐 때 |
| 1 / 2 | 무기 슬롯 전환 (검 / 활) | 행동 중이 아닐 때만. 모든 피어에 동기화 |
| Esc / 클릭 | 커서 해제 / 잠금 | 디버그 패널 밖 클릭 |

입력 에셋: `Assets/InputSystem_Actions.inputactions` Player 맵 — `Attack`(LMB) `Parry`(RMB, 게임패드 LB) `Dodge`(LeftShift, B) `LockOn`(T, R3) `Previous`/`Next`(1/2). `Sprint`·`HeavyAttack` 액션은 제거.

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
| `Assets/Art/Characters/Hero/Models/SK_Hero.fbx` | 개발자 제공 Humanoid 모델 (`_Test/SwordTest/Hero_Rigged.fbx`에서 GUID 유지 이동). 정점 34만 개, 키 약 1.0m → 프리팹에서 1.75배 |
| `.../Models/A_Hero_SwordSlash.fbx` | 클립 `A_Hero_SwordSlash`. 원본 152프레임 중 뒤 절반이 정지 자세라 0~76프레임(2.53s)으로 트림 |
| `.../Textures/T_Hero_BaseColor.png`, `T_Hero_Normal.png`, `Materials/M_Hero.mat`, `M_Hero_Enemy.mat`(붉은 톤) | 이동·생성 |
| `Assets/Animation/Player/AC_Player.controller` | 파라미터 Speed, bIsGrounded, ActionSpeed, 트리거 Attack1/2/3·Heavy·Dodge·Parry·Hit·Death. Locomotion(블렌드 트리)·Airborne·동작 상태 (Any State → 트리거, 종료 시 Locomotion) |
| `Assets/Animation/Enemy/AC_Enemy.controller` | Speed, ActionSpeed, bGroggy, 트리거 Attack0/Attack1/Hit/Death, Groggy 상태 |
| `Assets/Prefabs/Weapons/PF_Weapon_Sword.prefab`, `PF_Weapon_Bow.prefab`, `PF_Projectile_Arrow.prefab` | 임시 무기(프리미티브). 검은 `BladeBase`/`BladeTip` 마커, 활은 `Muzzle` 마커. `PlayerEquipment`가 오른손 본에 붙이고 (손−팔뚝) 방향을 칼날 +Y로 맞춘다. 캐릭터 모델에 구워진 검과 겹쳐 보이는 것은 **무기 없는 모델이 올 때까지의 임시 상태** |
| `Assets/Prefabs/Items/PF_Item_Currency.prefab`(엽전 10, 자동 흡수), `PF_Item_Potion.prefab`(회복약 +40), `PF_Item_Bow.prefab`(활 → 무기 슬롯 2 해금) | `WorldItem` + `NetworkWorldItem` + 트리거 구. `LV_NetSpike`에 엽전 3·회복약 1·활 1 배치. **플레이어는 검만 들고 시작**하며 활은 월드에서 E로 주워야 2번 슬롯이 열린다 |
| `Assets/Prefabs/PF_Player.prefab` | CharacterController(1.8/0.35) · NetworkObject · NetworkTransform(Owner) · NetworkAnimator(Owner, 자식 Animator 참조) · Motor · InputReader · AnimatorDriver · CombatController · LockOnTargeting · WeaponTrace · NetworkPlayer. 자식 `SK_Hero`(1.75배) · `Hurtbox`(트리거 캡슐) · `TeamMarker`(머리 위 구, 호스트 파랑/접속자 주황) |
| `Assets/Prefabs/PF_Enemy.prefab` | CharacterController · NetworkObject · NetworkTransform(**Server**) · NetworkAnimator(Server) · EnemyAnimatorDriver · WeaponTrace(Enemy) · EnemyAttackPlayback · EnemyBrain · LockOnTarget · NetworkEnemy. 자식 `SK_Hero`(M_Hero_Enemy) · `Hurtbox` |
| `Assets/Scenes/LV_NetSpike.unity` | `PF_Enemy` 인씬 배치 (0, 0.05, 8), `CombatDebugHud` 추가. `DefaultNetworkPrefabs`에 PF_Enemy 등록 |

### 애니메이션 클립 상태 (중요)
현재 **클립은 `A_Hero_SwordSlash` 하나뿐**이다. 모든 동작 상태가 이 클립을 쓰고, Idle/Run/Airborne/Groggy는 첫 프레임에 고정(timeScale≈0)해 T포즈를 피했다. 이동 중 발이 움직이지 않는 것은 정상(자리 표시자).

VARCO 3D에서 같은 리그로 아래 10개를 생성 완료했으나 **FREE 플랜 다운로드 한도**로 받지 못했다(flow `09c5103c…`, 노드별 taskId는 세션 기록 참조):
`standing_idle_1_looping`(Idle) · `run` · `jump_in_place` · `roll`(회피) · `cross_block`(패링) · `double_slash`(2타) · `two_hand_attack`(강공격·잡기) · `light_hit_forward`(피격) · `convulsion_death` · `injured_pain_idle`(그로기).

**임포트 절차 (클립이 오면):** FBX를 `Assets/Art/Characters/Hero/Models/`에 `A_Hero_<동작>.fbx`로 두고 Rig=Humanoid, 클립 이름을 코드 테이블과 같게 바꾼다 →
`A_Hero_Idle`, `A_Hero_Run`, `A_Hero_Jump`, `A_Hero_Roll`, `A_Hero_CrossBlock`, `A_Hero_DoubleSlash`, `A_Hero_TwoHandAttack`, `A_Hero_LightHit`, `A_Hero_Death`, `A_Hero_Groggy`.
그 다음 AC_Player/AC_Enemy의 해당 상태 Motion만 교체하고 Idle/Run의 timeScale을 1로 되돌린다 (`PlayerAnimatorDriver.ActionClips`의 ClipName과 일치해야 ActionSpeed 길이 보정이 동작한다). FBX마다 메시가 포함돼 약 69MB이므로 클립만 `.anim`으로 복제하고 FBX는 저장소에 넣지 않는 쪽을 권한다.

**쌍검 애니메이션 세트 (2026-11-03 추가, 아트 담당 요청, UVCS cs:14):** 언리얼 `Orientalism Dual Blade Anim Set`을 위 규칙에 맞춰 넣었다. 코드·프리팹·컨트롤러 변경 없음(아직 어느 상태에도 연결 안 함).
- 위치: `Assets/Art/Characters/Hero/Models/DualBlade/{Locomotion,Attack,Defence,ParryCounter,Dodge,HitReact,Down,Death,Equip,Pose}/A_Hero_DualBlade_<동작>` — FBX 119(메시 없는 애니 전용, 개당 약 0.6MB, 합계 약 75MB) + 패링→카운터 합성 `.anim` 9. 클립 이름 = 파일 이름.
- 임포트: Humanoid, `avatarSetup=CopyFromOther` → 공용 아바타 `DualBlade/AV_DualBlade_Humanoid.asset`(UE4 마네킹 리그 기준). SK_Hero 아바타로 리타겟되어 재생된다.
- 루트: 루프 이동(Idle·Strafe·Run_Front·LieDown_Idle·Stun·Pose) = 제자리, 그 외 = XZ 루트 모션(회전·높이는 포즈에 굽힘). `PF_Player`는 `applyRootMotion=false`이므로 연결 시 액션 클립의 이동을 쓸지 정해야 한다.
- 무기: `Assets/Art/Weapons/Sword/SM_Sword_DualBlade.fbx`, `Materials/M_Sword_DualBlade.mat`(URP Lit), `Textures/T_Sword_DualBlade_D.tga`. `PF_Weapon_Sword`에는 연결 안 함. 2026-11-03 블렌더로 재출력(`.meta`·GUID 유지): 언리얼에서 3배로 키워 쓰던 메시라 3배를 굽고, **칼날 +Y·손잡이 중앙 원점·루트 회전 0** (`/hero-asset-swap` 4단계 기준). 길이 0.84m, 칼날 시작 y≈0.12(`BladeBase`), 칼끝 y≈0.77(`BladeTip`), 휘어진 도라 칼끝이 x≈-0.09로 치우침, 칼날 면의 법선은 ±Z(코등이 포함 최대 두께 3cm). 배치 검사로 확인.
- 전체 목록·영상: 노션 "Orientalism Dual Blade 애니메이션 리스트"(파일 이름 동일).
- 검 없는 테스트 캐릭터 (2026-11-03 추가, 개발팀 요청 — `SK_Hero`는 검이 메시에 붙어 있어 새 검과 겹침): `Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx`(UE4 마네킹, Humanoid `CreateFromThisModel` — 쌍검 클립의 원본 리그라 리타겟 오차 없음), `Materials/M_Mannequin_Body`·`M_Mannequin_ChestLogo`(URP Lit), `Textures/T_Mannequin_N`·`_AO`·`_Logo_N`. 언리얼 원본 FBX는 루트에 축 변환(X 270°)이 남아 헷갈려서, 블렌더에서 Y-up·미터 단위로 다시 내보내 교체했다(2026-11-03, `.meta`·GUID 유지, 아바타 재생성 52본). 이제 루트 회전 0·크기 1(키 1.83m)로 그대로 서고, 쌍검 Idle·Combo 재생 중에도 서 있음·발 바닥 0m를 배치 검사로 확인했다. 계층: `root`(본) + `SK_Mannequin`(메시). 손 본 축은 언리얼 리그 그대로라 `HandLocalBladeAxis`는 이 모델 기준으로 다시 뽑아야 한다. **Epic 콘텐츠라 라이선스 미확인**(`RISKS.md` R-001) — 테스트용, 출시 전 교체 전제.
- 검증(배치 모드, Play 없음): 아바타 valid·human PASS, 클립 128/128 Humanoid·이름 일치 PASS, 무기 머티리얼·텍스처 PASS, SK_Hero에 4개 클립 샘플링(NaN 없음, 손·발 이동 정상) PASS. 리타겟 경고는 본 위치 오차 1~3mm 수준(정상). Game View 재생은 NOT RUN.

## 5. 설계 근거·주의
- **검 궤적:** 플레이어는 장착한 무기 프리팹의 `BladeBase→BladeTip` 선분을 쓴다(실제 보이는 검 위치). 단 생성 클립 SwordSlash는 팔을 앞으로 뻗지 않아(샘플링: 칼끝이 루트 기준 전방 0.6m까지만 나감) 실제 궤적만으로는 1m 밖의 적을 맞힐 수 없었다(스모크에서 확인). 그래서 **임시로 칼날 밑동에서 캐릭터 정면으로 1.1m 보조 캡슐**(`WeaponTrace.ForwardAssistLength`)을 함께 검사한다. **제대로 된 공격 클립이 오면 0으로 내린다.** 적은 아직 구워진 검이라 손 본 + 정면 근사다.
- **검 장착 축:** 메시의 검 정점이 손 본에 가중돼 있지 않아 메시에서 축을 뽑을 수 없었다. 가드 자세(클립 n=0.7)에서 칼날이 정면·약간 위를 보도록 손 로컬 축 `(-0.043, -0.290, -0.956)`을 역산해 슬롯 `HandLocalBladeAxis`에 넣었다. 무기 없는 모델·새 클립이 오면 같은 방법으로 다시 뽑는다.
- **락온(DEC-011·012):** 시야각(카메라 전방 ±60°) 안 가장 가까운 적. 대상이 죽으면 시야각 안 다음 적으로 자동 전환, 없으면 해제. 거리 이탈은 해제만. 원거리 무기로 바꾸면 해제되고 T는 무시된다.
- **전략 패턴·수치 위치(DEC-014):** 이전에는 `PlayerCombatController.TickIdle`이 `WeaponType == Ranged`로 분기하고 `HeavyCharge`/`RangedCharge` 상태를 따로 가졌다(하드코딩). 이제 무기 프리팹의 `WeaponDefinition`이 전략과 수치를 든다(B안: 슬롯 enum 팩토리 A안보다 변경 범위는 크지만 "장비가 공격을 결정"이 프리팹 교체만으로 성립하고 Phase C의 `DA_Weapon` SO로 가기 쉬움). 일반·강공격·원거리 수치는 `FPlayerCombatConfig`에서 `FMeleeWeaponConfig`/`FRangedWeaponConfig`로 옮겼고 `PF_Player`의 기존 직렬화 값은 코드 기본값과 같아 손실 없음(YAML 확인). 호스트의 배율 계산(`NetworkEnemy.ResolveMotionMultiplier`)은 반격·회피공격만 플레이어 설정에서, 나머지는 공격자의 복제된 장비 정의에서 받는다 — 클라이언트가 보낸 값이 아니라 호스트가 가진 프리팹 값이므로 판정 분리 원칙(README §3)은 유지된다. 전략은 순수 C#이라 EditMode로 검증한다(`WeaponStrategyTests`). 슬롯의 `Type` 필드는 출처를 하나로 두기 위해 제거했다.
- **행동 중 입력(DEC-012):** 공격 진행 중에는 어떤 스킬 입력도 받지 않는다(이전의 연타 버퍼는 "첫 타 도중 다음 타가 예약되는" 느낌을 줘 제거). 패링·회피로 후딜을 끊을지는 미정이라 `FPlayerCombatConfig.bAllowDodgeCancelInRecovery / bAllowParryCancelInRecovery`(기본 꺼짐)로 후딜 구간 캔슬 경로만 두었다.
- **아이템(DEC-011):** 인벤토리는 호스트 소유 NetworkVariable(재화·소모품 개수·해금 무기 비트마스크). 줍기는 호스트가 요청자 거리를 검증(허용치 1m)하고, 재화는 호스트가 매 틱 거리 검사로 자동 흡수한다. 소모품은 한 종류·최대 5개 [임시], 회복량은 마지막에 주운 아이템 기준. 아이템 정의는 Phase C에서 ScriptableObject로.
- **장비 분리(DEC-010):** 캐릭터와 무기를 분리하기 위해 `PlayerEquipment`가 손 소켓에 무기 프리팹을 붙인다. 생성 리그마다 손 본 축이 달라 장착 순간의 (손−팔뚝) 방향을 칼날 +Y로 삼고, 모델 확대(1.75배)를 상쇄해 무기는 미터 단위로 보이게 한다. 손 모델이 바뀌면 슬롯의 오프셋만 조정한다. 무기 없는 캐릭터는 개발자가 VARCO로 재생성해 제공한다.
- **원거리(한조식):** 당긴 비율 r(최소 0.2)로 속도 18→45 m/s, 배율 0.25→0.6을 보간한다. 중력 포물선이라 비거리가 홀드에 따라 달라진다. 발사자가 스피어캐스트로 판정하고 다른 피어에는 같은 초기 속도의 연출용 복제만 보낸다(위치는 결정적 적분이라 거의 같다). 락온 중에는 대상 조준점으로, 아니면 카메라 전방으로 쏜다.
- **클립 길이 보정:** 생성 클립 길이는 제각각이고 전투 타이밍은 설정값(초)이므로, 상태 속도 배수 `ActionSpeed = 클립 길이 ÷ (준비+활성+후딜)`로 맞춘다. NetworkAnimator가 float 파라미터를 동기화하므로 원격도 같은 속도다.
- **트리거 동기화:** NGO는 트리거를 `NetworkAnimator.SetTrigger`로만 보낸다. Gameplay는 `IAnimatorTriggerSink`로 요청만 하고 Networking이 구현을 끼운다.
- **판정은 각자 화면:** 적 공격 재생은 모든 피어에서 수신 시점부터 돌고, 맞은 쪽이 판정한다. 호스트는 결과만 받아 중복·지연 보고를 거른다. 같은 프레임에 패링 보고 → 호스트 `Cancel`이 일어나 재생 중 참조가 끊길 수 있어 `EnemyAttackPlayback.Tick`에 재확인을 넣었다 (스모크에서 발견·수정).
- **HP 소유:** 플레이어 HP도 호스트가 쓴다. 소유자는 값이 0이 되면 사망 연출, 0→양수면 부활(디버그) 처리.
- **배율의 출처:** 강공격 "완전 충전"은 공격자가 보고한 `bMarkCondition`으로 구분한다. 2인 협동 PvE라 수용하되 부정 보고 위험은 README §3에 기록된 대로 낮은 우선순위.
- **적 AI:** 추적 → 사거리 안 쿨타임마다 휘두르기(패링 가능)/잡기(패링 불가) 교대. 애니메이션은 제자리, 이동은 CharacterController만. 플레이어 사망 시 가장 가까운 생존 플레이어로 대상 변경.
- **성능:** SK_Hero는 정점 34만 개. 플레이어 2 + 적 1이면 100만 정점이 스킨된다. 개발자가 리토폴로지(1~3만)로 줄이는 것을 권한다 (VARCO Remesh는 FREE에서 막힘).

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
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
7. 사망 시 HUD `부활 (디버그)`, 적 HP 0이면 `적 리셋 (디버그)`.
7-1. **아이템**: 노란 구(엽전) 근처 1.5m 안에 가면 자동으로 사라지고 HUD `재화`가 10씩 오른다. 붉은 캡슐(회복약) 근처에서 HUD `[E] 줍기`가 뜨고 E → `소모품 1개`. HP가 깎인 뒤 R → +40. 활(4, 0.7, 0) 근처에서 E → HUD `활: 해금`, 그 전에는 2 키가 먹지 않는다. 상대 화면에서도 아이템이 사라지는가.
7-2. **락온 자동 전환**: 적이 하나뿐이라 지금은 "적이 죽으면 락온 해제"만 확인 가능. `적 리셋` 후 다시 T. 카메라를 적 반대쪽으로 돌린 채 T를 누르면 락온이 걸리지 않아야 한다(시야각 ±60°).
8. 이상 시 콘솔 Error를 알려 주면 된다. 1인 테스트는 `NetworkSessionGate.bAllowSoloForDebug`(커밋 금지).

10-0. **자동 스모크:** `/combat-smoke solo|coop|all` — 절차·스크립트·기대값은 `.claude/skills/combat-smoke/`. 2인은 MPPM Player 2를 띄우고 부트스트랩 태그 `AutoHost`(메인)/`AutoJoin`(Player 2)으로 자동 접속한다 (`NetworkSpikeBootstrap.Start`). 에셋 교체는 `/hero-asset-swap`.
11. **사망·부활·체크포인트 (2인, DEC-018):** `Respawn_Checkpoint.md` §7 참고 — 한 명 사망 → 동료가 3m 안 4초 → 제자리 부활(HP 50, 물약 5). 둘 다 사망 → 3초 뒤 체크포인트 재시작(적 초기화). 훈련용 보스 처치 → `체크포인트: 1`.
10. **Phase B 규칙 (2인 필요):** 호스트(토/원거리)와 게스트(금/반격)로 접속. HUD에 `오행`·`주스킬`이 보이는가. 한 명이 검 3타(마지막 타) 적중 → HUD `표식: P{id}`, 태세 그대로. 다른 한 명이 6초 안에 마지막 타·완충 강공격·패링 후 반격·정밀 회피 공격 중 하나를 적중 → 표식 사라지고 태세 100→75(두 사람 다 주스킬이면 62.5). 같은 사람이 다시 치면 8초 쿨타임(호스트 HUD에 남은 초) 동안 표식이 안 새겨짐. 태세 0 → 적이 그로기(행동 정지, 피해 1.5배) 8초 뒤 태세 100으로 복구. 활로 같은 적에 3발 → HUD `발화 중`, 1초마다 HP 24씩(토 특화) 감소. 활 장비 중 회피 직후 클릭 → 회피공격이 나가는가. 콘솔 Error 0.
9. **DEC-014 리팩터 동작 동일성:** 검으로 탭 3연타(후딜 뒤 유예 안 재입력), 홀드 강공격(충전 HUD %), 활로 당기기·발사·화살 적중 피해, 활 장착 시 락온 해제·T 무시, 회피 직후 공격(검만 회피공격), 2에서 다른 피어 화면의 화살 연출. 콘솔 Error 0.

## 8. 미해결·다음 단계
- **클립 다운로드** (VARCO 한도 초과): 한도가 풀리면 §4 절차로 교체. 그때까지 Idle/Run은 정지 자세.
- **비무장 캐릭터·검 에셋 교체 (2026-10-30, 개발자 지시 "VARCO로 검 없는 캐릭터와 검을 따로 생성")**: 현재 `SK_Hero.fbx`는 검이 몸 앞에 가로로 박힌 단일 메시(연결 요소 분석: 본체 342,500정점 1덩어리, 검 정점은 Head·RightUpLeg 본에 가중)라 임포트 설정으로는 뗄 수 없다. VARCO 플로우 `09c5103c-2f2d-4f31-81e5-9803aaa42785`에 생성 완료(440포인트): ① 기존 캐릭터 이미지에서 검을 지운 T포즈 이미지(EditImage `59945d1b…`) → Generate3D `4becf6ea…`(task `970d6f22-c487-4594-bd96-b72ef0679c72`) → Rig humanoid `e0e661ad…`(task `2c8e6e8d-847f-44ea-82a7-162ec6a02c70`), ② 검 단독 이미지(GenerateImage `6a83429b…`) → Generate3D `19624d18…`(task `8913ef0e-5031-466f-9e90-817b9b361d12`). FREE 플랜이라 MCP 경로 3D 다운로드(fbx/glb)는 "Download limit reached or plan unavailable"로 막힘 → 웹 에디터(3d.varco.ai)에서 내려받아야 한다. 받은 뒤 절차: 리그 FBX → `Assets/Art/Characters/Hero/Models/SK_Hero_Unarmed.fbx`(Humanoid, 머티리얼·텍스처 추출은 §4 절차), 검 FBX → `Assets/Art/Weapons/Sword/`(새 폴더, 승인 필요) → `PF_Player`의 `SK_Hero` 자식을 새 모델로 교체(1.75배, Animator 아바타·`AC_Player`, `NetworkAnimator.Animator`, `PlayerEquipment.HandSocket/ForeArmReference`, `WeaponTrace.BladeBase/BladeDirectionReference`를 새 `RightHand`/`RightForeArm`로 재연결) → `PF_Weapon_Sword`의 프리미티브(Blade/Guard/Grip)를 검 메시로 바꾸고 `BladeBase`/`BladeTip` 마커를 메시 길이에 맞춰 재배치, `HandLocalBladeAxis`와 `ForwardAssistLength` 재도출(새 리그는 손 본 축이 다를 수 있음).
- **Phase B 규칙 코어 (2026-10-31 구현 완료):** `Combat.Core`의 `CoopMarkRules`·`EnemyRuleState`·`MarkCooldownTracker`·`EmberTracker`·`SajuRules`·`ParryRules`·`PostureFormula`·`FCoopRuleConfig`를 `NetworkEnemy`가 호출. EditMode 17항목 PASS. Play·2인 검증 NOT RUN. 남은 것: §5.2 협동 특화 효과(수치 미정), 표식·발화 연출, 클라이언트 HUD의 쿨타임 표시(지금은 호스트만).
- **Phase C (2026-11-01 구현 완료, DEC-017):** 수치 클래스 4개(`FPlayerCombatConfig`·`FEnemyCombatConfig`·`FMeleeWeaponConfig`·`FRangedWeaponConfig`)를 `Assets/Scripts/Combat/Data/`(`ProjectEXO.Combat.Data`)로 옮기고 ScriptableObject 래퍼 `PlayerCombatData`·`EnemyCombatData`·`MeleeWeaponData`·`RangedWeaponData`를 추가했다. 에셋은 `Assets/Data/Combat/DA_PlayerCombat`·`DA_Enemy_TrainingBoss`(StopDistance 1.3)·`DA_Weapon_Sword`·`DA_Weapon_Bow`. `PlayerCombatController`·`EnemyBrain`·`MeleeWeaponDefinition`·`RangedWeaponDefinition`의 인라인 설정 필드는 제거하고 `Data` 참조로 바꿨다(에셋이 비면 코드 기본값 + Error 로그). `FCoopRuleConfig`는 `FEnemyCombatConfig.Rules`에 중첩된 채 적 에셋 안에 있다(보스/잡몹별로 다르게 둘 수 있음). Networking asmdef에 `ProjectEXO.Combat.Data` 참조 추가. 남은 것: 기획자 입력용 인스펙터 정리, 적 종류별 에셋 추가.
- **미정 규칙:** 플레이어 사망·부활(지금은 디버그 버튼), 적 공격 피해(20/35는 임시로 과함), 강공격 충전 중 이동 가능 여부, 공격 후딜 회피 캔슬, 원거리 무기.
- **연출:** 히트스톱·이펙트·사운드 없음. 적 경직 애니메이션은 Hit 자리 표시자.

## 변경 이력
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
