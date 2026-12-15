---
id: DESIGN-GAMEPLAY-ITEM-002
area: gameplay / networking / ui / art
type: feature
status: implemented 1차 (2026-11-27) — 컴파일 Error 0, EditMode 676/676 PASS, Play 1인 호스트 PASS(AI, §12, 시작 아이템 수정 후 Play 재확인 NOT RUN), 2인 NOT RUN
owner: unassigned
source: 기획 "아이템 기획안" (조윤빈, 2026-11-25) + 아이템_데이터테이블.xlsx (8장과 값 일치 확인)
related_decisions: [DEC-102, DEC-103, DEC-011, DEC-023, DEC-050, DEC-054, DEC-055, DEC-059, DEC-067, DEC-083, DEC-085, DEC-099, DEC-100, DEC-101]
read_when:
  - "장신구(오행·HP/기력 아이템)·장착 칸·체감 중첩·몹 드랍을 구현하거나 바꿀 때"
  - "인벤토리를 플레이어별로 바꾸는 작업을 할 때"
---

# 장신구 아이템 (오행 15종 + HP/기력 6종) 구현 계획

## 1. 개발자 답변 (2026-11-27)

| 질문 | 답 |
|---|---|
| 인벤토리 범위 | **전부 개인으로 전환** (물약·무기·재화 포함) → DEC-023·DEC-054 대체 |
| 구간(Z01~Z06) 판정 | **체크포인트·보스 처치로 대체** (구간 트리거 볼륨 없음) |
| 1차 범위 | **필수 먼저**: 일반 21종·몹 드랍·개인 인벤토리·장착/해제·체감 중첩·수치 반영·장착 UI. 2차: 상급 15종·미니보스 보상·주스킬 전환·사주 미리보기 레이더 |
| 아트 | **코드 생성 아이콘 + VARCO 드랍 모델** (DEC-101) |

## 2. 기존 코드와 기획의 차이 (확인된 사실)

| 기획 | 현재 코드 | 위치 |
|---|---|---|
| 개인 인벤토리 | 씬 싱글톤 `PartyInventory.Entries` 하나를 공유 | `Networking/Inventory/PartyInventory.cs:36` |
| 장신구 장착 | 장착은 무기 슬롯 하나(`EquippedSlot`)뿐, `bEquippable`=Equipment만 | `NetworkPlayer.cs:50`, `ItemData.cs:32` |
| 몹 처치 드랍 | 없음 (`ServerDie`에 드랍 없음) | `NetworkEnemy.cs:827` |
| 구간 | 코드 없음. Z0x는 아트 씬 조명 이름뿐. 체크포인트 0(시작)·1(미니보스 1 처치) | `Checkpoint.cs`, `LV_Game_Gyeongbokgung.unity` |
| 전투 중 판정 | 플레이어 쪽 개념 없음. 적 쪽 `MobRuleState.bEngaged`, `BossRuleState.bEngaged`, `BossArena.Contains` | `MobRules.cs:111`, `BossRules.cs:49` |
| 쓰러진 상태 | 별도 상태 없음 — HP 0 = `bIsDead` | `NetworkPlayer.cs:65` |
| 플레이어 수치 | 공용 SO `DA_PlayerCombat`를 매번 그대로 읽음 (플레이어별 보정 층 없음) | `PlayerCombatController.cs:138` |
| 반격·정밀 회피 창 | **소유자 클라이언트**가 판정, 호스트는 결과를 신뢰 | `PlayerCombatController.cs:859` |
| 사주 기운 | 가상 글자 주입 지점 없음 (명식 8글자 고정 루프) | `SajuStatCalculator.cs:179` |
| 표시 시작자·완성자 | `FMarkResult.InitiatorId/CompleterId`는 있으나 `NetworkEnemy`가 안 씀. 그로기 진입에 원인 플레이어 없음 | `CoopMarkRules.cs:43`, `NetworkEnemy.cs:769` |
| 큰 파일 | `NetworkPlayer.cs` 888줄, `NetworkEnemy.cs` 1159줄, `InventoryView.cs` 775줄 (DEC-099 600줄 초과) | |

## 3. 설계

### 3.1 데이터 (기획 8장 그대로, 하드코딩 없음 DEC-027)
- `EItemKind.Accessory = 3` 추가. 신규 열거형 `EItemCategory`, `EItemType`, `EItemTier`, `EItemStatField`(25종), `EItemCondition`(6종), `EModOp` — 기존처럼 열거형 하나당 파일 하나 (`Combat/Core`).
- `FItemModifier { Field, Op, Value, Condition, ConditionSkill }`, `FItemConfig`에 `Category, Type, Element, Tier, Effects[], Costs[], DropWeight, TintColor` 추가. 기존 무기·물약·엽전 에셋은 기본값이라 영향 없음.
- `ItemProgressionData` (`DA_ItemProgression`): `FZoneItemRule[] Zones`(ZoneId, EquipSlotCount, 진입 조건, 보장 횟수·개수, 보장 후 확률·개수), `StackRates[4]`, `Catalog`. `FBossRewardRule`은 구조만 1차에 넣고 동작은 2차.
- `DA_Item_*` 21개 (101~105, 111~115, 121~125, 201~206) 생성 + `DA_ItemCatalog.Entries` 등록. 값은 8-4 표. `TintColor`는 오행색 = `DA_SajuUi.ElementGlyphColors`, HP/기력 6색 = 7-2 표. 데이터-에셋 일치는 EditMode 검증 테스트로 막는다.

### 3.2 계산 규칙 (순수 함수, `Combat/Core`, EditMode 테스트 대상)
- `ItemModifierRules`: 장착 아이템 목록 + 상황(무기, 조건) → 필드별 합계. 같은 필드 효과를 큰 값부터 정렬(동률이면 상급 먼저) → `StackRates` 곱. 대가는 그 아이템이 효과에서 받은 순서 비율을 따른다. 4번째 이후 0 + "효과 없음" 표시용 비율 반환.
- 경계 자르기 (8-6 "경계" 열): 배율 하한, MaxHealth·MaxStamina ≥ 1, 시간 ≥ 0, `PreciseDodgeWindow` ≤ 무적 끝, `MarkDuration` ≥ 3, 그로기 합계 ≤ 6초(화 일간 특화 포함), `WeakPointActiveSeconds` ≤ `CycleSeconds`, 0명 태세 감소 < 1명 값.
- `SajuStatCalculator.Compute` 오버로드: 가상 글자 목록 `(Element, Weight)`를 받아 ①궁위 ②신강 ③상극·결핍 해소를 명식 글자와 같은 경로로 계산 (기획 4-3). 기존 호출은 빈 목록과 같아 결과 불변 — 기존 `SajuStatRulesTests` 그대로 통과해야 한다. 기획 수치(+0.13, 상극 -0.08, 결핍 해소 +0.05)를 테스트로 고정.
- 1차는 주스킬 = 일간 스킬 그대로 (주스킬 전환은 2차).

### 3.3 플레이어별 유효 수치
- `PlayerItemStats` (Gameplay): 장착 Id 배열(동기화됨)로 **호스트와 소유자가 같은 계산**을 해서 `FPlayerCombatConfig`·무기 수치의 플레이어별 사본을 만든다. 장착이 바뀔 때만 다시 계산 (매 프레임 할당 없음).
- `PlayerCombatController.Config`가 사본을 돌려주게 바꾼다 → 기력·반격 창·정밀 회피 창·회피·가드 비용이 소유자 쪽에서 자동 반영. **반격·정밀 회피 창 판정 주체는 지금처럼 소유자** (기획 "개발 B 재량").
- 호스트 피해 계산(`NetworkEnemy`)의 공격자 수치(백어택 범위·배율, 반격·회피공격 배율, 마지막 타 배율, 활 최대 배율, 사주 배율)도 같은 사본에서 읽는다.
- 적 규칙 보정(착용자 조건): 청 태세(표시 재사용·유지 — 표시 만든 사람 기준), 적 태세(그로기 시간·그로기 중 착용자 피해 — **연계 완성자** 기준, 단독 축적 그로기는 해당 없음), 황 판정·황 태세(약점 반경·열림 연장·약점 배율 — 착용자 화살), 백·흑 태세(0명 연계 태세 감소, 두 사람 효과는 한 필드로 체감). `NetworkEnemy`가 `FMarkResult.InitiatorId/CompleterId`를 쓰게 하고 그로기 진입에 완성자 Id를 넘긴다.
- 약효 주머니: 물약 사용 시 `HealAmount + PotionHealBonus`.
- 최대 HP·기력이 줄면 현재값을 자른다 (7-6).

### 3.4 개인 인벤토리 전환
- `PlayerInventory` (NetworkBehaviour, `PF_Player`에 추가): 플레이어별 `NetworkList<FInventoryEntry>`, 호스트만 쓰기. `PartyInventory`의 규칙(`InventoryRules` TryAdd·LootSlots 10종·MaxStack·드롭 순서)을 그대로 옮기고 소유자만 다르게 한다.
- 줍기 = 요청자 인벤토리로. 동시 줍기는 호스트가 먼저 받은 요청만 성공(기존 디스폰 순서 그대로).
- 장비 점유 규칙(DEC-054 MaxStack 2·"동료가 쓰는 중")은 제거 — 각자 자기 무기.
- 시작 지급: 각 플레이어 쌍검 1·활 1 (지금 공유 2개를 1개씩). 물약 리필은 이미 플레이어별 5개 규칙이라 그대로.
- 장신구도 획득 칸 10종에 셈(장착 중 포함), MaxStack 999.
- 체크포인트 스냅샷 버전 올림: 플레이어별 아이템 목록·장착 장신구·장착 무기, 파티 쪽 구간 진행·드랍 카운터. 옛 버전 파일은 기존 공유 목록을 **호스트 플레이어**에게 넣어 읽는다.
- `PartyInventory`는 씬 2곳(`LV_Game_Gyeongbokgung`, `LV_NetSpike`)·스모크 스크립트 4개·테스트 2개가 참조 → 함께 고친다.

### 3.5 장착·전투 중 잠금
- `NetworkPlayer`에 `EquippedAccessoryIds` (`NetworkList<ushort>`, 호스트 쓰기). 소유자 `EquipAccessoryRpc / UnequipAccessoryRpc` → 호스트 검증: 보유 여부, 칸 수 ≤ 현재 칸, 전투 중 아님. 장착 중 버리기 불가.
- `InCombat` (`NetworkVariable<bool>`, 호스트 계산): ① 일반몹이 나를 대상으로 교전 중 ② 보스 교전 중이고 내가 보스 구역 안 ③ 사망(쓰러짐). 0.25초 간격 갱신.

### 3.6 구간 진행 (트리거 없이 체크포인트·보스 처치로 대체)
`DA_ItemProgression.Zones[i].EnterWhen`으로 데이터에서 정한다. 권장 기본값:

| 구간 | 칸 | 진입 조건 (대체) | 몹 드랍 |
|---|---|---|---|
| Z02 | 1 | 게임 시작 (Z01은 몹·아이템이 없어 0칸 구간을 건너뜀) | 보장 10회 × 2개, 이후 15% × 1 |
| Z03 | 2 | Z02 보장 10회를 다 채움 | 보장 없음, 15% × 1 |
| Z04 | 3 | 미니보스 1 처치 (체크포인트 1) | 보장 10회 × 2개, 이후 15% × 1 |
| Z05 | 3 | Z04 보장 10회를 다 채움 | 15% × 1 |
| Z06 | 3 | 미니보스 2 처치 (적 없음 — 데이터만) | 없음 |

- 장착 칸은 최대 3칸이다 ([DEC-178](../../Decisions/Inventory/DEC-178.md), 2026-12-10). `MaxEquipSlots` 3, 인벤토리·ESC 스테이터스 화면도 3칸만 그린다(`DA_InventoryUi`·`DA_GameMenu`의 `AccessoryCount`).

- 카운터는 두 사람 공유·전멸 후 유지. 칸은 줄지 않음. "장착 칸 +1" 알림.

### 3.7 드랍
- 호스트 `ItemDropService`: 몹 사망(일반몹만) → 현재 구간 규칙 → 후보 = 카탈로그 중 Tier Normal·DropWeight > 0 → 가중치 추첨 → `ItemDropSpawner`로 적 위치에 스폰 (겹침 방지·줍기 대기 1.5초 기존 규칙). `ItemDropSpawner`에 "위치 지정" 입구 추가.
- 바닥 아이템은 사라지지 않음 (기존 그대로).

### 3.8 UI (1차)
- 인벤토리 "장신구" 섹션 + 장착 칸 줄(현재 칸 수만큼): 장착/해제 버튼, 각 효과 적용 비율 100/50/25/0%, "효과 없음", "현재 무기에서 효과 없음"(회색), 전투 중이면 "전투 중 — 장착 변경 불가".
- 상세: "반격 창 0.20 → 0.25초"처럼 숫자 전/후, 물약 회복량 40 → 50, 백·흑 태세 "적용 조건: 주스킬 0명 연계".
- 줍기 알림: 이름 + 한 줄 효과.
- `InventoryView.cs`(775줄)에 덧붙이지 않고 새 파일 `AccessorySlotsView.cs` / `ItemPickupToast.cs`.
- 2차: 사주 화면 전/후 레이더 차트, 상급 테두리.

### 3.9 아트 (DEC-101)

| 리소스 | 수단 | 1차 | 비고 |
|---|---|---|---|
| ICO_Qi/Judge/Posture_(오행) ×15 | 에디터 코드 생성 (`ItemIconGenerator`, 기존 `InventoryUiArtGenerator` 방식): 패 실루엣 + 오행색 + 종류 문양 + 한자 木火土金水 (NotoSerifKR) | O | 색만으로 구분하지 않음 |
| ICO_Vital_(종류) ×6 | 같은 도구: 주머니 실루엣 + 6색 + 문양(심장·숨·물결·바람·거북등·약사발 단순형) | O | |
| ICO_*_Superior ×15 | 같은 도구 + 상급 테두리(금색 금지) | 2차 | |
| SM_Item_Charm (패), SM_Item_Pouch (주머니) | VARCO 3D, 무채색 텍스처 512, 색은 `TintColor`로 머티리얼 틴트 (모델 2개로 21종) | O | 3D_Asset_Guide 프롬프트 템플릿·검수표. 생성 전 크레딧 비용 보고 |
| PF_Item_Charm, PF_Item_Pouch | 기존 `PF_Item_*` 구조 복제 + NetworkPrefabs 등록 | O | 단순 콜라이더 |
| VFX_ItemGlow_(색) | 기존 `PickupHighlight` 외곽 빛에 `TintColor` 적용 (새 VFX 없음) | O (임시) | 정식 빛 파티클은 확장 |

임시 아트 목록은 구현 보고에 남긴다.

## 4. 파일 분리 (DEC-099)
- `NetworkPlayer.cs`(888줄): `partial`로 바꾸고 인벤토리·장착·사용·드롭 RPC 부분을 `NetworkPlayer.Inventory.cs`로 **그대로 옮긴 뒤** 장신구 코드는 그 파일에 추가.
- `NetworkEnemy.cs`(1159줄): `partial`로 바꾸고 표시·태세·그로기 처리 부분을 `NetworkEnemy.CoopRules.cs`로 그대로 옮긴 뒤 착용자 보정을 거기에 넣는다.
- `InventoryView.cs`(775줄): 새 기능은 별도 위젯 파일. 기존 파일은 호출 연결만.
- 옮기는 커밋과 기능 추가를 단계로 나눠 검증한다 (옮긴 뒤 컴파일·EditMode 통과 확인 → 기능 추가).

## 5. 작업 단계 (1차)
1. 파일 분리(순수 이동) → 컴파일·EditMode
2. 데이터 타입·계산 규칙·사주 가상 글자 + 테스트
3. 개인 인벤토리 전환 + 스냅샷 + 씬·프리팹·스모크 스크립트 수정
4. 장착·전투 중 판정·플레이어별 유효 수치·적 규칙 보정
5. 구간 진행·몹 드랍
6. 아트(아이콘 생성 도구·VARCO 모델·프리팹) + DA_Item 21개 + 카탈로그
7. UI
8. 문서·결정 기록 (DEC-102 개인 인벤토리, DEC-103 구간 대체 규칙·장신구 구조)

## 6. 검증
- AI: 컴파일 Error 0, EditMode (체감 중첩·대가 순서·경계 자르기·조건, 사주 가상 글자 수치, 드랍 카운터·구간 진행, 개인 인벤토리 규칙, 데이터-에셋 일치, 스냅샷 직렬화), 프리팹·씬 직렬화 참조 Null 검사.
- Play Mode·2인: 진입 전 매번 질문 (CLAUDE.md §5). 체크리스트: 몹 처치 2개 드랍 → 각자 줍기 → 장착 → HUD 최대 HP 변화 / 보스 구역 안 장착 거부 / 버리기 → 동료 줍기 / 전멸 후 장착·인벤토리·카운터 유지.

## 7. 위험
- 개인 인벤토리 전환은 DEC-023·054를 뒤집는 큰 변경이고 `PF_Player`·게임 씬 2개를 건드린다. 팀원이 같은 파일을 작업 중이면 충돌 — 시작 전 UVCS 상태 확인.
- 소유자 판정 창(반격·정밀 회피)은 소유자 클라이언트를 신뢰한다 (기존과 같은 수준).
- 구간 대체 규칙은 기획의 "구간에 처음 들어갈 때"와 다르다 (Z03 2칸이 보스 구역 진입 전이 아니라 보장 드랍 완료 시 열림). 레벨에 구간 트리거가 생기면 `EnterWhen`만 바꾼다.
- 9-4 "미니보스 1 처치 시간 목표 미달(H1)"은 이 작업 범위 밖.

## 8. 기획서 확인 사항 (구현은 아래 해석으로 진행)
- T05 "27종"·T06 "7종"은 표·엑셀 기준 25종·6종으로 본다 (엑셀 시트와 일치).
- "쓰러진 상태" = 코드의 사망(HP 0) 상태.
- Z03·Z05 몹 드랍은 표에 "-" → 보장 없이 15% × 1로 본다.
- 적 태세패 OwnGroggy는 협동 연계 완성으로 들어간 그로기만 (단독 축적 그로기 제외).
- 기획서 "기존 문서와의 충돌" ①~⑦(핵심설정·용어집 갱신)은 기획 쪽 노션 작업.

## 9. 구현 결과 (2026-11-27, 1차)

계획(§3~§5)대로 구현했고, 계획과 달라진 점만 적는다.

| 계획 | 실제 | 이유 |
|---|---|---|
| `PlayerInventory`/`NetworkPlayer`에 플레이어별 NetworkList | 기존 `PartyInventory.Entries`에 `OwnerSlot`을 붙임 (DEC-102) | 씬·`PF_Player` 수정 없이 전환. 동료 목록도 그대로 보인다 |
| `ItemProgressionData.Catalog` (ERD) | 반대 방향: `ItemCatalogData.ProgressionRules` | 카탈로그가 이미 씬에서 참조돼 있어 씬 수정이 필요 없다 |
| 구간 진행·드랍 서비스 새 컴포넌트 | `PartyInventory.Progression.cs` partial | 같은 씬 오브젝트, 저장 경로 공유 |
| `PlayerCombatController` 분리 없음 | 새 기능만 `PlayerCombatController.ItemStats.cs` partial로 | DEC-099 — 큰 파일(951줄)에 덧붙이지 않음. 기존 본문 분리는 후속 |
| 장착 UI를 프리팹에 추가 | 런타임 생성 위젯 `AccessorySlotsView`·`ItemNoticeToast` | `PF_InventoryCanvas` 프리팹·빌더를 바꾸지 않음. 정식 UI 디자인이 오면 프리팹으로 옮긴다 |
| 아이콘 한자 = 글꼴 | 획(선분) 도형으로 직접 그림 | 가변 글꼴(NotoSerifKR-VF) 글리프를 에디터에서 읽지 못함 |

### 데이터·흐름
- 장착: 소유자 `RequestEquipAccessory` → `EquipAccessoryRpc` → 호스트 검증(생존·전투 중 아님·칸 수·보유 수 > 장착 수) → `EquippedAccessories`(NetworkList<ushort>) → 모든 피어 `RebuildItemStats` → `ItemStatRules.Build` → `PlayerCombatController.ApplyItemStats` (사본 설정, 현재 HP·기력 자르기).
- 피해 계산(호스트): 마지막 타·활 최대 배율 보너스, 약점 반경·연장·배율, 그로기 중 완성자 피해 배율 — `NetworkEnemy.ItemModifiers.cs`. 표시·그로기 보정은 `FMarkTuning`으로 `CoopMarkRules.ProcessHit`에 넘긴다 (표시 유지 시간은 표시마다 저장).
- 드랍: `NetworkEnemy.ServerDie` → `PartyInventory.ServerOnEnemyKilled` → 보스면 구간 진입, 몹이면 `ItemDropRules.ResolveMobDropCount` + 가중치 추첨 → `ItemDropSpawner`.
- 저장 Version 3: 아이템 `OwnerSlot`, 파티 `ZoneIndex`·`ZoneKillCount`, 플레이어 `Accessories`.

### 생성된 에셋 (`ProjectEXO/Items/Build Accessory Items` 메뉴로 다시 만들 수 있음)
- `Assets/Data/Items/Accessories/DA_Item_*.asset` 21개, `Assets/Data/Items/DA_ItemProgression.asset`, 카탈로그 등록
- `Assets/Art/UI/Icons/Items/ICO_*.png` 21개, `Assets/Prefabs/Items/Accessories/PF_Item_Charm|Pouch.prefab` + 아이템별 변형 21개 (DefaultNetworkPrefabs 등록)

### 임시 아트 (DEC-101 — 교체 대상)
| 리소스 | 지금 | 정식 |
|---|---|---|
| 드랍 모델 패·주머니 | **정식 (2026-11-27)**: VARCO 3D `Assets/Art/Items/{Charm,Pouch}/` SM·M·T(_BC/_N/_MASK 512), 무채색 모델에 `TintColor` 틴트. 출처 `Design/Art/AI_Asset_Sources.md` | 게임 판독성 때문에 실제 크기(약 0.18m)보다 크게 0.32m·0.30m로 들여옴 |
| 아이콘 21종 | **이미지 생성으로 교체 (2026-12-15)**. 한자 대신 오행 문양. 출처·덮어쓰기 주의: [AI_Asset_Sources_ItemIcons.md](../Art/AI_Asset_Sources_ItemIcons.md) | — |
| 줍기 빛 | 기존 외곽 강조에 아이템 색 | VFX_ItemGlow_(색) 파티클 (확장) |
| 장착 칸 UI | 런타임 생성 단순 칸 | 인벤토리 프리팹 디자인 |

## 10. Play 체크리스트 (NOT RUN)
1. 금군 처치 → 2개 드랍, 1.5초 뒤 줍기 → 획득 알림(이름 + 한 줄 효과)
2. 인벤토리(I) → 장신구 선택 → 상세에 "현재 → 장착 후" 숫자 → 장착 → 아래 칸에 아이콘·100%
3. 같은 아이템 2개 장착 → 두 번째 50%, 4개째 "효과 없음" (칸이 4개 열린 뒤)
4. 생명 주머니 장착 → HUD 최대 HP 120 / 해제 → 100으로 잘림
5. 금군에게 쫓기는 중 장착 시도 → 버튼 "전투 중", 칸 줄 "전투 중 — 장착 변경 불가"
6. 판정패(쌍검용) 장착 후 활 들기 → 칸에 "무기 불일치"
7. 10회 처치 → 장착 칸 +1 알림(2칸) / 미니보스 1 처치 → 3칸
8. 버리기(드래그) → 동료가 주움 (2인) / 장착 중인 개수는 버릴 수 없음
9. 전멸 → 재시작 후 인벤토리·장착·카운터 유지 / 이어하기 후 장착 복원

## 11. 남은 위험·후속
- `NetworkEnemy.cs` 860줄, `InventoryView.cs` 780줄, `PlayerCombatController.cs` 951줄, `NetworkPlayer.cs` 618줄은 여전히 600줄 초과 — 기능별 분리안 승인 필요.
- 소유자 판정 창(반격·정밀 회피)은 소유자를 신뢰한다(기존과 같은 수준).
- 2차: 상급 15종·BR01/BR02 보상·주스킬 전환·사주 레이더 전/후 미리보기·상급 테두리 아이콘.

## 12. Play 1인 호스트 결과 (2026-11-27, AI 실행, 개발자 승인 1회, LV_DEV_Gyeongbokgung)

입력 주입(execute_code)으로 확인했다. 화면 연출(아이콘·틴트·빛)은 보지 않았다.

| 항목 | 근거 | 판정 |
|---|---|---|
| 시작 쌍검 지급 | 스폰 직후 Entries 비어 있음 — 플레이어가 PartyInventory보다 먼저 스폰되면 `Entries.Clear()`가 지움 | **FAIL → 수정** (`PartyInventory.ServerEnsureStartingItemsForSpawnedPlayers`, 스폰·이어하기 적용 뒤 호출). 수정 후 EditMode 676/676, Play 재확인 NOT RUN |
| 몹 처치 드랍 | Z02 금군 1마리 → 백 기운패·숨 주머니 2개, 카운터 1 | PASS |
| 줍기 → 개인 소유 | `[o1 id104] [o1 id202]`, 획득 알림 "획득 숨 주머니 최대 기력 +20" | PASS |
| 장착·수치 | 숨 주머니: 최대 기력 100→120, 회복 대기 0.8→1.1, 비율 100% / 칸 1개라 두 번째 장착 거부 | PASS |
| 상세 미리보기 | 백 기운패: 반격 0.94→1.07, 일반공격 0.80→0.72 / 숨 주머니 두 번째: 120→130 (50%) | PASS |
| 전투 중 잠금 | 금군 2마리에게 쫓김 → `InCombat=True`, 해제 거부 / 처치 후 `False`, 해제 성공 (최대 기력 100 복귀) | PASS |
| 장착 칸 증가 | 처치 10회 → Z03, 칸 2, "장착 칸 +1 (이제 2칸)" / 미니보스 1 처치 → Z04, 칸 3 | PASS |
| 체감 중첩 | 든든 주머니 ×2: 최대 HP 145, 최대 기력 70, 비율 100%/50% | PASS |
| HP 자르기 | HP 145 상태에서 하나 해제 → 최대 130, HP 130 | PASS |
| 장착 중 버리기 | 2개 모두 장착 중 → 서버 거부(보유 2 유지) / 하나 해제 후 1개 드롭 성공 | PASS |
| 기운 → 피해 배율 | 반격 0.938→1.068 (+0.13), 일반공격 0.804→0.724 (−0.08) | PASS |
| 저장 데이터 | 아이템 4줄·구간 2·장신구 [205,104] → JSON 왕복, Version 3, OwnerSlot 1 | PASS |
| 콘솔 Error | 0건 / 종료 후 씬 더티 없음 | PASS |

NOT RUN: 2인(동료 줍기·두 사람 0명 연계 보너스 합산), 이어하기 실제 복원, 화면 표시 확인, 시작 아이템 수정 후 재진입.

