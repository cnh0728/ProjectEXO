---
id: DESIGN-NET-002
area: networking
type: feature
status: verified (1인 스모크 PASS, 2인 Multiplayer Play Mode PASS — 개발자 수행)
owner: unassigned
related_code:
  - Assets/Scripts/Session/ISessionService.cs
  - Assets/Scripts/Session/DirectSessionService.cs
  - Assets/Scripts/Session/UgsSessionService.cs
  - Assets/Scripts/Networking/NetworkSessionGate.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/NetworkSpikeBootstrap.cs
  - Assets/Scripts/Gameplay/Player/PlayerMotor.cs
  - Assets/Scripts/Gameplay/Player/PlayerInputReader.cs
  - Assets/Scripts/Gameplay/Player/PlayerAnimatorDriver.cs
  - Assets/Scripts/Gameplay/Camera/ThirdPersonFollowCamera.cs
  - Assets/Prefabs/PF_Player.prefab
  - Assets/Scenes/LV_NetSpike.unity
  - Assets/Animation/Player/AC_Player.controller
  - Assets/Scripts/Gameplay/LevelSceneLoader.cs
  - Assets/Scenes/LV_DEV_Gyeongbokgung.unity
  - Assets/Tests/EditMode/LevelSceneLoaderDataTests.cs
related_decisions: [DEC-001, DEC-005, DEC-008, DEC-049]
last_verified: 2026-10-30
read_when:
  - "세션 생성·참가, 플레이어 스폰, 이동·애니메이션 동기화 코드를 수정할 때"
  - "스파이크 씬(LV_NetSpike)으로 2인 테스트를 할 때"
  - "Steam 전환을 위해 세션 구현을 바꿀 때"
---

# 네트워크 스파이크: 2인 세션 + 이동·애니메이션 동기화

## 1. 목적
개발자 첫 목표 "구조 → 2인 세션 → 두 플레이어가 서로 움직이고 애니메이션이 보이며 동기화되는 것"의 최소 경로를 구현한다. 전투는 포함하지 않는다. 리깅 모델은 없으므로 캡슐 + 절차적 클립으로 애니메이션 동기화를 눈으로 확인한다(DEC-008 ⑥).

## 2. 구조와 책임
```
Session (ProjectEXO.Session)            Networking (ProjectEXO.Networking)       Gameplay (ProjectEXO.Gameplay)
 ISessionService ─┬─ DirectSessionService   NetworkSpikeBootstrap (IMGUI, 서비스 선택)   PlayerMotor (CharacterController 이동)
                  └─ UgsSessionService      NetworkSessionGate (2명 모였는가, 호스트 소유)  PlayerInputReader (Input System, 소유자만)
                                            NetworkPlayer (소유자 Tick, 원격은 보간만)      PlayerAnimatorDriver (Speed/bIsGrounded)
                                                                                           ThirdPersonFollowCamera
```
의존 방향: Networking → Session, Gameplay, Core. Session·Gameplay는 서로를 모르고 Networking도 모른다 (EditMode 테스트 `AssemblyLayoutTests`가 강제).

| 책임 | 구현 | 근거 |
|---|---|---|
| 방 생성→초대코드, 코드로 참가, 나가기 | `ISessionService` (`CreateAsync`, `JoinAsync`, `LeaveAsync`, `State`, `JoinCode`) | DEC-001, DEC-005 (Steam 전환 시 구현만 교체) |
| 출시 경로 | `UgsSessionService`: `SessionOptions{MaxPlayers=2, IsPrivate=true}.WithRelayNetwork()` → `MultiplayerService.Instance.CreateSessionAsync` / `JoinSessionByCodeAsync`. NGO가 있으면 패키지가 NetworkManager를 자동으로 호스트/클라이언트로 시작한다 | 설치 패키지 소스 `GameObjectsNetcodeNetworkHandler` 확인 |
| 로컬 검증 경로 | `DirectSessionService`: UnityTransport `127.0.0.1:7777`, `StartHost`/`StartClient`. 코드는 `LOCAL` 고정 | UGS 프로젝트 연결 없이 Multiplayer Play Mode로 검증하기 위함 |
| 2명일 때만 시작 | `NetworkSessionGate`(씬 배치 NetworkObject): 호스트가 `NetworkManager.ConnectedClientsIds.Count`를 NetworkVariable로 알림. `bIsStarted = Count >= 2`. 디버그용 `bAllowSoloForDebug`(기본 꺼짐) | DEC-001. 세션 인원 대신 NGO 연결 수를 쓰는 이유는 §4 |
| 이동 권한 | NetworkTransform `AuthorityMode = Owner`, Interpolate on, Scale·RotX/Z 동기화 끔 | Networking/README §4 #2 (소유자 권한). NGO 2.13.3 필드명 리플렉션으로 확인 |
| 애니메이션 권한 | NetworkAnimator `AuthorityMode = Owner`. 파라미터 `Speed`(0..1 정규화), `bIsGrounded`만 사용, 트리거 없음 | 트리거는 `NetworkAnimator.SetTrigger`로만 동기화되어 Gameplay가 NGO를 알아야 하므로 피함 |
| 입력 | 템플릿 `InputSystem_Actions` Player 맵(Move/Look/Jump/Sprint). 인스턴스별 복제, 소유자만 Enable | DEC-008 ⑥, `activeInputHandler=1` |
| 스폰 위치 | 소유자가 `OwnerClientId × 2.5m`로 Teleport (`PlayerMotor.Teleport` + `NetworkTransform.Teleport`) | 임시. 스폰 포인트 시스템은 추후 |
| 식별 | 호스트 파랑 / 접속자 주황 (MaterialPropertyBlock, OwnerClientId 기반이라 동기화 불필요) | 스파이크 가시성 |

## 3. 에셋
| 에셋 | 내용 |
|---|---|
| `Assets/Prefabs/PF_Player.prefab` | CharacterController(h2 r0.4) · Animator(AC_Player) · NetworkObject · NetworkTransform(Owner) · NetworkAnimator(Owner) · PlayerMotor · PlayerInputReader · PlayerAnimatorDriver · NetworkPlayer. 자식 `Visual`(캡슐, 콜라이더 제거) + `FacingMarker`(전방 큐브) |
| `Assets/Animation/Player/AC_Player.controller` | 상태 Idle / Run / Airborne. Idle→Run `Speed>0.1`, Run→Idle `Speed<0.1`, Any→Airborne `!bIsGrounded`, Airborne→Idle/Run `bIsGrounded` |
| `Assets/Animation/Player/A_Player_{Idle,Run,Airborne}.anim` | `Visual` 트랜스폼 커브(호흡 스케일 / 0.4s 바운스+12° 기울임 / 세로 스트레치). 리깅 모델이 오면 클립만 교체 |
| `Assets/Scenes/LV_NetSpike.unity` | Main Camera(+ThirdPersonFollowCamera), Directional Light, Ground(60×60), ReferenceBlocks, NetworkManager(UnityTransport, PlayerPrefab=PF_Player), NetworkSessionGate, NetSpikeBootstrap(Backend=Direct). 빌드 설정 index 0에 추가(기존 SampleScene은 index 1) |

생성 방식: Unity MCP `execute_code`로 에디터 안에서 만들었다. 에디터 스크립트는 저장소에 넣지 않았다. 활성 씬 `_Test/SwordTest`에 저장되지 않은 변경이 있어 새 씬은 Additive로 만들고 저장 후 닫았다(SwordTest는 그대로).

### 3.1 개발자용 실제 레벨 씬 `LV_DEV_Gyeongbokgung` (2026-11-07 추가, 같은 날 Additive 구조로 변경 — DEC-049)
개발자 지시: 실제로 쓸 레벨 `LV_ART_Gyeongbokgung`에서 개발 테스트를 한다. 처음에는 아트 씬 복사본에 테스트 세팅을 옮겼으나, 같은 날 개발자 지시("대안 적용")로 **시스템 씬 + 아트 씬 Additive** 구조로 바꿨다. **아트 씬 파일은 한 번도 수정하지 않았다.**

```
LV_DEV_Gyeongbokgung (시스템 씬, 빌드 index 2)            LV_ART_Gyeongbokgung (아트 씬, 빌드 index 3, 아트 담당 소유)
 LevelSceneLoader ──Awake: LoadSceneAsync(Additive)──▶    BO_Gyeongbokgung(콜라이더 170) · LT_Z01 · TempWalls · HorizonGround
   로드 완료 → 아트 씬 활성 · 아트 Camera/AudioListener 끔    Main Camera(미리보기, 런타임에 꺼짐) · RenderSettings(안개·앰비언트·스카이박스)
 NetSpikeBootstrap(LevelLoader 참조) ── bIsReady 전 Host/Join 막음, OnServerStarted → ClientSynchronizationMode = Additive
 Main Camera(+ThirdPersonFollowCamera, URP 후처리) · NetworkManager · Gate · PartyRespawnManager · 체크포인트 2 · PF_Enemy · 아이템 5 · HUD 2 · EventSystem · InventoryCanvas
```

| 항목 | 내용 |
|---|---|
| 시스템 씬 | `Assets/Scenes/LV_DEV_Gyeongbokgung.unity` (GUID `ecae6852110ce8f4f82bde524fd85558`). 아트 오브젝트 4개 루트 제거, 라이팅 데이터·설정 참조 비움(아트 씬 것을 쓰지 않으면 이중 로드 위험). 루트 18개 |
| `LV_NetSpike`에서 옮긴 루트 16개 | NetworkManager, NetworkSessionGate, NetSpikeBootstrap, PartyRespawnManager, Checkpoint_0_Start, Checkpoint_1_AfterMiniBoss, PF_Enemy, Item_Currency_1~3, Item_Potion_1, Item_Bow_1, CombatHud, CombatDebugHud, EventSystem, InventoryCanvas. 에디터 복사·붙여넣기로 옮겨 프리팹 연결과 오브젝트 간 참조 230개가 새 씬 오브젝트로 다시 연결됨(원본과 1:1 비교, 차이는 런타임 CanvasScaler가 정하는 InventoryCanvas 스케일뿐). NetSpike의 Ground·ReferenceBlocks·Directional Light·Main Camera는 옮기지 않음 |
| 카메라 | 시스템 씬 `Main Camera` + `ThirdPersonFollowCamera`(`Data=DA_PlayerCamera`). [2026-11-07 변경] 아트 카메라 사본은 시작 위치가 (0, 31, −16)·55° 내려다보기라 스폰 전 화면이 탑뷰였다 → 개발자가 새 카메라로 교체(시작 (0, 3, −6)·15°), AI가 렌더 설정(URP 후처리·AA·그림자·볼륨 마스크, Far 2000)을 아트 카메라와 맞춤. FOV는 런타임에 데이터가 덮어쓴다. **아트 씬의 미리보기 카메라는 지우지 않는다**(로더가 런타임에 끔) |
| 높이 보정 | 아트 바닥이 y=0이 아니라서(어도 0.15, 시작 받침 `CP01` 0.30) x·z는 그대로, y만 "바닥 + NetSpike 때 높이": Checkpoint_0 0.35, Checkpoint_1 0.20, PF_Enemy 0.20, 아이템 0.65~0.85 |
| `LevelSceneLoader` | `Assets/Scripts/Gameplay/LevelSceneLoader.cs`. `AdditiveScenes[]`(SceneAsset 직접 참조 + OnValidate가 채우는 경로), `ActiveSceneIndex`(조명 출처, -1이면 안 바꿈), `bDisableCamerasInLoadedScenes`. 에디터에서 이미 열린 씬은 다시 로드하지 않는다. `[DefaultExecutionOrder(-1000)]`. [2026-11-07 변경] ① Awake 시점에 씬이 계층에 있으나 아직 로드 중이면(멀티 씬으로 Play 진입) 다시 로드하지 않고 기다린다 ② 같은 씬이 두 벌 로드되면 나중 것을 내린다 ③ 준비 뒤에도 그 씬이 다시 로드되면 카메라를 끈다 — 아트 씬 중복 로드로 끄지 못한 미리보기 카메라(탑뷰)가 화면을 덮는 경우 방지 |
| 에디터 자동 열기 | 같은 파일의 `LevelSceneLoaderEditorHook`(`#if UNITY_EDITOR`, `EditorSceneManager.sceneOpened`). 시스템 씬을 열면 아트 씬을 Additive로 연다. **활성 씬은 시스템 씬 유지** — 아트 씬이 활성이면 새로 만든 오브젝트가 아트 씬에 들어가기 때문. 그래서 에디터 Scene 뷰의 안개·앰비언트 미리보기는 시스템 씬 기본값이다(Play에서는 아트 씬이 활성) |
| NGO | 로더가 있으면 `NetworkSpikeBootstrap.HandleServerStarted`가 `SetClientSynchronizationMode(Additive)`. 접속 클라이언트는 이미 연 두 씬을 다시 로드하지 않고 넘어간다(`DefaultSceneManagerHandler.ClientShouldPassThrough`). UGS 경로도 `OnServerStarted`를 타므로 같다. 로더가 없는 `LV_NetSpike`는 기존 Single 그대로 |
| NetworkObject | 씬 배치 8개 `GlobalObjectIdHash` 0 아님·중복 없음, 구조 변경 전후 값 동일 |
| 빌드 설정 | index 2 `LV_DEV_Gyeongbokgung`, index 3 `LV_ART_Gyeongbokgung` 추가 (기존 0·1 그대로) |
| 검증 테스트 | `Assets/Tests/EditMode/LevelSceneLoaderDataTests.cs`: 씬 YAML에서 `AdditiveScenes` 항목을 읽어 SceneAsset GUID ↔ ScenePath 일치, 대상·소유 씬이 빌드 설정에 켜져 있는지 확인 |

주의:
- 런타임에 스폰되는 오브젝트(플레이어·이펙트 등)는 활성 씬인 **아트 씬 소속**이 된다. 씬 배치 오브젝트는 시스템 씬 소속.
- 아트 씬과 시스템 씬을 둘 다 연 상태에서 Ctrl+S는 **수정된 씬을 모두** 저장한다. 아트 씬을 실수로 건드리면 같이 저장되니 아트 씬 변경은 Pending Changes에서 확인한다.
- `NetworkSessionGate.bAllowSoloForDebug = 1`(혼자서도 움직임)로 **체크인한다** (2026-11-07 개발자 결정: DEV 씬은 개발 테스트 전용). 2명 규칙 확인은 이 값을 0으로 바꾸거나 `LV_NetSpike`(0으로 체크인됨)에서 한다. '커밋 금지'는 `LV_NetSpike`에만 해당한다.
- `Checkpoint_1_AfterMiniBoss`는 테스트 편의상 시작점 근처(z=12). 아트 씬 레벨 마커 `CP02`(-106.5, 0.15, 158.6)·`CP03`·`BossSpawn_MB1/MB2/Final`로 옮길지 결정 필요.
- 아트 씬에 나중에 NetworkObject가 생겨도 Additive 동기화라 NGO가 처리하지만, 그 경우 아트 씬도 GlobalObjectIdHash 확정(재저장)이 필요하다.
- 처음 구조(복사본)의 문제였던 "아트 수정 미반영·라이트맵 어긋남"은 이 구조로 해소.

### 3.2 [2026-11-14 변경, DEC-065] LV_DEV = 개발용 부트스트랩 + LV_Game Additive
§3.1의 "LV_DEV가 게임플레이 오브젝트를 직접 갖는" 구성은 이 절로 대체한다.

| 씬 | 내용 | 부르는 씬 |
|---|---|---|
| `LV_DEV_Gyeongbokgung` | NetworkManager, NetSpikeBootstrap(1인 허용 켬), CombatDebugHud, EventSystem, LevelSceneLoader | LV_Game |
| `LV_Game_Gyeongbokgung` | 게이트(2인 규칙), 부활 관리자, 체크포인트, HUD, Main Camera, 훈련 보스, 아이템, 금군 17마리, BowFocusPoint, NavMeshSurface, LevelEndTrigger, LevelSceneLoader | LV_ART |
| `LV_ART_Gyeongbokgung` | 아트 (아트 담당 소유, 수정하지 않음) | — |

- **게임플레이 오브젝트는 LV_Game에만 둔다.** 에디터에서 LV_DEV를 열면 LV_Game·LV_ART가 함께 열리지만 활성 씬은 LV_DEV다 → 새로 만든 오브젝트는 Hierarchy에서 LV_Game으로 옮긴다. `LevelSceneLoaderDataTests.DevScene_LoadsOnlyGameScene_AndHasNoGameplayDuplicates`가 LV_DEV에 게이트·부활 관리자·체크포인트·HUD·카메라·프리팹 인스턴스가 생기면 실패한다.
- 로더 준비: LV_DEV 로더가 LV_Game을 로드 → LV_Game의 로더가 Awake에서 아트 씬을 로드. Host/Join은 `LevelSceneLoader.bAllReady`(모든 로더 준비)일 때 열린다.
- 1인 테스트: NetSpikeBootstrap의 `bAllowSoloForDebug`가 LV_Game 게이트에 `SetAllowSoloForDebug(true)`를 런타임에 건다. LV_Game 파일의 게이트 값은 0 그대로.
- 달라진 점: LV_DEV에만 있던 값은 없어졌다 — **시작 체크포인트 위치(LV_DEV는 (-107, 3, 57) 경회루 쪽, LV_Game은 (0, 0, 0))**. 개발 씬에서도 이제 LV_Game 위치에서 시작한다.
- `ProjectEXO/Flow/Build Game Flow Scenes`는 더 이상 LV_Game을 만들지 않는다(메인 메뉴·빌드 목록만).
- MPPM: 씬이 바뀌었으므로 Player 2를 껐다 켠다.
- 검증: 컴파일 Error 0, EditMode 379/379 PASS (2026-11-14). **Play 1인 PASS (2026-11-14, 개발자 승인 1회, AI 실행)** — 에디터에 LV_DEV만 연 상태(LV_Game·LV_ART는 런타임 로드)에서:

| 항목 | 관찰 | 판정 |
|---|---|---|
| 씬 로드 | 3개(LV_DEV·LV_Game·LV_ART, 아트 씬 1벌), 활성 씬 = LV_ART, `두 번 로드` 경고 없음, `bAllReady` true | PASS |
| 카메라·게이트 | 켜진 카메라 1개(LV_Game의 Main Camera), AudioListener 1개, 게이트 1개(LV_Game), 로더 2개 | PASS |
| 1인 시작 | MPPM AutoHost 태그로 호스트 시작, 게이트 `Started: True` (1/2명), 플레이어 스폰 (0, 0.2, 0) | PASS |
| 금군 17마리 | 전부 스폰·Patrol·이동 중, 전부 NavMesh 위(삼각형 6,992개 로드됨), 훈련 보스 Normal | PASS |
| 감지·추적 (Z04 B M4) | 8.2m에서 Alert 0.8초 → 3.5m/s로 추적 → 1.3m 앞 정지 | PASS |
| 동시 절 | Time 135에 16마리 Bowing, 16마리 모두 근정전 기준점 방향(오차 5° 미만). 전투 중이던 1마리는 불참 | PASS |
| 콘솔 Error / 종료 후 씬 더티 | 0건 / 없음 | PASS |

  NOT RUN(1인): 에디터에 세 씬을 모두 연 채 Play하는 경로(클론은 이 경로로 진입해 정상 — 아래 2인), 화면 표시(HP 바·카메라 화면), NavMesh 우회가 필요한 긴 추적(내부 문·월대 계단), 정식 흐름. 남은 체크리스트 — ① 세 씬을 연 채 Play해도 씬 3개·경고 없음 ② 2인(MPPM): 클론이 LV_Game의 게이트·적·아이템을 정상 동기화, 금군 상태·HP 바가 양쪽에서 같음 ③ 정식 흐름(메인 → 로비 → LV_Game)은 이전과 같음.

**Play 2인 (MPPM, 2026-11-14, 개발자 승인 1회, AI 실행)** — Player 2를 새로 띄운 뒤(씬 변경 반영) 진입. 클론 에디터는 MCP에 연결돼 있지 않아 **호스트 조회 + 클론 로그 파일**(`Library/VP/mppm*/Logs/Editor.log`)로 확인했다.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 접속 | 호스트: 접속 2명, 게이트 `Started: True` (2/2), 플레이어 2명 스폰(소유자 0·1) | PASS |
| 호스트 오브젝트 | 씬 3개, 적 18마리(금군 17 + 훈련 보스) 전부 스폰, 콘솔 Error 0 | PASS |
| 클론 동기화 | 클론 로그에 Error·예외·Netcode 경고 없음. `[CombatHud]` 로컬 플레이어·동료 바인딩, LV_Game의 씬 배치 NetworkObject(`CheckpointSaveService`)로 호스트 RPC 수신 → Additive로 붙인 LV_Game의 NetworkObject가 클론에서 동기화됨 | PASS (간접) |
| 클론의 금군 상태·HP 바·화면 | 클론을 직접 조회·관찰하지 못함 | NOT RUN |

**발견·수정: LV_Game 카메라에 피격 연출이 없었다.** 호스트·클론 양쪽에 `NetworkPlayer: no HitFeedback in scene` 경고. 원인: 체크인된 LV_Game(2026-11-08에 LV_DEV에서 복사)의 Main Camera에는 `HitFeedback`·전용 `Volume`이 없고, 다음 날(DEC-056) LV_DEV 카메라에만 추가됐다 — 즉 **정식 흐름에서는 전환 전부터 피격 셰이크·비네팅이 나오지 않았고**, 전환으로 LV_DEV 카메라를 지우면서 개발 씬에서도 드러났다. LV_Game 카메라에 LV_DEV와 같은 값으로 `Volume`(전역, 우선순위 100, 가중치 0, `VP_HitFeedback`)과 `HitFeedback`(`DA_HitFeedback`, 추적 카메라·Volume 연결)을 추가했다. 테스트가 LV_Game에 두 컴포넌트가 있는지 검사한다. LV_DEV와 LV_Game의 나머지 컴포넌트 구성은 비교해 차이가 없음을 확인했다. **추가 후 Play로 경고가 사라졌는지는 NOT RUN.**

## 4. 설계 근거·주의
- **인원 수의 출처는 NGO 연결 수다.** UGS 세션 참가와 NGO 접속 완료 사이에 시차가 있고, Direct 모드에는 세션 인원 개념이 없다. 따라서 `ISessionService`에는 인원 수를 두지 않고 `NetworkSessionGate`가 단일 출처다 (인계 문서 §5 "인원 수 조회"의 위치 변경).
- **소유자 권한의 비용:** 접속자 이동은 즉시 반응하지만 호스트가 접속자 위치를 검증하지 않는다. 협동 PvE라 수용 (Networking/README §4).
- **이탈 시:** 한 명이 나가면 `bIsStarted`가 false가 되어 둘 다 이동이 멈춘다. 접속자 이탈 정책(일시 정지 vs 방 종료)은 미확정이므로 결정 후 바꾼다.
- **세 번째 접속:** UGS는 `MaxPlayers=2`로 막힌다. Direct 모드는 막지 않는다(검증 전용).
- **커서:** 우클릭 잠금(카메라 회전), Esc 해제. IMGUI 디버그 패널과 충돌을 피하기 위한 임시 처리.
- **GlobalObjectIdHash:** 스크립트로 새 씬을 만들면 첫 저장 때 해시가 0이다. 다시 열어 저장해 해시를 채웠다. 프리팹은 재임포트 시 NGO 포스트프로세서가 최종 해시를 만든다.

## 5. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 (Session·Networking·Gameplay 추가 후) | PASS | 콘솔 Error 0, `Library/ScriptAssemblies`에 7개 ProjectEXO dll |
| EditMode `AssemblyLayoutTests` 6개 (의존 방향 가드 포함) | PASS 6/6 | `run_tests` → `get_test_job` |
| 프리팹 직렬화 참조 (Motor/InputReader/AnimatorDriver/TargetAnimator/ActionsTemplate/TintRenderers, AuthorityMode=1) | PASS | `PF_Player.prefab` YAML 확인 |
| 씬 직렬화 참조 (PlayerPrefab, NetworkTransport, Bootstrap.Manager) | PASS | `LV_NetSpike.unity` YAML 확인 |
| Play Mode 1인 호스트 스모크 (2026-10-30, 개발자 승인 후 Unity MCP로 실행) | PASS | `LV_NetSpike`에서 `DirectSessionService.CreateAsync` → `Hosting`, NetworkManager `IsHost`, `PF_Player` 1개가 (0, 0.05, 0)에 소유자로 스폰, 입력 Enable, AC_Player Idle, NetworkTransform/NetworkAnimator `AuthorityMode=Owner`, 카메라 타깃 설정. 게이트 `1/2, Started=False`(런타임에서 `bAllowSoloForDebug` 토글 시 True↔False 전환 확인, 씬에는 저장 안 함). 모터 직접 Tick: 걷기 4.0 m/s·달리기 7.0 m/s·yaw 90° 회전·점프 상승·`Speed` 파라미터 0→0.97 상승, 게이트 닫힘 상태에서 0으로 감쇠. `LeaveAsync` → `None`, NetworkManager 종료, 플레이어·게이트 디스폰, 카메라 해제, 커서 해제. 같은 Play 세션에서 재호스트 → 재스폰 PASS. 전 구간 콘솔 Error 0, 종료 후 씬 더티 없음 |
| Multiplayer Play Mode 2인 (Direct) | PASS (개발자 수행, 2026-10-30) | 개발자 보고: Host·Join 정상, 한쪽이 움직이면 반대편 화면에서도 정상 동작 확인. 애니메이션 상태별 세부 확인과 Leave/재접속(§6 5~6번)은 별도 보고 없음 |
| UGS Relay 경로 | BLOCKED | UGS 프로젝트 미연결 |
| [2026-11-07] DEV 씬 Additive 구조: 컴파일 | PASS | 콘솔 Error 0 (`LevelSceneLoader` 추가·`NetworkSpikeBootstrap` 변경 후) |
| [2026-11-07] DEV 씬 직렬화 참조·NetworkObject 해시 | PASS | 누락 스크립트 0·누락 참조 0, 해시 8개 0 아님·중복 없음·변경 전후 동일. `Bootstrap.LevelLoader`·`AdditiveScenes[0]` YAML 확인 |
| [2026-11-07] 에디터 자동 열기 | PASS | DEV 씬을 Single로 열자 아트 씬이 Additive로 함께 열리고 활성 씬은 DEV, 두 씬 모두 더티 아님 |
| [2026-11-07] EditMode 전체 (신규 `LevelSceneLoaderDataTests` 2개 포함) | PASS 199/199 | `run_tests` → `get_test_job`, 건너뜀 0 |
| [2026-11-07] DEV 씬 Play 1인 (개발자 승인 후 AI 실행, DEV+ART 멀티 씬 상태로 진입) | PASS | 아트 씬 1벌만 로드·활성 씬 = 아트, 아트 Main Camera·AudioListener 꺼짐, `Camera.main` = DEV 팔로우 카메라, Host(자동) 후 플레이어가 `CP01`(y 0.30) 위 (0, 0.35, 0)에 스폰(아트 씬 소속), 카메라가 플레이어 뒤 4.83 m·위 2.89 m·피치 15°로 추적(3인칭), `ClientSynchronizationMode = Additive`, 콘솔 Error 0, 종료 후 씬 더티 없음. 조명·안개 육안 확인은 NOT RUN |
| [2026-11-07] DEV 씬 MPPM 2인 | NOT RUN | 개발자 테스트 대기 — §6.1 4~5번 |

## 6. 개발자 테스트 체크리스트 (Multiplayer Play Mode, Direct)
1. `Window → Multiplayer → Multiplayer Play Mode`에서 **Player 2** 활성화 (첫 활성화는 가상 프로젝트 생성으로 1~3분 소요).
2. `Assets/Scenes/LV_NetSpike.unity`를 열고 Play. 메인 에디터 좌상단 패널에서 **Host** 클릭 → `State: Hosting`, `Players: 1/2  Started: False`, 파란 캡슐이 보이고 **움직이지 않아야 함**(2명 규칙).
3. Player 2 창에서 **Join** 클릭(코드 무시) → 양쪽 `Players: 2/2  Started: True`. 주황 캡슐이 x=2.5m에 스폰.
4. 각 창에서 WASD/Shift/Space, 우클릭 후 마우스로 카메라 회전. 확인할 것: 상대 캡슐의 위치·회전이 따라오는가, 달릴 때 바운스·기울임(Run), 점프 시 세로 스트레치(Airborne)가 **상대 화면에서도** 보이는가, 멈추면 Idle 호흡으로 돌아오는가.
5. Player 2에서 **Leave** → 호스트 화면 `Players: 1/2  Started: False`, 호스트 이동 정지. 다시 Join → 재개.
6. 호스트에서 Leave → Player 2가 `State: None`으로 돌아오는가.
7. 이상 시 콘솔 Error를 알려 주면 된다. 혼자 테스트하려면 `NetworkSessionGate`의 `bAllowSoloForDebug`를 켠다(`LV_NetSpike`에서는 커밋 금지. [2026-11-07] 로컬에서 켠 `LV_NetSpike` 변경은 `hidden_changes.conf`로 숨겨 둠. `LV_DEV_Gyeongbokgung`은 1로 체크인).

### 6.1 경복궁 DEV 씬 체크리스트 (2026-11-07 추가, DEC-049)
1. `Assets/Scenes/LV_DEV_Gyeongbokgung.unity`를 연다 → 아트 씬이 자동으로 함께 열리는가(Hierarchy에 두 씬).
2. Play → 좌상단 패널이 잠깐 `Level loading...` 뒤 Host 버튼 활성. Hierarchy에서 **아트 씬이 활성(굵은 글씨)**, 안개·달빛·스카이박스가 아트 씬과 같은가. Game 뷰가 플레이 카메라(아트 미리보기 카메라 아님)인가, AudioListener 2개 경고가 없는가.
3. Host → 플레이어가 시작 받침(`CP01`) 위에 서는가(떨어지거나 끼지 않음). 적(z=8)·아이템이 바닥 위에 있는가. `bAllowSoloForDebug=1`이라 혼자서도 움직인다.
4. MPPM Player 2 Join → Player 2 화면에서 경복궁이 **한 번만** 보이는가(중복 로드 없음), 적·아이템·체크포인트가 양쪽에서 같은 위치인가, 콘솔에 NGO 씬 동기화 Error가 없는가.
5. Player 2 Leave → 다시 Join → 정상 재접속.
6. DEV 씬만 열지 않고 아트 씬을 연 상태에서 DEV 씬을 Additive로 추가해 Play해도 같은 결과인가(이미 열린 씬은 다시 로드하지 않음).

UGS 경로 테스트: Project Settings → Services에서 프로젝트 연결 후 `NetSpikeBootstrap.Backend = UnityGamingServices`로 바꾸고 같은 절차. Host 시 6자리 코드가 표시되며 Player 2는 코드로 Join.

## 7. 미해결·다음 단계
- UGS 프로젝트 연결 (개발자 계정 작업) → Relay 경로 실측.
- 접속자/호스트 이탈 정책 확정 (Networking/README §6).
- 리깅 모델·실제 클립으로 교체 (프리팹 `Visual` 자식 교체 + AC_Player 클립 교체).
- 정식 UI로 IMGUI 패널 대체, 스폰 포인트, 이름표.
- Look 입력의 게임패드 스틱은 시간 보정이 없다(마우스 델타 기준).

## 변경 이력
- 2026-11-14: §3.2 추가 — LV_DEV를 개발용 부트스트랩 + LV_Game Additive로 전환 (DEC-065). 1인 Play PASS, 2인(MPPM) 접속·동기화 PASS(클론은 로그로 간접 확인). LV_Game 카메라에 피격 연출 복원.
- 2026-11-07 (3차): Play 시 탑뷰 문제 — 개발자가 지운 아트 씬 Main Camera를 롤백(`cm undo`, 아트 씬 서버 버전 그대로), DEV 카메라 렌더 설정을 아트 카메라와 맞춤, `LevelSceneLoader` 중복 로드 방지·재로드 시 카메라 끄기. (cs:27의 DEV 씬에는 Main Camera가 빠져 있었고 개발자가 새로 추가함.)
- 2026-11-07 (2차, DEC-049): 개발자 지시("대안 적용") + 4문항 선택으로 DEV 씬을 **시스템 씬 + 아트 씬 Additive**로 변경. `LevelSceneLoader`(+에디터 자동 열기), `NetworkSpikeBootstrap` 레벨 대기·Additive 동기화, DEV 씬 아트 루트 4개·라이팅 참조 제거, 빌드 index 3 아트 씬 추가, `LevelSceneLoaderDataTests`. 컴파일·참조·EditMode 199/199 PASS, Play NOT RUN.
- 2026-11-07: 개발자 지시로 `LV_ART_Gyeongbokgung` 복사본 `LV_DEV_Gyeongbokgung` 생성, NetSpike 테스트 세팅 16개 루트 이식, 빌드 설정 index 2 추가 (§3.1). 컴파일 Error 0·직렬화 참조 누락 0 확인, Play Mode NOT RUN.
- 2026-10-30 (3차): 개발자가 Multiplayer Play Mode 2인 테스트 수행, PASS 보고. 상태를 verified로 변경. UVCS Checkin.
- 2026-10-30 (2차): 개발자 승인 후 Play Mode 1인 호스트 스모크 실행·기록(§5). 2인 MPPM·UGS는 여전히 NOT RUN/BLOCKED.
- 2026-10-30: 초기 작성. Session/Networking asmdef, 세션 추상화 2구현, 게이트, 소유자 권한 이동·애니메이션, 프리팹·씬·클립 생성, 검증 기록.
