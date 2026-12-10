---
id: DESIGN-UI-001
area: ui
type: design-rationale
status: implemented
owner: unassigned
related_code:
  - Assets/Scripts/Networking/Hud/CombatHud.cs
  - Assets/Scripts/Networking/Hud/HudGauge.cs
  - Assets/Scripts/Networking/Hud/HudWidgets.cs
  - Assets/Scripts/Networking/Hud/EnemyHealthBarLayer.cs
  - Assets/Scripts/Networking/Hud/WorldNameplate.cs
  - Assets/Scripts/Networking/NetworkEnemy.cs
  - Assets/Scripts/Networking/NetworkSpikeBootstrap.cs
  - Assets/Scripts/Networking/ProjectEXO.Networking.asmdef
  - Assets/Scenes/LV_NetSpike.unity
related_decisions: [DEC-021, DEC-022, DEC-058]
last_verified: 2026-11-02
read_when:
  - "전투 HUD(플레이어·동료·적 게이지)를 수정하거나 보스 HUD·장비·스킬 UI를 추가할 때"
  - "HUD가 읽는 데이터(HP·기력·적 HP)의 출처나 동기화 방식을 바꿀 때"
---

# 1차 필수 전투 HUD

> [2026-12-06, DEC-160] UI 명세서 2단계로 배치·게이지 규칙이 바뀌었다. 현재 사실은 `HUD_Spec.md`가 우선한다.

## 1. 목적
2인 협동 전투에 최소한의 정식 HUD를 둔다: 좌상단 내 닉네임·HP·기력, 그 아래 동료 닉네임·HP(사망 표시), 일반 적 머리 위 HP 바, 동료 머리 위 닉네임 이름표(2026-11-02 추가, DEC-022). 기존 임시 디버그 HUD(`CombatDebugHud`, 우상단 IMGUI)가 쓰는 **실제 게임 데이터만** 읽고, 전투·네트워크 로직은 바꾸지 않는다. 보스 HUD·장비 UI·스킬 UI는 범위 밖이다.

## 2. 변경 전 동작
- HUD는 `CombatDebugHud`(IMGUI, 1초마다 `FindObjectsByType<NetworkEnemy>`)와 `NetworkSpikeBootstrap`(IMGUI, 좌상단 340×300 세션 패널)뿐이었다. 씬에 Canvas·EventSystem은 없었다.
- TMP Essential Resources는 임포트되지 않은 상태였다(`Assets/Resources` 비어 있음, `TMP Settings` 없음).

## 3. 채택한 설계 (DEC-021, 2026-11-02 개발자 승인 "권장안대로 진행")
| # | 결정 | 대안과 기각 이유 |
|---|---|---|
| ① 코드 위치 | `Assets/Scripts/Networking/Hud/` (기존 `ProjectEXO.Networking` asmdef, 네임스페이스 `ProjectEXO.Networking.Hud`) | 새 asmdef `ProjectEXO.UI`는 NetworkVariable을 읽어야 해 NGO 격리 규칙(DEC-005)에 어긋나거나 `NetworkPlayer`에 래핑 이벤트를 추가해야 함 |
| ② 구성 | `CombatHud` 컴포넌트 1개가 `Awake`에서 Canvas 계층을 코드로 생성. 크기·색은 인스펙터 필드 | 프리팹+씬 배치는 에디터 조작(Unity MCP 또는 수작업)이 필요했고 이 세션에는 MCP가 없었음. 이후 에디터에서 생성된 계층을 프리팹으로 저장할 수 있음 |
| ③ 텍스트 | TMP 사용. 1차는 숫자와 영문(`HP`, `ALLY`, `DEAD`)만 — 기본 폰트에 한글 글리프 없음 | 한글 폰트 임포트는 라이선스·에셋 추가 검토가 필요해 보류 |
| ④ 적 HP 바 | **막대마다 World Space Canvas**(HUD가 코드로 만들어 풀링, `CombatHud` 아래 `EnemyBars`) + 매 프레임 적 머리 위로 옮기고 카메라 회전을 따라 빌보드. 40m 밖·사망·비전투 시 숨김. 기본 UI 셰이더라 벽에 가려진다 (2026-12-09 변경, 이전: 스크린 캔버스 투영) | 적 프리팹에 캔버스를 붙이면 `PF_Enemy` 변경이 필요해 HUD 쪽 풀링을 유지 |
| ⑤ 적 탐색 | `NetworkEnemy.Registry`(정적 List, `OnNetworkSpawn`/`OnNetworkDespawn`/`OnDestroy`에서 등록·해제). 표시 전용, 규칙에 쓰지 않음 | `SpawnedObjectsList` 주기 순회는 최대 0.5초 지연. `FindObjectsByType` 폴링은 GC 할당 |
| ⑥ 겹침 | `NetworkSpikeBootstrap` 패널을 **세션 중에는 좌하단**(높이 180)으로 옮김. 세션 전(Host/Join)은 좌상단 그대로. 커서 잠금 판정도 같은 Rect 사용 | 새 HUD를 패널 아래로 내리면 HUD 위치가 비정상 |
| ⑦ 검증 | Play·2인 검증은 개발자가 직접 수행(§7 체크리스트) | MCP가 있어도 게스트 화면은 AI가 볼 수 없음 |

## 4. 책임·데이터 흐름
```
CombatHud (MonoBehaviour, 씬 오브젝트 "CombatHud")
 ├─ Awake/Update: EnsureBuilt() — Canvas가 없으면(최초·도메인 리로드 뒤) 자식을 지우고 다시 만든다
 │    HudWidgets.CreateOverlayCanvas → 닉네임 라벨 → HudGauge(HP) → HudGauge(기력) → 동료 닉네임 라벨 → HudGauge(동료 HP)
 │    + EnemyHealthBarLayer(적 HP 바 풀) + WorldNameplate(동료 머리 위 이름표)
 └─ Update (매 프레임)
     ├─ NetworkManager.Singleton.IsListening 아니면 Canvas.enabled=false, 참조·구독 해제
     ├─ BindPlayers (매 프레임 소유권 검증, 2026-11-02 변경):
     │   Local  = IsSpawned && IsOwner 인 플레이어 (GetLocalPlayerObject 결과를 IsLocalPlayer로 확인, 아니면 PlayerObjects에서 IsLocalPlayer 탐색)
     │   Partner = PlayerObjects 중 IsSpawned && !IsOwner && Local이 아닌 첫 NetworkPlayer
     │   조건이 깨지면(디스폰·소유권 불일치) 즉시 해제하고 다음 프레임 재탐색 = 퇴장·재접속 대응. 한 번 잡은 참조에 고정되지 않는다.
     │   (NGO 2.13: IsPlayerObject가 스폰 메시지에 실려 클라이언트에서도 PlayerObjects에 두 플레이어가 모두 들어간다 — NetworkSpawnManager.SpawnNetworkObjectLocallyCommon → UpdateNetworkClientPlayer)
     │   바인딩이 바뀌면 NetworkPlayer.Nickname.OnValueChanged 구독을 옮기고 라벨·이름표 텍스트를 1회 갱신. 로컬 바인딩 시 Info 로그 1회(진단)
     ├─ HP 게이지: NetworkPlayer.Health.Value / CombatController.CombatConfig.MaxHealth
     ├─ 기력 게이지: PlayerCombatController.Stamina / MaxStamina (소유자 로컬 값, 동기화 안 됨 → 내 것만 표시 가능)
     ├─ 동료 게이지: Partner.Health.Value / Max, Partner.bIsDead → 회색 + "DEAD"
     ├─ EnemyHealthBarLayer.Tick(Camera.main): NetworkEnemy.Registry 순회 → 바 배정/반납,
     │    Enemy.Health.Value / Config.MaxHealth, State==Dead·카메라 뒤·거리 밖이면 숨김
     └─ WorldNameplate.Tick(Camera.main, Partner.transform): 동료 머리(2.05m) 투영점으로 이동, 동료 없음·카메라 뒤·40m 밖이면 숨김.
          자기 캐릭터에는 붙이지 않는다 (Partner만 넘김)
```
- **닉네임:** `NetworkPlayer.Nickname`(호스트 확정 FixedString64Bytes, `Design/Networking/Player_Nickname.md`)을 읽기만 한다. 텍스트는 변경 콜백에서만 `ToString()`해 쓴다. 로비 입력이 생겨도 HUD는 같은 변수를 읽으므로 변경 없음.
- **읽기만 한다.** `Health`·적 `Health`·`StateValue`는 호스트 쓰기 NetworkVariable(Networking/README §3). HUD는 쓰지 않고 RPC도 보내지 않는다.
- **갱신 비용:** 값은 매 프레임 비교해 바뀐 프레임에만 Rect·텍스트를 갱신한다(`HudGauge.Set` 캐시, 적 바 `LastRatio`). 텍스트는 `TMP_Text.SetText(string, float, float)`로 문자열 할당 없이 쓴다. 채움은 `Image.fillAmount` 대신 채움 Rect의 `anchorMax.x`(스프라이트가 없으면 fillAmount가 무시되기 때문).
- **입력 없음:** GraphicRaycaster·EventSystem을 두지 않고 모든 Graphic은 `raycastTarget=false`. 부트스트랩 IMGUI 버튼은 영향받지 않는다.
- **해상도:** Screen Space Overlay + CanvasScaler(1920×1080, MatchWidthOrHeight 0.5). 플레이어·동료 게이지는 좌상단 앵커(0,1)·피벗(0,1), 적 바는 중앙 앵커 + 아래 중앙 피벗에 투영점을 `anchoredPosition`으로 넣는다.
- **TMP 리소스 부재 시:** `Resources.Load<TMP_Settings>("TMP Settings")`가 null이면 라벨·이름표를 만들지 않고 게이지만 그린다(경고 1회). `TMP_Settings.instance`를 쓰지 않는 이유는 그 접근이 에디터(MPPM 클론 포함)에서 임포터 창을 띄우기 때문이다(DEC-022 ⑥). 닉네임은 텍스트라 **TMP Essential Resources 임포트 없이는 표시되지 않는다.**

## 5. 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Scripts/Networking/Hud/CombatHud.cs` (신규) | HUD 진입점, 플레이어·동료 바인딩, 레이아웃·색 필드. 2026-11-02: 닉네임 라벨·구독, `EnsureBuilt`, 이름표 연결, 바인딩 로그 |
| `Assets/Scripts/Networking/Hud/HudGauge.cs` (신규) | 게이지 1개(배경·채움·캡션·값 라벨), 변경 시에만 갱신 |
| `Assets/Scripts/Networking/Hud/HudWidgets.cs` (신규) | Canvas·Rect·Image·TMP 라벨 생성 도우미, TMP 리소스 유무(Resources.Load, 캐시) |
| `Assets/Scripts/Networking/Hud/EnemyHealthBarLayer.cs` (신규) | 적 바 풀·투영·가시성 |
| `Assets/Scripts/Networking/Hud/WorldNameplate.cs` (신규, 2026-11-02) | 동료 머리 위 닉네임 이름표 (스크린 투영) |
| `Assets/Scripts/Networking/NetworkEnemy.cs` | `Registry` 추가(표시 전용), `OnNetworkSpawn`/`OnNetworkDespawn`/`OnDestroy` 등록·해제. 규칙·RPC 변경 없음 |
| `Assets/Scripts/Networking/NetworkSpikeBootstrap.cs` | 패널 Rect를 `GetPanelRect()`로(세션 중 좌하단), 커서 잠금 판정 동일 Rect |
| `Assets/Scripts/Networking/ProjectEXO.Networking.asmdef` | 참조 `UnityEngine.UI`, `Unity.TextMeshPro` 추가 |
| `Assets/Scenes/LV_NetSpike.unity` | 루트 오브젝트 `CombatHud`(fileID 1762039001~3) 추가, SceneRoots 등록. YAML 직접 편집 |
| `.meta` | `Hud.meta`, 스크립트 4개 `.meta`를 GUID 지정해 생성(씬이 `CombatHud` 스크립트 GUID `37387a3a…`를 참조) |

의존 방향: Networking → UnityEngine.UI·Unity.TextMeshPro(패키지). Gameplay·Core·Data는 변경 없음. `AssemblyLayoutTests`는 Networking의 참조를 제한하지 않는다.

## 6. 검증
### 6.1 1차 HUD (2026-11-02)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 (Networking 어셈블리) | PASS | Unity가 생성한 `Library/Bee/artifacts/1900b0aE.dag/ProjectEXO.Networking.rsp`에 신규 파일과 `UnityEngine.UI.dll`·`Unity.TextMeshPro.dll` 참조를 더해 에디터 내장 Roslyn(`DotNetSdkRoslyn/csc.dll`)으로 컴파일. 에러 0 |
| Unity 에디터 컴파일·씬 로드 | PASS (로그 확인) | 메인 에디터 로그: `Hud` 폴더 임포트, 씬 재임포트, Play 진입 시 `CombatHud.Awake` 경고(TMP 미임포트) 기록 → 스크립트·씬 참조 정상 |
| 2인 Play (개발자, 2026-11-02) | 부분 PASS | 메인 에디터(해당 세션에서 클라이언트) 화면에 HP·기력 표시. **Player 2 클론(해당 세션에서 호스트)에는 미표시** → §6.3 |

### 6.2 닉네임·이름표·보강 (2026-11-02, DEC-022)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 (Gameplay·Networking·Tests.EditMode) | PASS | 같은 방법, 에러 0 |
| 닉네임 규칙 단정 | PASS (대체 실행) | `Design/Networking/Player_Nickname.md` §7 |
| Unity 에디터 콘솔 Error 0·EditMode 러너 | NOT RUN | Unity MCP 미연결 |
| Play 2인 (§7 체크리스트 N1~N9, 1~8) | NOT RUN | 개발자 수행 |

### 6.3 Player 2 클론에서 HUD가 안 보인 원인 (2026-11-02 분석)
코드 결함이 아니라 **MPPM 클론이 디스크 변경을 다시 가져오지 않은 것**이다. 근거(로그 대조):
- 메인 에디터 로그: `Assets/Scripts/Networking/Hud` 임포트, 씬 재임포트(`Asset File Changes: new=5, changed=9`), Play 시 `CombatHud.Awake` 경고 기록.
- 클론 로그(`Library/VP/mppm77ef85a5/Logs/Editor.log`): `Hud` 문자열 0건, 모든 Asset Pipeline Refresh가 `new=0, changed=0`, `CombatHud.Awake` 경고 없음 → 클론 씬에 `CombatHud` 오브젝트가 없었다(클론은 16:31에 띄워져 변경 전 씬을 메모리에 들고 있었음).
- 해당 세션에서 클론이 호스트였고(`CheckpointSaveService.ServerSaveSnapshot` 로그가 클론에 있음) 메인이 클라이언트였다. 즉 클라이언트 쪽에서는 HUD가 정상 동작했다.

점검 항목별 결론: 생성 시점(Awake, 소유권·호스트 조건 없음) / 로컬 식별(`GetLocalPlayerObject`, 모든 피어) / 스폰·소유권(조건 없음) / Canvas(Overlay, `IsListening`일 때만 켬) / 재접속(매 프레임 재바인딩) 모두 정상. 보강: `EnsureBuilt`(도메인 리로드 대비), TMP 확인을 `Resources.Load`로(클론에서 임포터 창 방지), 로컬 바인딩 Info 로그 1회.

**절차:** 스크립트·씬을 바꾼 뒤에는 Multiplayer Play Mode 창에서 Player 2를 **비활성화 → 재활성화**(또는 클론 창에 포커스를 줘 Refresh)한 뒤 Play한다. `/combat-smoke` 사전 조건에도 기록.

### 6.4 "두 화면이 같은 플레이어 HP를 표시" 보고 분석 (2026-11-02, 3차 테스트)
개발자 보고: 닉네임은 구분되는데 양쪽 HUD가 Player 1의 HP를 보여 주는 것 같고, 한 화면은 HP 게이지만 보인다.

**로그로 확인한 런타임 사실 (바인딩 Info 로그):**
- Player 2 클론 창이 **호스트**였다: `로컬 플레이어 바인딩: clientId=0, slot=1, isHost=True` → 클론 화면의 메인 HUD = `Player 1`.
- Main Editor가 **클라이언트**였다: `로컬 플레이어 바인딩: clientId=1, slot=2, isHost=False` → 메인 에디터 화면의 메인 HUD = `Player 2`.
- 즉 두 HUD는 서로 다른 플레이어 오브젝트에 바인딩됐고, 각자 자기 소유 오브젝트의 `Health`를 읽었다. 코드상 공유 참조(정적·싱글턴·첫 번째 발견 고정)는 없다. MPPM 창 이름("Main Editor"/"Player 2")과 닉네임(`Player 1`/`Player 2`)이 **반대로 대응**해 혼동이 생길 수 있다.

**점검 항목별 결론:** `IsOwner`/`IsLocalPlayer`/`OwnerClientId` — 이전 코드는 `GetLocalPlayerObject()` 결과를 소유권 검증 없이 신뢰했다(결과는 맞았지만 방어가 없었음) → 매 프레임 소유권 검증으로 변경. `FindFirstObjectByType`·싱글턴·정적 참조 — HUD에 없음. 스폰 전 초기화 — Canvas만 먼저 만들고 바인딩은 스폰 뒤 매 프레임 재시도. HP·기력 연결 — HP는 바인딩된 `NetworkPlayer.Health`, 기력은 같은 오브젝트의 `PlayerCombatController.Stamina`(소유자 로컬 값). Canvas/Anchor — 좌상단 앵커 고정, 겹침 없음.

**원인 확정 여부:** 로그·코드로는 "같은 데이터 참조"가 재현되지 않아 **미확정**이다. 유력한 설명은 역할 반전(클론=호스트=Player 1)과 적이 가까운 한 명만 공격해 한쪽 HP만 변한 상황이다. 확정하려면 §7 D1~D3 절차가 필요하다.

**보강(이번 변경):** 로컬 = `IsSpawned && IsOwner`, 동료 = `IsSpawned && !IsOwner`를 매 프레임 검증(`IsValidLocal`/`IsValidPartner`), `FindLocalPlayer`가 `IsLocalPlayer`로 재확인, 로컬·동료 바인딩/해제 Info 로그(clientId·slot·nick·isOwner·localClientId).

## 7. 개발자 테스트 체크리스트 (Multiplayer Play Mode, Direct)
사전: ① `Window > TextMeshPro > Import TMP Essential Resources` 실행(닉네임·숫자 라벨 표시에 필수, 아직 미임포트). ② **Player 2 비활성화 → 재활성화**(§6.3). ③ 콘솔 Error 0 확인. 콘솔에 `[CombatHud] 로컬 플레이어 바인딩: clientId=…, slot=…` Info 로그가 양쪽에 한 번씩 찍힌다.

**닉네임 (DEC-022)**
- N1. 호스트 화면 좌상단 닉네임이 `Player 1`인가. N2. 게스트 화면 좌상단이 `Player 2`인가.
- N3. 호스트 화면의 동료 라벨이 `Player 2`, 게스트 화면의 동료 라벨이 `Player 1`인가(양쪽 동일 정보).
- N4. 각자 HUD에 자기 닉네임 아래 HP·기력이 있는가. N5. 동료 라벨 아래 동료 HP가 있는가.
- N6. 동료 캐릭터 머리 위에 동료 닉네임 이름표가 보이고, 카메라를 돌려도 정면으로 읽히는가. N7. **자기 캐릭터 머리 위에는 이름표가 없는가.**
- N8. 게스트 Leave → 호스트 화면에서 동료 라벨·HP·이름표가 사라지는가. 재접속 → 다시 `Player 2`로 나타나는가(중복·`Player 3` 아님).
- N9. 이동·공격·피격·적 HP 동기화가 이전과 같은가(이동·애니메이션에 이름표가 영향을 주지 않음).

**데이터 참조 확정 (§6.4, 먼저 수행)**
- D1. 양쪽 콘솔의 `[CombatHud] 로컬 플레이어 바인딩: clientId=…, slot=…, nick=…, isOwner=True` 로그를 읽어 **어느 창이 호스트(slot=1)인지** 확인한다. 좌하단 패널의 `Host: True/False`와 같아야 한다.
- D2. **한 명만 피격시킨다**: 호스트 캐릭터는 적에게서 멀리 두고, 클라이언트 캐릭터만 적 옆에 세운다. 기대: 클라이언트 창 메인 HP만 감소, 호스트 창은 `ALLY`(동료) HP만 감소. 반대로도 1회.
- D3. 각 창에서 **우상단 디버그 HUD의 HP**와 좌상단 메인 HP 숫자가 같은지 비교한다(둘 다 로컬 플레이어 `Health`를 읽으므로 같아야 한다). 다르면 코드 결함이므로 두 값을 보고한다.
- D4. 기력: 각 창에서 자기 캐릭터로 공격·회피 → 그 창의 기력만 감소(동료 기력은 표시하지 않음).

**HUD (DEC-021)**
1. **각 클라이언트가 자신의 HP·기력을 표시하는가** — 호스트·게스트 각 화면 좌상단에 HP 바(붉은, 두꺼움) `100 / 100`, 기력 바(파란, 얇음) `100 / 100`. 호스트 화면은 호스트 값, 게스트 화면은 게스트 값(두 사람 HP를 다르게 깎아 구분).
2. **동료 HP가 상대 클라이언트에서 갱신되는가** — 한 명이 피격되면 다른 쪽 화면의 `ALLY` 바가 같은 값으로 줄어드는가. 한 명이 죽으면 `ALLY` 바가 회색 + `DEAD`, 부활하면 복구되는가.
3. **공격·회피 시 기력 변화** — LMB 공격·Shift 회피 시 기력 바가 즉시 줄고 0.8초 뒤 회복되는가(수치는 `DA_PlayerCombat`/무기 SO).
4. **피격 시 HP 감소** — 적 공격에 맞으면 HP 바가 20씩(훈련 보스 임시값) 줄고 라벨이 맞는가. 디버그 HUD(우상단)의 값과 일치하는가.
5. **적 HP 양쪽 일치** — 적 머리 위 바가 두 화면에서 같은 비율인가. 적이 죽으면 바가 사라지고, 디버그 `적 리셋`으로 되살리면 다시 보이는가. 카메라를 돌려도 바가 항상 정면·머리 위에 있는가. 40m 밖·카메라 뒤에서는 사라지는가.
6. **퇴장·재접속** — 게스트가 Leave → 호스트 화면의 `ALLY` 바가 사라지는가. 다시 Join → 다시 나타나고 값이 맞는가. 호스트 Leave → 게스트 HUD 전체가 숨겨지는가.
7. 세션 중 부트스트랩 패널이 좌하단에 있고 Leave 버튼이 눌리는가. 패널 밖 클릭으로 커서가 잠기고, 패널 위 클릭은 잠기지 않는가.
8. 해상도 변경(Game 뷰 16:9 → 16:10, 4:3)에서 좌상단 여백이 유지되고 적 바가 머리 위를 따라가는가.

## 8. 불변 조건·알려진 위험
- HUD는 어떤 NetworkVariable도 쓰지 않고 RPC를 보내지 않는다. 게임 로직 수치를 갖지 않는다.
- `NetworkEnemy.Registry`는 표시 전용이다. 규칙·판정 코드에서 쓰지 않는다.
- 동료 기력은 동기화되지 않으므로 표시할 수 없다(요구 범위 밖). 필요해지면 `NetworkPlayer`에 소유자 쓰기 NetworkVariable 추가 결정이 필요하다.
- `NetworkManager.ConnectedClients`는 서버 전용 API다. 디버그 HUD가 클라이언트에서도 이를 읽는 부분은 이번 범위 밖이라 손대지 않았다(위험 메모).
- TMP Essential Resources 임포트는 `Assets/TextMesh Pro/` 에셋 추가(개발자 수행, UVCS 추가 대상).
- 씬 YAML을 직접 편집했다. 에디터에 해당 씬이 **저장되지 않은 변경과 함께 열려 있었다면** Unity가 디스크 변경을 다시 읽을지 물을 수 있다.
- 적 바 위치는 고정 오프셋(2.1m), 동료 이름표는 2.05m 고정 오프셋이다. 모델·크기가 바뀌면 인스펙터에서 조정하거나 앵커 Transform을 프리팹에 두는 결정이 필요하다.
- MPPM 클론은 디스크 변경을 자동으로 가져오지 않을 수 있다(§6.3). 변경 후 Player 2 재활성화가 필요하다.

## 변경 이력
- 2026-12-09: **적 HP 바를 월드 UI로** (개발자 지시 "화면비율 말고 적 위치 기준 월드 UI"). `EnemyHealthBarLayer`가 막대마다 World Space Canvas를 만들어 적 머리 위(`MobHeadOffset`)에 놓고 카메라 회전을 따른다. 실제 폭은 `HudData.MobBarWorldWidth`(1.2m, 높이는 `MobBarSize` 비율). 거리에 따라 작아지고 벽에 가려진다(개발자 선택). 표시 조건·풀링·보스 제외는 그대로. 프리팹·씬 변경 없음. `UiBatchingBenchmarkTests`의 HUD 측정은 이름표만 움직이도록 바꿨다(적 바가 HUD 캔버스 밖으로 나감). 검증: 컴파일 Error 0, EditMode 1181/1184 PASS — 실패 3건(`CameraOcclusionFadeTests` 셰이더 변형, `LV_NetSpike` 씬 글꼴·전리품 칸 검사)은 이번 변경과 무관한 씬·셰이더 파일 검사. Play NOT RUN.
- 2026-11-30: **화면 아래 보스 체력바(`BossHealthBarSource`)가 있는 적은 머리 위 HP 바를 그리지 않는다** (개발자 지시 "미니보스1 머리 위 피 게이지 삭제, 어차피 밑에 UI가 있으니까" — 두 바가 겹쳐 보였다). `EnemyHealthBarLayer.Acquire`에서 적 루트의 `BossHealthBarSource` 유무를 한 번 캐시(`FBar.bHasScreenBossBar`)하고, `Tick` 표시 조건에서 제외한다. 프리팹·씬·데이터 변경 없음 — 지금은 `PF_Enemy_MiniBoss01`만 해당, 금군·일반몹·훈련 보스는 그대로. 새 보스도 아래 바만 붙이면 자동으로 빠진다. 건드린 파일 주석 제거(DEC-077). 검증: 콘솔 Error 0, EditMode 715/715 PASS(벤치마크 1개 Inconclusive — 측정 불가, 기존), Play 1인 호스트(AI 실행, 개발자 승인): 적 19개 중 `MiniBoss01_Z03`만 `bHasScreenBossBar=True`, 전투 중(`Normal`) 머리 위 바 비활성·하단 보스 바 활성, 금군 18개는 False. 개발자 직접 확인 완료. 2인 NOT RUN.
- 2026-11-18: 적 HP 바를 보스 **전투 전 대기(`EEnemyState.PreFight`) 중에도 숨긴다** (개발자 지시 "너무 멀리 있는데도 몬스터 체력 바가 보이는 게 별로다, 가면이 벗겨진 다음에 표시"). `EnemyHealthBarLayer.Tick`의 표시 조건에 상태 하나를 더했다 — 전투가 시작되면(상태 `Normal`, 가면·달빛이 꺼지는 순간) 보이고, 재도전으로 대기에 돌아가면 다시 숨는다. 일반몹(정찰·절 숨김)·훈련 보스(대기 상태 없음)는 그대로. 컴파일 Error 0·EditMode 500/500 PASS (작업 시점에는 Unity MCP 연결이 끊겨 BLOCKED였고, 연결된 뒤 확인). Play는 개발자가 직접 확인("전투 전 대기 중 체력 바 숨김 확인했어요"). 2인 NOT RUN.
- 2026-11-11 (DEC-058): 적 HP 바(`EnemyBars`)·동료 이름표(`PartnerNameplate`)를 하위 Canvas `WorldMarkers` 아래로 옮김 — 매 프레임 움직여도 HUD 나머지는 다시 배칭되지 않는다. 배치 2→4(예상), 그리는 순서·좌표·비주얼 동일(편집 모드 렌더 픽셀 차이 0). `SetOnline`이 하위 Canvas도 함께 켜고 끈다. 자세한 근거·측정은 `UI_Batching.md`. 컴파일 Error 0, EditMode 299/299 PASS, Play 1인 호스트 PASS(적 바 위치가 루트 기준 투영과 일치, 세션 나가기 시 두 Canvas 모두 꺼짐 — `UI_Batching.md` §6.1). 2인 이름표 NOT RUN.
- 2026-11-04 (DEC-037): 활 차징 게이지 — 점 + 고정 바깥 원(40px, 두께 2px) + 반투명 연한 원(차징 0에서 바깥 원 크기 → 점 크기로 축소, 완충이면 숨김). `AimCrosshair.Tick(bShow, ChargeRatio)`, `CombatHud`는 `Charging` 상태일 때만 `ChargeRatio`를 넘기고 아니면 1(숨김). 인스펙터 "활 조준점"에 원 지름·두께·원 색·게이지 색 추가. 컴파일 PASS, EditMode 164/164, 개발자 Play 테스트(이상 보고 없음).
- 2026-11-04 (DEC-035): 활 조준선을 화면 중앙 점 하나로 단순화(`AimCrosshair`, 인스펙터 "활 조준점": 크기 4px·흰색). 네 줄·당김 막대·낙차 표시 제거.
- 2026-11-04 (DEC-032): 활 조준선 `AimCrosshair` 추가 — 로컬 플레이어가 활을 당기는 동안(`PlayerCombatController.bIsAiming`) 화면 중앙 네 줄+점, 당길수록 간격 16→3px, 아래 당김 막대(완충 시 금색). 레이아웃·색은 `CombatHud` 인스펙터 "활 조준선". 표시 전용, 동기화 없음. Play NOT RUN.
- 2026-11-02: 최초 구현 (DEC-021). 컴파일 PASS, 에디터·Play 검증 NOT RUN.
- 2026-11-02: 닉네임 라벨·동료 머리 위 이름표(`WorldNameplate`), `EnsureBuilt`, TMP 확인 방식 변경, 바인딩 로그 (DEC-022). Player 2 미표시 원인 분석(§6.3). 컴파일 PASS, Play NOT RUN.
- 2026-11-02 (3차): 로컬/동료 바인딩을 소유권(IsOwner)으로 매 프레임 검증, 바인딩·해제 로그 확장, "같은 HP 표시" 보고 분석(§6.4)·확정 절차(§7 D1~D4). 컴파일 PASS, Play NOT RUN.

## [2026-11-08] Play 중 도메인 리로드 뒤 NullReferenceException 수정
- 증상: Play 중 스크립트가 재컴파일되면 `CombatHud.SetOnline`(`EnemyLayer.HideAll()`)이 매 프레임 `NullReferenceException`을 냈다 (2026-11-08 인벤토리 작업 중 개발자 2인 Play에서 관찰).
- 원인: `EnsureBuilt`가 `RootCanvas != null`만으로 "이미 만들어졌다"고 판단했다. 에디터의 도메인 리로드는 private 필드라도 UnityEngine.Object 참조(`RootCanvas`)는 복원하지만, 일반 C# 객체(`EnemyLayer`·`PartnerNameplate`·`Crosshair`)는 비운다. 주석의 전제("비직렬화 참조가 비면 다시 만든다")와 실제 조건이 달랐다.
- 수정: `CombatHud.EnsureBuilt`가 네 참조를 모두 검사해 하나라도 비면 자식을 지우고 다시 만든다. 빌드·정상 Play 시작에는 영향 없음. `Inventory_Shared.md` §20.3의 "Play 종료 시 예외"도 같은 경로로 추정되나 종료 시점 재현은 하지 않았다(NOT RUN).
- 검증: 컴파일 Error 0, EditMode 255/255 PASS(HUD 전용 테스트 없음). Play 중 재컴파일 재현은 NOT RUN.

## 2026-11-21 추가 — 락온 표시 (개발자 요청 "세키로·엘든링처럼 락온 대상 표시")
- `Networking/Hud/LockOnMarker.cs`(새 파일): 로컬 플레이어의 `PlayerCombatController.LockOn.Current`(`LockOnTarget`)의 `AimPosition`(가슴 높이)을 화면에 투영해 흰 점 + 얇은 원을 띄운다. 대상이 바뀌면 원이 `LockOnPopScale`(1.4)배 → 1배로 `LockOnPopSeconds`(0.12초) 동안 줄어든다(ease-out).
- 숨김: 락온 없음, 대상 비활성, 카메라 뒤, HUD 오프라인·컷씬(WorldMarkers Canvas가 꺼짐 + `SetOnline(false)`에서 명시적으로 숨김).
- 위치: `WorldMarkers` 하위 Canvas(매 프레임 움직이는 표시 전용, UI_Batching.md). 원 텍스처는 활 조준점과 같은 것(`AimCrosshair.GetRingSprite`), 점은 새 원판 텍스처(`AimCrosshair.GetDiscSprite`, 코드 생성 1회).
- 값: `CombatHud` 인스펙터 "락온 표시" — 점 크기 6, 원 지름 22, 색, 팝 배율·시간. 원 두께 비율은 조준점 원과 공유한다(텍스처 1장).
- 네트워크 없음(로컬 화면 전용). 세키로식 위급 공격 빨간 표시·그로기 표시는 범위 밖.
- 건드린 파일 주석 제거(DEC-077): `CombatHud.cs`, `AimCrosshair.cs`.
- 검증: 컴파일 Error 0, EditMode 621/621 PASS. Play(화면 위치·크기·팝) NOT RUN.

## 2026-11-22 추가 — 연계 표식 표시 (DEC-083)
- 목적: 개발자 지시 "표식 UI — 보스 체력은 화면 하단 고정이라 적당한 위치에, 체력바랑 연계해서 만들지 마". 이전에는 표식이 디버그 HUD(`CombatDebugHud`)에만 보였다.
- 화면: 하단 가운데 고정 `CoopMarkIndicator` (`CombatHud.MarkBottomOffset` 170px 위 — 그 아래는 보스 게이지 자리로 비워 둠). 원형 남은 시간(표식 유지 6초 → 줄어듦), 가운데 마름모, 아래 글자. 색: 내 표식 벚꽃색 / 동료 표식 하늘색. 소유자나 대상이 바뀌면 1.35배에서 줄어드는 팝.
- 대상: 락온 대상이 표식을 가지면 그 적, 아니면 `MarkMaxDistance`(30m) 안 표식이 붙은 적 중 가장 가까운 적. 표식이 없으면 숨김.
- 데이터: `NetworkEnemy.MarkOwner`(기존) + `MarkExpireServerTime`(신규, 서버 시각) — 남은 시간 = 만료 시각 − `NetworkManager.ServerTime`. 소유자가 같은 갱신(`MarkRefreshed`)도 만료 시각이 바뀌어 원이 다시 찬다.
- 위치·크기·색·글자는 전부 `CombatHud` 인스펙터 값 (`[Header("연계 표식 (화면 하단 고정)")]`). 정식 아트가 오면 마름모·원 스프라이트만 바꾼다.
- 범위 밖: 내 표식 쿨타임(8초) 표시 — 호스트만 가진 값이라 동기화가 더 필요하다. 연계 성공 순간 연출.
- 변경 파일: `Networking/Hud/CoopMarkIndicator.cs`(신규), `Networking/Hud/CombatHud.cs`, `Networking/NetworkEnemy.cs`.
- 검증: 컴파일 Error 0, EditMode 632/632 PASS. Play(위치·남은 시간·색·2인 소유자 구분) NOT RUN.

- 2026-12-11 DEC-188 확장: 위험 테두리 #E03A2E → #C8322A, 경고 알림 글자 → #D2524C, 알림 글자 흰색 → #D8D4CC, 기력 깜빡임·협동 연결 강조 → #E4E0DA. 협동 연결 분홍·하늘은 기획 확인 전이라 그대로.
