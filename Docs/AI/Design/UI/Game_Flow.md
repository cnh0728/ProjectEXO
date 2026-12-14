---
id: DESIGN-UI-002
area: ui, networking
type: feature
status: implemented (컴파일·EditMode PASS, 명식 창 Play PASS, 전체 흐름·2인 Play NOT RUN)
owner: unassigned
related_code:
  - Assets/Scripts/Networking/Flow/GameFlowController.cs
  - Assets/Scripts/Networking/Flow/GameFlowView.cs
  - Assets/Scripts/Networking/Flow/LevelEndTrigger.cs
  - Assets/Scripts/Networking/Flow/LoadingTipsData.cs
  - Assets/Scripts/Networking/Flow/EGameFlowState.cs
  - Assets/Scripts/Networking/ESessionBackend.cs
  - Assets/Editor/GameFlowSceneBuilder.cs
  - Assets/Tests/EditMode/GameFlowSceneDataTests.cs
  - Assets/Scenes/LV_MainMenu.unity
  - Assets/Scenes/LV_Game_Gyeongbokgung.unity
  - Assets/Data/UI/DA_LoadingTips.asset
related_decisions: [DEC-001, DEC-005, DEC-022, DEC-027, DEC-049, DEC-057]
last_verified: 2026-11-08
read_when:
  - "메인 화면·로비·로딩·엔딩 UI나 씬 전환 순서를 바꿀 때"
  - "플레이어 스폰 시점, 게임 종료 조건, 메인으로 돌아가는 경로를 바꿀 때"
  - "로딩 글귀를 추가하거나 로딩·엔딩 시네마틱을 연결할 때"
  - "정식 레벨 씬(LV_Game_*)을 새로 만들거나 LV_DEV와의 차이를 알아야 할 때"
---

# 게임 흐름: 메인 → 로비(릴레이) → 로딩 → 게임 → 엔딩 → 메인

> 시작 화면 배치·로딩 화면(진행률)·16:9 해상도는 `Start_Loading.md`(DEC-162)에 있다. 이 문서의 시작 화면 세로 배치·로딩 패널 설명은 `DA_StartFlowUi`가 없을 때의 대비 동작이다.
> 로딩이 끝나면 바로 게임이 아니라 도입(침전 컷·대사 → 사주 확인 → 상궁의 당부 → 하얀 번짐, `EGameFlowState.Intro`)을 거친다 — `Intro_Dialogue_SajuCheck.md`(DEC-166), `Intro_Cinematic.md`(DEC-183).

## 1. 목적
개발자 지시(2026-11-08): "UI에서 매칭, 플레이, 엔딩 후 메인까지 전체 플로우. 메인에는 간단한 설정과 게임 시작. 호스트가 세션을 열어 참가 코드를 발급하고 친구가 코드로 들어오면 호스트가 시작. 에셋 로딩 때 글귀(스토리·팁 랜덤)를 띄우는 로딩 화면, 시네마틱 자리만 세팅. 정식 게임은 새 씬에."
기존 `LV_DEV_Gyeongbokgung`은 IMGUI 부트스트랩(`NetworkSpikeBootstrap`)으로 같은 씬 안에서 Host/Join 하는 개발용이라 그대로 두고, 정식 흐름은 새 씬 두 개로 만들었다.

## 2. 구조
```
LV_MainMenu (빌드 0, 부팅 씬)                         LV_Game_Gyeongbokgung (빌드 마지막)        LV_ART_Gyeongbokgung
 NetworkManager (UnityTransport, PlayerPrefab 비움)     LV_DEV 사본에서 NetworkManager·NetSpikeBootstrap·   아트 씬 (DEC-049, 무수정)
 GameFlow [DontDestroyOnLoad]                           CombatDebugHud·EventSystem 제거
  ├ GameFlowController (상태·세션·씬·스폰·커서)          + LevelEndTrigger (FinalBoss = 씬의 PF_Enemy)
  ├ EventSystem (InputSystemUIInputModule)              NetworkSessionGate.bAllowSoloForDebug = 0 (2명 규칙)
  └ GameFlowCanvas (sortingOrder 100) + GameFlowView    LevelSceneLoader ── Additive ──▶
      MainMenuPanel(+SettingsPanel) / LobbyPanel / LoadingPanel / EndingPanel
```

| 단계 | 누가 | 동작 | 코드 |
|---|---|---|---|
| 메인 | 로컬 | 닉네임(`LocalPlayerProfile.RequestedNickname`로 → DEC-022 로비 확장 지점 사용), 게임 시작 → 로비, **설정** 버튼 → 설정 패널, **게임 종료** → 확인 팝업 "게임을 종료하시겠습니까?"(기본 선택 취소, Esc = 닫기) → 확인이면 종료 (DEC-159, 버튼 모양은 Button01 — `UI_Common.md`) | `GameFlowController.BindView`, `GameFlowController.Popup.cs` |
| 설정 패널 [2026-11-08 변경] | 로컬 | 메인 화면 위 오버레이(`SettingsPanel`, 메인 패널 자식). 소리 크기(`AudioListener.volume`), 전체 화면, 해상도 드롭다운(`Screen.resolutions`를 가로×세로로 중복 제거, 저장은 가로·세로 값 — 모니터가 바뀌면 가장 큰 것). 바꾸는 즉시 PlayerPrefs 저장 + `Screen.SetResolution(w, h, fullscreen)` 적용. 에디터 Game 뷰에서는 해상도·전체 화면 효과 없음. [2026-11-11 추가] "물결 수면 입체 표현 (테셀레이션)" 토글(PlayerPrefs `Settings.WaterTessellation`, 기본 켬) → `WaterRippleSystem.TessellationEnabled`. 테셀레이션 미지원 기기는 꺼진 채 잠김 (`Design/Gameplay/Water_Ripple_Footstep.md` §3.4) | `LoadSettings/BuildResolutionOptions/SaveSettings/ApplySettings` |
| 설정 패널 밝기 | 로컬 | 2026-12-13 추가: 감마 슬라이더 `ScreenBrightness` + `DA_ScreenBrightness` (DEC-216) |
| 로비 | 호스트 | "방 만들기" → `ISessionService.CreateAsync` → 참가 코드 표시. 접속 수(`NetworkManager.ConnectedClientsIds.Count`) ≥ `MinPlayersToStart`(기본 2)일 때만 "게임 시작" 활성 | `RefreshLobby`, `CanHostStart` |
| 로비 | 참가자 | 코드 입력 → `JoinAsync` → "호스트가 시작하길 기다리는 중" | `RunSession` |
| 시작 | 호스트 | `NetworkSceneManager.LoadScene("LV_Game_Gyeongbokgung", Single)` → 모든 피어가 같이 로드 | `StartGame` |
| 로딩 | 모두 | `SceneEventType.Load`에 로딩 패널 + 무작위 글귀(`DA_LoadingTips`). `LoadEventCompleted`(모든 피어 완료) + `LevelSceneLoader.bIsReady`(아트 씬) + 최소 표시 시간(`MinLoadingSeconds` 1.5s) 뒤에 내리고 InGame | `HandleSceneEvent`, `Update` |
| 스폰 | 호스트 | `LoadEventCompleted`에서 스폰을 요청하고, **호스트의 아트 씬(바닥)이 준비된 뒤(`LevelSceneLoader.bAllReady`)** 접속자마다 `PlayerPrefab.SpawnAsPlayerObject` (DEC-165 — 먼저 생성하면 바닥이 없어 맵 아래로 떨어짐. 플레이어·적 중력도 각자 바닥 준비 뒤 시작) (NetworkManager 자동 스폰은 끔 — 로비에서 스폰되는 것 방지). 위치는 기존대로 `NetworkPlayer`가 활성 체크포인트로 | `ServerSpawnMissingPlayers` |
| 게임 | 모두 | 기존 전투·HUD·인벤토리 그대로. 커서 정책(클릭 잠금·Esc 해제·인벤토리 예외)은 부트스트랩에서 옮김 | `TickCursor` |
| 엔딩 | 호스트 판정 | `LevelEndTrigger`: `FinalBoss.State == Dead` 또는 트리거 콜라이더에 플레이어 진입 → NetworkVariable → 모든 피어 `Ended` → 엔딩 패널 | `LevelEndTrigger`, `HandleGameEnded` |
| 메인으로 | 로컬 | "메인으로" / 로비 "뒤로" → `LeaveAsync` → (게임 중이면) `SceneManager.LoadSceneAsync(LV_MainMenu)` → 메인. 되돌아온 메인 씬의 NetworkManager·GameFlow 사본은 `Awake`에서 지운다(NGO는 두 번째 NetworkManager를 스스로 지우지 않음) | `ReturnToMainMenu`, `Awake` |
| 끊김 [2026-11-08 변경] | 로컬 | NGO가 종료되면(`NetworkManager.OnClientStopped` — 호스트 전송 실패·참가자 끊김·상대가 방 닫음 모두) 우리가 시작한 나가기가 아닐 때 "연결이 끊어졌습니다"와 함께 같은 경로로 메인. 이전의 "내 클라이언트 Disconnected 이벤트" 분기는 삭제(호스트 쪽 실패를 못 덮었음) | `HandleClientStopped` |
| 진행 중 재접속 [2026-11-08 추가·변경] | 참가자·호스트 | 친구가 끊긴 뒤 코드로 다시 들어오면 NGO 초기 동기화가 레벨을 연다. `SynchronizeComplete`는 호스트(ClientId=참가자)와 참가자(ClientId=자기) 양쪽에 오므로 **한 분기**에서: 활성 씬이 메인이면 무시(로비 참가), 아니면 참가자는 로딩 화면 → 아트 씬 준비 후 InGame, 호스트는 그 참가자의 플레이어를 스폰. 이전의 `ClientConnected` 스폰(참가자가 씬을 받기 전)은 삭제 — 스폰과 화면 전환이 서로 다른 이벤트에 걸려 하나만 일어나는 상황이 없어졌다 | `HandleSceneEvent` |

### 2.1 명식 입력·결과 창 (2026-11-11 추가, DEC-059 ⑧)
흐름이 **메인 → [게임 시작] → 명식 입력 창 → 사주팔자 결과 창 → [확인] → 로비**로 바뀌었다. 상태(`EGameFlowState`)는 늘리지 않았다 — 명식 창은 설정 패널처럼 메인 상태 위에 뜨는 오버레이(`SajuPanel`, `SajuSetupView`)이고, 확인 연출이 끝나면 `Confirmed` 이벤트로 컨트롤러가 로비로 넘긴다. 창이 씬에 없으면 예전처럼 바로 로비로 간다.

| 화면 | 내용 | 코드 |
|---|---|---|
| 입력 | 양력 연/월/일 드롭다운(연도 범위·기본값은 `DA_SajuUi`, 그 달에 없는 날은 목록에서 빠짐). "고한다" = 일주는 생년월일·나머지 무작위, "운명에 맡긴다" = 전부 무작위, "돌아간다" = 메인. 태어난 시·성별·음력 없음 | `SajuSetupView.OnSubmitBirthDate/OnLeaveToFate/RebuildDayOptions` |
| 결과 (기획안 9장 순서) | ① 일간·주스킬 한 줄 ② 스킬 5종 배율(소수 둘째 자리, 주스킬은 금색 + "주스킬") ③ 8글자, 왼쪽부터 시/일/월/연. 글자마다 오행 색 판 + 한자 + "한글 · 오행 이름"(색만으로 구분하지 않음, 판마다 밝은 테두리 — 水의 흑색 판 대비). 일주는 금박 테두리, 생년월일에서 왔으면 "본명(本命)". 음양·계산 과정·오행 분포 막대·효과 요약 없음 | `SajuSetupView.ShowResult` |
| 확정 | "확인"(붉은 낙관) → 도장 찍히는 크기 연출 → `LocalPlayerProfile.ConfirmedSajuChart` + PlayerPrefs `Saju.ConfirmedChart`(8글자 값만, **생년월일은 저장하지 않음**) → 로비. 다음에 "게임 시작"을 누르면 결과 창이 바로 뜨고 "다시 입력"으로 입력 창에 간다. **[2026-12-11 대체, DEC-190] PlayerPrefs에 저장하지 않고 "게임 시작"마다 입력 창부터 연다. 예전 저장 값은 창을 열 때 지운다** | `OnConfirm`, `Open` |
| 로비 | 제목 아래에 내 일주·일간 오행·주스킬 한 줄 (`LobbySajuText`). **동료의 일주는 로비에서 보이지 않는다** — 플레이어 오브젝트가 레벨 로드 뒤에 스폰돼 로비에는 명식을 실어 보낼 곳이 없다(§6) | `GameFlowController.SetState`, `BuildLobbySummary` |
| 연출 | 열고 닫을 때 CanvasGroup 페이드(`FadeSeconds` 0.5s), 효과음 자리 2개(`OpenClip`·`ConfirmClip`, 비어 있음). 타임스탬프 비교만 쓴다(코루틴 없음, `Time.unscaledTime`) | `SajuSetupView.Update` |

- **데이터**: 색(오방색 토큰 6개 + 오행별 판·글자색)·문구·글자 표기·연도 범위·연출 시간은 `Assets/Data/UI/DA_SajuUi.asset`(`SajuUiData`), 배율 수치는 전투와 같은 `DA_SajuStat`. 문구·색은 에셋만 고치면 된다(런타임 문구는 `Bind`에서 에셋 값으로 다시 채운다. 판 배경·테두리처럼 빌드 때 칠한 색은 메뉴를 다시 실행해야 바뀐다).
- **씬 반영 방식**: 전체 재생성 대신 **메뉴 `ProjectEXO/Flow/Add Saju Panel To Main Menu`** 로 기존 `LV_MainMenu`에 `SajuPanel`과 로비의 한 줄만 넣었다 (`GameFlowSceneBuilder.AddSajuPanelToMainMenu`). 씬은 팀원이 cs:35에서 마지막으로 체크인했고 `Backend`가 Direct(1)로 바뀌어 있어, 전체 재생성으로 그 값과 손댄 UI를 덮지 않기 위해서다. 다시 실행하면 `SajuPanel`만 새로 만든다. 전체 빌더(`Build Game Flow Scenes`)도 같은 함수를 부르므로 처음부터 다시 만들어도 명식 창이 들어간다.
- **임시로 둔 것**: 한지 질감·먹 번짐·비네트는 텍스처·셰이더 없이 단색 판 + 얇은 테두리 + 족자 축 막대로 대신했다. 글꼴은 `KR_Sans SDF` 그대로(동적 아틀라스, 원본 NotoSansKR에 한자 있음 — 테스트가 검사). 입력 필드의 먹선 밑줄은 없다(기본 드롭다운 모양, 선택 색만 청색).
- **검증 (2026-11-11)**: 컴파일 PASS, EditMode 310/310 PASS(신규 `SajuUiData_*` 2개·`MainMenuScene_SajuPanel_IsWired_AndUsesCombatSajuStatAsset`), 편집 모드에서 1920×1080으로 두 화면을 렌더해 배치·글리프 확인(기획안 4-7 명식 → 1.57/1.33/1.02/0.99/0.82, 본명 표시). **Play(버튼·드롭다운 조작, 페이드·도장 연출, 로비 전환, PlayerPrefs 복원) NOT RUN.**

### 2.4 시안 톤으로 재구성 + 배칭 정리 (2026-11-11, 개발자 시안·지시)
개발자가 준 시안의 "느낌"(내용 제외)에 맞춰 두 창을 다시 만들었다. 로직(`SajuSetupView`의 입력·확정·저장)은 그대로이고 배치와 모양만 바뀌었다. 아래가 §2.1 표의 화면 설명을 대체한다.
- **구성:** 왼쪽 정렬의 작은 금색 글자 + 큰 제목 + 얇은 구분선. 결과 창은 왼쪽에 명식표(시/일/월/연, 일주 기둥만 더 크고 높게 + 금박 모서리 판 + 붓 자국 꼬리표 "나 · 일주", 생년월일에서 온 일주면 "본명(本命) · 일주"), 그 아래 일간·주스킬 요약 띠, 오른쪽에 스킬 5종 배율 목록(주스킬 줄은 붉은 띠 + 금색 글자 + "주스킬"), 오른쪽 아래에 "다시 입력"과 "확인"(붉은 붓 자국).
- **색 글자:** 색 판을 없애고 어두운 판 위에 오행 색으로 한자와 읽기("을 · 목(木)")를 쓴다. 글자색은 `DA_SajuUi.ElementGlyphColors`(오방색을 글자로 읽히게 밝힌 값, 水는 흑색 대신 밝은 회청색 — 개발자 승인). 색만으로 구분하지 않도록 오행 이름은 계속 같이 적는다. 테스트가 글자색과 바탕의 밝기 차를 검사한다.
- **글꼴:** 명식 창은 `KR_Serif SDF`(Noto Serif KR, 프로젝트에 이미 있던 폰트 — 개발자 승인) 하나만 쓴다. 로비의 일주 줄은 로비와 같은 `KR_Sans`.
- **스프라이트:** 새 에셋 없이 인벤토리용으로 이미 있는 `T_UI_PanelMain`(바탕·일주 기둥)·`T_UI_Slot`(기둥·줄·드롭다운·보조 버튼)·`T_UI_BrushButton`(확인·고한다)·`T_UI_BrushTag`(꼬리표)·`T_UI_Divider`(구분선·주스킬 띠)를 쓴다. 모두 `SA_UI_Inventory` 아틀라스에 들어 있다. 배칭 측정은 `UI_Batching.md` §9.
- **빠진 것(기획안·지시):** 시안의 오행 분포 차트, 능력치 증감, 생년월일·태어난 시 표시는 넣지 않았다.
- **검증:** 컴파일 PASS, EditMode 311/311 PASS, 편집 모드 렌더 `Images/saju_input.png`·`saju_result.png`. **재구성 뒤 Play는 NOT RUN** (§2.3의 Play 검증은 재구성 전 화면 기준 — 로직은 같지만 버튼·드롭다운 오브젝트가 새로 만들어졌다).

### 2.5 결과 창에서 배율 제거 + 가운데 정렬 (2026-11-11, 개발자 지시)
- **배율 목록 삭제 (기획 변경):** 결과 창의 스킬 5종 배율 목록을 없앴다. 능력치(공격력·체력 등)도 넣지 않는다 — 명식으로 달라지는 능력치가 없다(개발자 선택 2문항: "목록 전체 삭제", "능력치 표시 안 함"). **기획안 9장("스킬 5종 배율을 숫자로 표시")과 달라진 점**이며 DEC-059에 기록했다. 배율은 전투에는 그대로 적용되고(§`Saju_StatContribution.md` 8.3), 개발용 `CombatDebugHud`에는 계속 보인다. 플레이어가 자기 배율을 볼 수 있는 정식 화면은 지금 없다.
- **결과 창 구성:** 작은 금색 글자·제목·구분선 → 명식표(일주 강조·꼬리표) → 일간·주스킬 요약 띠 → "다시 입력"·"확인". 한 단(너비 880)이다.
- **가운데 정렬:** 페이지마다 내용 크기만큼의 컨테이너(`Frame/InputPage` 900×520, `Frame/ResultPage` 880×924)를 두고 앵커·피벗을 (0.5, 0.5)로 했다. 컨테이너 안의 배치·간격은 그대로다. `GameFlowCanvas`의 CanvasScaler는 Scale With Screen Size 1920×1080(match 0.5)이라 해상도가 바뀌어도 가운데에 남는다.
- **버튼 배치 [같은 날 변경, 개발자 지시]:** "확인"(붉은 붓 자국)을 컨테이너 가운데에 두고, "다시 입력"은 오른쪽 끝에 작게(150×48, 20pt) 둔다. EditMode 313/313 PASS, 편집 모드 렌더 확인, Play NOT RUN.
- **정리:** `SajuSetupView`의 배율 줄 위젯·`SajuStat` 참조, `SajuUiData`의 배율 문구 3개(`SkillSectionTitle`·`MultiplierFormat`·`PrimarySkillMark`)를 지웠다. 테스트 `MainMenuScene_SajuPanel_IsWired`로 이름 변경(배율 에셋 검사 제거).
- **검증:** 컴파일 PASS, EditMode 311/311 PASS, 편집 모드 렌더(`Images/saju_result.png`·`saju_input.png`)로 가운데 배치 확인, 배치 2·정점 956(결과)/616(입력). **Play NOT RUN** (16:9 외 해상도 포함).

### 2.6 재구성한 명식 창 Play 검증 (2026-11-11, 개발자 "AI가 실행" 승인 1회)
`LV_MainMenu` Play 1920×1080, 버튼·드롭다운을 스크립트로 조작하고 화면 글자를 읽었으며, 이번에는 게임 화면도 캡처해 눈으로 확인했다. 콘솔 Error 0, 종료 뒤 씬 더티 없음, 테스트로 확정한 명식은 PlayerPrefs에서 지움.

| 항목 | 결과 | 판정 |
|---|---|---|
| 게임 시작 → 입력 창, 페이드 뒤 alpha 1, 화면 가운데 | 캡처: 내용이 가운데, 금박 모서리 바탕 | PASS |
| 날짜 목록 (201개 연도, 2000-02 = 29일, 1900-02 = 28일, 말일 보정) | 동일 | PASS |
| "운명에 맡긴다" | 꼬리표 "나 · 일주", 무작위 명식(癸亥 일주), 요약 `일간 癸(계) · 수(水) → 주스킬 회피공격` | PASS |
| 2000-01-01 "고한다" | 꼬리표 "본명(本命) · 일주", 일주 戊午, 요약 `일간 戊(무) · 토(土) → 주스킬 원거리 공격`, 월간·시간 규칙 일치 | PASS |
| 결과 창 화면 | 캡처: 편집 모드 렌더와 같은 배치, 글꼴 KR_Serif, 水 글자(壬 · 수) 밝은 회청색으로 읽힘, 배율 줄 없음 | PASS |
| "확인" → 로비 | 확정 값·PlayerPrefs 저장, 명식 창 닫힘, 로비에 `나의 일주 戊午(무오) · 토(土) · 주스킬 원거리 공격` | PASS |
| 로비 "뒤로" → "게임 시작" | 결과 창이 바로 뜨고 같은 명식·꼬리표, 확인 버튼 다시 눌림 가능 | PASS |
| **드롭다운을 펼친 목록** | 캡처에서 **결함 발견**: 항목 높이(uGUI 기본 20)가 28pt 글자보다 작아 숫자가 겹치고 스크롤바가 흰색 | FAIL → 수정함 (항목 높이 46·목록 7칸 높이·스크롤바 먹빛·손잡이 금색, `DateDropdown`). 수정 뒤 값은 씬에서 확인(itemH 46), **수정 뒤 펼친 모습은 Play NOT RUN** |
| 도장·페이드 연출의 움직임, 16:9 외 해상도, 확정 명식으로 게임 진입(2인 필요) | — | NOT RUN |

### 2.7 연도 드롭다운: 1900 ~ 현재 연도, 최신순, 기본 2000 (2026-11-11, 개발자 지시)
- **범위:** `DA_SajuUi.MinYear`(1900) ~ 현재 연도. `MaxYear`가 0 이하면 실행 시점의 연도(`DateTime.Now.Year`)를 쓴다(`SajuUiData.ResolveMaxYear`) — 이전 값 2100에서 변경. 미래 연도는 고를 수 없다. 일주 계산 기준일(1900-01-01 = 甲戌)은 그대로다.
- **정렬:** 최신순(현재 연도가 맨 위, 1900이 맨 아래). 목록 번호 ↔ 연도 변환은 `SajuSetupView.YearToIndex`·`IndexToYear` 한 곳.
- **기본값:** 입력 창은 항상 `DefaultYear`(2000)년 1월 1일에서 시작한다(`ResetDateSelection`) — 처음 열 때도, 확정된 명식에서 "다시 입력"으로 올 때도, 결과 창에서 되돌아올 때도. 생년월일을 어디에도 기억하지 않기 때문이다. (같은 세션에서 방금 넣은 날짜도 남지 않는다.)
- **펼쳤을 때 스크롤:** 드롭다운 Template에 `DropdownScrollToSelected`를 붙였다. 펼친 목록(Template 복제본)의 `Start`에서 고른 항목이 보이는 영역 가운데에 오도록 `verticalNormalizedPosition`을 맞춘다. 연·월·일 세 드롭다운 모두에 붙어 있다.
- **일 목록 갱신:** 연도·월이 바뀌면 `RebuildDayOptions`가 그 달의 날 수로 다시 채운다(기존 동작, 최신순 변환 뒤에도 유지).
- **검증:** 컴파일 PASS, EditMode 313/313 PASS(신규 `YearDropdown_NewestFirstIndexMapping_RoundTripsAndClamps`·`DropdownScroll_SelectedItem_IsInsideViewport`). 편집 모드에서 씬의 드롭다운을 직접 조작해 확인(저장 안 함): 127개·첫 항목 2026·끝 1900, 처음 2000-1-1, 2000년 2월 29일까지 → 2001년으로 바꾸면 28일로 줄고 고른 29일이 28일로, 1900년 2월 28일, 2024년 2월 29일, 2026년 2월 28일, 4월 15일을 고른 뒤 입력 창을 다시 열면 2000-1-1. 펼친 목록은 아래 Play에서 확인.
- **Play 검증 (2026-11-11, 개발자 "AI가 실행" 승인 1회, `LV_MainMenu` 1920×1080, 콘솔 Error 0, 종료 뒤 명식 지움):**

| 항목 | 결과 | 판정 |
|---|---|---|
| 연도 목록 | 127개, 첫 항목 2026·끝 1900, 선택 2000 | PASS |
| 연도 드롭다운 펼침 | 목록에 2003~1997이 보이고 선택된 2000이 가운데(스크롤 0.808), 캡처 `Images/saju_input_year_dropdown.png` | PASS |
| 펼친 목록 모양 (§2.6에서 고친 것) | 항목 높이 46으로 숫자가 겹치지 않음, 스크롤바 먹빛·손잡이 금색 | PASS |
| 최신순에서 고른 날짜로 일주 계산 | 2021-2-28(일 목록 28개) → 일주 丁未 = `ComputeDaySexagenaryIndex(2021, 2, 28)` | PASS |
| 확정 → 로비 | `나의 일주 丁未(정미) · 화(火) · 주스킬 강공격` | PASS |
| 확정된 명식에서 "게임 시작" → 결과 창 → "다시 입력" | 입력 창이 2000-1-1에서 시작(표시 글자도 2000/1/1, 일 31개) — 방금 넣은 2021-2-28이 남지 않음 | PASS |
| 관찰 | 연도 목록을 펼치면 아래의 "고한다" 버튼을 가린다(열려 있는 동안만) | 기록 |

### 2.8 오행 분포 레이더 차트 (2026-11-11, 개발자 지시 — §2.5의 "배율 미표시"를 대체)
결과 창 오른쪽에 오각형 레이더 차트를 넣었다. 축 라벨이 오행별 글자 수와 그 오행에 대응하는 스킬의 피해 배율을 함께 보여 주며, **이것이 기획안 9장의 "스킬 5종 배율 표시"를 대신한다** (§2.5에서 뺐던 배율 표시가 차트 라벨로 돌아왔다).

| 항목 | 내용 | 코드 |
|---|---|---|
| 배치 | 넓은 화면(캔버스 너비 ≥ 1680): 기둥 묶음 왼쪽, 차트 묶음 오른쪽, 요약 띠·버튼은 화면 가운데 그대로. 좁은 화면: 기둥 → 차트 → 하단을 세로로 쌓고, 그래도 화면보다 크면 페이지를 통째로 줄인다(겹침·잘림 없음). 해상도가 바뀌면 다시 고른다 | `SajuSetupView.ApplyResultLayout`·`OnRectTransformDimensionsChange`, 묶음 자리는 빌더가 `ResultBlocks`에 넣는다 |
| 글자 수 | 명식 8글자(**일간 포함**)의 오행별 개수. 배율 계산(일간 제외 7글자 × 위치 가중치)과는 다른 값이다 | `SajuChartRules.CountElement` |
| 축 | 위 목 → 오른쪽 위 화 → 오른쪽 아래 토 → 왼쪽 아래 금 → 왼쪽 위 수 (상생 순서, 시계 방향). 최대값 `DA_SajuUi.RadarAxisMax`(4), 넘으면 끝에 붙고 숫자 라벨은 실제 개수 | `RadarChartGraphic.AxisDirection`, `FillElementChart` |
| 라벨 | 첫 줄 `火 화(강공격)  2`(오행 한자 + 한글(대응 스킬) + 개수), 둘째 줄 `×1.19`(전투와 같은 `DA_SajuStat` 계산값, 소수 둘째 자리). 주스킬 축은 금색·굵게 + "주스킬", 개수 0인 축과 1 미만인 배율은 낮은 대비 회색 | `FillElementChart`, 문구 형식은 `DA_SajuUi` |
| 범례 | 결핍(개수 0)만 `□ 금 없음 — 결핍`. 결핍이 없으면 줄을 숨긴다. "공격 성향" 같은 해석 문구는 없다 — 명식은 스킬 배율에만 영향을 준다(기획안 2-1) | 〃 |
| 모양 | 얇은 낮은 대비 동심 오각형 4단 + 축선, 면 = 주스킬 오행 색 투명도 22%, 테두리 1.5px, 꼭짓점 점 = 각 오행 색(기둥 글자와 같은 `ElementGlyphColors`), 개수 0인 축은 점 없음 | `RadarChartGraphic.OnPopulateMesh` |
| 연출 | 창 페이드가 끝난 뒤(기둥 글자가 다 드러난 뒤) 다각형이 중심에서 `RadarUnfoldSeconds`(0.4초) 동안 펼쳐진다. 편집 모드에서는 바로 다 펼친 모습 | `SajuSetupView.Update` |
| 배칭 | 차트는 메시 하나이고 텍스처는 `SA_UI_Inventory` 아틀라스의 불투명한 한 점(`T_UI_GaugeCell` 가운데)만 써서 주변 이미지와 같은 배치에 들어간다. 결과 창 2 배치 유지(`UI_Batching.md` §9) | `RadarChartGraphic.mainTexture` |

- **검증 (편집 모드, 개발자가 준 명식 壬戌 / 戊午 / 乙巳 / 壬寅):** 개수 목 2 · 화 2 · 토 2 · 금 0 · 수 2 — 기대값과 일치. 배율 라벨 ×1.16 / ×1.19 / ×1.63(주스킬) / ×0.68 / ×1.09 = 규칙 함수로 따로 계산한 1.158 / 1.186 / 1.626 / 0.676 / 1.094와 일치. 금 축 라벨·배율 회색, 토 축 금색·굵게·"주스킬", 범례 `□ 금 없음 — 결핍`. 1920×1080 렌더 `Images/saju_result.png`, 4:3(1440×1080) 렌더 `Images/saju_result_narrow.png`(차트가 기둥 아래, 페이지 0.79배). 컴파일 PASS, EditMode 314/314 PASS(신규 `CountElement_CountsAllEightCharacters_IncludingDayMaster`). Play 확인은 아래.
- **Play 검증 (2026-11-11, 개발자 "AI가 실행" 승인 1회, `LV_MainMenu` 1920×1080, 콘솔 Error 0):** 개발자가 직접 확정해 둔 명식(壬戌 / 戊午 / 乙巳 / 壬寅)이 PlayerPrefs에 있어 그대로 썼고 지우지 않았다.

| 항목 | 결과 | 판정 |
|---|---|---|
| 게임 시작 → 저장된 명식으로 결과 창 | 기둥 壬戌 戊午 乙巳 壬寅, 페이지 1560×924·축척 1.00 | PASS |
| 축 라벨 | `木 목(일반공격) 2 / ×1.16`, `火 화(강공격) 2 / ×1.19`, `土 토(원거리 공격) 2 / ×1.63 주스킬`, `金 금(반격) 0 / ×0.68`, `水 수(회피공격) 2 / ×1.09`, 범례 `□ 금 없음 — 결핍` | PASS (편집 모드 값과 같음) |
| 펼침 연출 | 0.1초 간격 기록: 창 alpha가 1.00이 된 프레임에 차트 0.00에서 시작 → 0.24 → 0.61 → 0.86 → 0.99 → 1.00, 약 0.4초 | PASS (값으로 확인. 클릭 직후 약 1초는 측정 스크립트 때문에 프레임이 멈춰 페이드 구간 자체는 기록되지 않았다) |
| 화면 캡처 | 편집 모드 렌더와 같은 모습 | PASS |
| "다시 입력" → "운명에 맡긴다" | 차트 진행값이 0.00으로 되돌아감(다시 펼칠 준비) | PASS |
| 그 뒤 다시 펼쳐진 모습·새 명식의 라벨 | 읽기 전에 Play가 종료돼 있었다(AI가 끈 것이 아님) | NOT RUN |
| 실행 중 해상도 변경(좁은 화면 전환) | — | NOT RUN (편집 모드 4:3 렌더로만 확인) |
- **알아 둘 점:** 개수가 4를 넘는 오행은 그래프가 끝에 붙어 5·6과 구별되지 않는다(숫자 라벨로만 구별). 한 오행이 0이면 다각형이 그 축에서 중심으로 꺼진다.

### 2.9 차트 범례 삭제 · 로비의 일주 줄 삭제 (2026-11-11, 개발자 지시)
- **차트 범례 삭제:** §2.8 표의 "범례" 행은 더 이상 유효하지 않다. 결핍 표시 줄을 포함해 범례 오브젝트(`AbsenceLegend`)·코드·문구(`AbsenceLegendFormat`·`AbsenceJoiner`)를 모두 지웠다. 결핍 오행은 축 라벨의 낮은 대비 회색(이름·배율)으로만 드러난다.
- **로비의 "나의 일주 …" 줄 삭제:** §2.1 표의 "로비" 행과 §2.3·§2.6·§2.7 표의 로비 일주 확인 항목은 더 이상 유효하지 않다. `LobbySajuText` 오브젝트, `GameFlowView.SetLobbySaju`, `SajuSetupView.BuildLobbySummary`, `DA_SajuUi.LobbySummaryFormat`, 컨트롤러의 호출을 지웠다. 로비 열은 세로 레이아웃 그룹이라 줄이 빠지면 제목과 "방 만들기" 사이가 다른 항목과 같은 간격(14)으로 맞춰진다.
- **철회:** 작업 요청의 "로비 상단/플레이어 슬롯에 일주와 주 오행 표시"는 철회됐다. 플레이어 슬롯 표시는 만든 적이 없어 지울 것이 없다. §6의 "로비에서 동료 일주 표시 없음" 항목도 할 일에서 빠진다.
- **유지:** 명식 데이터(`NetworkPlayer.SajuChartValue` 동기화·스냅샷 저장·`TryGetSajuChart`)는 그대로다 — 인게임 동료 탭 표시에 쓴다.
- **검증:** 컴파일 PASS, EditMode 314/314 PASS(씬에 `LobbySajuText`·`AbsenceLegend`가 남아 있지 않은지 검사 추가), 1920×1080 편집 모드 렌더 `Images/saju_result.png`(범례 없음, 金 축 회색)·`Images/lobby.png`(일주 줄 없음). Play NOT RUN.

### 2.10 색 토큰 확정 (2026-11-11, 개발자 지시)
> **2026-12-07 DEC-166:** 아래 표의 오행 색 줄은 명세 그림 색(木 #59B359 · 火 #DD5C5C · 土 #A6877C · 金 #D7C64B · 水 #5C89DD)으로 대체됐다. "金 백색과 본문 회색 구분", "금색 포인트 안 씀(土와 헷갈림)" 같은 설명은 옛 색 기준이다.
사주 화면의 색은 `Assets/Data/UI/DA_SajuUi.asset`(`SajuUiData`) 한 곳에서만 온다. 이전 절의 색 설명(§2.4의 글자색, §2.8의 "주스킬 금색·회색 처리·면 색")은 아래로 대체된다.

| 토큰 | 값 | 쓰는 곳 |
|---|---|---|
| 오행 색 `ElementGlyphColors` | 木 #6FA287 녹청 · 火 #D0603F 주홍 · 土 #CFA24A 황토 · 金 #E4E0D6 백 · 水 #7A92C4 쪽빛 | 8글자 기둥(한자·읽기), 차트 꼭짓점 점·축 라벨·배율, 일간 오행 표식 |
| `TitleText` | #D8D0C0 | 제목, 버튼·드롭다운·꼬리표 위의 글자 |
| `BodyText` | #9C9385 | 본문·보조 글자(작은 머리글, 안내, 기둥 제목, 일간·주스킬 줄) — 金의 백색과 구분된다 |
| `LineColor` | #4A443B | 구분선, 차트 그리드, 드롭다운 선택 항목 바탕 |
| `SealRed` | #9E2B25 | 유일한 강조 색 (일주 기둥 테두리). 붓 자국 버튼·꼬리표는 스프라이트 자체의 붉은색 |
| `RadarFillColor` / `RadarOutlineColor` | #E4E0D6 12% / 50% | 차트 다각형 면·테두리(1.5px) — 특정 오행 색을 쓰지 않는다 |

**규칙** (`SajuSetupView.FillElementChart`·`FillGlyph`)
1. 오행 색은 어떤 상황에서도 다른 색으로 덮어쓰지 않는다. 주스킬 축도 그 오행 색 그대로다.
2. 글자 수 0인 오행의 라벨: 같은 색, 불투명도 `AbsentElementAlpha`(35%). 회색으로 바꾸지 않는다.
3. 1.0 미만인 배율 숫자: 그 오행 색, 불투명도 `WeakMultiplierAlpha`(55%).
4. 주스킬 강조는 색이 아니라 **굵게 + 글자 크기 `PrimaryLabelScale`(1.15배) + "주스킬" 태그(같은 오행 색)**.
5. 금색 UI 포인트는 쓰지 않는다(土 색과 헷갈림). `GoldYellow`·`SelectBlue`(예전 木 계열)·`PaperWhite`·`MutedText` 토큰을 없앴다.

**스프라이트에 구워진 금빛 처리** — 인벤토리용 스프라이트를 다시 쓰고 있어 색 토큰만으로는 지울 수 없다. 새 스프라이트 없이 다음으로 처리했다.
- 화면 바탕(`T_UI_PanelMain`): 금박 모서리·테두리가 화면 밖으로 나가도록 바탕 그림만 사방 64만큼 크게 그린다(`Backdrop`). 입력을 막는 영역은 화면 크기 그대로.
- 기둥·요약 띠·드롭다운·보조 버튼(`T_UI_Slot`, 테두리 실측 #5E4E33): 곱하는 색으로 금빛을 낮춘다(`CellTint`). 곱셈이라 #4A443B에 정확히 맞추면 판 바탕이 푸르게 떠서, 테두리 약 #4A422F·바탕은 무채색에 가깝게 타협했다.
- 일주 기둥: 금박 모서리 판 대신 같은 어두운 칸 + 테두리 스프라이트(`T_UI_SlotSelected`, 단색 #D9B36C)에 인장 적색이 되도록 곱한 테두리(`DayFrame`).
- 올려 둠·누름 표시: 청색을 입히지 않고 어둡게만 한다(`HoverTint`·`PressedTint`).
- **남은 것:** 정확한 #4A443B 테두리를 원하면 무채색 테두리 스프라이트가 필요하다(아트 요청). 붓 자국 버튼·꼬리표의 붉은색은 스프라이트 색이라 #9E2B25와 완전히 같지는 않다.

**동료 탭(인벤토리 "우리 사주")**: 지금은 글자만 있고 오행 색을 쓰지 않는다. 그 화면에 오행 색을 넣게 되면 `DA_SajuUi`를 참조하게 해야 한다(미구현).

**검증 (편집 모드, 명식 壬戌 / 戊午 / 乙巳 / 壬寅):** 기둥 글자색과 차트 축 라벨 색을 오행별로 대조 — 木 6FA287, 火 D0603F, 土 CFA24A, 水 7A92C4 모두 일치(金은 이 명식에 글자가 없음). 金 축 라벨 E4E0D6 35%, 배율 ×0.68 E4E0D6 55%. 土(주스킬) 축 굵게·22 → 25.3pt·19 → 21.85pt·"주스킬" 태그·색은 CFA24A 그대로. 일간 표식 土 CFA24A, 제목 D8D0C0, 본문 9C9385. 컴파일 PASS, EditMode 314/314 PASS(색 토큰 값과 UI 색 비중복 검사 추가), 배치 2 유지(결과 1498 정점). 1920×1080 렌더 `Images/saju_result.png`. Play NOT RUN.

### 2.2 첫 Play 진입에서 드러난 문제 (2026-11-11, 개발자 승인 1회)
- **NetworkManager 프리팹 목록 중복 (기존 결함, 수정함):** `LV_MainMenu`의 `NetworkManager.NetworkConfig.Prefabs.NetworkPrefabsLists`에 `DefaultNetworkPrefabs`가 두 번 들어 있었다(서버 cs:35 버전도 같음 — 빌더가 목록을 넣는데 NGO도 기본 목록을 스스로 넣음). Play 첫 프레임에 프리팹마다 `duplicate GlobalObjectIdHash source entry` Error가 나고, 콘솔 Error Pause가 켜져 있으면 에디터가 일시정지된다. 정식 흐름을 Play로 돌린 적이 없어 드러나지 않았다. 씬에서 중복 한 줄을 지우고 빌더가 이미 있으면 넣지 않게 했다. 수정 뒤 목록 1개·씬 더티 없음·EditMode 310/310 PASS, **수정 뒤 Play는 NOT RUN**.
- **일시정지 상태(프레임 1)에서 확인한 것:** "게임 시작" 클릭 → 명식 창 열림(입력 페이지), 연도 201개(1900~2100)·기본 2000, 2000년 2월 29일·1900년 2월 28일·4월 30일, 31일을 고른 채 2월로 바꾸면 말일로 옮겨짐 — PASS. 페이드·제출·결과·확인·로비 전환은 프레임이 진행되지 않아 확인하지 못했다.

### 2.3 명식 창 Play 검증 (2026-11-11, 재진입 — 개발자 승인 1회)
`LV_MainMenu` Play, 버튼 `onClick`·드롭다운 값을 스크립트로 조작하고 화면 글자를 읽었다. 콘솔 Error 0(프리팹 목록 중복 Error 사라짐), 프레임 정상 진행, 종료 뒤 씬 더티 없음. 테스트로 확정한 명식은 끝에 PlayerPrefs에서 지웠다.

| 항목 | 결과 | 판정 |
|---|---|---|
| 게임 시작 → 명식 창(입력 페이지), 페이드 뒤 alpha 1 | 열림, alpha 1.00 | PASS |
| 2000-01-01 "고한다" | 일주 戊午·본명 표시, `일간 戊(무) · 토(土) → 주스킬 원거리 공격`, 원거리 줄에만 "주스킬", 기둥 제목 시/일/월/연 순, 월간·시간이 규칙과 일치(乙丑년 申월 = 甲申, 戊일 巳시 = 丁巳) | PASS |
| "운명에 맡긴다" ×9 | 일주가 매번 다름(乙巳·丙寅·辛丑·壬辰·庚午·庚寅·庚申·丙戌 등), 본명 표시 없음 | PASS |
| 같은 날짜(2000-01-03) "고한다" ×5 | 일주는 항상 庚申, 연주는 매번 다름(己未·甲申·辛丑·戊子·己丑) | PASS (§6 "다시 뽑기" 동작 확인) |
| "다시 입력"만 누르고 확인 전 | 확정 값·PlayerPrefs 모두 비어 있음 | PASS |
| "확인" | 버튼 잠김, 확정 값 = 화면의 명식(`0x146866615`), PlayerPrefs에 같은 값(`5478180373`) | PASS |
| 연출 뒤 | 명식 창 닫힘, 메인 꺼짐·로비 켜짐, 로비 제목 아래 `나의 일주 庚申(경신) · 금(金) · 주스킬 반격` | PASS |
| 로비 "뒤로" → 메인 → "게임 시작" | 결과 창이 바로 뜨고 같은 명식·본명 표시, 확인 버튼 다시 눌림 가능 | PASS |
| PlayerPrefs만으로 복원(메모리 값을 비운 뒤 읽기) | 같은 값 | PASS (에디터 재시작 뒤 복원은 직접 확인 안 함) |
| "다시 입력" → "돌아간다" | 창 닫힘, 메인 그대로 | PASS |
| 페이드·도장 연출이 눈에 어떻게 보이는지, 드롭다운을 마우스로 펼쳤을 때 모양, 16:9 외 해상도 | — | NOT RUN (값만 읽음) |
| 확정 명식으로 게임에 들어갔을 때 `NetworkPlayer`가 그 명식을 쓰는지 (로비 → 방 만들기 → 시작) | — | NOT RUN (`MinPlayersToStart` 2·레벨 게이트 2인 규칙이라 1인으로 못 들어감) |

## 3. 설계 근거·선택
- **릴레이 유지**: 개발자가 "다른 게 효율적이면 바꿔도 됨"이라 했으나, UGS Relay(`UgsSessionService`)는 DEC-001로 승인·구현돼 있고 Steam 전환은 `ISessionService` 구현 교체로 열려 있어(DEC-005) 그대로 쓴다. 인스펙터 `Backend`로 Direct(MPPM·LAN 검증)도 선택 가능. 기본값은 UGS — **UGS 프로젝트 미연결이면 Host가 실패하고 로비에 사유가 뜬다**(개발자 계정 작업).
- **NetworkManager는 메인 씬에 하나**: NGO `NetworkManager`는 스스로 DontDestroyOnLoad 되므로 레벨 씬에 두면 중복된다. 레벨은 "콘텐츠만" 가진다. 그래서 `LV_Game_*`은 단독 Play가 안 된다 — 단독 개발 테스트는 `LV_DEV_*`에서.
- **씬 동기화는 NGO 씬 관리(Single)**: 로비에서 두 피어가 같은 메인 씬에 있으므로 초기 동기화는 통과하고, 호스트의 `LoadScene(Single)`이 메인 씬을 내리고 레벨을 연다. DEV 씬의 `SetClientSynchronizationMode(Additive)`(DEC-049 ②)는 "이미 레벨에 있는 상태에서 접속"하는 경우용이라 정식 흐름엔 필요 없다. 아트 씬은 DEC-049 그대로 각자 로컬 Additive.
- **수동 플레이어 스폰**: `NetworkManager.PlayerPrefab`을 비우고 레벨 로드 완료 후 호스트가 스폰. ConnectionApproval을 켜는 방법보다 설정이 적다. 진행 중 재접속(ClientConnected while InGame)도 같은 함수로 스폰하지만 NOT RUN.
- **종료 조건은 컴포넌트 하나**: 보스 사망·트리거 볼륨 두 가지를 `LevelEndTrigger`에 두고, 다른 조건은 `ServerEnd()` 호출로 확장. 지금 `FinalBoss`는 씬에 있는 `PF_Enemy`(TrainingBoss)라 **그 적을 잡으면 엔딩**이 뜬다(데모 겸 검증용 — 실제 최종 보스가 생기면 참조만 바꾼다).
- **데이터 주도(DEC-027)**: 글귀는 `DA_LoadingTips`(에셋만 편집), 씬은 SceneAsset 직접 참조 + 자동 경로(`LevelSceneLoader.FLevelSceneEntry` 재사용), 플레이어 프리팹은 직렬화 참조. 어긋남은 `GameFlowSceneDataTests`가 잡는다.
- **UI는 빌더가 씬에 직접 생성**(프리팹 없음, uGUI+TMP, `KR_Sans SDF`): 참조만 유지하면 아트가 자유롭게 바꿔도 된다. 빌더를 다시 돌리면 **씬을 덮어쓴다**.
- **시네마틱 자리**: `LoadingPanel`·`EndingPanel`에 `PlayableDirector`(Timeline 1.8.13 설치됨, 에셋 미연결). 타임라인을 꽂으면 패널 열릴 때 재생, 닫힐 때 정지. 그 이상(영상 끝나면 자동 진행 등)은 미구현.

## 4. 에셋·설정
| 항목 | 내용 |
|---|---|
| `Assets/Scenes/LV_MainMenu.unity` | 빌드 index 0. Main Camera(단색), Directional Light, NetworkManager(UnityTransport 127.0.0.1:7777, DefaultNetworkPrefabs 목록, EnableSceneManagement, PlayerPrefab 비움), GameFlow 루트 |
| `Assets/Scenes/LV_Game_Gyeongbokgung.unity` | 빌드 마지막(index 5). LV_DEV 사본 − 4개 루트 + LevelEndTrigger. 게이트 solo 0. NetworkObject `GlobalObjectIdHash`는 새 씬 기준으로 재생성(3개, 0 아님·중복 없음) |
| `Assets/Data/UI/DA_LoadingTips.asset` | 글귀 5개(임시 문구 — 기획이 교체) |
| 빌드 목록 | `LV_MainMenu`(0), `LV_NetSpike`, `SampleScene`, `LV_DEV_Gyeongbokgung`, `LV_ART_Gyeongbokgung`, `LV_Game_Gyeongbokgung` — 기존 0번이던 `LV_NetSpike`가 1번으로 밀림 |
| `GameFlowController` 인스펙터 | `Backend`(UGS/Direct), `MinPlayersToStart`(2), `MinLoadingSeconds`(1.5), 씬 항목 2개, `PlayerPrefab`=PF_Player, `LoadingTips` |
| 재생성 | 메뉴 `ProjectEXO/Flow/Build Game Flow Scenes` (`GameFlowSceneBuilder`). DEV·아트 씬은 읽기만 한다 |

## 5. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 (Networking Flow 5개·Editor 빌더·테스트) | PASS | 콘솔 Error 0, ScriptAssemblies 갱신 확인 (2026-11-08) |
| 빌더 실행 → 씬·에셋 생성, 직렬화 참조 | PASS | YAML: View 참조 null 0, Manager/PlayerPrefab/씬 항목/LoadingTips 채워짐, LV_Game에 NetworkManager·Bootstrap 없음, DEV·ART 씬 mtime 불변 |
| EditMode 전체 235 (신규 `GameFlowSceneDataTests` 5 포함) | PASS 235/235 | `run_tests` → `get_test_job` (설정 패널 추가 후 재실행 PASS) |
| Play: 메인 → 로비 Host(Direct) → 시작 → 로딩 → 스폰 → 엔딩 → 메인 | NOT RUN | CLAUDE.md §5 — 개발자 질문 후 |
| 2인(MPPM Direct / UGS Relay) | NOT RUN / BLOCKED(UGS 미연결) | |

### 5.1 개발자 Play 체크리스트
1. `LV_MainMenu` 열고 Play(Direct로 바꾸려면 GameFlow → Backend = Direct). 메인: 닉네임 입력, 설정 버튼 → 패널에서 소리·전체 화면·해상도 변경 → 닫기. 값이 PlayerPrefs에 남는가(재시작 후 유지). 해상도·전체 화면은 빌드에서만 실제 적용.
2. 게임 시작 → 로비 → 방 만들기: 상태 "친구를 기다리는 중 (1/2)", 시작 버튼 비활성. 혼자 확인하려면 `MinPlayersToStart=1` + LV_Game 게이트 `bAllowSoloForDebug` 체크(둘 다).
3. MPPM 가상 플레이어로 참가(Direct는 코드 무시) → 호스트 "모두 모였습니다", 시작 활성. 참가자는 "호스트가 시작하길 기다리는 중".
4. 시작 → 양쪽 로딩 화면(글귀) → 아트 씬 로드 뒤 사라짐 → 두 플레이어가 Checkpoint_0에 스폰, HUD·인벤토리·커서 잠금 정상.
5. TrainingBoss 처치 → 양쪽 엔딩 패널 → "메인으로" → 호스트는 메인, 참가자는 "연결이 끊어졌습니다"와 함께 메인. 콘솔 Error 0, 메인에서 다시 Host 가능(NetworkManager 중복 경고 없음).
6. 재접속: 게임 중 참가자 창을 닫고 다시 실행해 같은 코드로 참가 → 로딩 화면 뒤 레벨에 스폰되고 로비 패널이 남지 않는가(Direct는 코드 무시).

## 6. 미해결·위험
- **[2026-11-11] 명식 다시 뽑기:** "다시 입력" → "고한다"를 반복하면 연·월·시주가 매번 새로 뽑힌다(주스킬은 생년월일이 정하므로 그대로, 배율만 바뀜). 확인 전까지 횟수 제한이 없어 원하는 배율이 나올 때까지 돌릴 수 있다 — 막을지는 기획 결정.
- ~~**[2026-11-11] 로비에서 동료 일주 표시 없음:**~~ (§2.9에서 로비의 일주 표시 자체를 철회 — 더 이상 할 일이 아니다. 아래는 당시 기록) 로비에는 플레이어 오브젝트가 없다. 넣으려면 로비용 동기화(연결 승인 페이로드·커스텀 메시지·로비 전용 NetworkObject 중 하나)가 새로 필요하다 — 네트워크 구조 결정.
- **[2026-11-11] 인게임 사주 화면(내 탭/동료 탭):** 인벤토리 "우리 사주" 탭은 아직 닉네임·오행·주스킬만 보여 준다. 기획안 9장 구성(배율 5종·8글자·본명)으로 넓히는 작업은 남아 있다 (`NetworkPlayer.TryGetSajuChart`·`GetSkillDamageMultiplier`가 준비돼 있음).
- **[2026-11-11] MPPM 클론과 PlayerPrefs:** 확정 명식은 닉네임처럼 PlayerPrefs에 둔다. 가상 플레이어가 같은 PlayerPrefs를 읽으면 두 창이 같은 명식으로 시작한다(닉네임과 같은 한계) — 2인 테스트 때는 한쪽에서 "다시 입력".
- UGS 프로젝트 연결 전에는 기본 Backend(UGS)로 Host 불가 → Direct로 바꿔 테스트. Relay 경로는 BLOCKED.
- 연결 끊김 처리는 `OnClientStopped` 하나에 의존한다. 참가자 끊김 시 NGO가 클라이언트를 자동 Shutdown해 이 콜백을 부르는지는 Play 체크리스트 5번에서 확인 필요. UGS 세션 종료 지연은 미검증.
- `LevelEndTrigger`의 `FinalBoss`가 TrainingBoss라 지금은 첫 적을 잡으면 끝난다. 최종 보스 배치 시 교체 필요(기획 결정).
- 되돌아온 메인 씬의 중복 NetworkManager/GameFlow는 `SetActive(false)` 후 `Destroy`한다(한 프레임 중복 표시 방지, 2026-11-08 변경).
- `LV_Game_*` 단독 Play 불가(의도). `CombatDebugHud`(우상단 디버그)는 정식 씬에서 뺐다.
- 진행 중 재접속(호스트 스폰 + 참가자 화면 전환), 로딩 글귀 교체·시네마틱 재생·엔딩 문구는 모두 Play NOT RUN.

## 호스트 끊김 알림 (2026-11-14, DEC-064 ②)
- 개발자 지시: 호스트 연결이 끊기면 방은 끝난다(AI·타이머를 다른 피어가 이어받지 않는다). 참가자는 알림 화면을 본 뒤 메인 화면으로 간다.
- 기존: `GameFlowController.HandleClientStopped`가 상태와 상관없이 곧바로 메인으로 보내고 메인 화면 상태 줄에 "연결이 끊어졌습니다."만 표시했다.
- 변경: 게임 중(InGame·Loading)이던 **참가자**는 새 상태 `EGameFlowState.Disconnected`로 간다 — 엔딩 패널을 재사용해 문구("호스트와의 연결이 끊어졌습니다. 메인 화면으로 돌아갑니다.")와 "메인으로" 버튼만 보여 주고, 버튼을 누르면 기존 `ReturnToMainMenu`. 엔딩 시네마틱은 재생하지 않는다. 커서는 풀린다.
- 엔딩 화면을 보던 중 끊기면 엔딩 화면을 그대로 둔다. 로비의 참가자와 호스트 자신(전송 실패)은 이전처럼 곧바로 메인 + 상태 줄 문구.
- 씬·프리팹 변경 없음(`GameFlowView.SetEndingMessage`가 문구를 바꾸고, 진짜 엔딩 때 원래 문구로 되돌린다).
- 참가자는 호스트가 끊긴 것과 자기 연결이 끊긴 것을 구분하지 못한다 — 둘 다 같은 알림이 뜬다.
- 검증: 컴파일 Error 0, EditMode 377/377 PASS. **2인 Play NOT RUN** — 체크리스트: ① 2인으로 게임 진입 후 호스트 종료 → 참가자 화면에 알림 + "메인으로" 버튼, 커서 풀림 ② 버튼 → 메인 화면 ③ 엔딩 화면에서 호스트가 먼저 나가도 참가자의 엔딩 화면 유지 ④ 로비에서 호스트가 나가면 참가자는 메인 + "연결이 끊어졌습니다."

## 씬 빌더 변경 (2026-11-14, DEC-065)
`ProjectEXO/Flow/Build Game Flow Scenes`는 LV_MainMenu·빌드 목록·로딩 글귀만 만든다. LV_Game은 더 이상 LV_DEV에서 복사하지 않는다 — LV_Game이 단일 출처이고 LV_DEV가 그것을 Additive로 부른다(`Design/Networking/NetSpike_SessionMovement.md` §3.2). LV_Game의 게이트 값(2인 규칙)·LevelEndTrigger는 씬에 저장된 그대로 유지한다.

## 로비·끝 화면 톤 (2026-12-11, DEC-189)
로비·엔딩·연결 끊김·설정 패널의 모양과 문구는 실행 중에 `DA_LobbyUi`로 덧입힌다. 끊김 알림은 `SetEnding(true)`로 바뀌었다 → `Design/UI/Lobby_Ending.md`.

## 명식 입력 소지 의식 (2026-12-11, DEC-191)

`DA_SajuUi.Ritual`이 있으면 §2.1의 날짜 드롭다운 대신 소지 종이에 날을 적고 태운다. 설계: `Design/UI/Saju_Sozi_Ritual.md`.

## 명식을 로비에서 적기 (2026-12-11, DEC-192)

§2.1의 "메인 → 명식 → 로비"가 **메인 → 로비 → (둘이 모이면) 각자 명식 → 둘 다 확정 → 호스트 시작**으로 바뀌었다. 로비 명식 메시지 `LobbySajuRelay`(`EXO.LobbySaju`)는 "누가 확정했나"와 동료 일주 표시에만 쓴다. 게임 안 명식 전송(`SubmitSajuChartRpc`)은 그대로다. 코드는 `GameFlowController.LobbySaju.cs`, 화면은 `LobbyScreenStyle.SetSaju`(동료 일주 줄, "명식을 고하라"/"다시 고한다" 글자 버튼)에 있다.

Play 체크리스트 (2인, NOT RUN):
1. 메인 "게임 시작"을 누르면 바로 로비로 간다.
2. 혼자일 때는 명식 창이 열리지 않는다.
3. 둘이 모이면 두 화면 모두에서 소지 창이 열린다.
4. 한쪽만 확정하면 상태 줄에 기다리는 이유가 나오고, 시작 버튼이 꺼져 있다.
5. 확정한 쪽 로비에 동료 일주가 오행 색으로 보인다.
6. 둘 다 확정하면 시작 버튼이 켜진다.
7. "다시 고한다"를 누르면 시작 버튼이 다시 꺼진다.
8. "돌아간다"로 창을 닫은 뒤 "명식을 고하라"로 다시 열 수 있다.
9. 참가자가 나갔다 다시 들어오면 명단이 맞다.
10. 게임에 들어간 뒤 사주 확인 대화가 확정한 명식을 쓴다.

2인 Play 결과 (2026-12-11, AI가 MPPM으로 실행, UGS Relay):
- PASS: 1, 2, 3, 4, 5, 6, 7, 10. 게임 안 `SajuChartValue`가 로비에서 확정한 값과 같았다(호스트 2152793634, 참가자 2684381329). 두 에디터 모두 Error 0.
- FAIL: 8. 명식 창이 페이드로 닫히기 전에 로비를 한 번만 갱신해서, 닫힌 뒤 "명식을 고하라"/"다시 고한다" 버튼이 숨은 채로 남는다. "돌아간다"로 닫으면 다시 열 방법이 없다. 갱신을 직접 불러 주면 다시 열렸다.
- FAIL(화면): 소지 종이가 탄 뒤 입력칸의 선택 영역(주황 반투명 네모)이 남는다. TMP는 `DeactivateInputField()`에 `clearSelection`이 없으면 선택 영역을 그대로 둔다. 포커스를 받을 때 글자 전체가 선택되는 것도 원인이다.
- NOT RUN: 9 (나갔다 다시 들어오기).

수정 (2026-12-11, 개발자 승인 "두 개 다 고쳐"):
- 8번: `SajuSetupView.Hidden`(창이 실제로 꺼질 때, `OnDisable`)에 로비 갱신을 붙였다. 예전 `Cancelled` 연결은 뺐다. 이제 페이드가 끝난 뒤에 버튼이 다시 보인다.
- 네모: 숫자 칸은 포커스 때 전체 선택을 하지 않고(`onFocusSelectAll = false`), 입력을 끌 때 선택 영역도 지운다(`DeactivateInputField(true)`).
- 2인 Play 재확인: NOT RUN.

2인 Play 재확인 (2026-12-11, AI가 MPPM으로 실행, UGS Relay, 두 에디터 Error 0):
- PASS 8: 호스트가 "돌아간다"로 닫으면 창이 사라진 뒤 "명식을 고하라"가 나온다. 참가자가 확정하면 창이 사라진 뒤 "다시 고한다"가 나온다(상대 쪽 변화가 없어도 나옴).
- PASS 9: 참가자가 나가면 호스트 쪽은 명단 1명, 시작 꺼짐, "동행을 기다리는 중 (1/2)"이 된다. 다시 들어오면 새 번호(2)에 확정 없음으로 잡히고(예전 1번과 그 확정은 사라짐) 참가자 창이 다시 저절로 열린다. 호스트는 이미 닫았으므로 버튼만 보인다.
- 네모: 1차 수정(`DeactivateInputField(true)`)은 부족했다. 버튼 클릭으로 칸 선택이 먼저 풀린 상태에서는 TMP가 아무것도 하지 않고 돌아가서(`m_AllowInput` false) 선택 영역이 남는다. 그래서 `ReleaseSelection()`을 함께 부르고, 입력을 끈 동안에는 선택 색을 투명하게 했다(한 프레임 늦게 다시 켜지는 칸 대비). 편집기 미리보기 씬에서 그 상황을 재현해 `m_SelectionStillActive`가 True → False가 되는 것을 확인했다. 실제 화면 재확인: NOT RUN.
