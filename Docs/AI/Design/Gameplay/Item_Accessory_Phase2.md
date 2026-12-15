---
id: DESIGN-GAMEPLAY-ITEM-003
area: gameplay / networking / ui / art
type: feature
status: implemented 2차 (2026-11-27) — §6 1~5단계 구현, 컴파일 Error 0, EditMode 700/700 PASS, Play 1인 호스트 PASS (AI, §9), 2인 MPPM PASS (AI, §10, 게스트 목록 중복 표시 발견 → 수정·재현 PASS)
owner: unassigned
source: 기획 "아이템 기획안" (2026-11-25) 3-1·3-2·3-5·4-5·4-7·5-5·6-5·6-6·8-5·8-6 T08
related_decisions: [DEC-101, DEC-102, DEC-103, DEC-104, DEC-105]
read_when:
  - "상급 장신구·미니보스 보상·주스킬 전환·사주 미리보기를 구현하거나 바꿀 때"
---

# 장신구 2차 구현 계획 (상급·보스 보상·주스킬 전환·사주 미리보기)

1차 결과는 [Item_Accessory.md](Item_Accessory.md). 이 문서는 기획서에서 "확장"으로 표시했거나 1차에서 미룬 것만 다룬다.

## 1. 범위

| # | 기능 | 기획 근거 | 1차 상태 |
|---|---|---|---|
| A | 상급 15종 (Id 301~325) | 8-5, 4-5, 5-5, 6-5 | 구조만 있음 (`EItemTier.Superior`, 체감 동률 시 상급 먼저 — 구현·테스트됨) |
| B | 미니보스 보상 BR01·BR02 | 3-1 드랍 규칙, 8-3 T08 | 데이터(`FBossRewardRule`)만 있음, 동작 없음 |
| C | 주스킬 전환 | 3-1 "주스킬 판정", 3-2 주스킬 상태, 4-6 | 주스킬 = 일간 고정 |
| D | 사주 미리보기 (전/후 레이더) | 3-5 사주 화면, 4-7 | 숫자 미리보기만 (상세 패널 텍스트) |
| E | 상급 아트 | 4-8·5-8·6-8 `ICO_*_Superior`, 3-5 `VFX_ItemGlow_Superior` | 없음 |
| F | UI 마무리 | 3-5 "현재 효과 없음", 6-4 "다음 단계까지 1개 더", 6-7 "적용 조건" | "적용 조건"만 있음 |
| G | 1차 미검증 | 시작 아이템 수정 Play 재확인, 2인 테스트 | NOT RUN |

범위 밖: 최종보스(없음), 미니보스 1 HP(H1) 재조정(9-4, 기획), 기획 노션 문서 충돌 ①~⑦ 정리(기획).

## 2. 확인된 사실 (코드)

| 항목 | 현재 | 위치 |
|---|---|---|
| 주스킬 판정 | `PrimarySkill => SajuRules.GetPrimarySkill(Element)` (일간 오행) | `NetworkPlayer.cs:67` |
| 주스킬을 쓰는 곳 | 태세 감소 표의 주스킬 인원 `SajuRules.IsPrimarySkill(Element, RuleSkill)` | `NetworkEnemy.PlayerHits.cs:152` |
| | 사주 탭 텍스트, 디버그 HUD | `InventoryAccess.cs:200`, `InventoryView.cs:716`, `CombatDebugHud.cs:79` |
| 스킬 배율 | 피해마다 `SajuStatCalculator.Compute`를 다시 계산 (캐시 없음) | `NetworkPlayer.Saju.cs` |
| 레이더 | `RadarChartGraphic.SetData(값 5개, 점 색, 채움, 외곽선)` — 메인 메뉴 사주 설정 화면에서만 사용 | `Networking/Flow/RadarChartGraphic.cs:62` |
| 보스 사망 | `ServerDie` → `PartyInventory.ServerOnEnemyKilled` (구간 진입만) | `NetworkEnemy.cs:573` |
| 미니보스 2 | 씬·데이터 없음 | — |

## 3. 설계

### A. 상급 15종
- `AccessoryItemBuilder`에 상급 행 추가: Id = 일반 + 200, 같은 효과·조건, **대가 없음**, 기운만 값 1.5, `Tier = Superior`, `DropWeight = 0` (몹 드랍 표 제외), 이름 "상급 ○ ○패".
- 드랍 프리팹: 일반과 같은 모델(패) 변형 21 → 36개. 상급 표시는 E의 빛 강화.
- 검증 테스트 확장: 301~325 존재, 대가 0개, `DropWeight 0`, 원본(Id − 200)과 효과 필드·조건 일치, 기운 1.5.

### B. 미니보스 보상
- `ServerOnEnemyKilled`에서 죽은 적이 `FBossRewardRule.BossEnemy`와 같으면 보상을 만든다 (규칙은 데이터, 고르는 계산은 `Combat/Core` 순수 함수 `BossRewardRules` + 테스트).
  - BR01: 각자 일간 색, 종류(기운·판정·태세) 무작위. **두 사람 일간이 같으면 종류를 서로 다르게** (8-3).
  - BR02: 색 무작위, 두 개는 서로 다른 색. 종류 무작위.
- 보상 지급: **보스 자리에 2개를 떨군다** (개발자 결정 2026-11-27). 기존 `ItemDropSpawner`로 보스 위치에 스폰, 줍기 대기 1.5초·겹침 방지 그대로. 누가 무엇을 줍는지는 강제하지 않는다(기획 3-3과 같은 흐름). 바닥 아이템은 사라지지 않으므로 전멸 뒤에도 남는다.
- 구간 진입과 보상은 같은 처치 이벤트에서 처리한다 (보상 지급 → 구간 진입 순서. 순서는 무관하지만 테스트로 고정).
- 전멸·재시작 뒤 보스가 다시 죽어도 두 번 받지 않게 지급 기록(`RewardId` 목록)을 저장에 넣는다 (저장 Version 4).

### C. 주스킬 전환
- 규칙(기획 3-1): 장착 기운을 포함한 다섯 스킬 배율 중 가장 높은 스킬. **일간 스킬과 동점이면 일간**. 일간 협동 특화는 일간에 고정 (지금 특화 구현은 없음).
- `Combat/Core`에 `SajuRules.ResolvePrimarySkill(배율 5개, 일간 오행)` 순수 함수 + 테스트 (동점·하한·기운 없음 = 일간과 같음).
- `NetworkPlayer`: 명식(`SajuChartValue`)이나 장착(`EquippedAccessories`)이 바뀔 때 스킬 배율 5개와 주스킬을 한 번 계산해 둔다 (`RebuildItemStats`에 합침). 모든 피어가 같은 입력(둘 다 동기화됨)으로 같은 결과를 내므로 **새 NetworkVariable 없음**. 기획 3-6의 "주스킬 결과 UI용 동기화"는 결정적 계산으로 대신한다.
- 사용처 교체: `NetworkEnemy.PlayerHits.cs:152`의 `IsPrimarySkill(Element, …)` → `Attacker.IsPrimarySkill(…)`. 사주 탭·디버그 HUD는 `PrimarySkill`을 그대로 읽으므로 자동 반영.
- 표시 연출: 기획대로 별도 연출·효과음 없음. 사주 화면 표시만 바뀐다.
- 배율 캐시는 기능상 필요해서 넣는다(주스킬 판정에 5개가 다 필요). 피해 계산도 캐시를 읽게 바꾸면 성능 변경이므로 DEC-039에 따라 `SajuStatBenchmarkTests`로 전·후(피해 1회당 시간, 할당)를 재서 보고한다. 측정 없이 바꾸지 않는다.

### D. 사주 미리보기 (전/후 레이더)
- 인벤토리 상세 패널에서 장신구를 고르면 레이더 2겹: 지금(채움) + 장착 후(외곽선). `RadarChartGraphic`을 그대로 2개 겹쳐 쓴다 (새 그래픽 코드 없음).
- 축 라벨: 스킬 이름 + "1.66 → 1.81". 내려가는 스킬은 붉은 글씨 + ▼ (색만으로 구분하지 않음, 4-7). 색 규칙은 `DA_SajuUi`(오행색, 금색 금지, 강조는 인장 적색).
- 주스킬이 바뀌는 장착이면 "주스킬 → 반격" 한 줄 (전환 근접 표시는 하지 않음 — 4-7 "운 요소 유지").
- "우리 사주" 탭에도 현재 배율 레이더(장착 반영)와 주스킬 표시.
- 1차와 같이 `PF_InventoryCanvas` 프리팹은 바꾸지 않고 런타임 위젯(`SajuPreviewView.cs`)으로 붙인다. 정식 UI 디자인이 오면 프리팹으로 옮긴다.

### E. 상급 아트 (DEC-101)
| 리소스 | 수단 | 비고 |
|---|---|---|
| `ICO_*_Superior` ×15 | `AccessoryItemBuilder` 아이콘 생성에 상급 테두리 추가 | 금색 금지(DA_SajuUi 규칙) → **인장 적색 이중 테두리 + 모서리 매듭** 제안 (§5-2) |
| 상급 드랍 빛 | 기존 `PickupHighlight` 외곽 강조에 상급 배율(크기·밝기·맥동) 데이터 추가 | `DA_PickupHighlight`에 상급 값. 새 파티클 없음 |
| `VFX_ItemGlow_Superior` (파티클) | 확장 — 이번에는 안 함 | 필요하면 별도 |
| 모델 | 일반과 같은 패 모델 | 추가 비용 없음 |

### F. UI 마무리
- 백·흑 태세패: 두 사람 모두 주스킬로 연계하는 팀(두 사람 주스킬이 반격·회피공격이 아닌 경우 등)에서 "현재 효과 없음". C의 주스킬을 쓰므로 C 뒤에 한다.
- 백·흑 태세패 2번째: 상세에 "다음 단계까지 1개 더" (6-4 확정).
- 같은 필드 4번째 이후 "효과 없음"은 1차에 있음.

### G. 1차 미검증 정리
- Play 1인: 시작 쌍검 지급 수정 확인 + A~F 확인 (진입 전 질문).
- Play 2인: 동료 줍기, 두 사람 0명 연계 보너스 합산, BR01·BR02 지급, 상대 주스킬 전환이 태세 감소 표에 반영되는지 (개발자 승인 후).

## 4. 변경 파일 (예상)

| 영역 | 파일 | 내용 |
|---|---|---|
| Core | `SajuRules.cs`, 새 `BossRewardRules.cs` | 주스킬 판정, 보상 색·종류 고르기 |
| Data | `ItemProgressionData.cs`(필요 시), `PickupHighlightData.cs` | 상급 빛 값 |
| Networking | `NetworkPlayer.Saju.cs`, `NetworkPlayer.Accessories.cs`, `NetworkEnemy.PlayerHits.cs`(1줄), `PartyInventory.Progression.cs` 또는 새 `PartyInventory.BossRewards.cs` | 주스킬 캐시, 보상 지급 |
| Save | `FPartySnapshot.cs`, `SnapshotSerializer.cs` | 지급한 보상 Id, Version 4 |
| UI | 새 `SajuPreviewView.cs`, `AccessoryEffectText.cs`, `InventoryUiStrings.cs`, `InventoryView.cs`(호출 연결만) | 레이더·문구 |
| Editor | `AccessoryItemBuilder.cs` | 상급 15종·상급 아이콘 |
| 에셋 | `DA_Item_*_Superior` 15, 프리팹 변형 15, 아이콘 15, `DA_ItemCatalog`, `DefaultNetworkPrefabs` | 생성 |
| 테스트 | `ItemStatRulesTests`, `AccessoryItemDataTests`, 새 `BossRewardRulesTests`, `SajuRulesTests`, `SnapshotSerializerTests` | |

DEC-099: `InventoryView.cs`(780줄)는 호출 연결 몇 줄만, `NetworkEnemy.cs`는 건드리지 않음(partial 1줄). 600줄 넘는 기존 파일의 본문 분리는 이번 범위가 아니다 — §5-4.

## 5. 개발자 결정 (2026-11-27)

| 질문 | 결정 |
|---|---|
| 보상 지급 방식 | 보스 자리에 떨구고 각자 줍기 (BR01 내 일간 색 보상을 동료가 주울 수 있음 — 버리고 줍기로 넘김) |
| 상급 아이콘 테두리 | 인장 적색 이중 테두리 + 모서리 매듭 (금색 금지) |
| BR02 확인 | EditMode 테스트로만, Play는 미니보스 2가 들어온 뒤 (NOT RUN) |
| 큰 파일 분리 | 별도 작업 (2차는 새 파일·partial에만 추가) |

## 6. 작업 단계
1. C 주스킬 판정(Core + 테스트) → 캐시·사용처 교체 → (선택) 피해 계산 캐시 벤치마크
2. A 상급 15종 데이터·아이콘·프리팹 + 검증 테스트
3. B 보상 규칙(Core + 테스트) → 지급 → 저장 Version 4
4. D 사주 미리보기 위젯, F 문구
5. E 상급 빛
6. 문서·결정 기록(DEC-104 주스킬 전환, DEC-105 보스 보상) → Play 1인(질문 후) → 2인(승인 후)

## 7. 위험
- 주스킬이 바뀌면 같은 연계의 태세 감소량이 달라진다(0명 ↔ 1명). 기획 의도(9-2 협동 이득 유지)와 맞는지는 플레이테스트로 확인.
- 기운으로 일간 외 스킬이 동점이 되는 경계에서 부동소수 오차로 주스킬이 흔들릴 수 있다 → 판정에 작은 허용치(예: 1e-4)를 두고 테스트로 고정.
- 보상 지급 기록이 저장에 없으면 이어하기·전멸 후 보상을 다시 받을 수 있다 → Version 4로 막는다.
- 상급 프리팹·아이콘 15종 추가로 `DefaultNetworkPrefabs`가 커진다(31 → 46). 스폰 비용 영향은 없음.

## 8. 구현 결과 (2026-11-27)

계획 §3·§6대로 구현했고, 달라진 점만 적는다. 결정: [DEC-104](../../Decisions/Saju/DEC-104.md) 주스킬 전환, [DEC-105](../../Decisions/Inventory/DEC-105.md) 보스 보상.

| 계획 | 실제 | 이유 |
|---|---|---|
| C 피해 계산도 배율 캐시 (선택, 벤치마크) | **안 함.** 주스킬만 캐시, 피해 계산은 그대로 | 성능 변경이라 DEC-039 전·후 측정이 필요. 기능에는 필요 없다 |
| B "보상 → 구간 순서를 테스트로 고정" | 코드 순서로만 고정 (`PartyInventory.Progression.cs` `ServerOnEnemyKilled`) | NetworkBehaviour 흐름이라 EditMode로 못 잰다. 고르는 규칙(`BossRewardRules`)과 데이터-카탈로그 일치는 테스트 |
| D 레이더를 인벤토리 상세 패널 안에 | 상세 패널 **위 머리 영역 빈 곳** (인벤토리 루트 기준 x 1130, y -30, 약 300×230)에 런타임 위젯 하나. 아이템 탭에서는 고른 장신구의 지금/장착 후, 사주 탭에서는 지금 배율 | 상세 패널(684×450)에 빈 공간이 없다. 위치·크기·색은 `InventoryUiTheme`(데이터). 정식 UI가 오면 프리팹으로 |
| D "우리 사주 탭에 동료 레이더" | 내 레이더만 | 동료 장착 목록으로도 계산은 가능하나 범위를 줄였다 |
| A 상급 기운패 "대가 없음" | 장신구 대가(`Costs`)는 0개. 기운 글자가 사주 계산에서 받는 **상극 감소는 그대로** (일반 기운패와 같은 계산) | 상극 감소는 아이템 대가가 아니라 사주 계산 규칙. 설명에 "대가: 상극"을 남겼다 |
| F "다음 단계까지 1개 더" | 같은 묶음(필드·조건·조건 스킬, 일반·상급 공통)을 하나 더 장착해도 그로기까지 연계 횟수가 줄지 않으면 표시. 횟수 = 올림(최대 태세 ÷ (0명 연계 감소 × (1 + 체감 합))), 순수 함수 `PostureLinkRules` | 기획 6-4 표(미니보스 1: 10/8/8/7회)·확정 문장. 기준 적은 `DA_ItemProgression.StackHintEnemy`(= 미니보스 1, 데이터). 비우면 2번째 장착 때 표시. 동료 장착분은 합치지 않는다 |
| F "현재 효과 없음" | 착용자 주스킬(DEC-104)이 그 패의 조건 스킬(백=반격, 흑=회피공격)과 같으면 표시 | 그 스킬로는 0명 연계가 성립할 수 없다. 기획 3-5·6-6의 "팀이 주스킬로만 연계"는 행동이라 계산할 수 없어 **착용자 쪽 조건만** 판정한다 |

### 데이터·흐름
- 주스킬: 명식·장착·무기 변경 → `NetworkPlayer.RebuildItemStats` → `RebuildPrimarySkill` → `DA_SajuStat.ResolvePrimarySkill` → `SajuRules.ResolvePrimarySkill`. 명식이 늦게 오면 `SajuChartValue.OnValueChanged`로 다시 계산.
- 보상: `NetworkEnemy.ServerDie` → `PartyInventory.ServerOnEnemyKilled` → `ServerGrantBossRewards`(지급 기록 확인 → 기록 → 각 플레이어 일간 수집 → `BossRewardRules.Pick` → 카탈로그에서 Tier·Type·Element로 찾기 → 보스 위치 `ItemDropSpawner`) → 구간 진입.
- 저장 Version 4: `FPartySnapshot.GrantedBossRewards` (V3는 빈 목록).
- 상급 빛: `DA_PickupHighlight`의 `Superior*` 값(테두리 1.14배·맥동 2Hz·투명도 0.3~0.85·밝기 1.4배). 에셋에 값이 아직 저장되지 않아 코드 기본값이 쓰인다 — 인스펙터에서 저장하면 에셋으로 옮겨진다.

### 생성된 에셋 (`ProjectEXO/Items/Build Accessory Items (아이템 기획안 1·2차)`로 다시 만들 수 있음)
- `Assets/Data/Items/Accessories/DA_Item_{Qi|Judge|Posture}_{오행}_Superior.asset` 15개, 카탈로그 등록
- `Assets/Art/UI/Icons/Items/ICO_*_Superior.png` 15개 (인장 적색 `DA_SajuUi.SealRed` 이중 테두리 + 모서리 매듭)
- `Assets/Prefabs/Items/Accessories/PF_Item_*_Superior.prefab` 15개 (패 모델 변형, DefaultNetworkPrefabs 등록 → 46개)

### 임시 아트 (DEC-101)
| 리소스 | 지금 | 정식 |
|---|---|---|
| `ICO_*_Superior` 15 | **이미지 생성으로 교체 (2026-12-15)**. 인장 적색 이중 테두리 → 가시 쇠테 + 붉은 끈. 출처: [AI_Asset_Sources_ItemIcons.md](../Art/AI_Asset_Sources_ItemIcons.md) | — |
| 상급 줍기 빛 | 외곽 강조 크기·밝기·맥동 강화 | `VFX_ItemGlow_Superior` 파티클 (확장) |
| 사주 미리보기 레이더 | 런타임 위젯, 기본 흰 텍스처(배치 1개 추가) | 인벤토리 프리팹 디자인 |

### 검증
| 항목 | 결과 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | PASS 700/700 (신규 24: `SajuRulesTests` 7, `BossRewardRulesTests` 6, `PostureLinkRulesTests` 6, `AccessoryItemDataTests` 4, `SnapshotSerializerTests` 1) |
| 상급 아이콘 눈 확인 | PASS (Qi_Fire·Posture_Metal) |
| Play 1인 | PASS (§9, AI 실행, 개발자 승인 1회) |
| Play 2인 | PASS (§10, MPPM, AI 실행) |
| BR02 | NOT RUN (미니보스 2 없음, EditMode만) |

### Play 체크리스트 (1인은 §9에서 실행, 2인 NOT RUN)
1. 시작 쌍검·활 각 1개 지급 (1차 수정 재확인)
2. 미니보스 1 처치 → 보스 자리에 상급 장신구 2개(1인이면 1개), 내 일간 색 → 줍기 → 상급 아이콘·빛이 일반보다 두껍고 빠름
3. 체크포인트 저장 → 전멸·재시작 → 미니보스 1을 다시 처치해도 보상 없음 / 이어하기 뒤에도 없음
4. 상급 기운패(일간 아닌 색) 장착 → 그 스킬 배율이 일간보다 높아지면 사주 탭 주스킬이 바뀜, 디버그 HUD 주스킬 동일
5. 인벤토리에서 장신구 선택 → 상세 패널 위 레이더 2겹, 내려가는 스킬은 붉은 글씨 + ▼ (TMP 글꼴에 ▲▼가 있는지 확인), 주스킬이 바뀌면 "주스킬 → ○○"
6. 백 태세패: 주스킬이 반격이면 "현재 효과 없음 — 내 주스킬이 반격" / 1개 장착 중 상세 → "다음 단계까지 1개 더", 0개·2개 장착 중이면 없음
7. (2인) 상대 주스킬 전환이 태세 감소 표(0명/1명)에 반영되는지, 동료가 BR01 보상을 줍는지

### 남은 위험
- 주스킬 전환으로 같은 연계의 태세 감소량이 0명 ↔ 1명으로 바뀐다. 협동 이득 의도(기획 9-2)와 맞는지는 플레이테스트.
- 레이더 위치는 머리 영역 빈 곳을 가정했다. 화면 해상도·머리 영역 디자인이 바뀌면 `InventoryUiTheme.RadarTopLeft`를 맞춘다.
- "다음 단계까지 1개 더"는 미니보스 1 수치 기준이다. 적마다 다르게 하려면 기준 적을 바꾼다.

## 9. Play 1인 호스트 결과 (2026-11-27, AI 실행, 개발자 승인 1회, LV_DEV_Gyeongbokgung)

입력 주입(execute_code)으로 확인했다. 주스킬 전환이 보이는 명식을 찾으려고 Play 중에만 `SajuChartValue`를 바꿨다(에셋·씬 변경 없음). 레이더는 화면 캡처 1장으로 위치만 봤다.

| 항목 | 근거 | 판정 |
|---|---|---|
| 시작 지급 (1차 수정 재확인) | 스폰 직후 `[o1 쌍검 x1]`, 데이터 `StartingItems` = 쌍검 1개와 같음 | PASS |
| 주스킬 = 일간 (기운 없음) | 토 일간: 배율 원거리 1.87 최고 → 원거리 | PASS |
| 주스킬 전환 | 화 일간 명식: 일반 토 기운패(+1.0) 장착 → 강공격 유지, 상급 토 기운패(+1.5) 장착 → 원거리, `IsPrimarySkill(원거리)` true·`(강공격)` false | PASS |
| 상급 장착 | 303 장착, 기운 토 1.5, 비율 100% | PASS |
| F "현재 효과 없음" | 반격 주스킬 명식: 백 태세패(124) 상세 "현재 효과 없음 — 내 주스킬이 반격", 흑 태세패(125)는 없음 | PASS |
| F "다음 단계까지 1개 더" | 백 태세패 0개 장착: 없음 / 1개 장착: 124·상급 324 상세 모두 표시 | PASS |
| 레이더 위젯 | 상급 토 기운패 선택: 원거리 1.40 → 1.59 ▲, 회피공격 0.78 → 0.66 ▼(인장 적색), 바닥 "주스킬 → 원거리", 축 이름 "(주)". 위치 (1130, -30) 300×227. ▲▼→ 글리프 KR_Sans SDF에 있음, 안 보이는 글자 0 | PASS |
| BR01 보상 | 미니보스 1 처치 → 상급 적 태세패(322, 내 일간 화 색) 1개(1인) 보스 1.7m 옆 스폰, 구간 Z04·칸 3 | PASS |
| 재지급 차단 | 같은 처치를 한 번 더 처리 → 상급 드랍 수 그대로 | PASS |
| 지급 기록 저장 | 스냅샷 `[BR01]` → JSON Version 4 왕복 → 기록 지운 뒤 적용 → 복원 | PASS |
| 상급 줍기 빛 | 외곽 껍데기 1.14배(일반 1.08), 켜짐 | PASS |
| 상급 줍기 | 보스 옆 322 줍기 → `[o1 id322 x1]`, 바닥에서 사라짐 | PASS |
| 콘솔 Error | 0건 / 종료 후 씬 더티 없음 | PASS |

- 로컬 저장 `slot0.json`(persistentDataPath/Saves)이 Play 시작 체크포인트에서 Version 4로 다시 쓰였다. 원래 명식·쌍검만 들어 있고 테스트 아이템·명식은 없다.
- 낮은 해상도 게임 뷰(1205×519)에서 레이더 바닥 글자가 "P1 나" 칩과 가깝다. 정식 UI에서 위치를 다시 잡는다.

NOT RUN: 2인(동료가 BR01 보상 줍기, 2인일 때 2개 드랍, 상대 주스킬 전환이 태세 감소 표에 반영), 실제 타격으로 태세 감소 0명/1명 차이, 이어하기 실제 복원, 상급 빛 색·맥동 눈 확인.

## 10. Play 2인 결과 (2026-11-27, AI 실행, 개발자 승인 1회, MPPM 호스트 + Player 2)

입력 주입으로 확인했다. 게스트 주스킬 전환을 보려고 Play 중에만 게스트 명식을 바꿨다(에셋·씬 변경 없음). 끝난 뒤 Player 2를 원래대로 비활성화했다.

| 항목 | 근거 | 판정 |
|---|---|---|
| 2인 접속·시작 지급 | clients=2, 호스트 토 일간(원거리), 게스트 금 일간(반격), `[o1 쌍검] [o2 쌍검]` (호스트 기준) | PASS |
| BR01 2인 | 미니보스 1 처치 → 상급 황 판정패(313, 호스트 일간 토)·상급 백 판정패(314, 게스트 일간 금) 2개, 보스 1.1·1.8m 옆, 구간 Z04 | PASS |
| 동료 줍기 | 게스트가 호스트 색 313을 주움 → `[o2 id313]` (호스트·게스트 모두) | PASS (첫 요청은 순간이동 직후라 서버 거리 검사에서 무시됨, 위치 동기화 뒤 재요청 성공 — 테스트 주입 순서 문제) |
| 상대 주스킬 전환 동기화 | 게스트(화 일간 명식)가 상급 토 기운패 장착 → 게스트 자신·호스트 모두 게스트 주스킬 = 원거리, 호스트 `IsPrimarySkill(원거리)` true·`(강공격)` false (태세 감소 표가 쓰는 값) | PASS |
| 콘솔 Error | 호스트 0건. 게스트: 전송 경고 "Receive queue is full" 4건, 테스트 코드가 낸 `GetPlayerNetworkObject` 1건 | PASS (이번 변경과 무관) |

### 발견 (이번 변경과 무관, 후속)
- **게스트 쪽 인벤토리 목록에 `[o2 쌍검 x1]`이 두 줄**로 보였다(호스트는 한 줄). 이번 2차는 `Entries`를 건드리지 않았다. 1차 개인 인벤토리(DEC-102) 시작 지급과 늦게 들어온 클라이언트의 NetworkList 동기화, 또는 같은 시각 게스트 전송 경고("Receive queue is full")와 관련 있어 보인다. 화면상 장비 수량이 2로 보일 수 있다.
- **원인 (2026-11-27 조사, 코드 근거):** ① LV_DEV의 NetworkManager는 `PlayerPrefab`이 지정돼 있어 NGO가 접속 승인 중 게스트 플레이어를 서버에서 먼저 스폰하고, 같은 호출 안에서 그 게스트에게 초기 동기화를 보낸다 (NGO 2.13.3 `NetworkConnectionManager.HandleConnectionApproval`: `AuthorityLocalSpawn` → `SynchronizeNetworkObjects`). ② 서버 `NetworkPlayer.OnNetworkSpawn` → `PartyInventory.ServerEnsureStartingItems`가 그 사이에 `Entries.Add([o2 쌍검])`를 해서 목록이 변경 대기 상태가 된다. ③ 초기 동기화는 `NetworkList.WriteField`로 **현재 목록(추가분 포함)**을 보내고, 틱 끝에 같은 Add 변경분이 새 클라이언트에게도 간다 → 두 번 적용. `NetworkVariable<T>`는 이 경우 이전 값을 보내도록 NGO가 막았지만(#3081, `WriteFieldSynchronization` 재정의) `NetworkList`는 재정의가 없다.
- **영향:** 서버 판정은 정상(호스트 목록 기준). 게스트 표시가 어긋나고, 이후 서버의 위치 기반 변경(`Entries[Index] =`, `RemoveAt`)이 게스트에서 다른 줄에 적용될 수 있다. 정식 흐름(LV_MainMenu, `PlayerPrefab` 비움 → `GameFlowController`가 레벨 로드 완료 뒤 스폰)은 게스트가 이미 동기화된 뒤에 추가되므로 같은 경로를 타지 않을 것으로 본다(미검증). 같은 원리로 접속 승인 중 스폰 시점에 바뀌는 다른 NetworkList(이어하기 시 `EquippedAccessories` 복원)도 위험하다(미검증).
- **수정 (2026-11-27, 개발자 승인 A안):** 새 partial `PartyInventory.JoinSync.cs`. 서버가 `NetworkSceneManager.OnSynchronizeComplete`로 동기화를 마친 클라이언트를 기록하고, 원격 클라이언트 + 씬 관리 켜짐 + `NetworkConfig.PlayerPrefab` 지정(접속 승인 중 자동 스폰) + 아직 동기화 전이면 시작 아이템 지급을 그 클라이언트의 동기화 완료 때로 미룬다. 그 밖(호스트, 정식 흐름)은 지금처럼 바로 지급. 시작 지급 호출 3곳(`NetworkPlayer.OnNetworkSpawn`, `NetworkPlayer.ServerApplySnapshot`, `PartyInventory.ServerEnsureStartingItemsForSpawnedPlayers`)을 `ServerGrantStartingItemsWhenSynchronized`로 바꿨다. NGO 내부 `NetworkClient.IsConnected`는 internal이라 쓰지 않았다. 컴파일 Error 0, EditMode 700/700 PASS. **Play 2인 재현 PASS** (AI 실행, 개발자 승인 1회): 접속 직후 호스트·게스트 목록 모두 `[o1 쌍검] [o2 쌍검]`(중복 없음), 게스트 쌍검 장비. 이어서 서버에서 게스트 추가·호스트 추가·호스트 쌍검 삭제(위치 기반 RemoveAt)를 한 뒤에도 두 목록 일치 `[o2 쌍검] [o2 id101] [o1 id202 x2]`. 콘솔 Error 호스트 0, 게스트 전송 경고 "Receive queue is full" 2건(기존과 같음).
- **범위 밖 (위험으로 남김):** 이어하기 때 `EquippedAccessories` 복원(같은 스폰 시점의 NetworkList 변경)은 고치지 않았다.

NOT RUN: 실제 타격으로 태세 감소 0명/1명 차이, 이어하기 실제 복원, 상급 빛 색·맥동 눈 확인.

## 11. 상급 보상 빛 기둥 (2026-12-12, 개발자 승인 A안)

**이유:** 개발자 Play 캡처에서 미니보스 2 상급 드랍이 얇은 외곽선만 보여 어두운 경회루 전장에서 거의 안 보였다. 외곽선은 손바닥만 한 패 메시를 1.14배 키운 껍데기라 어두운 곳에서 한계가 있다(미니보스 1도 같은 코드).

**구현:**
- `FPickupHighlightConfig`에 `SuperiorBeacon*` 항목(프리팹·HDR 세기 3·투명도 0.6·맥동 0.6Hz/최저 0.7·바닥 찾기 3m) 추가. 값은 `DA_PickupHighlight`.
- `PickupHighlight`가 상급(`EItemTier.Superior`) 아이템을 처음 표시할 때 `PF_FX_ItemGlow_Superior`를 자식으로 붙인다. 아래로 한 번 레이캐스트해 바닥 높이를 잡고, `LateUpdate`에서 아이템의 떠다님·회전과 상관없이 바닥에 똑바로 세운다. 색 = 아이템 오행색 × 세기(HDR, 블룸으로 번짐). 줍으면 아이템과 함께 사라진다. 각 화면 로컬 연출이라 동기화 없음.
- 일반몹 드랍(일반 등급)은 그대로. 상급은 미니보스 보상에서만 나오므로 미니보스 1·2 보상 모두 적용.

**에셋 (`Assets/Art/VFX/Shared/ItemGlow/`, 임시 아트 — 코드 생성):**
| 에셋 | 내용 |
|---|---|
| `PF_FX_ItemGlow_Superior` | `Pillar`(십자 세로판 2장, 높이 2.5m·폭 0.7m) + `Ground`(바닥 원 1.4m). 그림자·프로브 끔, 충돌체 없음 |
| `SM_FX_ItemGlow_PillarCross` | 십자 세로판 메시 (정점 8, 삼각형 4) |
| `M_FX_ItemGlow_Pillar`·`M_FX_ItemGlow_Ground` | URP Unlit 투명 가산(SrcAlpha·One), 양면, ZWrite 끔 |
| `T_FX_ItemGlow_Pillar` 64×256, `T_FX_ItemGlow_Ground` 128×128 | 세로 그라데이션·가로 가우스 / 원형 감쇠 (알파만) |

**비용:** 상급 아이템 하나당 렌더러 2개(그리기 최대 2회), 실시간 조명·그림자·파티클 없음. 바닥에 동시에 있는 상급은 2인 기준 최대 2개라 추가 그리기 최대 4회. 생성 시 레이캐스트 1회, 매 프레임 위치 갱신·PropertyBlock 1회(아이템당).

**변경 파일:** `Combat/Data/PickupHighlightData.cs`, `Gameplay/Items/PickupHighlight.cs`, `Tests/EditMode/PickupHighlightDataTests.cs`(`SuperiorBeacon_IsAssigned_AndHasNoColliders`), `Assets/Data/Feedback/DA_PickupHighlight.asset`.

**검증:** 컴파일 Error 0 PASS. EditMode `PickupHighlightDataTests`·`AccessoryItemDataTests`·`BossRewardRulesTests` 15/15 PASS. Play: 아래 기록.

**임시 아트:** 빛 기둥 전체(정식은 기획 `VFX_ItemGlow_Superior` 파티클, 확장). 밝기·높이는 데이터·프리팹에서 조정.

**위험:** 블룸이 강한 구역에서는 과하게 번질 수 있다 → `SuperiorBeaconIntensity`로 조정. 지붕·처마 밑처럼 바로 위가 막힌 곳에서는 기둥이 천장을 뚫고 보일 수 있다.
