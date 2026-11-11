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
| 메인 | 로컬 | 닉네임(`LocalPlayerProfile.RequestedNickname`로 → DEC-022 로비 확장 지점 사용), 게임 시작 → 로비, **설정** 버튼 → 설정 패널, 종료 | `GameFlowController.BindView` |
| 설정 패널 [2026-11-08 변경] | 로컬 | 메인 화면 위 오버레이(`SettingsPanel`, 메인 패널 자식). 소리 크기(`AudioListener.volume`), 전체 화면, 해상도 드롭다운(`Screen.resolutions`를 가로×세로로 중복 제거, 저장은 가로·세로 값 — 모니터가 바뀌면 가장 큰 것). 바꾸는 즉시 PlayerPrefs 저장 + `Screen.SetResolution(w, h, fullscreen)` 적용. 에디터 Game 뷰에서는 해상도·전체 화면 효과 없음 | `LoadSettings/BuildResolutionOptions/SaveSettings/ApplySettings` |
| 로비 | 호스트 | "방 만들기" → `ISessionService.CreateAsync` → 참가 코드 표시. 접속 수(`NetworkManager.ConnectedClientsIds.Count`) ≥ `MinPlayersToStart`(기본 2)일 때만 "게임 시작" 활성 | `RefreshLobby`, `CanHostStart` |
| 로비 | 참가자 | 코드 입력 → `JoinAsync` → "호스트가 시작하길 기다리는 중" | `RunSession` |
| 시작 | 호스트 | `NetworkSceneManager.LoadScene("LV_Game_Gyeongbokgung", Single)` → 모든 피어가 같이 로드 | `StartGame` |
| 로딩 | 모두 | `SceneEventType.Load`에 로딩 패널 + 무작위 글귀(`DA_LoadingTips`). `LoadEventCompleted`(모든 피어 완료) + `LevelSceneLoader.bIsReady`(아트 씬) + 최소 표시 시간(`MinLoadingSeconds` 1.5s) 뒤에 내리고 InGame | `HandleSceneEvent`, `Update` |
| 스폰 | 호스트 | `LoadEventCompleted`에서 접속자마다 `PlayerPrefab.SpawnAsPlayerObject` (NetworkManager 자동 스폰은 끔 — 로비에서 스폰되는 것 방지). 위치는 기존대로 `NetworkPlayer`가 활성 체크포인트로 | `ServerSpawnMissingPlayers` |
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
| 확정 | "확인"(붉은 낙관) → 도장 찍히는 크기 연출 → `LocalPlayerProfile.ConfirmedSajuChart` + PlayerPrefs `Saju.ConfirmedChart`(8글자 값만, **생년월일은 저장하지 않음**) → 로비. 다음에 "게임 시작"을 누르면 결과 창이 바로 뜨고 "다시 입력"으로 입력 창에 간다 | `OnConfirm`, `TryGetConfirmedChart` |
| 로비 | 제목 아래에 내 일주·일간 오행·주스킬 한 줄 (`LobbySajuText`). **동료의 일주는 로비에서 보이지 않는다** — 플레이어 오브젝트가 레벨 로드 뒤에 스폰돼 로비에는 명식을 실어 보낼 곳이 없다(§6) | `GameFlowController.SetState`, `BuildLobbySummary` |
| 연출 | 열고 닫을 때 CanvasGroup 페이드(`FadeSeconds` 0.5s), 효과음 자리 2개(`OpenClip`·`ConfirmClip`, 비어 있음). 타임스탬프 비교만 쓴다(코루틴 없음, `Time.unscaledTime`) | `SajuSetupView.Update` |

- **데이터**: 색(오방색 토큰 6개 + 오행별 판·글자색)·문구·글자 표기·연도 범위·연출 시간은 `Assets/Data/UI/DA_SajuUi.asset`(`SajuUiData`), 배율 수치는 전투와 같은 `DA_SajuStat`. 문구·색은 에셋만 고치면 된다(런타임 문구는 `Bind`에서 에셋 값으로 다시 채운다. 판 배경·테두리처럼 빌드 때 칠한 색은 메뉴를 다시 실행해야 바뀐다).
- **씬 반영 방식**: 전체 재생성 대신 **메뉴 `ProjectEXO/Flow/Add Saju Panel To Main Menu`** 로 기존 `LV_MainMenu`에 `SajuPanel`과 로비의 한 줄만 넣었다 (`GameFlowSceneBuilder.AddSajuPanelToMainMenu`). 씬은 팀원이 cs:35에서 마지막으로 체크인했고 `Backend`가 Direct(1)로 바뀌어 있어, 전체 재생성으로 그 값과 손댄 UI를 덮지 않기 위해서다. 다시 실행하면 `SajuPanel`만 새로 만든다. 전체 빌더(`Build Game Flow Scenes`)도 같은 함수를 부르므로 처음부터 다시 만들어도 명식 창이 들어간다.
- **임시로 둔 것**: 한지 질감·먹 번짐·비네트는 텍스처·셰이더 없이 단색 판 + 얇은 테두리 + 족자 축 막대로 대신했다. 글꼴은 `KR_Sans SDF` 그대로(동적 아틀라스, 원본 NotoSansKR에 한자 있음 — 테스트가 검사). 입력 필드의 먹선 밑줄은 없다(기본 드롭다운 모양, 선택 색만 청색).
- **검증 (2026-11-11)**: 컴파일 PASS, EditMode 310/310 PASS(신규 `SajuUiData_*` 2개·`MainMenuScene_SajuPanel_IsWired_AndUsesCombatSajuStatAsset`), 편집 모드에서 1920×1080으로 두 화면을 렌더해 배치·글리프 확인(기획안 4-7 명식 → 1.57/1.33/1.02/0.99/0.82, 본명 표시). **Play(버튼·드롭다운 조작, 페이드·도장 연출, 로비 전환, PlayerPrefs 복원) NOT RUN.**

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
- **[2026-11-11] 로비에서 동료 일주 표시 없음:** 로비에는 플레이어 오브젝트가 없다. 넣으려면 로비용 동기화(연결 승인 페이로드·커스텀 메시지·로비 전용 NetworkObject 중 하나)가 새로 필요하다 — 네트워크 구조 결정.
- **[2026-11-11] 인게임 사주 화면(내 탭/동료 탭):** 인벤토리 "우리 사주" 탭은 아직 닉네임·오행·주스킬만 보여 준다. 기획안 9장 구성(배율 5종·8글자·본명)으로 넓히는 작업은 남아 있다 (`NetworkPlayer.TryGetSajuChart`·`GetSkillDamageMultiplier`가 준비돼 있음).
- **[2026-11-11] MPPM 클론과 PlayerPrefs:** 확정 명식은 닉네임처럼 PlayerPrefs에 둔다. 가상 플레이어가 같은 PlayerPrefs를 읽으면 두 창이 같은 명식으로 시작한다(닉네임과 같은 한계) — 2인 테스트 때는 한쪽에서 "다시 입력".
- UGS 프로젝트 연결 전에는 기본 Backend(UGS)로 Host 불가 → Direct로 바꿔 테스트. Relay 경로는 BLOCKED.
- 연결 끊김 처리는 `OnClientStopped` 하나에 의존한다. 참가자 끊김 시 NGO가 클라이언트를 자동 Shutdown해 이 콜백을 부르는지는 Play 체크리스트 5번에서 확인 필요. UGS 세션 종료 지연은 미검증.
- `LevelEndTrigger`의 `FinalBoss`가 TrainingBoss라 지금은 첫 적을 잡으면 끝난다. 최종 보스 배치 시 교체 필요(기획 결정).
- 되돌아온 메인 씬의 중복 NetworkManager/GameFlow는 `SetActive(false)` 후 `Destroy`한다(한 프레임 중복 표시 방지, 2026-11-08 변경).
- `LV_Game_*` 단독 Play 불가(의도). `CombatDebugHud`(우상단 디버그)는 정식 씬에서 뺐다.
- 진행 중 재접속(호스트 스폰 + 참가자 화면 전환), 로딩 글귀 교체·시네마틱 재생·엔딩 문구는 모두 Play NOT RUN.
