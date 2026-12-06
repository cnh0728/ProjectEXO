# ESC 메뉴·스테이터스 (DEC-145 ⑮, DEC-159, 2026-12-06)

## 1. 목적
게임 중 Esc로 여는 메뉴(UI 명세서 3-3, 9장)와 메뉴 안 스테이터스 화면(UI 명세서 11장: 내 사주·상대 사주)을 만든다. 튜토리얼 TUT05 "사주 확인"이 이 화면을 쓴다(`Tutorial_Quest.md`).

## 2. 기존 동작
- Esc는 인벤토리 닫기와 컷씬 건너뛰기(`InventoryClose` 입력)에만 쓰였다. 그 밖에는 `GameFlowController.TickCursor`·`NetworkSpikeBootstrap`이 Esc로 커서만 풀었다.
- 게임 중 메뉴나 스테이터스 화면은 없었다. 게임 종료는 엔딩·연결 끊김에서만 메인 메뉴로 돌아갔다.

## 3. 입력과 상태
- 새 입력 `Menu` (`InputSystem_Actions.inputactions` Player 맵: `<Keyboard>/escape`, `<Gamepad>/select`). 읽는 곳은 `PlayerInputReader.bMenuPressed` 한 곳이고, 컷씬 잠금 중에는 읽지 않는다.
- Esc·Tab 순서는 공통 규칙 `UiKeyRouting`을 따른다(`UI_Common.md` §4, DEC-159): Esc = 팝업 → 인벤토리(드래그 중이면 드래그 취소) → 스테이터스(메뉴로) → 메뉴 닫기 → 메뉴 열기. 씬에 메뉴가 없으면 열지 않는다.
- 메뉴(스테이터스 포함)가 열린 동안 Tab은 메뉴를 닫고 인벤토리를 연다. 메뉴의 "인벤토리" 버튼도 같다 (DEC-159 결정 B로 버튼 복구 — 2026-12-06 낮에 지웠던 것).
- 튜토리얼 TUT06 모달(`LocalUiFocus.bModalOpen`)이 열린 동안에는 Esc·Tab 둘 다 무시한다(`Tutorial_Quest.md` §4).
- 열림 상태는 `LocalUiFocus.bMenuOpen` (로컬 전용, 동기화 없음, `Time.timeScale`을 건드리지 않음 — 동료는 계속 움직인다). `bAnyPanelOpen`(인벤토리 또는 메뉴)이면 이동·전투·줍기 입력을 막고(`bCanAct`), 튜토리얼 창을 숨긴다.
- 커서: 첫 패널이 열릴 때 커서를 풀고 마지막 패널이 닫힐 때 되돌린다. 메뉴가 연 경우에는 닫을 때 항상 다시 잠근다. 흐름 관리자가 같은 Esc 프레임에 커서를 먼저 풀었을 수 있어서다.
- 컷씬(`GameplayInputLock`)이 시작되면 메뉴를 닫는다.

## 4. 화면
- **메뉴:** 왼쪽 `OverlayWidth`(881) 폭의 왼쪽→오른쪽 그라데이션(2픽셀 텍스처). 열 때 0.15초(`DA_UiCommon.WindowFadeSeconds`) 동안 왼쪽에서 미끄러져 들어온다. Button01 4개는 (162, 248)부터 `ButtonSpacing`(174 = 62 + 명세 간격 112):
  - 인벤토리 → 메뉴를 닫고 인벤토리(Tab과 같음).
  - 스테이터스 → 스테이터스 화면.
  - 설정 → 비활성 모습(명세 ESC_E04, 설정 화면은 확장 범위).
  - 게임 종료 → 확인 팝업 "시작 화면으로 돌아가시겠습니까?"(`QuitConfirmText`) → 확인이면 `GameFlowController.LeaveToMainMenu()`. 개발 씬처럼 흐름 관리자가 없으면 비활성.
  - 왼쪽 아래 키 안내 "ESC 돌아가기"(누르면 Esc와 같다 — 팝업이 열려 있으면 팝업만 닫는다).
  - 버튼·키 안내·팝업 글꼴은 본명조(`ButtonFont` = `KR_Serif SDF`), 스테이터스는 기존 `Font`(`KR_Sans SDF`).
- **스테이터스:** 화면 전체 먹빛 바탕, 가운데에서 ±`ColumnCenterOffset`(336)에 칸 두 개(470 × 800). 상대 칸은 좌우를 뒤집어 놓는다(피그마).
  - 제목, "속성 (일간 오행 한자) 주스킬 (이름)" — 색은 `DA_SajuUi` 오행 색.
  - 8글자: 시·일·월·연 순서(위 천간, 아래 지지), 한자 + 오른쪽 아래 한글 읽기, 글자색은 그 글자의 오행 색.
  - 무기 칸(장착 무기 이름), 장신구 5칸(아이콘, 아이콘이 없으면 이름).
  - 체력 막대, 기력 막대(내 칸만 — 동료 기력은 숨김, 2026-12-06 결정).
  - 오행 배율 막대 5줄(`RowOrder` 火水木土金): 진한 부분 = 장신구 없는 배율, 옅은 부분(`BonusAlpha`) = 장신구로 늘어난 부분, 숫자 = 지금 배율. 장신구로 줄었으면 진한 부분만 짧아진다(`StatusView.SplitBar`). 주스킬 줄은 노란 테두리.
  - 동료가 없으면 상대 칸에 "동료 없음".
  - 오른쪽 아래 "ESC 돌아가기".
  - 값은 열려 있는 동안 0.2초마다 다시 읽는다(HP 등). 동료 값은 그 피어에서 이미 다시 계산되는 장신구 시트(`RebuildItemStats`)와 동기화된 HP를 읽는다. 새 네트워크 메시지는 없다.
- 캔버스 정렬 8: HUD(3) 위, 인벤토리(10)·튜토리얼 말풍선(11) 아래. 메뉴 캔버스에만 `GraphicRaycaster`가 있다.

## 5. 데이터·코드
| 파일 | 내용 |
|---|---|
| `Assets/Scripts/Combat/Data/GameMenuData.cs` → `Assets/Data/UI/DA_GameMenu.asset` | 정렬, 위치·간격, 그라데이션 색, 문구(버튼 4개·종료 확인·돌아가기), 오행 줄 순서, 배율 막대 최대값(2.5). 버튼·키 모양은 `DA_UiCommon`으로 옮김(DEC-159) |
| `Assets/Scripts/Networking/Hud/Menu/GameMenuView.cs` | 메뉴 캔버스·버튼·밀려 들어오기·종료 팝업. `LV_Game_Gyeongbokgung` 루트 `GameMenu`에 붙음 (Data, `DA_SajuUi`, `KR_Sans SDF`, `DA_UiCommon`, `KR_Serif SDF`) |
| `Assets/Scripts/Networking/Hud/Menu/StatusView.cs` | 스테이터스 화면(코드 생성 uGUI) |
| `Assets/Scripts/Gameplay/Player/LocalUiFocus.cs` | 메뉴 열림 상태·이벤트, 커서 저장/복원을 인벤토리와 공유 |
| `Assets/Scripts/Gameplay/Player/PlayerInputReader.cs` | `Menu` 입력 |
| `Assets/Scripts/Networking/NetworkPlayer.cs` | Esc 순서, 패널이 열린 동안 조작 막기 |
| `Assets/Scripts/Networking/Flow/GameFlowController.cs`, `NetworkSpikeBootstrap.cs` | 패널이 열렸거나 이번 프레임에 닫혔으면 커서를 건드리지 않음, `LeaveToMainMenu()` |
| `Assets/Scripts/Networking/Inventory/InventoryAccess.cs` | `FindPartner`를 어셈블리 안에서 재사용 |

## 6. 아트
| 항목 | 출처 | 상태 |
|---|---|---|
| 메뉴 그라데이션 | 코드 생성 2픽셀 그라데이션 | **임시** |
| 버튼·ESC 키 칸·종료 팝업 | 공통 부품 (`UI_Common.md` §7, VARCO A안) | 정식 (DEC-159) |
| 스테이터스 칸·글자 상자·막대 | 코드 생성 uGUI, 색은 `DA_SajuUi` 오행 색과 먹빛 토큰 | **임시** |
| 장신구 아이콘 | 기존 아이템 `Icon` 재사용 | 기존 |

## 7. 검증 (2026-12-06)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | Error 0건 |
| EditMode 전체 | PASS | 1004/1004. `GameMenuTests`: 배율 막대 나누기 3개, `DA_GameMenu` 오행 줄·정렬 1개 |
| 씬 참조 `GameMenu` (Data·SajuUi·Font) | PASS | 저장 뒤 다시 읽음 |
| Play 1인 | PASS (버튼 4개 판) | 메뉴 열기·닫기, 스테이터스, 버튼 4개, Esc 순서, 커서, 이동·Tab 막기 (`Tutorial_Quest.md` §9 "TUT05 1인 Play 결과") |
| Play 2인 (상대 사주 값) | NOT RUN | |
| 인벤토리 버튼 제거 (2026-12-06) | 컴파일·EditMode 1005/1005 PASS, Play NOT RUN | 버튼 3개(스테이터스·설정·게임 종료)가 한 칸씩 올라감. 튜토리얼 말풍선은 `StatusButtonRect`를 따라감 |
| DEC-159 공통 부품 적용·인벤토리 버튼 복구 | 컴파일·EditMode 1081/1081 PASS, Play NOT RUN | 스테이터스 버튼이 다시 두 번째 칸(Y 422)으로. 튜토리얼 말풍선은 `StatusButtonRect`를 따라감 |

## 8. 미해결·위험
- 메뉴가 닫힐 때는 미끄러져 나가지 않고 바로 사라진다(명세는 열림 연출만 적음).
- 설정 버튼은 비활성이다. 게임 안 설정 화면은 메인 메뉴 설정(`Game_Flow.md`)을 옮겨 와야 한다.
- 개발 씬(`LV_DEV_*`)에서는 게임 종료가 비활성이다(흐름 관리자 없음).
- 피그마는 흰 바탕이지만 `DA_SajuUi`의 金 글자색(#E4E0D6)이 흰 바탕에서 안 보여 먹빛 바탕을 썼다. 색은 `DA_GameMenu`에서 바꿀 수 있다.
- 동료가 아이템을 바꾼 직후에는 그 피어의 장신구 목록이 도착할 때까지(보통 한 프레임) 배율이 이전 값일 수 있다.
- 패드 Select로도 메뉴가 열리지만 버튼 패드 탐색은 확인하지 않았다.
- 아주 넓은 화면(높이가 1080 기준보다 낮게 잡히는 비율)에서는 스테이터스 칸이 화면 높이를 거의 다 쓰고, 튜토리얼 말풍선이 아래 줄과 겹칠 수 있다. 16:9 확인은 NOT RUN.
