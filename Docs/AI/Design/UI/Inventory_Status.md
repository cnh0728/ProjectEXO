# 인벤토리·스테이터스 (UI 명세서 10·11장, DEC-167, 2026-12-07)

## 1. 목적
UI 명세서 5단계 10장 `[UI_Inventory]`와 11장 `[UI_Status]`를 명세대로 만든다. 예전 임시 인벤토리(섹션형 목록·상세 패널·장착 버튼·우리 사주 탭·레이더)와 예전 스테이터스(가운데 ±336 두 칸)를 대체한다. 개발자 지시(2026-12-07): 예전 임시 UI 때의 결정은 무시하고 명세를 우선한다.

## 2. 기존 동작 (대체됨)
- 인벤토리: `PF_InventoryCanvas` 안에 손으로 짠 계층 + `InventoryUiPrefabBuilder`(에디터 메뉴)로 만든 칸 프리팹 3개. 물약 목록·장비 카드·획득 격자 10칸(종류 기준), 클릭 선택 → 상세 패널 장착 버튼, 드래그로 버리기, 장착분은 못 버림.
- 창이 열리면 이동·전투가 막혔다(`bCanAct`에서 `bAnyPanelOpen`).
- 스테이터스 Esc는 메뉴로 돌아갔다. 동료 기력은 숨겼다. 오행 줄 순서는 火水木土金.

## 3. 공통 규칙 (두 창)
- **연 채로 플레이:** 막는 것은 `LocalUiFocus.bBlocksPlay`(모달·팝업·사망 화면)뿐이다. 창이 열려 있고 커서가 보이면, 창 UI 위에서 시작한 클릭은 창으로 가고 공격·패링·가드 입력에서 빠진다(`NetworkPlayer.WindowInput.cs` `FilterWindowClicks`, 판정은 `EventSystem.IsPointerOverGameObject`). 손을 뗄 때까지 같은 클릭을 계속 걸러 낸다.
- **전투 중(INV_S02·STS_S02):** `InCombat`이고 살아 있으면 창 전체 불투명도 40%(`CombatAlpha`), 클릭 막음, 커서 숨김·잠금(`LocalUiFocus.SetCursorSuppressed`) — 카메라가 다시 돈다. 인벤토리는 정보 영역을 숨기고 왼쪽 영역 X −34, 가운데 영역 X +488로 옮긴다. 스테이터스는 덮개를 끈다.
- **공격 중(INV_S03):** 내 캐릭터가 공격 동작 중이면 40%·커서 숨김(배치는 그대로).
- **카메라:** 커서가 보이면 회전하지 않는다. 기존 `ThirdPersonFollowCamera`가 커서 잠금일 때만 돌기 때문에 바꾸지 않았다.
- **쓰러진 동안:** Esc 메뉴는 열리지 않고, Tab은 인벤토리를 확인 전용으로 연다(클릭 무반응). 근정전(Z06) 확인 전용은 `InventoryView.bReadOnlyByZone` 플래그만 있고 연결은 Z06 레벨 작업 때 한다.
- **키:** 스테이터스 Esc = 닫고 HUD로, Tab = 인벤토리로(`UiKeyRouting`, `UI_Common.md` §4).
- 열고 닫는 시간은 `DA_UiCommon.WindowFadeSeconds`(0.15초).

## 4. 스테이터스 (11장)
- 화면 전체 덮개 `StatusDimColor`(불투명도 75% — 명세 [TBD], 임시). 전투 중에는 덮개 없음.
- 내 패널 (400, 149), 동료 패널 (1072, 149), 크기 448 × 782. 동료 패널은 제목·헤더를 오른쪽 정렬하고 명식 칸·무기 칸을 좌우로 뒤집는다(x' = 448 − x − w). 장신구 줄·막대·체력 상자는 뒤집지 않는다.
- 패널 안: 제목(본명조 40), 헤더 "속성 (일간 한자) 주스킬 (이름)" 오행 색, 명식 8칸(시·일·월·연, 일간 칸 테두리 = 오행 색), 무기 칸, 장신구 5칸(열린 칸 밖은 자물쇠), 체력·기력 상자(432 × 94, "현재 / 최대" 숫자), 오행 막대 5줄.
- 동료 기력은 표시한다(DEC-161 `StaminaSync` 재사용, 새 네트워크 비용 없음).
- 동료가 쓰러지면 패널 50% + "잠식" 꼬리표. 동료가 나가면 마지막 값을 회색(50%)으로 남긴다 — 명세 [TBD], 임시. 한 번도 없었으면 "동료 없음".
- 값은 0.2초마다 다시 읽고, 막대는 0.25초 동안 새 길이로 간다.

## 5. 인벤토리 (10장)
| 요소 | 구현 |
|---|---|
| INV_E01 바탕 | `T_UI_Inventory_BG`(VARCO, 먹 물든 한지 + 얇은 나무 틀) 전체 화면 |
| INV_E02·03·04·07 왼쪽 영역 | 공용 `SajuSummaryWidget` (명식 (221,220), 무기 (549,253), 장신구 (202,400), 막대 (210,636)). 장신구 칸 좌클릭 = 해제 |
| INV_E05 체력 | "체력" (210,523), "현재 / 최대" (376,523) |
| INV_E06 주스킬 | 명세 그림대로 72 × 32 얇은 둥근 테두리(바탕 없음, `T_UI_PillOutline` 9분할) (210,570), 테두리·"주스킬" 글자 18 모두 흐린 #B6A58B α0.7 + 14px 뒤 스킬 이름 24(오행 색). 2026-12-07 개발자 Play 뒤 흰 키 칸 → 먹빛+노란 글자 → 적색 도장 모두 "튀어서 눈 아프다"로 거절 — 강조는 스킬 이름 색만 맡는다 |
| INV_E08 무기·물약 3칸 | (825,284) 82 간격 12. 카탈로그의 무기 순서대로, 남는 칸에 물약(수량 표시). 좌클릭: 무기 = 즉시 교체, 물약 = 사용. 없는 무기는 35% |
| INV_E09 보관함 | (736,412) 80 간격 12, 5열 × 4행 = 20칸. 칸 1개 = 아이템 1개. 장착된 사본은 앞쪽에 "장착" 표식(33 × 18). 좌클릭 = 장착/해제, 우클릭 = 1개 버리기. 장착된 사본은 확인 팝업 "장착 중인 아이템입니다. 버리시겠습니까?" 뒤 호스트가 해제 + 버리기를 한 번에(`DropEquippedAccessoryRpc`, 실패 시 장착 복구) |
| INV_E10 정보 | 마우스를 올린 동안: 이름 (1294,412), 설명 (1294,458) 285 × 126(오행 한자는 오행 색), 효과 줄(장신구만 `AccessoryEffectText`), 큰 아이콘 (1594,400) 185. 떠 있는 툴팁 없음 |
| INV_E11 안내 | 칸이 꽉 찬 채 장착을 누르면 (660,826) 600 × 45 "장착할 수 있는 최대 아이템 개수를 초과하였습니다." 3초 |
| INV_E13 돌아가기 | 오른쪽 아래 "ESC 돌아가기" 키 안내 (누르면 Esc와 같음) |

- **보관함 용량 = 개수 기준(게임 규칙 변경):** `PartyInventory.LootSlots` 20, 줍기 가능 판정이 "종류 수"에서 "획득 아이템 총 개수"로 바뀌었다(`InventoryStorageRules.CanAddItems`). 무기·물약은 별도 칸이라 세지 않는다. 저장 형식은 그대로(수량).
- **칸 순서:** 같은 아이템 사본은 붙어 있고, 종류는 처음 얻은 순서(`PartyInventory.CollectLootKinds`). 사본 하나하나의 얻은 순서는 아니다 — `// shortcut:` 남김, 사본별 순서가 필요하면 항목을 개별로 저장해야 한다.
- 튜토리얼 TUT04: 선택·장착 버튼이 없어져 `TutorialActionRect`는 null, 말풍선은 칸 자체를 가리킨다.

## 6. 데이터·코드
| 파일 | 내용 |
|---|---|
| `Combat/Core/ElementBarRules.cs` (신규) | 막대 세 구간(진한 = 지금 값까지, 옅은 = 장비로 오른 부분, 빗금 = 장비로 내려간 부분), `RowOrder` 木火土金水 |
| `Combat/Core/InventoryStorageRules.cs` (신규) | 개수 기준 용량, 수량 → 칸 펼치기, 장착 사본 버리기 조건 |
| `Combat/Core/UiKeyRouting.cs` | `bDowned`: Esc 무시·Tab 확인 전용 |
| `Combat/Data/SajuSummaryLayout.cs` (신규) | `FSajuSummaryLayout`·`FSajuSummaryStyle` (두 창 공용) |
| `Combat/Data/InventoryUiData.cs` (신규) → `Assets/Data/UI/DA_InventoryUi.asset` | 인벤토리 위치·크기·문구·시간·전투 중 값, 장신구 효과 문구(`FItemEffectStrings`, 옛 `InventoryUiStrings`에서 옮김) |
| `Combat/Data/GameMenuData.cs` → `DA_GameMenu` | 스테이터스 필드 교체(패널 위치·덮개·체력/기력 상자·잠식) |
| `Networking/Flow/SajuUiData.cs` → `DA_SajuUi` | 막대 끝 `MultiplierBarMax` 2.81 한 곳(사주 확인·인벤토리·스테이터스 공통), `BarValueFormat` |
| `Networking/Hud/Common/SajuSummaryWidget.cs` (신규) | 명식·무기·장신구·막대 공용 위젯, 좌우 대칭 |
| `Networking/Hud/Common/UiPointerTarget.cs` (신규) | 코드로 만든 칸의 마우스 올림·좌/우클릭 |
| `Networking/Hud/Menu/StatusView.cs` (교체), `GameMenuView.cs` | 스테이터스 화면, 전투 상태·커서 |
| `Networking/Hud/Inventory/InventoryView*.cs` (교체: 본체·Build·Storage·Info·Tutorial) | 인벤토리 화면 |
| `Networking/NetworkPlayer.WindowInput.cs` (신규), `NetworkPlayer.cs` | 창 키, 창 위 클릭 거르기, `bCanAct` |
| `Networking/NetworkPlayer.AccessoryDrop.cs` (신규) | 사본 해제, 장착 사본 버리기 RPC |
| `Networking/Inventory/PartyInventory.cs` | `LootSlots` 20, `CountLootItems`, `CollectLootKinds` |
| `Gameplay/Player/LocalUiFocus.cs` | `bBlocksPlay`, `bWindowOpen`, `SetCursorSuppressed` |
| `Prefabs/UI/PF_InventoryCanvas.prefab` | GUID 그대로, 옛 자식 계층 비움, `InventoryView` 참조 5개 연결 |
| `LV_Game_Gyeongbokgung.unity`, `LV_NetSpike.unity` | `LootSlots: 20` 한 줄씩 |
| 삭제 | `InventoryView.Detail/Drag/SajuPreview.cs`, `SajuPreviewView`, `AccessorySlotsView`, `InventoryDragSource`, `InventoryItemCardWidget`, `InventorySlotWidget`, `InventoryUiStrings`(+`InventoryUiTheme`), `Editor/InventoryUiPrefabBuilder.cs`, `PF_InventorySlot/PotionRow/EquipCard.prefab`, `InventoryUiPrefabTests.cs` (+ `.meta`) |

## 7. 아트 (DEC-101)
| 리소스 | 수단 | 상태 |
|---|---|---|
| 인벤토리 바탕 `T_UI_Inventory_BG` | 2026-12-11 힉스필드 GPT Image 2.6 (`AI_Asset_Sources.md` P45)로 교체, 같은 파일·GUID (이전 VARCO P35) | 정식 시도 |
| 칸 테두리 | `T_UI_Saju_Cell` 재사용, 마우스 올림은 인주색 틴트 | 재사용 |
| 자물쇠 | `T_Icon_Lock` | 기존 |
| 주스킬 꼬리표 틀 | `T_UI_Saju_Cell` 재사용 + 먹빛 바탕 | 재사용 |
| 빗금 `T_UI_ElementBarHatch` (16 × 16 타일) | 코드 생성 | **임시** |
| "장착" 표식 | 인주색 사각 + 본명조 글자(코드) | **임시** |
| 스테이터스 덮개·체력/기력 막대 | 단색(데이터) | 임시(그림 불필요) |

## 8. 검증 (2026-12-07)
| 항목 | 결과 | 비고 |
|---|---|---|
| 컴파일 | PASS | Error 0 |
| EditMode 전체 | PASS 1148/1148 | 바탕 그림 연결 전 실행. 새 테스트 `InventoryScreenTests`(보관함 규칙·쓰러짐 키·데이터·프리팹 연결·씬 용량), `GameMenuTests`(막대 규칙·순서·스테이터스 데이터) |
| Play 1인·2인 | NOT RUN | §9 체크리스트 |

## 9. Play 체크리스트 (개발자)
1인: Tab·메뉴 두 경로로 열기 / 보관함 좌클릭 장착·해제, "장착" 표식 / 장신구 칸 좌클릭 해제 / 칸이 꽉 찬 채 장착 → 안내 3초 / 우클릭 버리기, 장착 사본은 확인 팝업 / 무기 칸 좌클릭 교체 / 마우스 올림 정보 / 창 연 채 이동·공격(창 위 클릭은 공격 안 됨) / 전투 중 40%·배치 이동·커서 숨김·카메라 회전 / 공격 중 40% / 스테이터스 Esc → HUD / TUT04 말풍선이 칸을 가리킴.
2인: 동료 패널(대칭·기력·장신구) 즉시 반영 / 동료 쓰러짐 "잠식" 회색 / 동료가 나간 뒤 회색 유지 / 버린 아이템을 동료가 주움 / 쓰러진 동안 Tab 확인 전용 / 보관함 20개에서 줍기 실패.

## 10. 미해결·위험
- 활 조준 우클릭과 보관함 우클릭: 창 위에서 시작한 우클릭은 버리기, 창 밖은 조준.
- 명세 [TBD] 임시값: 덮개 75%, 내려간 구간 빗금, 나간 동료 회색 유지.
- 물약 칸 좌클릭 = 사용은 명세에 없는 동작이다(옛 "사용하기" 버튼 대체). 원치 않으면 데이터가 아니라 코드 한 줄(`OnWeaponClicked`)을 바꾼다.
- 전투 중 레이아웃 오프셋은 왼쪽·가운데 영역 전체를 옮긴다. 명세 그림과 칸 단위로 다르면 오프셋만 조정.

## 11. 어두운 톤 (DEC-188, 2026-12-11)
멘토 피드백("캐주얼하다, 더 무섭고 사실적으로, UI 톤이 안 맞는다")에 따라 A안 "부적 제단"으로 색만 바꿨다. 코드 변경 없음, 데이터·그림만.

| 항목 | 전 | 후 |
|---|---|---|
| 바탕 `T_UI_Inventory_BG` | 갈색 한지 1536×864, 중앙 밝기 41/255, 평균 RGB (41,31,22) | 거의 검은 무채색 한지 1920×1080, 중앙 밝기 19/255 (생성 원본 11에서 감마 0.8) |
| 제목 / 본문 | #D8D0C0 / #E8DFCC 크림 | #D8D4CC / #C9C5BE 회백 |
| 보조 글자(한글 읽기·빈 칸·주스킬 꼬리표·효과 줄) | #9C9385·#B6A58B(꼬리표 α0.7) | #85807A(α1)·효과 줄 #A09A93 |
| 칸 테두리 / 칸 바탕 | #E8DFCC α0.55 / #141211 α0.6 | #5A5552 α0.8 / #151313 α0.9 |
| 막대 트랙 / 내려간 구간 | #8A847B α0.5 / #3A332D | #3A3634 / #2A2624 |
| 선택·장착 표식·잠식 | #B03A32 인주색 | #A32626 주사색 |
| 마우스 올림 테두리 | #B03A32 | #8A847C 회색 |
| 주스킬 테두리 | #F2C94C 노랑 | #C9C5BE |
| 스테이터스 제목·본문·숫자 | #D8D0C0·#9C9385·#F2ECE0 | #D8D4CC·#A09A93·#E4E0DA |
| 체력·기력 막대 | — | 그대로 (HUD와 같게) |

- 검증: `UiToneContrastTests` 3개(인벤토리 글자 대 바탕 그림 중앙, 스테이터스 글자 대 덮개, 팝업·키·버튼 글자) — 본문 7 : 1, 보조 4.5 : 1 이상. 바탕 그림 대비는 원본 PNG를 읽어 잰다. Play: 개발자 확인(2026-12-11).
- 이번 범위 밖: 아이템 아이콘(코드 생성 평면 아이콘) — 어두운 UI에서 더 튈 수 있음, 오행 구분 방식(술 색·한자 표식)이 정해지면 교체.

## 12. 먹 붓획 막대 (DEC-199, 2026-12-13)
오행 배율 막대와 스테이터스 체력·기력 막대가 그림 없는 단색 사각형이라 먹 톤 화면에서 혼자 튀었다. 흰 붓획 그림을 막대 색으로 틴트해 그린다.

- **그림 설정:** `FBrushBarStyle`(`DA_InventoryUi.StatusStyle.Brush`, `DA_GameMenu.PanelStyle.Brush`). `FillSprite`를 비우면 예전 사각 막대·빗금·직선 테두리로 돌아간다.
- **그리는 방식:** `BrushBar`. 9분할이라 길이가 바뀌어도 양 끝 모양은 유지된다. 모든 구간은 왼쪽 끝(0)에서 시작하고 짧은 획이 위에 온다(내려간 구간 → 오른 구간 → 지금 값 순). 중간에서 시작하면 뭉툭한 시작이 막대 가운데에 하나 더 보인다.
- **값 위치:** 획은 `Overhang.x` 8px만큼 넘겨 그려 갈라진 붓끝 가운데가 실제 값에 온다. 빈 자국(트랙)도 같은 만큼 넘으므로 가득 찬 막대는 트랙과 끝이 같다. 값 0이면 획이 사라진다.
- **알려진 점:** 스테이터스 체력·기력 막대는 상자 오른쪽 여백이 5px라 가느다란 붓끝이 상자를 최대 3px 넘는다. 명세 크기(432 × 94)를 지키려고 그대로 두었다.

| 항목 (에디터, 1920×1080, 예시 값 5줄) | 전 | 후 |
|---|---|---|
| 인벤토리 배치 | 11 | 10 |
| 인벤토리 정점 | 1764 | 1848 |
| 스테이터스 배치 / 정점 | 측정 못 함 | 4 / 1892 |
| `SA_UI_Inventory` 크기 | 2048×1024 | 2048×1024 |

측정: `UiBatchingBenchmarkTests`의 `InventoryCanvas_…`(예시 막대 값을 넣도록 고침)와 새 `StatusScreen_WithSampleGauges_…`. EditMode 전체 1349/1353(실패 4개는 미니보스·카메라·금군 데이터로 무관). Play: 붓획 막대 PASS — 개발자 Play 확인(2026-12-13, "다 확인했엉"). 2인 NOT RUN.

