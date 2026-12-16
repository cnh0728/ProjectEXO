# 시작 화면·로딩 화면 — UI 명세서 4단계 4A (DEC-162)

## 1. 목적
UI 명세서 4장(시작 화면)·7장(로딩 화면)을 적용한다. 게임 이름 "요무" 로고, 한국풍 배경, 16:9 기준 배치, 실제 진행률 로딩 막대. 전멸 재시작 덮개(DEC-161 ②의 "4단계 전까지 검은 화면 임시")도 같은 로딩 화면으로 바꾼다. 4B(대화창·명식 확인)는 뒤로 미룬다.

## 2. 기존 동작
- 시작 화면: `LV_MainMenu`의 `MainMenuPanel/Column`에 제목 글자("화수목토")·닉네임·버튼 3개·상태 문구가 세로로 쌓여 있었다.
- 로딩: `LoadingPanel`(제목 + 무작위 글귀)을 켜고 끄기만 했다. 진행률 없음, 최소 1.5초.
- 전멸 재시작: `DeathScreenView`의 검은 덮개.

## 3. 구현 (구현된 사실)
| 항목 | 내용 |
|---|---|
| 데이터 | `StartFlowUiData`(`Assets/Scripts/Combat/Data/StartFlowUiData.cs`) → `Assets/Data/UI/DA_StartFlowUi.asset`. 배경·로고 스프라이트, 로고 칸, 버튼 위치, 시간, 로딩 문구·칸·색, 진행률 가중치, 정렬 순서 |
| 시작 화면 | `TitleScreenView`(일반 클래스). 같은 배치가 `LV_MainMenu` 씬에도 저장돼 있고, 실행 때 `ApplyLayout`이 씬의 배경·로고를 다시 써서 한 번 더 맞춘다. 배경을 패널 첫 자식으로 꽉 채움(넘치는 쪽 자름), 로고 1초 페이드인, 버튼 3개를 Column 밖으로 꺼내 명세 위치 (821,639)/(821,725)/(821,811)에 `Button01` 크기로, 옛 제목 글자 숨김, 상태 문구는 버튼 아래 `StatusRect` |
| 게임 시작 | 누르면 시작 화면이 0.3초 사라진 뒤 명식 창을 연다(`GameFlowController.ProceedFromTitle`). 명식 창을 취소하면 시작 화면이 다시 보이고 로고가 다시 페이드인 |
| 닉네임 | 명세 4장 시작 화면에 없어 로비 Column 둘째 칸으로 옮겼다(실행 중). 방에 들어가면 숨김 |
| 로딩 화면 | `LoadingScreenView`. GameFlowCanvas 안의 별도 Canvas(`overrideSorting`, 160 — 사망 화면 150 위). 배경, "불러오는 중" + 점 0→3 반복(0.4초 간격), 진행 막대(800×11) |
| 진행률 | `GameFlowController.Loading.cs`: 레벨 씬 `SceneEvent.AsyncOperation`(0.5) + 아트 씬 `LevelSceneLoader.AllProgress`(0.4) + 내 캐릭터 생성(0.1). `LoadingProgressRules`: 줄지 않음, 늘 때 0.2초에 걸쳐 채움 |
| 배치 기준 | 명세 좌표(1920×1080 왼쪽 위)를 `TitleScreenView.PlaceCentered`가 화면 중앙 기준으로 바꿔 놓는다. 16:9보다 넓거나 좁은 창에서도 로고·버튼·상태 문구·로딩 문구·막대가 가운데에 남는다 |
| 닫는 조건 | 레벨·아트 씬 준비 + 최소 0.5초 + 내 캐릭터 생성(최대 5초 기다림). 데이터가 없으면 예전 조건(최소 1.5초, 생성 안 기다림) |
| 전멸 재시작 | `CombatHud.Death`가 덮개 알파를 `GameFlowController.SetRestartCover`로 넘긴다. 같은 로딩 배경이 막대 없이 덮인다(`// shortcut:` — 재시작에는 진행률이 없음). 메인 메뉴를 거치지 않은 개발 씬(`LV_DEV_*`)은 예전 검은 덮개 |
| 해상도 | 설정의 해상도 목록을 16:9만 보이게 거른다(`DisplayRules.IsSixteenByNine`, 1% 오차 허용). 16:9가 하나도 없으면 전부 보인다 |
| 글귀 | 명세 7장에 없어 기본 숨김(`bShowTips`). 켜면 `TipRect`에 표시 |

데이터가 비면(`DA_StartFlowUi` 미연결) Error 로그를 내고 예전 세로 배치·로딩 패널을 그대로 쓴다.

## 4. 데이터 흐름
`GameFlowView.Awake` → `BuildStartFlow` → `TitleScreenView`·`LoadingScreenView` 생성 → `GameFlowView.Update`가 둘을 Tick(`Time.unscaledTime`). 상태·진행률은 `GameFlowController`가 `SetLoading`·`SetLoadingProgress`·`LeaveTitle`·`RestoreTitle`·`SetRestartCover`로만 넘긴다. 점 문구는 만들 때 4개를 미리 만들어 두어 매 프레임 문자열을 만들지 않는다.

## 5. 변경 파일
- 신규: `Combat/Core/LoadingProgressRules.cs`·`DisplayRules.cs`, `Combat/Data/StartFlowUiData.cs`, `Networking/Flow/TitleScreenView.cs`·`LoadingScreenView.cs`·`GameFlowController.Loading.cs`, `Assets/Data/UI/DA_StartFlowUi.asset`, `Tests/EditMode/StartFlowUiTests.cs`
- 변경: `GameFlowView.cs`, `GameFlowController.cs`(로딩 코드를 `.Loading.cs`로 옮김, 596줄), `Gameplay/LevelSceneLoader.cs`(로드 진행률, 이력·XML 주석 정리), `Networking/Hud/CombatHud.Death.cs`
- 씬: `LV_MainMenu.unity` — `GameFlowView.StartFlowUi` 참조 한 줄만

## 6. 아트 (VARCO, `Design/Art/AI_Asset_Sources.md` P28~P30)
- `T_UI_TitleBG`(시작 배경 A), `T_UI_LoadingBG`(로딩 배경 B), `T_UI_Logo_Yomu`(로고 A, 크림 먹 + 붉은 낙관). 셋 다 임시 아트 — 정식 아트가 생기면 데이터만 바꾼다.

## 7. 검증
- 컴파일 Error 0, EditMode 전체 1134/1135 → 점 계산 부동소수 1건 수정 후 관련 67/67 PASS (`StartFlowUiTests`·`HudTests`·`BossHealthBarTests`·`DeathScreenTests`).
- 로딩 글꼴(`KR_Serif SDF`, Dynamic)에 "불러오는 중." 글자 있음 확인.
- Play·2인 NOT RUN.

### 7.1 Play 체크리스트 (개발자 확인용)
1. `LV_MainMenu` Play → 배경·로고(1초 페이드인)·버튼 3개가 명세 위치에, 닉네임 칸 없음.
2. 게임 시작 → 0.3초 사라진 뒤 명식 창. 명식 창 취소 → 시작 화면 복귀.
3. 로비에 닉네임 칸이 둘째 줄에 있고, 방에 들어가면 숨는다.
4. 게임 시작 → 로딩 화면: 점 0~3 반복, 막대가 줄지 않고 채워진 뒤 게임 화면.
5. 전멸 → 둘 다 부활하기 → 로딩 배경이 막대 없이 덮였다가 걷힌다.
6. 메인으로 돌아가기 → 로딩 화면 → 시작 화면(로고 다시 페이드인).
7. 설정 해상도 목록이 16:9만.

## 8. 위험·미해결
- 로고 칸: 명세 648×119는 두 글자 로고에 너무 낮아 높이 300(가운데 y≈298 유지, x·폭은 명세)으로 두었다 — 개발자 승인(2026-12-06, "이대로 승인").
- 점 간격 0.4초: 명세에 값이 없어 정한 값 — 개발자 승인(2026-12-06).
- 내 캐릭터 생성을 기다리는 조건이 새로 생겼다. 생성이 안 되면 5초 뒤 닫는다.
- 16:9가 아닌 모니터에서 전체 화면 창 모드일 때 레터박스가 생기는지는 확인 안 함.
- `DA_StartFlowUi`·`DA_UiCommon`의 시작 화면 값을 바꾸면 Play에는 바로 반영되지만 Play 전 미리보기는 메뉴 `ProjectEXO/Flow/Apply Title Layout To Main Menu`를 다시 실행해야 바뀐다. `Build Game Flow Scenes`로 씬을 다시 만든 뒤에도 같다. 위치·크기·그림이 어긋나면 `MainMenuScene_TitlePreview_MatchesRuntimeLayout`이 실패한다.

- 2026-12-11 DEC-188 확장: 로딩 글자 #ECE3CF → #D8D4CC, 진행 막대 → #C9C5BE. 배경 그림은 그대로.

- 2026-12-11 (DEC-189): `DA_StartFlowUi`에 `Lobby`(`DA_LobbyUi`) 필드를 추가했다. 로비·끝 화면 덧입히기는 `Design/UI/Lobby_Ending.md`.

- 2026-12-16 가운데 맞춤 수정: 배치가 왼쪽 위 기준이라 넓은 창에서 시작·로딩 화면 UI가 왼쪽으로 밀렸고, 로고는 비율 유지로 남는 폭(약 121)이 왼쪽 위 피벗 때문에 오른쪽에 몰려 16:9에서도 약 60 왼쪽에 있었다. 둘 다 중앙 기준·중앙 피벗으로 고쳤다. 명식 확인 화면(`SajuCheckView`)은 예전 `PlaceTopLeft`를 그대로 쓴다(넓은 창에서 밀리는지 확인 안 함). 컴파일 PASS, EditMode 관련 121/121 PASS(`TitleAndLoading_AnyAspect_StayCentered` 화면 비율 3종 포함). 개발자가 직접 Play로 실행해 확인(2026-12-16).

- 2026-12-16 Play 전 미리보기 정리(개발자 승인): 씬에 남아 있던 옛 세로 배치("화수목토" 제목·갈색 버튼) 때문에 Play 전에 옛 화면이 보였다. `TitleScreenSceneBaker`(에디터 메뉴)가 런타임과 같은 `TitleScreenView.ApplyLayout`으로 새 배치를 씬에 저장하고 옛 `Column`·`Title`을 지운다. 닉네임 칸은 씬에서도 로비에 있다. `GameFlowView` 참조 누락 0, 컴파일 PASS, EditMode 관련 164/164 PASS. Play NOT RUN.
