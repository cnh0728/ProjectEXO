# 미니보스 1 §5.40 페이즈 2 전환 2단계 — 플레이어 달려 나가기·보스 뛰어들기·컷 샷 형식 확장 (2026-12-05, DEC-150)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 1단계: [39_Phase2_PondArena.md](39_Phase2_PondArena.md) · 3단계(시각 +2.0초, 샷 9개): [41_Phase2_Collapse.md](41_Phase2_Collapse.md)

### 요청·결정
- 1단계는 3.6초에 보스·플레이어가 순간이동해서 화면이 툭 바뀌었다. 2단계는 "플레이어 둘이 물 쪽으로 뛰쳐나오고 → 보스가 돌진 자세로 따라 들어온다"를 움직임으로 보여 준다.
- 개발자 승인 "권장안대로 승인"(2026-12-05): 달리기 = **A 호스트가 지시, 소유자가 달림**, 보스 동작 = **① P03 물구나무 차기 클립**, 카메라 = **샷 데이터에 필드 추가(기본값 = 기존 동작)**, 아래 임시 시각표.

### 조사 사실 (편집 모드 측정)
- 경회루 바닥 y 1.89 → 남쪽 단 1.57(z 96~100) → 1.09(z 92~95), z 91에서 끝. z 90부터 연못 바닥 y −1.00(수면 −0.40).
- 정자 → 연못 NavMesh 길은 126m 우회(정자 북쪽으로 내려가 돌아옴) → 보스는 NavMesh가 아니라 정해진 포물선 경로로 옮긴다.
- 정자 위 플레이어가 남쪽 끝 달려 나갈 지점까지의 NavMesh 길: 중심에서 21.5m, 북서쪽 구석에서 32m. 1.6초(6.4m) 안에는 끝까지 못 간다 — 3.6초 컷에서 옮기므로 결과에는 영향이 없다.
- 플레이어 달리기 4m/s(`PlayerMotor.MoveSpeed`), 보스 프리팹에 `FootWaterEmitter`가 있어 수면을 위에서 뚫으면 물튐이 자동으로 난다.

### 흐름 (8초, 첫 회만. 재도전·건너뛰기는 1단계처럼 도착 지점으로 바로)
| 시각 | 호스트 | 화면(각 피어 `DA_BossPhaseCut_MB1`) |
|---|---|---|
| 0.0 | 전환 시작 | 샷 1 보스 정면 |
| 1.2 | | 샷 2 아래에서 올려다봄 |
| 2.0 | 각 플레이어 소유자에게 "정자 남쪽 끝 `RunOut_Player*`까지 달려라" (`ServerRunTo`) | |
| 2.3 | | 샷 3 두 플레이어 가운데를 앞에서 따라감(플레이어 중심·따라가기·둘레 165°) |
| 3.6 | 플레이어 → 연못 `RunStart_Player*`(z 81)로 옮기고 도착 지점(z 68)까지 계속 달리게 함(`ServerTeleportAndRun`). 보스 → 정자 끝 `Boss_LeapStart`로 옮김. 구역 단계 1 | |
| 3.7 | | 샷 4 연못 남쪽 물 높이 고정 카메라(`Cut_WaterSouth`)가 달려오는 플레이어를 따라봄 |
| 4.4~6.0 | 보스가 뛰어내릴 지점 → 보스 도착 지점(z 78)으로 1.6초 포물선(높이 1.5m). 컨트롤러 `bPhaseLeap` 켜서 물구나무 차기 클립 재생 | 4.5 샷 5 같은 카메라로 보스를 따라봄 |
| 6.0 | 착지 — `bPhaseLeap` 끄면 전환 자세(인사 2초)가 다시 나옴 | 샷 6 보스 정면 낮은 각도 |
| ~6.9 | 플레이어 도착 → 도착 지점 방향(북쪽, 보스 쪽)으로 540°/s 돌기, 카메라 각도도 그쪽으로 | |
| 7.0 | | 샷 7 플레이어 시점 복귀 |
| 8.0 | 전환 끝. 도착 지점에서 1.5m 넘게 떨어진 플레이어(막혔을 때)는 호스트가 옮김 | |

### 구조
- **Core** `FBossPhaseConfig` 칸 추가(기본값이면 1단계 동작): `PlayerRunOutSeconds`(−1 = 안 달림)·`PlayerRunArriveRadius`·`PlayerRunTurnDegreesPerSecond`·`PlayerRunSnapDistance`·`BossLeapSeconds`(−1 = 바로 도착 지점)·`BossLeapDuration`·`BossLeapHeight`·`BossLeapAnimatorBool`.
- **Core** `BossPhaseStageRules`: `UsesRunOut`·`UsesBossLeap`(재도전이면 꺼짐)·`GetLeapProgress`·`GetLeapArcHeight`(4h·t(1−t)), `Validate`에 "달려 나가기 < 이동 시각 ≤ 뛰어들기, 착지 ≤ 전환 끝" 추가.
- **Gameplay** `BossArena`(옮겨 갈 구역에 둔다): `PlayerRunOutPoints[]`·`PlayerRunStartPoints[]`(접속 순서, 모자라면 반복)·`BossLeapStartPoint`·`CutPoints[]`.
- **Networking** `NetworkPlayer.ScriptedRun.cs`(신규): 호스트 → 소유자 RPC 1개 `ScriptedRunOwnerRpc(FScriptedRunOrder)`. 소유자는 조작 잠금 중에만 NavMesh 꺾임점을 따라 이동 입력(카메라 기준 2D)을 대신 넣는다 — 이동·애니메이션 동기화는 기존 소유자 권한 경로 그대로. 잠금이 풀리거나·제한 시간이 지나거나·쓰러지면 멈춘다. 잠금 대상은 지운다(옆걸음 방지). 쓰러진 플레이어는 달리지 않고 도착 지점으로 바로 옮긴다(1단계 규칙 유지). 옮길 때·도착할 때 따라가기 카메라 각도를 도착 방향으로 맞춘다(`ThirdPersonFollowCamera.SnapYaw`) — 1단계 "카메라 방향 그대로" 문제 해결. 1단계 순간이동 RPC도 같은 처리.
- **Networking** `NetworkEnemy.PhaseStage.cs`: 달려 나가기 지시, 첫 회 이동 때 달리기 시작점·뛰어내릴 지점 사용, 보스 뛰어들기(캐릭터 컨트롤러를 끄고 위치를 직접 씀 → 끈 동안 `EnemyBrain.Tick`은 몸을 움직이지 않음, 기존 `NetworkTransform`이 동기화), 끝날 때 남은 뛰어들기 즉시 완료·달리다 막힌 플레이어 보정, 리셋 때 컨트롤러 복구.
- **Gameplay** `EnemyAnimatorDriver.SetOptionalBool`: 데이터가 정한 bool 이름으로 켬/끔. 없으면 Error 로그.
- **애니메이터** `AC_Enemy_MiniBoss01`: bool `bPhaseLeap`, 상태 `PhaseLeap`(`KillerDoll_AttackForwardHandStandKicks02` 3.33초, 속도 2.083 → 1.6초), Any State → PhaseLeap(`bPhaseLeap`), PhaseLeap → Locomotion(`bPhaseLeap` 꺼짐), 기존 Any State → PhaseChange에 `bPhaseLeap` 꺼짐 조건 추가(뛰어드는 동안 전환 자세로 끌려가지 않게). 클립은 원본 팩 그대로 참조(수정 없음).
- **컷 샷 형식** `FBossPhaseCutShot`(미니보스 2와 공용) 칸 추가 — 0번 값이 기존 동작:
  - `Focus` 보스 / 내 플레이어 / 플레이어 중심(쓰러지지 않은 플레이어들의 가운데, 모두 쓰러졌으면 전원) / 구역 지점(`FocusPointIndex`)
  - `bTrackFocus` 꺼짐 = 샷 시작 위치 고정(기존), 켜짐 = 매 프레임 따라감
  - `Placement` 대상 둘레(기존 각도·거리) / 구역 지점에 고정(`CameraPointIndex`, 대상을 바라봄, 화각만 바뀜)
  - 기준 방향: 보스는 기존처럼 매 프레임 보스 정면, 나머지는 샷 시작 때 고정(내 플레이어 몸 방향·지점 앞 방향).
  - 구역 지점은 그 샷이 시작될 때의 현재 보스 구역(`EnemyBrain.BossArena`)에서 찾는다 → 전장 이동 뒤 샷에서만 쓴다(테스트가 검사). 플레이어 목록은 컷 시작 때 한 번 찾는다.

### 데이터·씬 (모두 임시 — 93번 표 82~85)
| 항목 | 값 | 위치 |
|---|---|---|
| 달려 나가기 / 도착 반경 / 돌기 / 보정 거리 | 2.0초 / 0.5m / 540°/s / 1.5m | `DA_Enemy_MiniBoss01` Phases[0] |
| 뛰어들기 시각·길이·높이 | 4.4초 / 1.6초 / 1.5m, bool `bPhaseLeap` | 같은 곳 |
| 달려 나갈 지점 | (−122, 1.09, 92.8)·(−118, 1.09, 92.8) 남쪽을 봄 | `LV_Game` `MiniBoss01_Arena_Pond/RunOut_Player*` |
| 연못 달리기 시작점 | (−122.5, −0.95, 81)·(−117.5, −0.95, 81) | `RunStart_Player*` |
| 보스 뛰어내릴 지점 | (−120, 1.09, 92.5) 남쪽을 봄 | `Boss_LeapStart` |
| 컷 카메라 지점 | (−121.5, 0.1, 61) 북쪽을 봄(수면 위 0.5m) | `Cut_WaterSouth` (`CutPoints[0]`) |
| 컷 샷 7개 | 위 흐름 표 | `DA_BossPhaseCut_MB1` |

### 네트워크 비용
- NetworkVariable 추가 0. RPC 1개 추가(`ScriptedRunOwnerRpc`), 전환 1회에 플레이어당 2번(달려 나가기 41B, 옮기고 달리기 53B — NGO 직렬화기로 잰 페이로드, 헤더 제외). 보스 뛰어들기는 기존 `NetworkTransform` 위치 동기화 + 애니메이터 bool 2번.

### 변경 파일
- 신규: `Assets/Scripts/Networking/NetworkPlayer.ScriptedRun.cs`, `Assets/Tests/EditMode/MiniBoss01PhaseRunTests.cs`
- 수정: `Combat/Core/FBossRuleConfig.cs`·`BossPhaseStageRules.cs`, `Combat/Data/BossPhaseCutData.cs`, `Gameplay/Enemy/BossArena.cs`·`BossPhaseCutSustain.cs`·`EnemyAnimatorDriver.cs`, `Gameplay/Camera/ThirdPersonFollowCamera.cs`(`SnapYaw`), `Networking/NetworkEnemy.PhaseStage.cs`·`NetworkPlayer.cs`(한 줄)·`NetworkPlayer.Health.cs`(한 줄)
- 데이터·씬: `DA_Enemy_MiniBoss01`, `DA_BossPhaseCut_MB1`, `AC_Enemy_MiniBoss01.controller`, `LV_Game_Gyeongbokgung`(연못 구역 자식 6개 + 배열 4칸). 아트 씬·금군 파일은 건드리지 않았다. 미니보스 2·최종보스 데이터 파일은 바꾸지 않았다(새 칸은 기본값으로 읽힌다).

### 검증 (2026-12-05)
| 항목 | 결과 |
|---|---|
| 컴파일 | 콘솔 Error 0 |
| EditMode 전체 | **1007/1007 PASS** (새 테스트 10개 포함) |
| 미니보스 2 컷 동작 보존 | 형식 확장 **전에** 같은 입력(기준점 (1,2,3), 보스 방향 30°)으로 잰 샷별 카메라 위치·화각 5개를 테스트에 고정 → 확장 후 같음(오차 0.001 안). MB2 샷 3개 모두 보스·둘레·고정으로 읽힘 |
| 새 테스트 10개 | 규칙 3(첫 회만·기본 꺼짐, 진행도·포물선, 데이터 점검), 데이터 2(미니보스 1 값 + 컨트롤러 상태 길이·조건, 다른 보스는 안 함), 컷 3(MB2 보존, 구역 지점 샷은 이동 뒤, 고정 카메라 자세), 씬 1(지점 6개·배열 연결), 전송량 1 |
| Play 1인 / 2인 | **NOT RUN** — 진입 전 개발자에게 확인 필요 |

### Play 체크리스트 (2단계)
1. 체력 60%: 보스 정면 → 올려다봄 → 2.0초에 두 플레이어가 정자 남쪽으로 달리기 시작, 2.3초 앞에서 따라가는 샷(기둥에 카메라가 가리는지 확인).
2. 3.6~3.7초: 연못 물 높이 카메라로 바뀌고 플레이어가 카메라 쪽으로 달려온다. 순간이동이 화면에 보이는지 확인.
3. 4.4초: 정자 끝에서 보스가 물구나무 자세로 뛰어내려 6.0초에 연못 착지, 물튐. 착지 뒤 인사 자세.
4. ~6.9초: 플레이어가 도착 지점에서 멈추고 보스 쪽으로 돈다. 7.0초 시점 복귀 때 카메라가 보스 쪽을 본다.
5. 8초 전투 재개. 2인에서는 상대 플레이어의 달리기(걷기/달리기 애니메이션)가 보이는지.
6. 0.5초 뒤 건너뛰기: 달리기·뛰어들기 없이 도착 지점으로 바로. 달리던 중(4초쯤) 건너뛰기: 보스·플레이어가 도착 지점으로 맞춰짐.
7. 재도전: 0.5초 만에 바로 옮김(달리기 없음).
8. 전환 순간 쓰러져 있던 플레이어: 달리지 않고 도착 지점으로 옮겨짐, 동료가 살릴 수 있음.
9. 미니보스 2 페이즈 전환은 이전과 같다.

### 바닥 돌진으로 바꿈 (2026-12-09, 개발자 "정면에서 보면 공중을 돌진하는 느낌, 바닥에 맞게" → A안 "연못 바닥에서 출발" 승인)
- 원인: 정자 끝(높이 1.09m)에서 도착 지점(−0.95m)까지 직선 + 포물선 1.5m라 연못 위를 날아갔다. 동작은 지상 돌진기(P03) 클립이고 6.5초 샷이 물 높이 정면 카메라라 공중 돌진으로 보였다.
- 변경(코드 없음): `DA_Enemy_MiniBoss01` Phases[0] `BossLeapHeight` 1.5 → **0**, `LV_Game_Gyeongbokgung` `MiniBoss01_Arena_Pond/Boss_LeapStart` (−120, 1.09, 92.5) → **(−120, −0.95, 90)** (방향 그대로 남쪽). 위 표·흐름의 "뛰어내릴 지점·포물선 1.5m"는 이 값으로 읽는다. 시각(6.4~8.0초)·클립·샷은 그대로.
- 전·후 (편집 모드, 경로 33점에서 아래로 레이캐스트해 바닥과의 높이 차를 잼):

  | 항목 | 전 | 후 |
  |---|---|---|
  | 바닥 위 높이 최대 | 2.74m | 0.05m |
  | 이동 거리 / 속도 | 14.64m / 9.15m/s | 12.00m / 7.50m/s |

- 달라지는 점: 5.6초 이동 때 보스가 정자 위가 아니라 정자 바로 앞 연못 바닥에 선다. "정자에서 뛰쳐나온다"는 느낌은 없어진다 — 아쉬우면 B안(앞부분만 뛰어내리고 나머지 바닥 돌진, 코드 변경 필요).
- 위험: 무너진 정자 잔해(§5.42)가 z 90 근처까지 쏟아지면 출발 자세가 잔해에 묻힐 수 있다 — Play에서 확인. 물 깊이 0.6m라 발목~정강이가 잠긴다(도착 지점과 같은 높이).
- 검증: 콘솔 Error 0. EditMode 전체 1216개 중 1213 PASS, 3 FAIL — 이번 변경과 무관(`CameraOcclusionFadeTests.VariantKeepers_CoverEveryEnvironmentHoleVariant`, `MobRulesTests.GameLevelScene_HasPlannedMobs_BowFocusPoint_AndNavMeshData`(씬의 NavMesh 데이터 참조가 체크인된 원본에서도 테스트 기대값과 다름), `TutorialQuestTests.Data_GroupsAreComplete`). `MiniBoss01PhaseRunTests` 전부 PASS. Play NOT RUN.

### 알려진 점·위험
- 정자 위 달리기는 1.6초라 남쪽 끝까지 못 간다(의도). 3단계 먼지 화이트아웃이 2.3~3.6초 샷 끝을 덮는다.
- 2.3초 샷의 기준 방향은 내 플레이어의 몸 방향(샷 시작 때)이라, 달리기 시작 0.3초 안에 다 돌지 못한 경우 각도가 어긋날 수 있다. 기둥 가림도 Play에서 확인해야 한다.
- 각 피어의 컷 시각은 상태 값이 도착한 때 기준이고, 호스트 지시 RPC도 같은 지연을 겪는다 — 3.7초 샷 전환과 3.6초 이동 사이 0.1초 여유.
- 착지 뒤 인사(전환 자세 2초)가 다시 재생된다 — 착지 6.0초 + 2초 = 전환 끝과 맞는다. 다른 자세가 필요하면 컨트롤러만 바꾼다.
- 뛰어드는 동안 보스는 캐릭터 컨트롤러가 꺼져 다른 몸과 부딪치지 않는다(플레이어는 그때 연못 앞쪽에 있음).
- 소유자 쪽 달리기 경로는 소유자의 NavMesh 계산이다(각 피어 같은 씬이라 같은 결과).
