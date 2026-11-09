---
id: DESIGN-UI-002
area: ui, networking
type: feature
status: implemented (컴파일·EditMode PASS, Play·2인 NOT RUN)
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
- UGS 프로젝트 연결 전에는 기본 Backend(UGS)로 Host 불가 → Direct로 바꿔 테스트. Relay 경로는 BLOCKED.
- 연결 끊김 처리는 `OnClientStopped` 하나에 의존한다. 참가자 끊김 시 NGO가 클라이언트를 자동 Shutdown해 이 콜백을 부르는지는 Play 체크리스트 5번에서 확인 필요. UGS 세션 종료 지연은 미검증.
- `LevelEndTrigger`의 `FinalBoss`가 TrainingBoss라 지금은 첫 적을 잡으면 끝난다. 최종 보스 배치 시 교체 필요(기획 결정).
- 되돌아온 메인 씬의 중복 NetworkManager/GameFlow는 `SetActive(false)` 후 `Destroy`한다(한 프레임 중복 표시 방지, 2026-11-08 변경).
- `LV_Game_*` 단독 Play 불가(의도). `CombatDebugHud`(우상단 디버그)는 정식 씬에서 뺐다.
- 진행 중 재접속(호스트 스폰 + 참가자 화면 전환), 로딩 글귀 교체·시네마틱 재생·엔딩 문구는 모두 Play NOT RUN.
