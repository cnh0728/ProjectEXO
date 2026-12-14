---
id: DESIGN-GAMEPLAY-INV-001
area: gameplay / networking / ui
type: feature
status: superseded (2026-11-27, DEC-102 개인 소유 → Item_Accessory.md) — 이전: implemented (2026-11-04) — 컴파일 Error 0, EditMode 150/150 PASS, Play 1인 호스트 PASS. 2인(MPPM)·이어하기 복원·해상도 검수 NOT RUN (§14). **§21 섹션 재구성(2026-11-08, DEC-052)·§21.7 장비 점유(DEC-053): 컴파일 Error 0, EditMode 249/249 PASS, 편집 모드 렌더 PASS, Play 1인 PASS, 2인 PASS(개발자 직접)**
owner: unassigned
related_code:
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/NetworkWorldItem.cs
  - Assets/Scripts/Gameplay/Items/WorldItem.cs
  - Assets/Scripts/Combat/Core/EItemKind.cs
  - Assets/Scripts/Networking/PartyRespawnManager.cs
  - Assets/Scripts/Networking/CheckpointSaveService.cs
  - Assets/Scripts/Save/FCheckpointSnapshot.cs
  - Assets/Scripts/Networking/Hud/CombatHud.cs
  - Assets/Scripts/Networking/Hud/Inventory/InventoryView.cs
  - Assets/Scripts/Networking/Hud/Inventory/InventoryItemCardWidget.cs
  - Assets/Scripts/Networking/Hud/Inventory/InventorySlotWidget.cs
  - Assets/Scripts/Networking/Hud/Inventory/InventoryUiStrings.cs
  - Assets/Scripts/Networking/Inventory/InventoryAccess.cs
  - Assets/Scripts/Combat/Core/EInventorySection.cs
  - Assets/Scripts/Combat/Core/InventoryRules.cs
  - Assets/Editor/InventoryUiPrefabBuilder.cs
  - Assets/Editor/InventoryUiArtGenerator.cs
  - Assets/Scripts/Gameplay/Player/PlayerInputReader.cs
  - Assets/InputSystem_Actions.inputactions
related_decisions: [DEC-011, DEC-014, DEC-017, DEC-018, DEC-019, DEC-021, DEC-022, DEC-023, DEC-024, DEC-052, DEC-053, DEC-054]
last_verified: 2026-11-08 (§21 컴파일·EditMode·편집 모드 렌더)
read_when:
  - "공유 인벤토리·아이템 정의(DA_Item_*)·인벤토리 UI를 구현하거나 바꿀 때"
  - "개인/혼합형 인벤토리로 전환할 때"
  - "체크포인트 스냅샷 Version 2 항목을 바꿀 때"
  - "인벤토리 섹션(물약·장비·획득 아이템)·P1/P2 배지·우리 사주 탭을 바꾸거나 장비 점유 규칙을 넣을 때 (§21)"
---

# 2인 공유 인벤토리 시스템 및 UI (제안)

> **2026-12-07 (DEC-167):** 인벤토리 화면·조작·보관함 용량은 `Design/UI/Inventory_Status.md`로 대체됐다. 이 문서의 UI 절(섹션형·상세 패널·드래그 버리기·레이더)은 옛 설명이다.

개발자 요청(2026-11-04): 두 플레이어가 하나의 인벤토리를 공유하고, 획득한 무기는 두 플레이어가 동시에 장착할 수 있으며(장착은 수량을 소비·점유하지 않음), 장착 상태는 플레이어별 독립, 재화·회복약 수량은 공유, 인벤토리 UI(`I` 토글)를 임시 아트로 구현한다. 향후 개인/혼합형 인벤토리로 전환 가능해야 한다. **이 문서는 분석과 계획이다. 승인 전까지 코드는 바꾸지 않는다.**

## 1. 기존 코드 분석 (확인된 사실)

| 항목 | 현재 구현 | 위치 |
|---|---|---|
| 인벤토리 저장소 | **플레이어별** 호스트 쓰기 NetworkVariable 4개: `Currency`(int), `ConsumableCount`(byte, 최대 `ConsumableSlotCapacity`=5), `ConsumableHealAmount`(float, 마지막에 주운 물약 기준), `UnlockedWeaponMask`(byte, bit0 검·bit1 활) | `NetworkPlayer.cs:66-69`, 시작 마스크 `:44`, 용량 `:45` |
| 장착 | `EquippedSlot`(byte) **소유자 쓰기** NetworkVariable. 소유자가 로컬에서 마스크를 보고 슬롯을 쓰면 모든 피어가 `PlayerEquipment.Equip(슬롯)`으로 같은 무기 프리팹을 손에 붙인다. 호스트 검증 없음 | `NetworkPlayer.cs:64`, `TryEquipSlot` `:255` |
| 줍기 | 재화는 호스트가 매 틱 거리 검사로 자동 흡수, 소모품·장비는 E → `RequestPickupRpc`(호스트가 요청자 거리 검증, 허용치 1m) → `ServerGiveTo` → **요청한 플레이어의** `ServerReceiveItem` → 디스폰 | `NetworkWorldItem.cs:52`, `:77`; `NetworkPlayer.cs:418` |
| 사용 | R → `UseConsumableRpc`(SendTo.Server, 소유자만) → 개수 0 또는 사망이면 거부, 아니면 개수−1·HP 회복(최대치 클램프). **HP 최대치에서도 사용됨**(소모) | `NetworkPlayer.cs:445` |
| 아이템 정의 | 프리팹 인라인 `FItemDefinition { Name, Kind, Amount, HealAmount }` (`WorldItem` 직렬화 필드). SO 전환은 코드 주석에 "Phase C" 예정으로만 남아 있음 | `WorldItem.cs:10`, `:29` |
| 아이템 프리팹 | `PF_Item_Currency`(엽전 10), `PF_Item_Potion`(회복약, Heal 40), `PF_Item_Bow`(장비, 슬롯 2). 씬 `LV_NetSpike`에 엽전 3·회복약 1·활 1 배치, `DefaultNetworkPrefabs` 등록 | `Assets/Prefabs/Items/` |
| 무기 슬롯 | `PF_Player`의 `PlayerEquipment.Slots[]` = {Sword → `PF_Weapon_Sword`, Bow → `PF_Weapon_Bow`}. 수치는 `DA_Weapon_Sword`/`DA_Weapon_Bow`(DEC-017) | `PlayerEquipment.cs:38`, `:61` |
| 리필 | 동료 부활·전멸 재시작·디버그 부활마다 **플레이어별** `ServerRefillConsumables`: 개수 = 용량(5), 회복량이 0이면 `DA_RespawnRules.DefaultConsumableHeal`(=50) | `NetworkPlayer.cs:509`, 호출 `:487`·`:497` |
| 스냅샷 | `FPlayerSnapshot { Element, EquippedSlot, UnlockedWeaponMask, Currency, ConsumableHealAmount }` 플레이어별. 물약 개수·HP·위치 제외. Version 1 | `FCheckpointSnapshot.cs:11`, `SnapshotSerializer.cs:27`, 수집 `CheckpointSaveService.cs:291`, 적용 `NetworkPlayer.cs:518` |
| 디버그 표시 | `CombatDebugHud`(IMGUI)가 재화·소모품·활 해금을 표시 | `CombatDebugHud.cs:62-63` |
| 스모크 스크립트 | `40_feedback_solo.cs`가 `ConsumableCount`·`ConsumableHealAmount`를 직접 조작 | `.claude/skills/combat-smoke/scripts/40_feedback_solo.cs:31`, `:62` |

### 요청 문서 §1과 다른 점
1. **지금은 공유가 아니라 플레이어별 인벤토리다.** 재화도 각자 따로 센다. "공유"는 새 규칙이다.
2. 회복량 기본값이 두 군데다: 물약 프리팹은 40, 한 번도 줍지 않은 상태의 리필 기본값은 `DA_RespawnRules`의 50. 요청대로 40으로 통일하면 50 규칙은 폐기된다.
3. ~~새 게임 시작 시 물약 개수는 0이다(주워야 생김).~~ → 2026-12-10 DEC-177: 새 게임도 5개(최대)로 시작한다(`LV_Game` `PartyInventory.StartingItems`에 `DA_Item_Potion`, `StartingItemCount` 5 — MaxStack으로 잘려 쌍검·활은 1). 가득 찬 동안 Z01 바닥 물약은 주워지지 않는다. 리필은 부활·재시작 때만. 이어하기는 재시작 경로를 타므로 5개로 시작한다.
4. 장착은 **소유자 권한**이고 호스트 검증이 없다(`.claude/rules/networking.md`, `Combat_Spike.md` 승인 구조). 요청 §6.2의 "장착 요청 호스트 검증"은 권한 변경에 해당한다(§10 충돌 2).
5. ~~HP 최대치에서도 물약이 소비된다.~~ → 2026-12-13 DEC-217: 최대 체력이면 쓰지 않는다.
6. 씬에 **EventSystem이 없다**(uGUI 버튼 클릭에 필수). `CombatHud`는 읽기 전용이라 필요 없었다.
7. TMP 폰트는 `LiberationSans SDF`뿐이라 **한글이 그려지지 않는다**(DEC-021 ③에서 보류). 요청 UI의 한글 라벨(전체/소모품/장비 등)은 폰트 결정이 필요하다.
8. 커서: `NetworkSpikeBootstrap`이 세션 중 Esc로 커서를 풀고, 패널 밖 클릭이면 다시 잠근다(`:127`, `:144`). 인벤토리가 열린 동안 UI 클릭이 커서를 다시 잠그고, Esc 의미가 겹친다.
9. Unity MCP가 이 세션에 연결돼 있지 않다. 컴파일은 `.rsp` + 에디터 내장 Roslyn으로, 규칙 단정은 독립 하네스로 대체 실행한다(`Combat_HUD.md` §6, `Player_Nickname.md` §6과 같은 방식). Unity Test Runner·Play는 개발자 직접 또는 MCP 연결 후.

## 2. 네트워크·체크포인트 구조 분석
- 호스트 소유 씬 NetworkObject 패턴이 이미 있다: `PartyRespawnManager` + `CheckpointSaveService`(같은 오브젝트, `LV_NetSpike`). 호스트 쓰기 NetworkVariable + 정적 `Instance` + 소유자 RPC 요청. 공유 인벤토리도 같은 자리에 둔다.
- 스폰 순서 주의(`Checkpoint_Snapshot.md` §3): 호스트 플레이어가 씬 오브젝트보다 먼저 스폰된다. 공유 인벤토리의 시작 아이템(검)은 **인벤토리 오브젝트 자신의 `OnNetworkSpawn`(호스트)** 에서 넣으면 플레이어 스폰 순서와 무관하다.
- 게스트 재접속: 씬 NetworkObject의 NetworkVariable/NetworkList는 접속 시 전체 상태가 동기화된다. 별도 재동기화 코드 불필요.
- 씬 전환: 현재 플레이 씬은 `LV_NetSpike` 하나. 인씬 NetworkObject는 씬 로드마다 호스트가 1개만 스폰하므로 중복 생성 없음.
- 스냅샷은 호스트가 NetworkVariable을 모아 JSON으로 쓰고 게스트에 사본을 보낸다. 공유 인벤토리 항목을 넣으려면 **Version 2**가 필요하다(§7).

## 3. 공유 데이터 / 플레이어별 데이터 분리 계획

| 공유 (호스트 소유, `PartyInventory`) | 플레이어별 (기존 유지) |
|---|---|
| 아이템 보유 목록: `{ItemId, Count}` — 엽전(수량), 회복약(수량, 최대 5), 검(보유 1), 활(보유 1) | `EquippedSlot`(소유자 쓰기), `Health`, `ElementValue`, `PlayerSlot`/`Nickname`, 부활 상태 |
| 향후 공유 아이템 | 인벤토리 UI 열림·닫힘, 선택 항목, 탭 — **로컬 전용**(동기화 안 함) |

`NetworkPlayer`에서 **제거**: `Currency`, `ConsumableCount`, `ConsumableHealAmount`, `UnlockedWeaponMask`, `InitialUnlockedWeaponMask`, `ConsumableSlotCapacity`, `ServerRefillConsumables`. 같은 보유 상태가 두 곳에 남지 않게 한다(요청 §4.1).

## 4. 인벤토리 아키텍처 제안

```
[Combat.Core]   FItemStack {ushort ItemId; int Count}   InventoryRules (순수 함수: 추가 클램프, 소비 가능, 보유 판정)   EItemKind (유지)
[Combat.Data]   ItemData : ScriptableObject (FItemConfig: Id, 표시 이름, 설명, Kind, 아이콘, MaxStack, bUsable, HealAmount)
                ItemCatalogData : ScriptableObject (ItemData[] → Id 조회, 중복 ID 검사)
[Gameplay]      WorldItem: FItemDefinition → ItemData 참조 (Amount는 유지: 재화 수량/소모품 개수)
                PlayerEquipment.FWeaponSlot: + ItemData Item (슬롯 ↔ 아이템 매핑, 출처 하나)
[Networking]    PartyInventory : NetworkBehaviour (씬 오브젝트, PartyRespawnManager와 같은 GO)
                  NetworkList<FInventoryEntry>(호스트 쓰기)  ServerAdd(ItemData, amount) / ServerTryConsume(id) / ServerRefill(id, count) / Has(id) / GetCount(id)
                  StartingItems: ItemData[] (검 1)             Changed 이벤트(UI·HUD용)
                NetworkWorldItem.ServerGiveTo → PartyInventory.Instance.ServerAdd(...)
                NetworkPlayer: UseItemRpc(ushort ItemId) [호스트 검증·소비·회복], TryEquipItem(ushort ItemId) [소유자: 보유 확인 → EquippedSlot]
                InventoryAccess (로컬, 플레이어당 1개): 공유 인벤토리 + 로컬 NetworkPlayer를 묶어 UI에 "항목 목록·상태·요청 함수"만 노출
[Networking/Hud] InventoryView (UI, 로컬): InventoryAccess만 읽고 호출한다. NetworkVariable·NetworkList를 직접 모른다.
```

- **저장 형식**: `NetworkList<FInventoryEntry>`(`struct FInventoryEntry : INetworkSerializable, IEquatable` = ItemId ushort + Count int). ID 기반이라 아이템이 늘어도 필드가 늘지 않고, 개인 인벤토리(B/C)는 같은 리스트 타입을 `NetworkPlayer`에 두면 된다. 대안으로 고정 8칸 struct NetworkVariable이 있으나(NetworkList 이슈 대비), 항목 추가 시 구조 변경이 필요해 2순위.
- **InventoryAccess**가 "접근 계층"(요청 §2.1)이다. 인터페이스·추상 클래스 없이 클래스 하나. B/C 전환 시 이 클래스가 읽는 출처(공유 리스트 → 플레이어 리스트, 또는 둘의 합)만 바꾸고 UI는 그대로 둔다.
- **보스 처치 리필 (DEC-219)**: 보스가 죽으면 `ServerOnEnemyKilled`가 회복약을 최대로 채운다. Play 2인(2026-12-14) PASS: 보스 3종 모두 1개·0개 → 5개·5개, 참가자 화면도 같음(미니보스 2종 확인).
- **리필**: `PartyRespawnManager`가 부활·전멸 재시작 때 `PartyInventory.ServerRefillConsumables(Config)`를 **한 번** 호출한다(플레이어별 호출 제거). 리필은 "최대로 설정"이지 "더하기"가 아니므로 두 번 불려도 수량이 늘지 않는다(이어하기 경로에서 플레이어마다 재시작이 불리는 기존 흐름에 안전).
- **동시 사용**: `UseItemRpc`는 호스트가 받은 순서대로 처리한다. 수량 1에 둘이 동시에 누르면 첫 요청만 성공, 둘째는 수량 0으로 거부. 수량은 0 미만으로 내려가지 않는다(`InventoryRules`로 EditMode 검증).
- **RPC 검증(요청 §6.2)**: `UseItemRpc`는 `SendTo.Server` + 기본 `RequireOwnership=true` → 그 플레이어 오브젝트의 소유자만 보낼 수 있다(요청자 = 조작 대상). 호스트는 생존·카탈로그 존재·bUsable·수량·HP 적용 가능 여부를 확인한다. 클라이언트가 보내는 값은 ItemId뿐이고 수량은 보내지 않는다.

## 5. 무기 획득과 장착 상태의 분리
- 획득 = 공유 인벤토리에 `{ItemId, 1}` 등록(검은 시작 아이템, 활은 줍기). 보유 여부 = `Has(ItemId)`.
- 장착 = 플레이어별 `EquippedSlot`(기존). 슬롯 → 아이템 매핑은 `PF_Player`의 `FWeaponSlot.Item`(ItemData 참조)이 가진다. `TryEquipSlot`의 마스크 검사를 `PartyInventory.Has(Slots[슬롯].Item.Id)`로 바꾼다. 1/2 키와 UI "장착" 버튼이 같은 함수를 탄다.
- 장착은 수량을 바꾸지 않는다. 두 플레이어가 같은 활을 동시에 장착할 수 있고, 한쪽의 전환이 다른 쪽에 영향을 주지 않는다(각자 NetworkVariable).
- 중복 획득: 무기 `MaxStack=1`. 이미 보유한 무기를 또 주우려 하면 호스트가 거부하고 월드 아이템은 남긴다(제안, §12 결정 3). 수량 기반 장착 제한은 만들지 않는다.
- 호스트 검증(권한 변경 없이): 호스트가 `EquippedSlot.OnValueChanged`에서 보유하지 않은 슬롯이면 Warning 로그를 남긴다(부정 요청 탐지). 강제 되돌림·서버 권한 전환은 §10 충돌 2의 결정에 따른다.

## 6. ScriptableObject 아이템 정의 전환 계획
- `Assets/Scripts/Combat/Data/FItemConfig.cs` + `ItemData.cs`(SO), `ItemCatalogData.cs`(SO). DEC-017 규칙(F*Config + *Data, `Assets/Data/`).
- 에셋: `Assets/Data/Items/DA_Item_Currency`(Id 1, 재화, MaxStack 999999), `DA_Item_Potion`(Id 2, 소모품, MaxStack 5, bUsable, Heal 40), `DA_Item_Sword`(Id 10, 장비, MaxStack 1), `DA_Item_Bow`(Id 11, 장비, MaxStack 1), `DA_ItemCatalog`(4개 등록). ID는 숫자 상수이며 이름·프리팹 이름과 무관.
- **무기 정의 참조 방식(요청 §4와 다른 점)**: `WeaponDefinition`은 `Gameplay` 어셈블리의 MonoBehaviour이고 `Combat.Data`는 `Gameplay`를 참조할 수 없다(의존 방향, `AssemblyLayoutTests`). 그래서 아이템 에셋이 무기를 가리키는 대신 **`PF_Player`의 무기 슬롯이 아이템 에셋을 가리킨다**. 공격 수치는 기존 `DA_Weapon_*`에만 있고 `DA_Item_*`에는 넣지 않는다(중복 없음).
- `WorldItem`: `FItemDefinition` 인라인 필드를 `ItemData Item` + `int Amount`로 교체. 프리팹 3개의 참조를 YAML로 연결한다(씬 인스턴스는 `Definition` 오버라이드가 없음을 확인했다 → 씬 수정 불필요). `EItemKind`는 유지.
- 회복량은 `ItemData.HealAmount`(ID별)로 읽는다 → "마지막에 주운 물약이 덮어씀" 문제 해소, 물약 종류가 늘어도 ID로 구분. `ConsumableHealAmount` NetworkVariable 제거. `DA_RespawnRules.DefaultConsumableHeal`(50)은 미사용이 된다(필드는 남기고 문서에 폐기 표시, 에셋은 건드리지 않음 — §12 결정 2).

## 7. 체크포인트 스냅샷 — Version 2 (보고)
- 현재 V1은 플레이어별 `UnlockedWeaponMask`·`Currency`·`ConsumableHealAmount`를 담는다. 공유 인벤토리에서는 이 값들이 플레이어에게 없으므로 **Version 2가 필요하다**.
- 제안 형식:
  ```
  FCheckpointSnapshot { Version=2, CheckpointIndex, SavedAtUtcTicks, FPartySnapshot Party, FPlayerSnapshot[] Players }
  FPartySnapshot     { FItemStackSnapshot[] Items }        // {int ItemId; int Count}: 재화·검·활. 회복약은 제외(재시작 리필 규칙 유지)
  FPlayerSnapshot    { Element, EquippedSlot, (V1 읽기용으로 유지) UnlockedWeaponMask, Currency, ConsumableHealAmount }
  ```
- 호환·마이그레이션: `SnapshotSerializer.Migrate`에 V1 → V2 변환을 추가한다. `Party.Items` = 검 1 + (어느 플레이어든 bit1이 켜져 있으면) 활 1 + 재화 = 두 플레이어 Currency 합. V1 필드는 쓸 때 0으로 남긴다. 새 버전 거부·빈 필드 기본값 규칙은 그대로. `SnapshotSerializerTests`에 V1 파일 읽기 → V2 항목 확인 케이스를 추가한다.
- 저장 시점·게스트 사본·이어하기 적용 경로는 변경 없음. 이어하기 적용에서 플레이어별 마스크/재화 적용을 빼고 `PartyInventory.ServerApplySnapshot(Party)`를 1회 호출한다(호스트 `EnsureCheckpointApplied` 옆).
- 장착 슬롯은 플레이어별로 유지. 이어하기 때 보유하지 않은 슬롯이면 0번(기존 규칙).

## 8. UI 프리팹·화면 계층 구조
- 코드 위치: `Assets/Scripts/Networking/Hud/Inventory/`(DEC-021 ①, 새 asmdef 없음). 구성 요소: `InventoryView`(루트 Canvas·패널·탭·그리드·상세·하단), `InventorySlotWidget`(슬롯 1칸), `InventoryUiTheme`(색·치수, `[Serializable]` 인스펙터 블록 — 공통 색 5종은 한 곳).
- **생성 방식 결정 필요(§12 결정 5)**: (a) `CombatHud`처럼 코드 생성(슬롯은 코드로 만든 템플릿 GameObject를 `Instantiate`, 인스펙터로 치수·색 조정, 아이콘은 `ItemData.Icon` Sprite 교체만으로 아트 적용) — 에디터 없이 작성·검증 가능, 기존 HUD와 일관. (b) 에디터에서 만든 슬롯·패널 프리팹 — 요청 §9.2 문구에 더 가깝지만 Unity MCP 미연결 상태라 AI가 만들 수 없고 개발자 수작업이 필요. **권장 (a)**.
- 계층(1920×1080 기준, Canvas Scaler `ScaleWithScreenSize`):
  ```
  InventoryCanvas (Overlay, sortingOrder 10, 전체 배경 #202020 α)
   └ Panel (#303030, 중앙 1200×720)
      ├ Header: Title "INVENTORY", Badge "SHARED", Tabs[ALL | CONSUMABLE | EQUIPMENT]
      ├ Body
      │  ├ SlotGrid (좌 720px, GridLayoutGroup 6열 × 96px, ScrollRect) ← 슬롯 N개 (카탈로그 항목 전부 + 최소 12칸까지 빈 칸)
      │  └ Detail  (우 420px): Name, Kind, Description, Count/Owned, Usable, Equippable, [USE] / [EQUIP] 버튼, 로컬 장착 상태
      └ Footer: Currency "엽전 N", "I / ESC: 닫기", 조작 안내
  ```
  슬롯 상태: 보유(기본 #424242) / 선택(#B89A68 테두리) / 미보유(α 0.4) / 사용 불가(명도 −). 텍스트 #E5E0D8. 아이콘이 없으면 아이템 이름 앞 글자 텍스트.
- EventSystem: 씬에 없으므로 `InventoryView`가 없을 때만 런타임에 `EventSystem + InputSystemUIInputModule`(액션 에셋 연결)을 만든다(씬 YAML 수정 회피, MPPM 클론 재활성화 부담 감소). 대안: 씬에 직접 배치(§12 결정 5와 같이 정함).
- 한글 라벨: 폰트 결정(§12 결정 4) 전까지 라벨 문자열은 `InventoryUiStrings` 한 곳에 모아 두고 기본값은 영문. 한글 TMP 폰트 에셋이 연결되면 문자열만 바꾼다.

## 9. Input System·`I`키 연동 계획
- `InputSystem_Actions.inputactions`의 **Player 맵에 `Inventory` 액션(Button, `<Keyboard>/i`, 게임패드 `start`) 추가**. `I`는 현재 미사용이라 충돌 없음. 닫기는 UI 맵의 기존 `Cancel`(Esc).
- `PlayerInputReader`에 `bInventoryPressed`(WasPressedThisFrame → 한 프레임 1회, 중복 처리 없음) 추가. 소유자만 읽는다.
- 열림 상태는 **로컬** 정적 플래그 `LocalUiFocus.bInventoryOpen`(Gameplay, 네트워크 없음). 효과:
  1. `NetworkPlayer.Update`의 `bCanAct`에 `&& !LocalUiFocus.bInventoryOpen`을 더한다(`:213`). 열린 동안 공격·회피·이동·줍기·R이 모두 막히고 캐릭터는 제자리에 선다. 월드·전투·상대 플레이어는 계속 진행된다. 닫으면 다음 프레임부터 그대로 복구.
  2. 커서: 열 때 `Cursor.lockState=None`, 닫을 때 `Locked`. `NetworkSpikeBootstrap`의 "패널 밖 클릭 시 재잠금"과 "Esc → 커서 풀기"는 `bInventoryOpen`이면 건너뛴다(`:127`, `:144`). 카메라는 커서가 풀리면 이미 회전하지 않는다(`ThirdPersonFollowCamera.cs:55`).
  3. UI 클릭이 공격으로 새지 않는 이유: 열린 동안 전투 입력을 읽지 않으므로(1) 클릭은 uGUI에만 간다.
- 요청 §12.3대로 열림·닫힘·선택·탭은 동기화하지 않는다.

## 10. 기존 시스템과의 충돌 가능성
1. **DEC-011 "장비를 주우면 무기 슬롯이 해금된다"** → "보유 아이템이 되고, 보유 중이면 장착 가능"으로 의미가 바뀐다. 플레이 결과는 같지만(활을 주우면 2번 슬롯 가능) 저장 항목·변수명이 달라지므로 DEC로 기록(대체 관계).
2. **장착 권한**: 요청 §6.2 "장착 요청 호스트 검증" vs 승인된 소유자 권한(`EquippedSlot` Owner 쓰기, `networking.md`). 서버 검증형(RPC → 호스트가 씀)으로 바꾸면 Authority 변경이라 승인이 필요하고 장착 지연이 생긴다. **권장: 소유자 권한 유지 + 호스트 로그 검증**(§5).
3. **DEC-018 ③ 리필**: 플레이어별 리필 → 공유 1회 리필. 규칙 취지(부활마다 최대)는 유지, 대상만 공유 풀.
4. **DEC-019 ⑤ 스냅샷 항목**: Version 2로 교체(§7).
5. **DEC-021 ② "프리팹 없이 코드 생성"**: HUD에 한한 결정이었으나 인벤토리도 같은 방식을 권장(§8).
6. `CombatDebugHud`·`40_feedback_solo.cs` 스모크 스크립트·`Combat_Spike.md` 기대값이 제거되는 NetworkVariable을 참조 → 함께 갱신.
7. `EItemKind.Equipment`의 `Amount = 슬롯 인덱스` 의미가 사라진다(아이템 ID로 대체). 프리팹 `PF_Item_Bow`의 Amount는 1로 둔다.

## 11. 변경·신규 파일 목록 (예정)
**신규**
- `Assets/Scripts/Combat/Core/FItemStack.cs`, `InventoryRules.cs`
- `Assets/Scripts/Combat/Data/FItemConfig.cs`, `ItemData.cs`, `ItemCatalogData.cs`
- `Assets/Data/Items/DA_Item_Currency.asset`, `DA_Item_Potion.asset`, `DA_Item_Sword.asset`, `DA_Item_Bow.asset`, `DA_ItemCatalog.asset` (+ `.meta`, GUID 신규 생성)
- `Assets/Scripts/Gameplay/Player/LocalUiFocus.cs`
- `Assets/Scripts/Networking/Inventory/FInventoryEntry.cs`, `PartyInventory.cs`, `InventoryAccess.cs`
- `Assets/Scripts/Networking/Hud/Inventory/InventoryView.cs`, `InventorySlotWidget.cs`, `InventoryUiTheme.cs`, `InventoryUiStrings.cs`
- `Assets/Scripts/Save/FPartySnapshot.cs`
- `Assets/Tests/EditMode/InventoryRulesTests.cs`, `ItemCatalogTests.cs`(ID 중복·카탈로그 누락), `SnapshotSerializerTests.cs`에 V1→V2 케이스

**변경**
- `NetworkPlayer.cs`: 인벤토리 NetworkVariable 4개·리필·`ServerReceiveItem`·`UseConsumableRpc`·`TryEquipSlot`·`ServerApplySnapshot` 교체, `UseItemRpc`/`TryEquipItem`/`bCanAct` 추가, `public static NetworkPlayer Local`(UI 바인딩용)
- `NetworkWorldItem.cs`(`ServerGiveTo` → `PartyInventory`), `WorldItem.cs`(ItemData 참조), `PlayerEquipment.cs`(`FWeaponSlot.Item`)
- `PartyRespawnManager.cs`(공유 리필 1회), `CheckpointSaveService.cs`(Party 수집·적용), `FCheckpointSnapshot.cs`·`SnapshotSerializer.cs`(V2·Migrate)
- `NetworkSpikeBootstrap.cs`(커서 처리 2곳), `CombatDebugHud.cs`(표시 출처), `PlayerInputReader.cs`(Inventory 액션)
- `Assets/InputSystem_Actions.inputactions`(Inventory 액션·바인딩)
- `Assets/Prefabs/Items/PF_Item_*.prefab`(ItemData 참조), `Assets/Prefabs/PF_Player.prefab`(슬롯 Item 참조)
- `Assets/Scenes/LV_NetSpike.unity`: `PartyRespawnManager` 오브젝트에 `PartyInventory` 컴포넌트(StartingItems·Catalog 참조), `InventoryView` 오브젝트 추가
- `.claude/skills/combat-smoke/scripts/40_feedback_solo.cs`, `Docs/AI/Design/Gameplay/Combat_Spike.md`(아이템 절·기대값), `Checkpoint_Snapshot.md`(V2), `Respawn_Checkpoint.md`(리필 대상), `DECISIONS.md`, `INDEX.md`, `.claude/rules/unity-csharp.md`(아이템 정의 규칙 한 줄)

## 12. 개발자 결정 필요
1. **구현 승인 여부**와 범위(§11 전체 vs. UI 제외 데이터부터).
2. 회복량 통일: 물약 40(아이템 정의)로 하고 `DefaultConsumableHeal`(50)은 폐기 — 맞는가?
3. 이미 보유한 무기를 또 주울 때: 거부(월드에 남김, 권장) / 수량 증가(의미 없음) / 흡수 후 버림.
4. 한글 폰트: (a) 1차는 영문 라벨, (b) OFL 한글 폰트(Noto Sans KR 등) 파일을 개발자가 넣고 Font Asset Creator로 TMP 에셋 생성 → 연결. (b)면 폰트 파일 출처·라이선스 확인 필요.
5. UI 생성 방식: (a) 코드 생성(권장) / (b) 에디터 프리팹. EventSystem도 같은 결정(런타임 생성 권장).
6. 장착 검증: (a) 소유자 권한 유지 + 호스트 로그(권장) / (b) 서버 권한 RPC 전환(Authority 변경 승인 필요).
7. 인벤토리가 열린 동안 이동도 막을지(권장: 전부 막음) / 이동만 허용.
8. 새 폴더 승인: `Assets/Scripts/Networking/Inventory/`, `Assets/Scripts/Networking/Hud/Inventory/`, `Assets/Data/Items/`.

## 13. 구현 순서·테스트 계획 (승인 후)
| 단계 | 내용 | 검증 |
|---|---|---|
| 1 | Core: `FItemStack`, `InventoryRules` + EditMode 테스트 | 독립 하네스(또는 Test Runner) PASS |
| 2 | Data: `ItemData`·`ItemCatalogData` + 에셋 5개, `WorldItem`·프리팹 참조 교체 | Roslyn 컴파일 Error 0, 프리팹 GUID 참조 확인 |
| 3 | Networking: `PartyInventory`, `NetworkWorldItem`·`NetworkPlayer`·`PartyRespawnManager` 교체, 디버그 HUD·스모크 스크립트 갱신 | 컴파일 Error 0 |
| 4 | Save: V2 + Migrate + 테스트, `CheckpointSaveService` | EditMode PASS(기존 18 + 신규) |
| 5 | Input·UI: 액션 추가, `LocalUiFocus`, `InventoryAccess`, `InventoryView`, 씬 오브젝트 | 컴파일 Error 0 |
| 6 | Play 1인(승인 후): 줍기·사용·장착·UI 토글·커서 | 개발자 직접 또는 AI(진입 직전 질문) |
| 7 | Play 2인(MPPM, 승인 후): 요청 §13 멀티플레이·체크포인트 항목 | 체크리스트 |

Play 검증은 CLAUDE.md §5 규칙대로 진입 직전에 질문한다. 실행하지 않은 항목은 `NOT RUN`으로 보고한다.

## 14. 구현 결과 (2026-11-04, DEC-023) — 위 §1~§13은 제안 당시 기록이며 아래가 최신이다
개발자 구현 지시로 §12의 결정이 다음처럼 확정됐다: 2 회복량 40 통일·50 폐기 / 3 중복 획득 거부 / 4 영문 임시 라벨 / 5 **에디터 프리팹**(코드 생성 아님, EventSystem은 씬에 배치) / 6 소유자 권한 유지 + 호스트 감지·되돌림(서버 권한 RPC는 미적용) / 7 이동 포함 전부 차단 / 8 폴더 승인.

### 14.1 구조 (실제 파일)
| 계층 | 파일 |
|---|---|
| Core | `Combat/Core/InventoryRules.cs`(수량 규칙 + `ItemIds` 잘 알려진 ID) |
| Data | `Combat/Data/FItemConfig.cs`, `ItemData.cs`, `ItemCatalogData.cs`(ID 중복·빈칸·MaxStack 검증) |
| Gameplay | `Items/WorldItem.cs`(`ItemAsset` + `Amount`), `Combat/PlayerEquipment.cs`(`FWeaponSlot.Item`, `GetSlotItem`/`TryGetSlotForItem`), `Player/LocalUiFocus.cs`(로컬 열림 상태·커서 복귀), `Player/PlayerInputReader.cs`(`Inventory`·`InventoryClose` 액션) |
| Save | `FPartySnapshot.cs`, `FCheckpointSnapshot.cs`(Party), `SnapshotSerializer.cs`(V2 + `MigrateV1ToV2`) |
| Networking | `Inventory/FInventoryEntry.cs`, `PartyInventory.cs`, `InventoryAccess.cs`, `Hud/Inventory/InventoryView.cs`·`InventorySlotWidget.cs`·`InventoryUiStrings.cs`(문자열·색 한 곳), `NetworkPlayer.cs`, `NetworkWorldItem.cs`, `PartyRespawnManager.cs`, `CheckpointSaveService.cs`, `NetworkSpikeBootstrap.cs`, `CombatDebugHud.cs` |
| 에셋 | `Assets/Data/Items/DA_Item_Currency(1)·Potion(2)·Sword(10)·Bow(11)`, `DA_ItemCatalog`; `Assets/Prefabs/UI/PF_InventoryCanvas`, `PF_InventorySlot`; `PF_Item_*`(ItemAsset 연결), `PF_Player`(무기 슬롯 `Item` 연결, 인벤토리 필드 제거); `LV_NetSpike`(`PartyRespawnManager` 오브젝트에 `PartyInventory`, `InventoryCanvas`, `EventSystem`+`InputSystemUIInputModule`); `InputSystem_Actions`(Player/Inventory = I·Start, Player/InventoryClose = Esc·East) |

### 14.2 §1~§13과 달라진 점
- UI 계층: 열림/닫힘 토글 대상 `InventoryPanel`은 **전체 화면 배경(#202020 α0.75)**이고 1200×720 패널은 그 자식 `Window`다(요청 구조의 `InventoryPanel` = `Window`).
- 회복약 줍기: 최대 수량(5)이면 **거부되어 월드 아이템이 남는다**(기존에는 소비됐음 — 요청 "획득 실패 시 월드 아이템 제거 금지").
- 사용 연출: 공유 수량은 사용자를 알 수 없어 `OnConsumableCountChanged` 구독을 없애고 호스트가 성공 시 `NotifyItemUsedRpc`(Everyone)로 사용자 오브젝트에서만 재생.
- `ServerReviveInPlace(NewHealth)`·`ServerRespawnAt(Position)`에서 `FReviveRuleConfig` 인자 제거(리필은 `PartyRespawnManager`가 공유 풀에 호출). `PartyRules.ResolveConsumableHeal` 제거, `ReviveRulesTests`에서 해당 단정(50) 삭제.
- 장착 검증: `TryEquipSlot`(공개) = UI 버튼용(1·2 키는 2026-12-04 제거, 소유자: 보유·사망·행동 중 검사). 호스트는 `EquippedSlot.OnValueChanged`에서 미보유 슬롯 감지 시 소유자에게 `RevertEquipRpc`(슬롯 0). **한계:** 소유자 쓰기 변수라 악의적 클라이언트가 되돌림을 무시하면 그 클라이언트에서 미보유 무기가 보일 수 있음. 피해량은 호스트 계산이라 전투 수치 조작으로는 이어지지 않음. 완전 차단 = 서버 권한 RPC 전환(Authority 변경, 승인 필요 — DEC-023 ⑥).
- 인벤토리 필드를 지운 `PF_Player`의 `InitialUnlockedWeaponMask`·`ConsumableSlotCapacity` YAML 항목은 함께 삭제.

### 14.3 검증 결과
| 항목 | 상태 | 근거 |
|---|---|---|
| Unity 컴파일 | PASS | 강제 컴파일 후 콘솔 Error 0 |
| EditMode 전체 | PASS | 150/150 (기존 + `InventoryRulesTests`·`ItemCatalogTests`·`SnapshotSerializerTests` V1→V2 확장) |
| 에셋·참조 | PASS | `InventoryView` 참조 19개·`InventorySlotWidget` 8개 null 0, 카탈로그 4개 Validate 통과, `PF_Player` 슬롯 Item(Sword/Bow), 씬 `WorldItem` 5개 ItemAsset·수량, `PartyInventory` Catalog/StartingItems, EventSystem 1개 + 액션 에셋 연결 |
| 입력 액션 | PASS(존재) | `Player/Inventory`, `Player/InventoryClose` 조회 성공. 키 반응은 Play 필요 |
| Play 1인 호스트 (2026-11-04, 개발자 승인 "AI가 1인 실행", 1회 진입) | **PASS** (아래 상세) | 입력은 Input System 가상 키보드 이벤트(I, W, Esc)·`ExecuteEvents.pointerClickHandler`로 주입, 호스트 경로는 `RequestPickupRpc`/`RequestUseItem`/`UseItemRpc` 호출 |
| 2인(MPPM): 공유 동기화·동시 활 장착·두 클라이언트 회복약 동시 사용·재접속 | **NOT RUN** | 1인 호스트만 진행. 1인에서는 "같은 호스트 큐에 RPC 2번"으로만 동시성 확인 |
| 체크포인트 이어하기 적용(`bResumeFromSnapshot`) 후 복원 | **NOT RUN** | Play 재진입 필요(승인은 1회). V2 파일 저장은 PASS |
| 해상도 변경 레이아웃, 클릭이 공격으로 새는지(실제 마우스) | **NOT RUN** | 입력이 막히는 것은 이동 키로 확인(아래). 화면 크기별 육안 검수와 실제 마우스 클릭은 미수행 |

**Play 1인 상세 (모두 기대값 일치):**
- 초기: 호스트 시작, 공유 인벤토리 = 검 1만. 활 장착 시도(`TryEquipItem`/`TryEquipSlot`) 거부.
- 활: 월드 활 E 요청 → 보유 1, 월드 아이템 디스폰. **같은 활을 또 줍기 → 수량 1 유지, 월드 아이템 남음.** 활/검 장착 전환 중 활 수량 1 유지(비소비).
- 호스트 되돌림: 활을 인벤토리에서 빼고 `EquippedSlot`을 직접 1로 써서 소유자 검사를 우회 → 호스트 경고 로그 + 슬롯 0으로 되돌아옴.
- 회복약: 줍기 1, HP 40→80(**+40**), 수량 0, 수량 0에서 사용 거부, 추가 시 최대 5(초과분 버림, 5에서 추가 거부), 5개에서 월드 포션 줍기 거부(월드 아이템 유지), 1개에 같은 프레임 RPC 2회 → 수량 0·**HP 정확히 +40(1회만 성공)**, 사망 중 사용 거부(수량 불변).
- 리필: 전멸 재시작 후 공유 5개, `ServerRespawnPlayerAtCheckpoint` 2회 호출해도 5 유지(중복 리필 없음).
- 엽전: 월드 엽전 근처 이동 → 공유 10.
- UI: `I`(가상 키)로 열림 → 패널 활성·커서 `None`·visible·`timeScale` 1·슬롯 12칸(아이템 3 + 빈 칸)·엽전 10 표시·상세(이름·종류·설명·`OWNED x5`·USE). 탭 ALL 3/CONSUMABLE 1/EQUIPMENT 2. 슬롯 선택 → 상세 갱신. EQUIP 클릭 → 슬롯 1(활)·EQUIPPED 표기, 검 EQUIP → 슬롯 0. USE 클릭 → 수량 5→4, HP 50→90.
- 입력 차단: 인벤토리 열림 중 W 유지 → 위치 불변(3.00,3.00). `Esc`(가상 키) → 닫힘·패널 비활성·커서 `Locked` 복귀. 닫은 뒤 W → 이동(z 3.00→4.44) = 차단이 인벤토리 때문임을 확인.
- V2 저장: `Version 2`, `Party.Items` = 검 1·활 1·엽전 10(회복약 없음), 플레이어 레거시 필드 0, `EquippedSlot` 유지. 저장 파일 `%LocalLow%/DefaultCompany/ProjectEXO/Saves/slot0.json`을 이 테스트가 **덮어썼다**(게임 시작 저장 + 수동 저장, 기존 동작).
- 콘솔 Error 0. 테스트 중 적에게 한 번 쓰러져 전멸 재시작이 일어났고(리필 확인에 활용), 이후 적 AI를 꺼서 오염을 막았다. Netcode 경고 1건("in-scene network objects destroy")은 테스트가 임시로 만든 월드 아이템을 `Despawn(true)`한 것이다.

### 14.4 미해결·위험
- 서버 권한 장착 전환 미적용(§14.2). 한글 폰트 없음 → 모든 라벨·아이템 이름 영문 임시(`InventoryUiStrings` + `ItemData.DisplayName`).
- 슬롯 아이콘은 비어 있어 이름 첫 글자를 표시. `ItemData.Icon`에 Sprite를 넣으면 교체된다.
- 인벤토리가 열려 있는 동안 소유자의 전투·이동·줍기·무기 전환·R 입력은 읽지 않는다(애니메이션은 진행 중인 동작을 마침). 열린 채 사망/접속 종료 시 `NetworkPlayer`가 닫는다.
- 호스트 플레이어가 `PartyInventory`보다 먼저 스폰되므로 이어하기 인벤토리 적용은 `CheckpointSaveService.Update`에서 PartyInventory 스폰 후 한 번 수행(장착 복원보다 먼저).

## 15. 한국풍 인벤토리 UI 리디자인 (2026-11-04, DEC-024) — §8·§14의 회색 임시 UI를 대체
개발자 지시(디자인 시안 첨부)로 UI 표현만 교체했다. **데이터·네트워크·입력·권한 코드는 변경 없음**(`InventoryAccess`에 읽기 전용 `CountOwnedKinds()` 추가만).

### 15.1 구조 (기준 1920×1080, `ScaleWithScreenSize` match 0.5)
`InventoryCanvas`(항상 켜짐, `InventoryView`) → `InventoryPanel`(전체 화면, CanvasGroup 페이드) → `Backdrop`(`T_UI_Backdrop`) / `Header`(제목 소지품·부제 인벤토리·공유 태그·엽전 아이콘+수량) / `Tabs`(전체·소모품·장비, 아이콘+라벨, 선택=`T_UI_TabActive`·비선택=`T_UI_TabIdle`) / `SlotPanel`(`T_UI_PanelMain` 9-Slice, `SlotGrid` 8열×5행=40칸 `PF_InventorySlot`, "수량 N / 40") / `DetailPanel`(`T_UI_Hanji`: 큰 아이콘·이름·종류 붓태그·보유 수량·설명·효과(하트)·`사용하기`/`장착하기` 붓 버튼) / `Footer`(`[ I ] 열기 / 닫기  [ ESC ] 닫기`).
- 슬롯 상태: 보유/미보유(반투명)/선택(금빛 테두리 `T_UI_SlotSelected`)/마우스 오버(`T_UI_SlotHover`)/로컬 장착 중("장착" 마커)/빈 칸(은은한 꽃 문양).
- 탭·버튼 오버는 `ColorTint`(오버 시 밝아짐). 열기/닫기는 0.15초 페이드(`Time.unscaledDeltaTime`, 코루틴 없음, 닫는 동안 클릭 차단). `Time.timeScale` 불변.
- 시안의 **정렬(I)·버리기(R)·탭 단축키(Q/E)·F 사용 단축키는 미구현이라 표시하지 않았다**(요청 "동작하지 않는 버튼 금지"). "수량 N/40"은 보유 종류 수 / 칸 수로 읽기 전용 표시.
- 40칸은 **표시용 칸 수**(`InventoryView.MinSlotCount`)다. 인벤토리 용량 규칙·저장 형식은 바뀌지 않았다(이전 12칸 최소 표시를 40으로 바꿈).

### 15.2 한국어화
표시 문자열은 `InventoryUiStrings`(인스펙터 한 곳), 아이템 이름·설명은 `DA_Item_*`(엽전·회복 물약·검·활). 내부 ID·enum·네트워크는 그대로. 폰트: 제목 `KR_Serif SDF`(Noto Serif KR), 본문·숫자 `KR_Sans SDF`(Noto Sans KR) — 둘 다 TMP **Dynamic** 아틀라스(`Assets/Art/UI/Fonts/`), 인벤토리에 쓰는 글자 342자는 미리 채움. `TMP Settings.asset`의 `m_UseModernHangulLineBreakingRules`를 1로 켜 한글을 어절 단위로 줄바꿈(프로젝트 전역 TMP 설정 변경).

### 15.3 아트 리소스 (모두 코드로 그린 임시 PNG)
AI 이미지 제공자(fal/OpenRouter) 키가 없어 `Assets/Editor/InventoryUiArtGenerator.cs`(메뉴 `ProjectEXO/UI/Generate Inventory Art`)가 투명 PNG 19개를 절차 생성한다: `Assets/Art/UI/Sprites/T_UI_{PanelMain,Slot,SlotSelected,SlotHover,TabIdle,TabActive,Hanji,BrushButton,BrushTag,Divider,Backdrop}`(9-Slice 설정), `Assets/Art/UI/Icons/T_Icon_{Coin,Heart,Potion,Sword,Bow,TabAll,TabConsumable,TabEquipment}`. **최종 아트가 아니다** — 같은 파일명으로 덮어쓰면 프리팹·9-Slice 연결 유지. 프리팹은 `Assets/Editor/InventoryUiPrefabBuilder.cs`(메뉴 `Build Inventory Prefabs`)가 만든다(손으로 고친 뒤에는 재실행 금지).
**더 필요한 아트(권장 크기):** 메인 배경 일러스트 1920×1080(기와지붕·달·소나무 실루엣), 한지 패널 질감 512², 창살/전통 문양 코너 장식 256², 아이템 아이콘 256² × 아이템 수, 탭·붓터치 버튼 고해상도 버전.

### 15.4 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일·콘솔 Error | PASS | 0건 |
| EditMode | PASS | 150/150 |
| 프리팹 참조 | PASS | `InventoryView` 27개·`InventorySlotWidget` 9개 null 0 |
| 레이아웃 시각 확인 (1920×1080) | PASS(편집 모드 렌더) | 임시 캔버스에 예시 데이터를 채워 카메라로 렌더한 PNG로 확인. 실제 Game View·Play는 아래 |
| Play 1인 (2026-11-04, 개발자 승인 "AI가 1인 실행"): 한글 런타임 표시, 탭·호버·페이드·사용/장착 버튼 | **PASS** | 아래 상세 |
| 화면 비율 (1920×1080, 917×1177, 2560×1080, 1280×1024) | **PASS** (편집 모드 카메라 렌더) | 전부 잘림·겹침 없음. 처음 917×1177에서 우측 패널이 잘려 캔버스 스케일러를 `Expand`로 바꾸고 콘텐츠를 `Content`(1920×1080 중앙)에 담음 |
| 2인(MPPM) 동기화 회귀 | **NOT RUN** | |
| `I`/`Esc` 키 주입 | 이번 세션 **NOT RUN**(에디터 포커스로 입력 주입 불안정) | `LocalUiFocus` 직접 호출로 대체. 키 경로는 §14.3(2026-11-04 1차 Play)에서 PASS, 해당 코드는 이번에 변경 없음 |

**Play 상세:** 한글 런타임 텍스트(제목 `KR_Serif`, 본문 `KR_Sans`) 정상, 슬롯 40칸 생성, 엽전 120·수량 3/40·상세(회복 물약·소모품·보유 수량 5·설명·"체력 40 회복")·`사용하기` 활성. 탭 ALL 3/EQUIPMENT 2/CONSUMABLE 1 + 선택 탭 스프라이트(Active/Idle) 전환, 활 선택 시 효과 줄 숨김, `장착하기` → 슬롯 1·검 `장착 중` 비활성·검 장착 → 슬롯 0, `사용하기` → 수량 5→4. 호버: 선택되지 않은 아이템 칸만 호버 테두리(빈 칸 제외). 닫기: 레이캐스트 즉시 차단 후 페이드 아웃 → 패널 비활성, `timeScale` 1. 콘솔 Error 0.
**Game View 스크린샷 한계:** 에디터 Game View가 917×1177 세로 비율이라 첫 스크린샷에서 우측 패널 잘림을 발견(→ 위 수정). 수정 후 Game View 재촬영은 Play 재진입이 필요해 하지 않았다(편집 모드 렌더로 대체).

## 16. 반투명 오버레이 (2026-11-04, DEC-024 보강) — §15.1의 `Backdrop`을 대체
- **원인:** `InventoryPanel` 아래 `Backdrop` Image가 `T_UI_Backdrop`(달·산 그림, **모든 픽셀 알파 1**)을 전체 화면에 깔아 게임 월드를 완전히 가렸다. 월드를 숨기는 코드·카메라 비활성·RenderTexture·별도 카메라는 없었다(캔버스는 `Screen Space - Overlay`, 메인 카메라 정상).
- **수정:** `Backdrop` → `BackgroundDimmer`(`T_UI_Dimmer`: 먹색 비네팅, **알파가 PNG에 구워짐** 중앙 ~0.48 / 가장자리 ~0.74 / 위·아래 띠 +0.10). `Content` → `InventoryRoot`. 알파 중복 방지: Dimmer Image 색 알파 1, `InventoryPanel` CanvasGroup 알파는 열린 상태 1(페이드 중에만 변함). 패널 알파: `SlotPanel` 0.80, 슬롯 칸 0.78, `DetailPanel`(한지) 0.97, 텍스트·아이콘 1.0.
- **권장 0.90~0.95보다 낮춘 이유:** 8×5 격자가 화면 중앙을 덮어 0.92에서는 중앙의 캐릭터·적이 거의 보이지 않았다. 0.80/0.78에서 격자 뒤 적 실루엣이 식별되고 글자·아이콘은 선명(편집 모드 카메라 렌더 비교). 프리팹 `SlotPanel` Image 알파와 `PF_InventorySlot` Image 알파에서 바로 조정.
- 카메라·월드·입력·페이드·데이터 코드는 변경 없음. 인벤토리 뒤 월드 클릭은 Dimmer가 막는다(`raycastTarget`).
- 삭제: 미사용 `T_UI_Backdrop.png`(+meta).
- **검증:** 컴파일 Error 0, EditMode 150/150. 월드 가시성은 편집 모드에서 같은 카메라로 UI 유무를 비교 렌더해 확인(PASS). **Play 중 실제 Game View·두 플레이어·I/Esc 키: NOT RUN.**

## 17. 수묵화 먹 번짐 배경 (2026-11-04, DEC-024 보강) — §16의 비네팅 `T_UI_Dimmer`를 대체
- **구조:** `InventoryPanel` → `InputBlocker`(알파 0, 전체 화면 클릭 차단) → `BackgroundDimmer`(`T_UI_InkWash`, **2112×1188 고정 크기·중앙 앵커**, 늘어나지 않음) → `InventoryRoot`(내용). 먹 마스크는 게임 카메라 위에 합성되는 UI 레이어이고 월드는 교체하지 않는다. 슬롯·아이콘·글자·한지 패널은 먹 레이어와 별개라 흐려지지 않는다.
- **마스크(`Assets/Editor/InventoryUiArtGenerator.cs` `InkWash`, 2048×1152 RGBA):** 도메인 워핑 노이즈로 좌표를 휘어 경계를 구름처럼 번지게 하고(직선·사각형 경계 제거), 중심 알파 0.78~0.90(먹 농담 얼룩)→경계에서 부드럽게 0(번짐 농도 곡선), 경계대에서 변 방향 마른 붓 틈, 바깥에 먹 튀김 점, 이미지 가장자리 90px는 0으로 페이드(넓은 화면에서도 이미지 경계 없음). 색은 먹색~흑갈색.
- **콘텐츠 86% 축소:** UI가 화면을 꽉 채우면 먹 경계를 놓을 여백이 없어 `InventoryRoot` 스케일을 0.86으로 줄였다(내부 좌표·비율 불변, 1.0으로 되돌리면 원래 크기). 시안의 "먹 바깥으로 월드가 보임"을 위한 최소 변경이다.
- **알파 값:** 중심 0.78~0.90(권장 0.65~0.80보다 높임 — 밝은 월드 위에서 슬롯·글자 가독성), 경계 중간 영역 약 0.25~0.55, 바깥 가장자리 0~0.15. 슬롯 패널 0.80·슬롯 칸 0.78·한지 0.97·텍스트 1.0은 유지. 알파는 PNG에 구워져 있고 `InkGroup`은 열린 뒤 1이라 중복 적용 없음.
- **열기·닫기 연출(`InventoryView`):** 진행도 하나(0~1, `FadeSeconds` 0.3 unscaled)로 먹 알파(스무스스텝)·먹 크기(0.94→1.0, 번지듯 퍼짐)·내용 알파(진행 20% 이후 짧게)를 계산. 닫을 때는 거꾸로. 코루틴·파티클 없음. `FadeGroup`은 알파를 건드리지 않고 클릭 허용만 제어.
- **삭제:** 미사용 `T_UI_Dimmer.png`.
- **검증:** 컴파일 Error 0, EditMode 150/150, 참조 null 0. 편집 모드 카메라 렌더로 1920×1080·2560×1080·917×1177 확인(먹 경계 불규칙, 이미지 경계 없음, 월드 보임).
- **Play 1인 호스트 (2026-11-04, 개발자 승인 "AI가 1인 실행", 1회 진입) PASS:** 실제 Game View(917×1177)에서 플레이어 캐릭터가 격자 뒤로 보이고 먹 번짐 경계 바깥으로 지형·적·월드 아이템이 비침(캡처). 열기 연출 값(t=0/0.25/0.5/0.75/1 → 먹 알파 0/0.16/0.50/0.84/1.0, 먹 크기 0.94→1.0, 내용 알파 0/0.09/0.55/1.0/1.0) 확인 + t=0.5 고정 캡처에서 먹 절반·내용 반투명. 탭 ALL 3/EQUIP 2/CONSUMABLE 1, 활 EQUIP→슬롯 1(수량 불변)·검 EQUIP→슬롯 0, USE→수량 5→4·HP +40, 닫기 요청 시 `blocksRaycasts` 즉시 false → 페이드 아웃 후 패널 비활성(`progress` 0, `timeScale` 1), 카메라 1개 유지·메인 카메라 활성·네트워크 계속 동작(`IsListening`). 콘솔 Error 0.
- **이번 Play에서 하지 못한 것:** `I`/`Esc` 키 입력(에디터 포커스로 가상 키 주입이 불안정해 `LocalUiFocus` 직접 호출로 대체 — 키 경로는 §14.3에서 PASS, 해당 코드 변경 없음), 두 번째 플레이어·2인 동기화(NOT RUN), 연출을 실시간 프레임 단위로 재생해 보는 확인(에디터가 포커스 밖이라 프레임이 드물어 값·고정 캡처로 대체).

## 18. 2인(MPPM) 검증 (2026-11-04, 개발자 승인 "AI가 2인 실행", 1회 진입)
MPPM Player 2(`AutoJoin`) 활성화 → 호스트 Play 진입 → `clients=2 gateStarted=True`. **MCP에는 메인 에디터만 연결돼 있어 게스트(클론) 화면·로컬 값은 읽지 못했다.** 게스트가 보낸 RPC는 호스트에서 NGO 내부 실행 단계(`__rpc_exec_stage`)를 `Execute`로 바꿔 `UseItemRpc` 본문을 게스트 `NetworkPlayer`에 직접 실행하는 방식으로 대체했다(RPC 전송 구간은 검증 안 됨, 호스트 판정 로직만 검증).

| 항목 | 상태 | 근거 |
|---|---|---|
| 2인 연결·게이트 시작·공유 인벤토리 오브젝트 1개 | PASS | `clients=2`, `PartyInventory` 인스턴스 1, 플레이어별 `Player 1`/`Player 2` |
| 회복약 1개에 호스트·게스트 동시 사용(양 순서) | PASS | 호스트 먼저: 호스트 15→55(+40), 게스트 거부(40 유지), 수량 0. 게스트 먼저: 게스트 40→80(+40), 호스트 거부(55 유지), 수량 0. 정확히 한 명만 성공, 회복은 사용자에게만 |
| 회복약 2개에 둘 다 사용 | PASS | 호스트 30→70, 게스트 50→90, 수량 0 |
| 수량 0에서 둘 다 사용 | PASS | HP·수량 불변 |
| 전멸 후 재시작 리필(공유 1회) | PASS | 수량 0 → 5(10 아님), 활·엽전 불변, 인벤토리 오브젝트 1 |
| 콘솔 Error/Warning | PASS | 0건 |
| 게스트 화면에서 공유 인벤토리 값 일치(NetworkList 복제) | **PASS (개발자 직접 확인, "문제없음")** | AI는 게스트 에디터를 MCP로 읽을 수 없어 개발자가 두 에디터에서 수동 확인. **항목별 상세 결과는 기록되지 않음** |
| 두 플레이어 동시 활 장착·한쪽 변경이 다른 쪽에 영향 없음 | **PASS (개발자 직접 확인)** | 위와 동일 (`EquippedSlot`은 소유자 쓰기라 AI가 호스트에서 게스트 값을 쓸 수 없었음) |
| 게스트가 줍기·USE 버튼 클릭 → 호스트 반영(RPC 전송 구간) | **PASS (개발자 직접 확인)** | 위와 동일 |
| 재접속 시 공유 상태 동기화 | **개발자 확인 범위에 포함 여부 불명** | 개발자가 "문제없음"이라고만 보고. 항목별로 확인했는지는 기록 없음 → 필요하면 재확인 |
| 게스트 화면의 인벤토리 UI·먹 번짐 합성 | **PASS (개발자 직접 확인)** | 위와 동일 |

## 19. TMP 말줄임표 경고 수정 (2026-11-04)
경고 "The character used for Ellipsis is not available in font asset [KR_Sans SDF]…": 텍스트가 영역을 넘칠 때 TMP가 `…`(U+2026)를 찾는데 두 폰트 에셋 아틀라스에 없었다(미리 채운 글자가 인벤토리 문자열·아이템 이름/설명 342자뿐이었음). `KR_Sans SDF`·`KR_Serif SDF`에 `… · — – ‘ ’ “ ” × • ▶ ◀`를 추가해 저장했다(에셋 YAML에 U+2026 확인). 새 문구를 한글 폰트로 쓸 때 같은 경고가 나면 `TryAddCharacters`로 글자를 더하면 된다.

## 20. Dynamic 폰트 운영과 Static + Dynamic Fallback 전환 계획 (2026-11-04, DEC-024 보강)
**결정(개발자):** UI·한국어 문구가 계속 바뀌므로 지금은 **Dynamic 폰트를 유지**한다. 에셋을 삭제하거나 버전 관리에서 제외하지 않는다.

### 20.1 문제와 처리
- Dynamic 아틀라스는 Play 중(또는 에디터에서 새 문구를 미리볼 때) 글리프를 즉석 추가하고 에디터가 약 8MB 에셋 2개(`KR_Sans SDF`, `KR_Serif SDF`)를 다시 저장해 UVCS에 "Checked-out (changed)"로 뜬다. 2026-11-04 확인: 추가된 글자 `긴 명 문 설 입`은 제가 말줄임표를 재현하려 에디터에서 쓴 시험 문장이 원인이었고, 필요한 변경이 아니어서 **`cs:17` 버전으로 되돌렸다**(바이트 동일 확인). `…`(U+2026)를 포함한 필요한 글리프는 `cs:17`에 이미 있다.
- **재발 방지:** `Assets/Editor/DynamicFontSaveGuard.cs` — 에디터가 에셋을 저장하려 할 때(`AssetModificationProcessor.OnWillSaveAssets`) `Assets/Art/UI/Fonts/` 아래 **Dynamic** TMP 폰트 에셋만 저장 목록에서 뺀다. 파일·프리팹·씬·`.ttf`는 영향 없음. 메모리의 동적 글리프는 에디터를 다시 열면 사라진다.
  - 의도적으로 글리프를 추가해 저장해야 할 때: 메뉴 `ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)` (가드를 한 번만 통과). 끄기: `ProjectEXO/UI/Dynamic Font Save Guard` 체크 해제(개인 설정).
  - **쓰지 말 것:** `Resources.UnloadAsset`으로 폰트를 메모리에서 내려 변경을 버리는 방식 — 프리팹·씬의 `font` 참조가 끊긴다(처음 시도했다가 텍스트 15개 중 13개가 `font == null`이 되는 것을 확인하고 폐기, 프리팹 재임포트 + 씬 재오픈으로 복구, 디스크 파일은 영향 없었음).
- 새 폰트를 만들거나 글리프를 일부러 미리 채울 때(`TryAddCharacters`)는 가드가 저장을 막으므로 위 Deliberate 메뉴를 쓴다.

### 20.2 UI 문구가 안정된 뒤: Static + Dynamic Fallback
1. `Window > TextMeshPro > Font Asset Creator`(또는 `TMP_FontAsset.CreateFontAsset` + `AtlasPopulationMode.Static`)로 **Static 에셋**을 만든다. 글자 집합은 `InventoryUiStrings`·`ItemData` 이름/설명 등 실제 사용 문자열 + 상용 한글 범위. 한 장 4096² 아틀라스는 샘플링 90에서 약 1,600자 수준이라, 상용 한글(약 2,350자)을 넣으려면 샘플링을 낮추거나(예 60) 멀티 아틀라스를 쓴다.
2. 기존 `KR_Sans SDF` / `KR_Serif SDF`(Dynamic)를 Static 에셋의 **Fallback Font Assets**에 등록한다 → 목록에 없는 글자만 Dynamic이 런타임에 받는다. Static 에셋은 한 번 체크인하면 바뀌지 않는다.
3. `InventoryUiPrefabBuilder.LoadFont`의 이름을 Static 에셋으로 바꾸고 프리팹을 다시 만든다(또는 프리팹의 폰트 참조만 교체).
4. 빌드에서는 TMP Settings의 `Clear Dynamic Data On Build`를 켜 오래된 동적 글리프가 배포에 남지 않게 한다.
5. 가드(`DynamicFontSaveGuard`)는 Dynamic 에셋에만 적용되므로 코드 변경이 필요 없다.

### 20.3 별건: Play 종료 시 예외 (미조사)
Play를 끝낼 때 콘솔에 `NullReferenceException`이 쌓이는 것을 확인했다(`CombatHud.SetOnline` → `EnemyLayer` null, `NetworkManager.OnApplicationQuit → OnDestroy → NetworkSceneManager.Dispose`, `NetworkObject.OnDestroy`). 스택에 `PartyInventory` 등 인벤토리 코드는 없고 NGO 종료 순서와 `CombatHud`가 원인으로 보이나, 인벤토리 작업 이전부터 있던 것인지는 **확인하지 못했다**(내 Play 세션에서는 종료 전에 콘솔을 읽었다). 별도 조사가 필요하다.

## 21. 섹션 재구성 — 탭·엽전 제거, 물약/장비/획득 아이템, P1·P2 표시, 우리 사주 탭 (2026-11-08, DEC-052) — §15의 탭·엽전·단일 격자를 대체
개발자 지시(참고 목업 첨부). **아트풍은 그대로**(기존 스프라이트·Noto KR 폰트·먹 번짐·색), **데이터·네트워크 권한·게임 규칙은 변경 없음**. 새 스프라이트는 자물쇠·게이지 칸 2개뿐이며 같은 생성기로 만들었다.

### 21.1 요구사항 대비 처리
| 요구 | 처리 | 상태 |
|---|---|---|
| 엽전(재화) 표시·기능 제거 | 헤더 `CurrencyIcon`/`CurrencyText`, `InventoryAccess.Currency`, `Strings.CurrencyFormat` 삭제. **개발자 결정(2026-11-08): UI 표시 제거만.** 데이터 측(`DA_Item_Currency`, `WorldItem` 자동 흡수, 스냅샷 V2 Party 항목·V1→V2 마이그레이션, `CombatDebugHud` 표시)은 그대로 두며 제거 여부는 미해결 항목(§21.5) | UI 완료 / 데이터 유지 |
| 전체/소모품/장비 탭 제거 | `Tabs` 오브젝트·`EInventoryTab` 삭제 → 한 화면 섹션 3개 | 완료 |
| 카테고리 순서 물약 → 장비 → 획득 아이템 | `Combat/Core/EInventorySection`(Potion=0, Equipment=1, Loot=2) + `InventoryRules.TryGetSection(EItemKind)`(소모품→물약, 장비→장비, 재화→숨김, 그 밖의 종류→획득 격자). 왼쪽 패널 `SectionStack`(VerticalLayoutGroup)에 순서대로 | 완료 (EditMode 테스트) |
| 물약 현재/최대 + 게이지, 부활 리필 | `PF_InventoryPotionRow`: 아이콘·이름·한 줄 설명(`ItemData.ShortDescription` 신설)·게이지 칸(`T_UI_GaugeCell` 템플릿을 `MaxStack`만큼 복제, 채움 = 공유 수량)·"3/5". 리필은 DEC-023 ④ 그대로 | 완료 |
| 장비 P1/P2 표시 | `PF_InventoryEquipCard`: 내가 장착 중 → 황동 배지 "P1 장착 중"(`BadgeLocalFormat`), 동료 장착 중 → 붉은 붓 배지 "P2 사용 중". 값은 동기화된 `EquippedSlot`·`PlayerSlot` 읽기 전용(`InventoryAccess.FindPartner`, CombatHud와 같은 기준) | 완료 |
| 장비 점유(동료 사용 중 장착 불가·자물쇠·버튼 비활성) | **DEC-053(2026-11-08 개발자 결정 B)으로 구현.** `ItemData.bExclusiveEquip`(검 false, 활 true, 두 번째 장비 자리표시 true) + `InventoryRules.IsLockedByPartner` + 소유자 측 `TryEquipSlot` 거부 + 호스트 `ServerValidateEquip` 되돌림. UI는 `FInventorySlotInfo.bLockedByPartner` → 카드 `LockIcon`·상세 버튼 "동료 사용 중" 비활성. 상세 §21.7 | 완료 (Play NOT RUN) |
| P1 나 / P2 동료 | 헤더 우상단 칩 2개(`LocalChip`/`PartnerChip`, `T_UI_TabIdle`). 동료 미접속이면 `MemberPartnerAbsent`("P2 대기 중") | 완료 |
| 우리 사주 탭 (검토 중인 선택 기능) | 상세 패널 상단 `DetailTabs`(HorizontalLayoutGroup) 안 `ItemTab`/`SajuTab` + 페이지 `ItemInfoPage`/`SajuPage`. **`SajuTab` 오브젝트만 비활성화하면** `InventoryView.Awake`가 탭을 끄고 레이아웃 그룹이 남은 탭을 채운다(테스트 `Canvas_SajuTab_IsSeparateObjectUnderTabRow`). 데이터는 `NetworkPlayer.ElementValue`(오행)·`PrimarySkill`(파생)·`Nickname`·`PlayerSlot`만 읽고 없으면 "미정". `FSajuChart`(DEC-050)는 미동기화라 쓰지 않음 | 완료 |
| [I]/[ESC] 안내 | `Footer` 유지 | 완료 |

### 21.2 구조 (기준 1920×1080, 콘텐츠 86% 축소 유지)
`InventoryCanvas` → `InventoryPanel` → `InputBlocker` / `BackgroundDimmer`(먹) / `InventoryRoot`:
- `Header`: `Title`(소지품, KR_Serif 96) · `LocalChip`(1440,76 170×64) · `PartnerChip`(1626,76 198×64).
- `SlotPanel`(96,330 1020×540 [2026-11-08 §21.8, 이전 196·808], `T_UI_PanelMain` α0.80) → `SectionStack`(36,24 948×492, VerticalLayoutGroup spacing 12, 자식 높이 = preferred): `PotionHeader`(40) → `PotionList`(VerticalLayoutGroup, 행 110) → `EquipmentHeader`(52) → `EquipmentRow`(GridLayoutGroup 462×92, 2열) → `LootHeader`(52: `Title` + `SlotCountText` "0 / 10") → `SlotGrid`(GridLayoutGroup 80×80, 간격 10, **10열 1행**, 칸 수 = `PartyInventory.LootSlotCapacity`). 예시 데이터 기준 486/492.
- `DetailPanel`(1140,196 684×808, `T_UI_Hanji` α0.97) → `DetailTabs`(16,14 652×64: `ItemTab`·`SajuTab`, 선택=`T_UI_TabActive`) / `ItemInfoPage`(이름·분류 붓태그·설명·구분선·효과 줄 "체력 40 회복 · 남은 수량 3/5"·`ActionButton`) / `SajuPage`(`LocalMember`·`PartnerMember` 블록: `Title`·`Nickname`·`Element`·`Skill`, 기본 비활성).
- `Footer` 그대로. 큰 아이콘 `IconFrame`·부제 "인벤토리"·"공유" 붓태그는 목업에 없어 제거(`InventoryView.ItemIconImage`는 선택 필드로 남김).
- 새 프리팹: `Assets/Prefabs/UI/PF_InventoryPotionRow.prefab`, `PF_InventoryEquipCard.prefab` (공용 위젯 `InventoryItemCardWidget`: 쓰지 않는 필드는 비움). `PF_InventorySlot`은 재생성하지 않음(빌더가 있으면 그대로 사용). `PF_InventoryCanvas` 루트 fileID(씬 인스턴스 오버라이드 대상 2223008999133211056) 보존 확인.
- 새 스프라이트(`InventoryUiArtGenerator.GenerateExtras`, 메뉴 `ProjectEXO/UI/Generate Inventory Art (Lock, Gauge)`): `Icons/T_Icon_Lock.png`(64², 황동 자물쇠), `Sprites/T_UI_GaugeCell.png`(32×44 흰 붓 자국, 색은 `InventoryUiTheme.GaugeFilled/GaugeEmpty` 틴트). 기존 19개는 건드리지 않음.

### 21.3 코드·데이터 흐름
- `InventoryAccess.BuildSection(섹션, 목록)`·`CountOwnedKinds(섹션)`·`GetLocalMember()`·`GetPartnerMember()`·`PollRemoteState()`. 동료 값(장착·오행·닉네임)은 변경 이벤트가 없어 **UI가 열려 있는 동안만** `InventoryView.LateUpdate`가 정수 서명 비교로 감지한다(할당 없음, 닫히면 멈춤). `NetworkPlayer`·`PartyInventory`는 **수정하지 않았다**.
- `InventoryView`: 풀 3개(물약 행·장비 카드·격자 슬롯), 선택 기본값은 물약 → 장비 → 획득 순 첫 항목, 아이템을 고르면 아이템 정보 탭으로.
- 문구·색은 전부 `InventoryUiStrings`/`InventoryUiTheme`(프리팹 직렬화): 섹션 제목·부제, 칩·배지 포맷, 탭 이름, 효과 줄 포맷, 오행/주스킬 한국어 이름 배열(`ElementNames`·`SkillNames`, enum 순서), "미정". 코드에 문구 없음(DEC-027).
- 데이터: `FItemConfig.ShortDescription` 추가(비면 `Description`). `DA_Item_Potion` 설명·한 줄 설명 갱신, `DA_Item_Sword` 이름 "검" → "쌍검"(쌍검 무기와 일치). ID·수량·종류 변경 없음.

### 21.4 검증 (2026-11-08)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 강제 컴파일 후 콘솔 Error 0 (어셈블리 4개 재빌드 확인) |
| EditMode 전체 | PASS | **243/243** (기존 + `InventoryRulesTests` 섹션 매핑 5개 + 신규 `InventoryUiPrefabTests` 8개) |
| 프리팹 직렬화 참조 | PASS | `InventoryView` 필수 참조 null 0(선택 `ItemIconImage`만 비움), 카드 위젯 2종·슬롯 위젯 null 0 — 테스트가 매번 검사 |
| 요구 오브젝트 유무·순서 | PASS | 테스트: 엽전·탭 없음, 섹션 순서 물약<장비<획득, `SajuTab`은 레이아웃 그룹 아래 형제 |
| 레이아웃 시각 확인 | PASS(편집 모드 렌더) | 예시 데이터(물약 3/5, 쌍검 P1 장착 중, 활 자물쇠 + P2 사용 중, 빈 격자 40칸)로 1920×1080 카메라 렌더 2장(아이템 정보·우리 사주). 겹침·잘림 없음, `SectionStack` preferred 756/760. 임시 오브젝트는 삭제, 씬 dirty 아님 |
| Play 1인 호스트 (2026-11-08, 개발자 승인 "AI가 Play 실행", 1회 진입, 씬 `LV_DEV_Gyeongbokgung` 로컬 solo 플래그) | **PASS** | 아래 상세. 입력은 `LocalUiFocus.SetInventoryOpen`·`ExecuteEvents.pointerClickHandler` 주입(키 입력 자체는 NOT RUN, 코드 변경 없음) |
| Play 2인(MPPM): 게스트 칩·배지 갱신·배타 장비 잠금·호스트 되돌림·접속 종료 해제 | **NOT RUN** | 별도 승인 필요 — 체크리스트 §21.6 |

**Play 1인 상세 (2026-11-08, 모두 기대값 일치):** 호스트 시작(`clients=1 gateStarted=True`), 시작 인벤토리 검 1·회복약 5(리필). 열기 → 칩 "P1 나 / P2 대기 중", 섹션 제목 3개, 물약 행 "회복 물약 / 부활하면 최대치까지 다시 채워짐 / 5/5" + 게이지 5칸 채움 + 선택 테두리·아이콘, 장비 카드 3개(쌍검 "P1 장착 중", 활 보유, 미정 장비 α0.4 미보유), 격자 40칸 "0 / 40", 상세 "회복 물약 / 공유 소모품 / 체력 40 회복 · 남은 수량 5/5 / 사용하기 활성", 커서 None·`timeScale` 1. 활 카드 클릭 → 상세 "활 / 장비 / 장착하기 활성·효과 줄 숨김" → 장착하기 → `EquippedSlot` 1·`RangedWeaponStrategy`, 활 카드 "P1 장착 중"으로 배지 이동, 쌍검 배지 꺼짐, 버튼 "장착 중" 비활성, 호스트 되돌림 없음(`IsSlotLockedByOther(1)=False`). 적 AI를 끈 뒤 물약 사용하기 → HP 25→**65(+40)**, 수량 5→**4**, 행 "4/5"·게이지 4/5·효과 줄 "남은 수량 4/5". 우리 사주 탭 → 페이지 전환(탭 스프라이트 Active/Idle 교대), P1 "닉네임 Player 1 / 오행 토(土) / 주스킬 원거리", P2 "P2 대기 중 / 미정 ×3". 닫기 → `blocksRaycasts` 즉시 false → 페이드 뒤 패널 비활성, `timeScale` 1, 카메라 1, 네트워크 유지. 콘솔 Error 0. 종료 후 씬 dirty 0, 폰트·씬 파일 Pending 없음.
- 관찰 1: 스폰 지점 1.3m 옆의 적이 플레이어를 반복 처치해 첫 사용 측정이 오염됐다(사망 → 전멸 재시작 → 회복약 5로 리필·HP 25). `EnemyBrain`을 끄고 재측정했다. 사망 중에도 `EquippedSlot` 1(활)이 유지됐다 = 점유 유지(미정 항목 2의 현재 동작 확인).
- 관찰 2: 닫은 뒤 커서가 `Locked`로 돌아가지 않고 `None`이었다. 에디터 Game View가 포커스를 갖지 않은 상태에서 Unity가 커서 잠금을 적용하지 않는 것으로 보이며(`LocalUiFocus` 코드는 이번에 변경 없음, 2026-11-04 Play에서는 Locked 확인), 포커스된 Game View·빌드에서 재확인이 필요하다.
- 관찰 3: 콘솔 Warning "The character used for Ellipsis is not available in font asset [KR_Sans SDF]…"가 여러 건 있었다. 두 폰트 에셋 파일에는 U+2026이 들어 있어(§19) 원인은 미조사(편집 모드 렌더 중 발생 가능). 기능 영향은 없음(Truncate로 대체).

### 21.5 결정 결과와 미해결 항목 (2026-11-08)
개발자 결정(상위 세션 선택 UI): **장비 점유 = B(배타 장비 플래그, DEC-053)**, **엽전 = UI 표시 제거만**.
- ~~미해결 1 — 두 번째 배타 장비의 실체~~ → **해소(DEC-054)**: 배타 플래그 자체를 폐기하고 모든 장비를 "수량 = 인원"으로 다루므로 별도 배타 장비 종류가 필요 없다. 새 무기는 데이터(MaxStack 2) 추가만으로 같은 규칙을 따른다. 종류가 정해지면 무기 프리팹(`PF_Weapon_*`)·`DA_Weapon_*`·`DA_AnimSet_*`·`PF_Player` 슬롯(`FWeaponSlot.Item`)·월드 아이템 프리팹을 데이터로 추가한다(새 전투 코드 없이, DEC-026·027).
- 미해결 2 — **사망 중 점유 유지 여부**: 미정. 현재 흐름(사망해도 `EquippedSlot` 유지 → 점유 유지, 부활 뒤 그대로)을 바꾸지 않았다.
- 미해결 3 — **엽전 데이터 제거 범위**: UI만 제거. `DA_Item_Currency`·월드 자동 흡수·스냅샷 Party 항목·V1→V2 마이그레이션·`CombatDebugHud` 표시는 유지(저장 포맷·전투 담당 코드에 걸침). 데이터까지 지우려면 별도 결정.

### 21.6 Play 체크리스트 (승인 후)
1인 호스트: I로 열림 → 물약 행 "회복 물약 … N/5" 게이지 = 수량, 사용하기 → 수량·게이지·효과 줄 감소. 쌍검 카드 "P1 장착 중", 활 미보유 반투명 → 활 줍기 → 장착하기 → 배지 이동. 획득 아이템 0 / 40. 우리 사주 탭: P1 닉네임·오행·주스킬, P2 "미정". Esc 닫힘. 2인(MPPM): 게스트 화면 칩 "P2 나 / P1 동료", 호스트가 활 장착 시 게스트 활 카드 "P1 사용 중" 배지(열려 있는 동안 갱신), 우리 사주 탭 양쪽 오행 표시, 두 플레이어 동시 활 장착(현재 규칙상 허용) 시 배지 두 개.

### 21.7 장비 점유 규칙 (DEC-053, 2026-11-08) — **§21.9(DEC-054, 수량 기준)로 대체됨. 아래는 기록용**
- **데이터:** `FItemConfig.bExclusiveEquip`(기본 false) → `ItemData.bExclusiveEquip`(장비 종류에서만 true). `DA_Item_Sword` false(공용 시작 무기), `DA_Item_Bow` true, `DA_Item_ExclusiveWeapon2` true(자리표시). `ItemCatalogTests`가 "배타 플래그는 장비에만, 배타 장비 2종 이상"을 검사한다.
- **규칙(순수 함수):** `InventoryRules.IsLockedByPartner(bExclusive, bEquippedByPartner, bEquippedByLocal)` = 배타이고 동료가 장착 중이며 내가 장착 중이 아닐 때 true. 소유자 검사·호스트 검증·UI 자물쇠가 모두 이 함수를 쓴다(`InventoryRulesTests`).
- **소유자 측:** `NetworkPlayer.TryEquipSlot` → `IsSlotLockedByOther(Slot)`: 슬롯 장비가 배타이고 스폰된 다른 플레이어 오브젝트(`SpawnManager.PlayerObjects`)의 `EquippedItemId`가 같으면 거부. 1·2 키와 UI 버튼 공용.
- **호스트 측:** `ServerValidateEquip`: 미보유(기존) 또는 `IsSlotLockedByOther`면 `RevertEquipRpc`(슬롯 0 = 공용 검). 같은 장비를 두 명이 같은 틱에 요청하면 호스트가 먼저 받은 변경은 상대가 아직 안 들고 있어 통과하고, 늦게 받은 변경은 상대가 들고 있어 되돌아간다 → **먼저 받은 쪽 승인**. 권한 구조(소유자 쓰기 + 호스트 되돌림, DEC-023 ⑥)는 그대로이며 한계도 같다(악의적 클라이언트가 되돌림을 무시하면 그 화면에서만 겹쳐 보임, 피해량은 호스트 계산).
- **점유 해제:** 동료가 다른 장비로 바꾸면(`EquippedItemId` 변경) 즉시, 접속 종료는 플레이어 오브젝트 스폰 해제로 `PlayerObjects`에서 빠져 즉시 풀린다. 이어하기 스냅샷이 두 플레이어 모두 활로 복원하는 경우도 `OnEquippedSlotChanged` → `ServerValidateEquip`가 늦게 적용된 쪽을 되돌린다.
- **UI:** `InventoryAccess.GetSlotInfo`가 `bLockedByPartner`를 계산 → 장비 카드 `LockIcon` 켜짐·`bCanEquip` false, 상세 버튼 라벨 "동료 사용 중"(`ActionLockedByPartner`) 비활성. 동료 상태는 열려 있는 동안 `PollRemoteState`로 갱신된다.
- **검증:** 컴파일 Error 0, EditMode 249/249 PASS(규칙 5개·카탈로그 1개 추가). Play 1인(2026-11-08): 활 장착 시 되돌림 없음·`IsSlotLockedByOther` false **PASS**. Play 2인(한쪽이 활을 들면 다른 쪽 자물쇠·버튼 비활성, 1·2 키 거부, 호스트가 늦은 요청 되돌림, 접속 종료 후 해제)은 **NOT RUN**.

### 21.8 획득 칸 10개·미정 장비 제거·쌍검 공용 표기 (2026-11-08, 개발자 지시)
- **획득 아이템 격자 40 → 10칸(1행).** 칸 수의 출처는 데이터 `PartyInventory.LootSlots`(인스펙터 `LootSlotCapacity`, 기본 10) 하나다: `ServerTryAdd`가 획득 아이템(물약·장비가 아닌 종류)의 **새 종류**를 더할 때 `InventoryRules.CanAddLootKind(보유 종류 수, 칸 수)`로 거부하고(월드 아이템 유지), UI는 `InventoryAccess.LootSlotCapacity`만큼 칸을 그리고 "N / 10"을 쓴다. `InventoryView.MinSlotCount`(10)는 인벤토리가 스폰되기 전 표시 기본값일 뿐이다. 씬의 `PartyInventory`는 새 필드가 없으므로 코드 기본값 10을 쓴다(씬 파일 변경 없음).
- **패널 높이:** 슬롯 크기(80) 유지, 4행 → 1행으로 줄어든 270px만큼 왼쪽 `SlotPanel`·오른쪽 `DetailPanel`을 808 → **540**으로 함께 줄이고(`SectionStack` 492), 상세 페이지 내부(이름·분류·설명 124·효과·버튼 84)와 우리 사주 블록(200×2)을 압축했다. 전체 블록(제목~푸터)을 134px 내려 세로 중앙을 유지(제목 y 152, 패널 y 330, 푸터 y 880).
- **넘침 확인:** 예시 내용(물약 1행·장비 2카드·슬롯 10칸) 기준 `SectionStack` preferred **486px ≤ 492px**(패널 안쪽), 격자 preferred 80 = 1행 — 테스트 `Canvas_SectionStack_FitsInsideSlotPanel_WithTenLootSlots`가 프리팹을 인스턴스화해 매번 검사한다. 편집 모드 렌더(`inv_round3.png`)에서도 격자가 패널 안에 있다.
- **미정 장비 제거:** 자리표시 `DA_Item_ExclusiveWeapon2.asset`(+.meta)·카탈로그 항목 삭제. 장비 섹션은 쌍검·활 2카드. 두 번째 배타 장비는 종류 확정 후 데이터로 추가(§21.5 미해결 1 유지, `ItemCatalogTests`는 배타 장비 ≥ 1).
- **쌍검 공용 표기:** 공용 장비(`bExclusiveEquip` 꺼짐)는 카드 배지가 "공용"(`Strings.BadgeShared`, 보유 시 항상) 하나이고 P1/P2 배지를 쓰지 않는다. 배타 장비(활)만 "P1 장착 중 / P2 사용 중" + 자물쇠. 상세 분류는 `Strings.KindNameFor(ItemData)` → 공용 장비 "공용 장비"(`KindEquipmentShared`), 활 "장비". 장비 섹션 부제 `SectionEquipmentHint` = "활은 한 번에 한 명만 사용"(인스펙터 문자열).
- **검증:** 컴파일 Error 0, EditMode **254/254** PASS(칸 수 규칙 4개·넘침 검사 1개 추가, 배타 장비 ≥1로 조정), 프리팹 루트 fileID 보존, 편집 모드 렌더 PASS, 씬 dirty 0. Play NOT RUN(이번 변경은 레이아웃·표시·칸 수 규칙).

### 21.9 장비 점유 = 수량 기준, 설명 문구 제거 (2026-11-08, 회의 결정 → DEC-054, DEC-053 대체)
개발자 지시: "두 개 줍고 두 명이 쓴다", "둘이 함께 사용 / 활은 한 번에 한 명만 사용 / 두 사람이 모두 장착할 수 있다 같은 텍스트는 뺀다".
- **규칙:** 장비 보유 수량 = 동시에 장착할 수 있는 인원. `InventoryRules.IsEquipLocked(OwnedCount, OtherHolders, bEquippedByLocal)` = 내가 장착 중이 아니고 다른 플레이어 장착 수 ≥ 보유 수량이면 잠김. `bExclusiveEquip`(DEC-053)은 코드·데이터에서 삭제.
- **데이터:** `DA_Item_Sword`·`DA_Item_Bow` `MaxStack` 1 → **2**(세 개째 획득 거부, 월드 아이템 유지). `PartyInventory.StartingItemCount`(새 필드, 기본 2)로 시작 쌍검을 2개 보장(옛 저장의 1개도 2개로 올림; 씬의 `PartyInventory`는 새 필드가 없어 코드 기본값 사용, 씬 파일 변경 없음). 카탈로그 테스트가 "모든 장비 MaxStack == 2"를 검사.
- **소유자·호스트:** 소유자 측 `NetworkPlayer.IsSlotLockedByOther`(다른 플레이어 장착 수, 자기 장착 예외)로 `TryEquipSlot` 거부. 호스트 측은 [2026-11-09] `IsSlotOverOccupied`(자신 포함 장착 인원 > 보유 수량)로 `ServerValidateEquip` 되돌림 — 값이 바뀐 뒤 검증하므로 자기 예외를 두면 안 된다(§21.10 결함). 권한 구조 DEC-023 ⑥ 유지. 동시 요청은 호스트가 먼저 받은 변경 승인. 점유 해제는 상대의 장비 교체·접속 종료(스폰 해제). **사망 중 점유 유지 여부는 여전히 미정**(현재 유지).
- **UI:** 장비 카드 이름 아래 보유 수량 "×2"(`EquipCountFormat`), 내가 장착 중이면 "장착 중" 배지(동료 배지는 아래 보강에서 제거), 남은 사본이 없으면 자물쇠 + 상세 버튼 "동료 사용 중" 비활성. 상세 효과 줄은 장비일 때 하트 없이 "보유 N · 사용 중 M"(`EffectEquipFormat`, `InventoryView.ItemEffectIcon`으로 하트만 끔). "공용" 배지·`KindEquipmentShared`·`KindNameFor` 삭제.
- **문구 제거:** `SectionPotionHint`·`SectionEquipmentHint` 빈 값(섹션 제목만 "물약 / 장비 / 획득 아이템"), `KindConsumable` "공유 소모품" → "소모품". 아이템 설명: 쌍검 "처음부터 지니고 있는 쌍검이다. 빠른 연속 베기에 알맞다.", 활 "멀리서 적을 노리는 활이다.", 물약 "마시면 체력을 회복하는 물약이다."(물약 행의 한 줄 "부활하면 최대치까지 다시 채워짐"은 목업 요소라 유지).
- **[2026-11-08 보강] 배지 단순화 (개발자 지시, 2인 Play 화면에서 배지 2개가 카드를 넘침):** 장비 카드 배지는 내가 장착 중일 때 "장착 중"(`Strings.BadgeEquipped`) 하나뿐이다. 동료 배지(`PartnerBadge`)는 프리팹·위젯에서 제거. 동료가 남은 사본을 모두 쓰고 있으면 자물쇠 + 상세 버튼 "동료 사용 중" 비활성으로만 표현한다. 보유 수량 "×N"과 상세 "보유 N · 사용 중 M"은 유지.
- **[2026-11-08 별건] `CombatHud` 리로드 가드:** Play 중 재컴파일 뒤 `CombatHud.SetOnline`이 매 프레임 NullReferenceException을 내던 원인은 `EnsureBuilt`가 `RootCanvas`(리로드에서 살아남는 오브젝트 참조)만 보고 재생성을 건너뛰어 비직렬화 객체(`EnemyLayer`·`PartnerNameplate`·`Crosshair`)가 빈 채 남았기 때문. 네 참조를 모두 검사하도록 고쳤다(§20.3 "Play 종료 시 예외"와 같은 뿌리로 추정, 종료 경로는 재확인 필요). `Design/UI/Combat_HUD.md`에 메모.
- **검증:** 컴파일 Error 0, EditMode **255/255** PASS, 편집 모드 렌더 PASS(`inv_round5.png`, 섹션 묶음 486/492, 배지가 카드 안), 씬 dirty 0. Play(2인: 활 1개를 한쪽이 들면 다른 쪽 자물쇠·되돌림, 활 2개면 둘 다, 쌍검 둘 다 장착)는 NOT RUN.

### 21.10 2인(MPPM) Play 검증과 호스트 되돌림 결함 수정 (2026-11-08~09, 개발자 승인 "AI가 2인 Play 실행", 1회 진입)
절차: 스크립트·프리팹 변경 뒤라 Player 2를 비활성화 → 재활성화(`AutoJoin`), 메인 `AutoHost` → Play → `clients=2 gateStarted=True`. 이번에는 MCP에 클론 인스턴스(`mppm…`)도 연결돼 있어 **게스트 쪽 코드 실행·UI 읽기까지 직접** 했다(입력은 `TryEquipSlot`·`LocalUiFocus`·`ExecuteEvents` 주입). 적 AI는 꺼 두었다.

| 항목 | 상태 | 근거 |
|---|---|---|
| 시작 상태 | PASS | 쌍검 ×2(`StartingItemCount`), 회복약 5, 두 플레이어 모두 쌍검 장착(슬롯 0), `LootSlotCapacity` 10 |
| 활 1개: 호스트 장착 → 게스트 `TryEquipSlot(1)` | **PASS** | 호스트 true·슬롯 1, 게스트 `IsSlotLockedByOther(1)=True`·`TryEquipSlot` false·슬롯 0 유지 |
| 게스트 UI (활 1개, 호스트 점유) | **PASS** | 칩 "P2 나 / P1 동료", 쌍검 카드 "×2 · 장착 중", 활 카드 "×1 · 자물쇠 켜짐 · 배지 없음", 상세 "장비 / 보유 1 · 사용 중 1 / 동료 사용 중 비활성", 하트 숨김 |
| 게스트가 소유자 검사를 우회해 `EquippedSlot=1` 직접 기록 → 호스트 되돌림 | **FAIL → 수정** | 호스트가 되돌리지 않았고 경고 로그 없음. 원인: `ServerValidateEquip`이 값이 **바뀐 뒤** `IsSlotLockedByOther`(자기 장착 예외)를 불러 게스트 자신이 "이미 장착 중"으로 보여 false. 수정: 호스트용 `InventoryRules.IsEquipOverOccupied(보유, 장착 인원 자신 포함)` + `NetworkPlayer.IsSlotOverOccupied`(2026-11-09). 같은 결함으로 **동시 요청 중재도 작동하지 않았을 것**이다. 수정 후 EditMode PASS, **Play 재검증 §21.11 PASS** |
| 활 2개 → 둘 다 장착 | PASS | 호스트 `ServerTryAdd` 2개째 true·3개째 false(MaxStack 2), 두 플레이어 모두 활(슬롯 1), 호스트 UI 활 "×2 · 장착 중", 상세 "보유 2 · 사용 중 2 / 장착 중 비활성", 게스트 활 자물쇠 꺼짐 |
| 호스트 쌍검 복귀 → 게스트 활 유지 | PASS | 호스트 슬롯 0, 게스트 슬롯 1 유지, 게스트 `IsSlotLockedByOther(1)=False` |
| 우리 사주 탭(호스트 화면의 동료 값) | PASS | "P2 동료 / 닉네임 Player 2 / 오행 금(金) / 주스킬 반격" |
| 콘솔 Error (호스트·게스트) | PASS | 0건 |
| 종료 | PASS | Play 종료, P2 비활성화, 씬 dirty 0 |

- **남은 미검증:** (되돌림은 §21.11에서 PASS) 같은 틱 동시 요청, 접속 종료 후 점유 해제, 사망 중 점유(미정).

### 21.11 호스트 되돌림 수정분 2인 Play 재검증 (2026-11-09, 개발자 승인 "AI가 2인 Play 재검증", 1회 진입) — 전부 PASS
Player 2 재시작(최신 코드) → Play → `clients=2`, 적 AI 끔. 활 1개 기준.
| 항목 | 상태 | 근거 |
|---|---|---|
| 호스트가 활 장착 중 게스트가 `EquippedSlot=1` 우회 기록 | **PASS** | 2초 내 게스트 슬롯 0·`MeleeWeaponStrategy` 복귀, 호스트 경고 "보유 수량을 넘겨 점유된 장비 슬롯 1 … (클라이언트 1, DEC-054)", 호스트는 활 유지 |
| 정상 경로: 호스트 쌍검 복귀 → 게스트 `TryEquipSlot(1)` | PASS | `IsSlotLockedByOther(1)=False`, true, 2초 뒤에도 슬롯 1·`RangedWeaponStrategy` 유지(오탐 되돌림 없음) |
| 게스트가 활 장착 중 호스트 자신이 우회 기록 | **PASS** | 호스트 `TryEquipSlot(1)` false → 직접 기록 → 같은 프레임에 슬롯 0 복귀(호스트는 자기 RPC를 즉시 실행), 경고 "(클라이언트 0, DEC-054)", 게스트 활 유지 |
| 콘솔 Error (호스트·게스트) / 종료 | PASS | 0건 / Play 종료, P2 비활성화, 씬 dirty 0 |

남은 미검증: 두 클라이언트의 같은 틱 동시 요청(호스트 처리 순서 의존, 2개 에디터로 재현 불가), 접속 종료 후 점유 해제, 사망 중 점유(미정).

## 22. 아이템 드롭 (2026-11-09, DEC-055) — 구현됨, 컴파일 Error 0, EditMode 274/274 PASS, Play 1인 PASS, 2인 PASS(개발자 직접)
인벤토리 칸을 좌클릭 드래그해 패널 밖에 놓으면 그 아이템을 **1개** 월드에 떨군다 (수량 인자는 열어 둠 — 절반·전량 드롭은 수량만 바꿔 붙인다).

### 22.1 구조 (구현된 사실)
| 계층 | 파일 | 역할 |
|---|---|---|
| Core | `Combat/Core/InventoryRules.cs` `ResolveDropAmount` | 드롭 가능 수량 = 일반 아이템은 보유 수량, 장비는 **보유 − 장착 중**. 0이면 드롭 불가. 요청이 많으면 가능 수량으로 줄임 |
| Data | `FItemConfig.DropPrefab`, `ItemData.DropPrefab/bDroppable` | 프리팹이 있고 재화가 아니면 드롭 가능 (DropPrefab 없음 = 드롭 불가) |
| Data | `FItemDropConfig`, `ItemDropRulesData` → `Assets/Data/Items/DA_ItemDropRules.asset` | 앞 거리 1~1.5m, 랜덤 반지름 0.3, 지면 위 0.7, 벽 검사·겹침 간격·쿨다운 1.5초. `DA_ItemCatalog.DropRules`가 참조 (씬 수정 없음) |
| Gameplay | `WorldItem.SetAmount/BlockPickupUntil/CanBePickedUp/RefreshBasePosition` | 드롭 수량·줍기 쿨다운 (네트워크를 모름) |
| Networking | `NetworkPlayer.RequestDropItem` → `DropItemRpc`(SendTo.Server, 소유자만) | 클라이언트는 **아이템 ID·수량만** 보낸다 (위치·차감은 호스트) |
| Networking | `PartyInventory.ServerTryDrop` | 호스트 검증(생존·카탈로그·DropPrefab·장착 중 개수) → `ItemDropSpawner`로 위치 계산·스폰 → `ServerTryConsume`. 스폰 실패 시 수량 불변, 차감 실패 시 스폰 취소(복제 방지) |
| Networking | `ItemDropSpawner` | 플레이어 앞 위치 + 벽 검사(막히면 벽 앞) + 지면 레이캐스트 + 겹치면 바깥으로 벌림. 지면·벽 검사는 NetworkObject·트리거 무시(모든 오브젝트가 Default 레이어라 레이어로 구분 불가). 허공이면 플레이어 발밑 |
| Networking | `NetworkWorldItem` | 쿨다운 동안 자동 흡수·E 줍기 거부, 스폰 시 흔들림 기준 위치 재설정 |
| Networking | `InventoryAccess.DropItem(itemId, amount)` | UI의 단일 진입점. `FInventorySlotInfo.DroppableCount/bCanDrop` |
| UI | `InventoryDragSource`(코드로 붙는 어댑터), `InventoryView.Begin/Update/End/CancelItemDrag` | 고스트(최상위 Canvas 마지막 자식, 레이캐스트 차단 없음), 원래 칸 반투명(`SetDragDim`), `DropBoundary`(슬롯+상세 패널 영역, 프리팹의 빈 RectTransform) 밖이면 드롭 |
| UI | `LocalUiFocus.bItemDragging/RequestCancelItemDrag`, `NetworkPlayer.Update` | 드래그 중 Esc = 드래그만 취소 (인벤토리는 닫히지 않음) |

### 22.2 요청서와 다른 점
- `DropItem(slotIndex, …)`이 아니라 `DropItem(itemId, amount)`: 공유 인벤토리는 칸 번호 없이 ID·수량으로 보관한다.
- 칸 이동 기능이 없어 인벤토리 안에 놓으면 원위치. 우클릭 취소는 이번 범위에서 뺐다(Esc만).
- `PF_Item_Sword` 신규(`PF_Item_Potion` 복제 + `SM_Sword_DualBlade.fbx` 모델 자식 + `DA_Item_Sword` 연결, 임시 눕힘 각도). `PF_Item_Bow`는 기존 것 사용. 두 프리팹 모두 `DefaultNetworkPrefabs`에 있음(NGO 자동 등록 확인).
- 호스트 장착 검증(`ServerValidateEquip`·`RevertEquipRpc`)은 건드리지 않았다. 장착 중인 개수는 드롭하지 않으므로 평소에는 발동하지 않는다.

### 22.3 체크포인트와의 상호작용 (코드 확인, 구현 아님)
- 월드에 놓인 드롭 아이템은 저장하지 않는다 (범위 밖). 스냅샷은 `PartyInventory`의 **비소모품 수량**(엽전·검·활)만 저장하고 물약은 저장하지 않는다 (`ServerCollectSnapshot`).
- **같은 세션 안의 재시작(전멸·부활)**: 월드 아이템은 그대로 남고 인벤토리 비소모품도 그대로 → 장비 복제·소실 없음. 물약은 재시작마다 최대(5)로 리필되고 바닥의 물약이 남으므로 **쓴 뒤 바닥 물약을 주우면 리필 위에 1개가 더 생긴다** (최대 5 상한은 유지).
- **저장 후 새 세션 이어하기**: 드롭 시점 인벤토리(드롭 후 수량)가 저장되고 바닥 아이템은 사라진다. 씬을 다시 불러오므로 **씬에 원래 있던 월드 아이템은 다시 생긴다**. 활: 드롭한 활은 저장에 없고 씬의 활이 다시 놓이므로 사라지지 않는다(다시 주울 수 있음). **검은 `StartingItemCount`(2)까지 시작 아이템으로 항상 보장되므로** 드롭한 검이 이어하기에서 인벤토리에 복원된다(드롭한 개수가 사라지지 않고 오히려 원상복구). 물약은 이어하기 시 리필.
- 즉 "복제"는 물약(리필 + 바닥)과 검(시작 아이템 보장) 두 경우에서 생길 수 있고, "소실"은 씬에서 주운 장비 중 저장 이후 드롭한 것이 이어하기에서 바닥에 없는 경우다. 월드 아이템 저장·정리는 별도 결정이 필요하다 (§22.5).

### 22.4 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| Unity 컴파일 | PASS | 신규 Error 0 (기존 CS0618 경고 3건은 이번 변경과 무관) |
| EditMode 전체 | PASS | 274/274 — 신규 `ResolveDropAmount` 13 케이스, `RealAssets_DropPrefabs_AreConsistent`(드롭 프리팹·ItemAsset·NetworkObject·재화 제외), 프리팹 Missing 참조 검사 |
| 신규 프리팹 점검 (MCP) | PASS | `PF_Item_Sword/Bow/Potion`: NetworkObject·NetworkWorldItem·WorldItem 존재, ItemAsset 연결, Missing 스크립트 0, 깨진 참조 0, 트리거 콜라이더, `DefaultNetworkPrefabs` 등록 |
| Play 1인 호스트 (2026-11-09, 개발자 승인 "AI가 1인 실행", 1회 진입, `LV_DEV_Gyeongbokgung`) | **PASS** (아래) | 입력은 EventSystem `ExecuteEvents`로 begin/drag/endDrag 주입, 호스트 경로는 `DropItem`/`RequestPickupRpc` 호출. 적 오브젝트는 사망 방지를 위해 Play 중 비활성화 |
| Play 2인(MPPM): 호스트·게스트 가시성, 게스트 드롭·줍기, 장비 규칙, 취소 동작 (§22.6 체크리스트 1~6) | **PASS** (개발자 직접 테스트 2026-11-09, "문제없음") | 개발자 보고. 세부 수치·로그는 받지 못함. 같은 틱 동시 요청은 재현 불가라 미검증 |
| 실제 마우스 드래그(물리 입력)·고스트 시각 확인·해상도별 영역 | **NOT RUN** | 이벤트 주입으로 로직만 검증 |

**Play 1인 상세 (기대값 일치):**
- 쌍검 2개(1개 장착): UI 정보 `droppable=1` → `DropItem(10,1)` 성공, 검 2→1, 월드 아이템 +1(수량 1, 플레이어 앞 약 1.6m, 지면 위). 장착 중인 마지막 1개는 `ServerTryDrop` 거부, 카드 드래그 시작 불가(`bCanDrop=false`).
- 쿨다운: 드롭 직후 `CanBePickedUp=false`, 그 상태의 `RequestPickupRpc`는 수량 불변. 쿨다운 후 줍기 → 검 1→2, 월드 아이템 사라짐.
- 미장착 활 드롭(1→0)·물약 드롭(5→4) 성공, 서로 겹치면 바깥으로 벌어져 앞 1.5~2.4m 범위에 놓임. 쿨다운 후 전부 줍기 → 검 2·활 1·물약 5 복구 (물약은 최대 5라 두 번째 월드 물약은 남음).
- UI: 물약 행 드래그 시작 시 고스트 생성·원래 칸 알파 0.4, 패널 안에 놓기 → 변화 없음(알파 1 복귀), Esc(`RequestCancelItemDrag`) → 고스트 제거·인벤토리 열린 채 유지, 이후 마우스를 놓아도 드롭 없음, 빈 칸 드래그 시작 거부, 패널 밖에 놓기 → 물약 5→4. 고스트는 프레임 끝에 제거됨(`Destroy`).
- 사망 중 드롭: 요청자 사망 시 거부 확인(테스트 중 우연히 사망해 확인됨, 물약은 부활 리필로 5).
- 종료: 콘솔 Error 0, 씬 dirty 0. 경고는 기존 한글 폰트 줄임표(`KR_Sans SDF`) 안내만.

### 22.5 미해결 위험
- 드롭 아이템 영속화(이어하기) 없음 — §22.3. 재시작 시 바닥 아이템 정리·저장 여부는 개발자 결정.
- 동시성: 파트너가 같은 순간 장착해 보유 수량을 넘기면 기존 호스트 되돌림이 파트너를 슬롯 0으로 돌린다 (무기 0개 상태는 생기지 않음). 2인 동시 재현은 NOT RUN.
- 드롭 위치는 호스트 기준 지면·벽 검사라 지형 콜라이더가 없는 곳에서는 플레이어 발밑에 놓인다. `Gyeongbokgung` 씬의 실제 지면 검사는 Play에서 확인해야 한다.
- 동료가 죽은 상태의 드롭, 인벤토리를 연 채 사망하는 경우는 미검증(호스트가 사망한 요청자를 거부한다).

### 22.6 Play 체크리스트 (개발자 직접 또는 승인 후 AI)
1. 물약 0→줍기→`I`→물약 행을 드래그해 패널 밖(좌측/아래 빈 곳)에 놓기 → 플레이어 앞 1~1.5m에 물약, 수량 −1.
2. 1.5초 안에는 줍기 불가, 이후 E → 수량 복구.
3. 쌍검 2개 중 1개만 장착(다른 1개는 미장착) → 쌍검 드롭 가능(수량 1). 둘 다 장착 → 카드를 드래그해도 고스트가 뜨지 않음.
4. 미장착 활 드롭 가능, 다시 줍기 → 복구.
5. 빈 칸 드래그 무시, 패널 안에 놓기·Esc → 아무 일 없음(Esc 시 인벤토리는 닫히지 않음).
6. 2인: 호스트가 드롭 → 게스트 화면에도 보임·게스트가 E로 줍기. 게스트가 드롭 → 호스트에도 보임.

## 23. 활 시작 지급 (2026-12-04, 개발자 지시) — §5 "활은 줍기"를 대체
- 데이터만 변경, 코드 변경 없음: `PartyInventory.StartingItems` = [`DA_Item_Sword`, `DA_Item_Bow`] (`LV_Game_Gyeongbokgung.unity`, `LV_NetSpike.unity`). `ServerEnsureStartingItems`가 플레이어(소유 슬롯)마다 `StartingItemCount`(현재 1)개씩 보장하므로 모든 플레이어가 시작부터 활 1개를 갖고, 이어하기에서도 다시 보장된다.
- 개수는 검·활이 같은 `StartingItemCount`를 쓴다. 활만 다른 개수가 필요하면 별도 결정.
- 씬의 줍기용 `PF_Item_Bow`는 그대로 둔다(개발자 결정). 주우면 그 플레이어의 활이 2개(MaxStack 2)가 된다.
- `LV_NetSpike.unity`는 `hidden_changes.conf` 대상이라 UVCS 변경 목록에 나오지 않는다(로컬 전용).
- 검증: 컴파일 Error 0, EditMode 972/973 PASS(실패 1 = `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`, 미니보스 가면 크기 — 이번 변경과 무관). Play 1인·2인 NOT RUN.

## 변경 이력
- 2026-12-04 (개발자 지시): §23 활을 시작 아이템에 추가(씬 데이터만). EditMode 972/973(무관 실패 1), Play NOT RUN.
- 2026-11-11 (DEC-058): 인벤토리 스프라이트를 Sprite Atlas `Assets/Art/UI/Atlases/SA_UI_Inventory`로 묶음(`T_UI_InkWash` 제외, `Art/UI/Icons`는 폴더 단위). 프리팹·스프라이트 참조 변경 없음. 연 상태 UI 배치 25→4, 편집 모드 렌더 픽셀 차이 최대 2/255. 새 9-slice 스프라이트는 아틀라스에 직접 추가해야 한다 — `Design/UI/UI_Batching.md` §8. Play 1인 PASS(실제 데이터 6 배치, 이미지 33/34가 아틀라스 사용, 화면 깨짐 없음), 2인 NOT RUN.
- 2026-11-09 (DEC-055, 개발자 지시): §22 인벤토리 아이템 드롭(드래그 1개). 컴파일 Error 0, EditMode 274/274 PASS, 프리팹 MCP 점검 PASS, Play 1인 PASS(개발자 승인 1회), 2인 NOT RUN.
- 2026-11-09: §21.11 호스트 되돌림 수정분 2인 Play 재검증(승인 1회) 전부 PASS — 게스트·호스트 우회 기록 되돌림, 정상 경로 오탐 없음.
- 2026-11-09: §21.10 2인 Play 검증(승인 1회) — 수량 기준 잠금·UI·활 2개·사주 탭 PASS, 호스트 되돌림 FAIL → `IsEquipOverOccupied`로 수정(EditMode 260/260 PASS, Play 재검증 NOT RUN).
- 2026-11-08 (DEC-054, 회의 결정): §21.9 장비 점유를 수량 기준으로 변경(장비 MaxStack 2, 쌍검 2개 시작, 배타 플래그 삭제), 인벤토리 설명조 문구 제거. 컴파일 Error 0, EditMode **255/255** PASS, 편집 모드 렌더 PASS(`inv_round5.png`, 섹션 묶음 486/492, 배지가 카드 안), 씬 dirty 0.
- 2026-11-08 (개발자 지시): §21.8 획득 칸 40 → 10(데이터 `LootSlotCapacity`와 동일), 패널 808 → 540, 미정 장비 자리표시 제거, 쌍검 "공용" 배지·"공용 장비" 분류, 장비 부제 "활은 한 번에 한 명만 사용". EditMode 254/254 PASS.
- 2026-11-08: Play 1인 호스트 PASS(개발자 승인 1회) — §21.4 상세. 2인 NOT RUN.
- 2026-11-08 (DEC-053): §21.7 장비 점유 — `bExclusiveEquip` 장비만 한 번에 한 명(소유자 거부 + 호스트 되돌림 + UI 자물쇠), 활 true·자리표시 두 번째 배타 장비 추가. 엽전은 UI 제거만으로 확정. EditMode 249/249 PASS, Play NOT RUN.
- 2026-11-08 (DEC-052): §21 섹션 재구성 — 탭·엽전 표시 제거, 물약/장비/획득 아이템 섹션, P1·P2 칩·배지, 우리 사주 탭. 컴파일·EditMode 243/243·편집 모드 렌더 PASS, Play NOT RUN. 장비 점유 규칙·엽전 데이터 제거는 승인 대기.
- 2026-11-04 (DEC-034, 전투 담당 AI): E로 주울 수 있는 가장 가까운 아이템에 임시 테두리 강조(`PickupHighlight`, `DA_PickupHighlight`). 로컬 표시 전용, 아이템 프리팹·`WorldItem`·인벤토리 규칙 변경 없음.
- 2026-11-04: 최초 작성(제안). 코드 변경 없음. UVCS Pending에 이 문서만 추가.
- 2026-11-04: DEC-023으로 구현 (§14). 컴파일·EditMode PASS, Play·2인 NOT RUN.
