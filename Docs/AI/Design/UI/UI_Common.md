# UI 공통 부품·창 규칙 (DEC-159, 2026-12-06)

## 1. 목적
기획 "UI 명세서"(2026-12-03 초안) 3-4·3-6의 공통 부품과 창 규칙을 한 곳에 만든다. 모든 화면이 같은 버튼·팝업·키 안내를 쓰게 해, 화면마다 모양을 따로 만들지 않는다. 1단계는 시작 화면과 ESC 메뉴에 적용했다. HUD·사망 화면·시작 흐름·인벤토리는 2~5단계에서 같은 부품으로 옮긴다.

## 2. 기존 동작
- ESC 메뉴(`Game_Menu.md`)는 단색 사각형 버튼과 단색 키 상자를 코드로 그렸다. 시작 화면은 TMP 기본 버튼(`UISprite`) + `KR_Sans`였다.
- 확인 팝업은 없었다. 시작 화면 "종료"는 바로 `Application.Quit()`, ESC 메뉴 "게임 종료"는 바로 메인 메뉴로 갔다.
- Esc 순서 판단은 `NetworkPlayer.Update` 안의 if 문에 있었고, 메뉴가 열린 동안 Tab은 무시했다.

## 3. 부품
| 부품 | 만드는 곳 | 모습 |
|---|---|---|
| Button01 | `UiWidgets.CreateButton01`(코드 버튼), `UiWidgets.StyleButton01`(씬에 이미 있는 버튼의 모양만 바꿈) | 흰 붓 자국 스프라이트(`T_UI_Button01`, 9분할 좌우 72)에 상태 색을 곱한다: 기본 먹색, 마우스 올림·선택 = 낮춘 인주색, 누름 = 진한 먹, 비활성 = 옅은 회색 + 흐린 글자. 278 × 62, 본명조 30 |
| 비활성 | `UiWidgets.SetButtonInteractable` | 색 블록은 붓만 칠하므로 글자색도 같이 바꾼다 |
| 확인 팝업 | `UiConfirmPopup.Create` → `Open(문구, 확인 시 할 일)` | 화면 전체 어둡게(`PopupDimColor`, 뒤 클릭 막음) + 한지 틀(`T_UI_PopupFrame`, 9분할 64, 720 × 340) + 문구 + 확인·취소 Button01. 정렬 200(인벤토리 10·튜토리얼 11·시작 화면 100 위). 열면 **취소가 선택**된 상태(Enter = 취소), 좌우 방향키로 이동. 0.15초 페이드 |
| 키 안내 | `UiWidgets.CreateKeyHint` | 먹 사각형 키 칸(`T_UI_KeyCap`, 9분할 24, 64 × 64, 밝은 색을 곱함) + 키 글자 + 문구(본명조 30). 오른쪽 정렬 지원 |

- 수치·색·문구·스프라이트: `Assets/Data/UI/DA_UiCommon.asset`(`UiCommonData`). 글꼴은 `Combat.Data`가 TMP를 참조하지 않아 화면 컴포넌트가 넘긴다(`GameMenuView.ButtonFont`, `GameFlowView.ButtonFont` = `KR_Serif SDF`).
- 연타: 팝업은 열려 있으면 다시 열지 않고, 확인·취소는 첫 클릭에 닫혀 뒤 클릭이 무시된다. "게임 시작"은 기존 상태 확인(`OnPlayClicked`)이 막는다. 시간 기반 연타 잠금은 두지 않았다.

## 4. 창 규칙
- 상태: `LocalUiFocus`에 팝업 상태 `bPopupOpen`·`SetPopupOpen`을 더했다. `bAnyPanelOpen`에 팝업이 포함되어 팝업이 열린 동안 조작이 막힌다(결정 A). 2026-12-07 5단계부터 조작을 막는 것은 `bBlocksPlay`(모달·팝업·사망 화면)뿐이고 인벤토리·메뉴는 연 채로 움직인다(DEC-167, `Inventory_Status.md` §3).
- 키 순서 (`Combat.Core/UiKeyRouting`, 순수 규칙):
  - Esc: 팝업 → 인벤토리(드래그 중이면 드래그 취소) → 튜토리얼 모달이면 무시 → 쓰러진 동안이면 무시 → 스테이터스(닫고 HUD로) → 메뉴 닫기 → 메뉴 열기. (2026-12-07 DEC-167: 스테이터스 Esc는 HUD로, 쓰러진 동안 메뉴 없음)
  - Tab: 팝업·모달이면 무시, 인벤토리면 닫기(드래그 중이면 무시), 쓰러진 동안이면 확인 전용 인벤토리 열기, 메뉴(스테이터스 포함)면 메뉴를 닫고 인벤토리, 아니면 인벤토리 열기.
- 실행: `UiKeyRouter`(Networking/Hud/Common)가 현재 상태를 모아 규칙을 묻고 실행한다. `NetworkPlayer.Update`가 Esc(`Menu`·`InventoryClose`)·Tab(`Inventory`)을 받아 한 프레임에 한 번만 부른다. 시작 화면에는 플레이어 입력이 없어 `GameFlowController.TickQuitPopupKeys`가 Esc로 팝업을 닫는다.
- 사망: 내 캐릭터가 죽는 순간 `LocalUiFocus.CloseAll()` — 팝업(`CloseAllRequested` 이벤트)·인벤토리·메뉴를 닫는다. 튜토리얼 모달은 단계가 사라지지 않게 남긴다.
- 컷씬 잠금(`GameplayInputLock`)이 걸리면 ESC 메뉴와 그 팝업을 닫는다(기존 동작 + 팝업).
- 팝업을 닫은 클릭·키가 같은 프레임에 공격으로 이어지지 않게 `bPopupClosedThisFrame`도 `bCanAct`에서 막는다.

## 5. 적용 (1단계)
- 시작 화면(`LV_MainMenu`): 버튼 3개를 Button01로(실행 시 `GameFlowView.Awake`에서 모양만 바꿈, 배치는 기존 세로 묶음 그대로), "종료" → "게임 종료", 종료는 팝업 "게임을 종료하시겠습니까?"(`GameFlowView.QuitConfirmText`) 확인 뒤 `Application.Quit()`. 설정은 화면이 있어 켜 둔다(명세는 비활성).
- ESC 메뉴: `Game_Menu.md` §3·§4.

## 6. 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Scripts/Combat/Core/UiKeyRouting.cs` (신규) | `EUiKeyAction`, `FUiFocusState`, `ResolveEsc`·`ResolveTab` |
| `Assets/Scripts/Combat/Data/UiCommonData.cs` (신규) → `Assets/Data/UI/DA_UiCommon.asset` | Button01·팝업·키 안내·창 시간 |
| `Assets/Scripts/Networking/Hud/Common/UiWidgets.cs` (신규) | Button01 만들기·입히기·비활성, 키 안내 |
| `Assets/Scripts/Networking/Hud/Common/UiConfirmPopup.cs` (신규) | 확인 팝업 |
| `Assets/Scripts/Networking/Hud/Common/UiKeyRouter.cs` (신규) | 규칙 실행 |
| `Assets/Scripts/Gameplay/Player/LocalUiFocus.cs` | 팝업 상태, `CloseAll`, `CloseAllRequested` |
| `Assets/Scripts/Networking/NetworkPlayer.cs` | Esc·Tab을 라우터로, 사망 시 `CloseAll`, `bCanAct`에 팝업 닫힘 프레임 |
| `Assets/Scripts/Networking/Flow/GameFlowView.cs` | `UiCommon`·`ButtonFont`·`QuitConfirmText`, 버튼 스타일, 팝업 생성. 이력·`///` 주석 정리(DEC-106) |
| `Assets/Scripts/Networking/Flow/GameFlowController.cs`, `GameFlowController.Popup.cs` (신규 partial) | 종료 → 팝업, 시작 화면 Esc |
| `Assets/Editor/GameFlowSceneBuilder.cs` | "게임 종료" 문구, `UiCommon`·`ButtonFont` 연결 |
| `Assets/Art/UI/Sprites/T_UI_Button01·T_UI_PopupFrame·T_UI_KeyCap.png`, `Assets/Art/UI/Atlases/SA_UI_Common.spriteatlasv2` (신규) | VARCO A안 (`AI_Asset_Sources.md` P21~P23) |
| `LV_MainMenu.unity`, `LV_Game_Gyeongbokgung.unity` | 새 직렬화 필드 연결, 시작 화면 종료 문구 |

## 7. 아트
| 항목 | 출처 | 상태 |
|---|---|---|
| 버튼 붓 자국·팝업 한지 틀·키 칸 | VARCO 이미지 생성 A안 → 배경 제거·축소 | 정식(개발자 선택) |
| 팝업 뒤 어둡게, 상태 색 | `DA_UiCommon` 색 | 정식 |
| 팝업 틀 어두운 판 (2026-12-11, DEC-188) | 새 인벤토리 바탕 가운데를 잘라 회색 두 줄 테두리를 그림, 같은 파일·GUID. 글자 #D8D4CC, 키 칸 #3A3634 + 밝은 글자, 버튼 기본 #3A3634·마우스 올림 #6E1C1C. 크림 한지·구름 모서리는 뺐다 | 정식 |
| 효과음(열림·닫힘·버튼) | 없음 | 명세 [TBD: 소리] — 미제작 |

## 8. 검증 (2026-12-06)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| EditMode 전체 | PASS | 1081/1081. `UiCommonTests` 9개: Esc·Tab 순서 5, 스프라이트 연결·크기·9분할, 명세 크기·0.15초·정렬·간격 112·문구, 본명조 글리프, 두 씬 연결 |
| Play (시작 화면·ESC 메뉴·사망 닫기) | NOT RUN | 개발자 확인 체크리스트는 결과 보고에 |
| 2인 | NOT RUN | 로컬 UI만 바꿔 네트워크 메시지 변경 없음 |

## 9. 미해결·위험
- 시작 화면 버튼은 기존 세로 묶음 배치(가로 520)를 그대로 써 명세 좌표(x 821, 278 폭)와 다르다. 배치는 4단계 시작 흐름에서 함께 바꾼다.
- 버튼 선택 색 = 마우스 올림 색이라, 마우스로 누른 버튼이 다른 곳을 누를 때까지 인주색으로 남을 수 있다. Play에서 거슬리면 `ButtonHoverColor`와 별도로 선택 색을 데이터로 나눈다.
- 본명조는 동적 아틀라스라 새 글자가 처음 나올 때 에디터가 `KR_Serif SDF`를 다시 저장할 수 있다(`Inventory_Shared.md` §19와 같은 현상). 체크인 전 변경 여부를 본다.
