# 최종보스 1단계 — 보스 규칙 코어 확장

상태: implemented (2026-11-27), 컴파일 Error 0, EditMode 717/717 PASS (기존 700 + 신규 17), **1인 Play 2026-11-28: 규칙 PASS, 다가가기·추적 멈춤 FAIL → 수정 후 재확인 PASS (EditMode 755/755)**, 2인 NOT RUN. 결정: DEC-107.

## 목적
최종보스 BT(기획 7-3 N00~N12)에 필요한데 미니보스 1용 `BossRules`에 없던 규칙을 **공통 규칙**으로 더한다. 새 필드는 기본값이 모두 꺼짐이라 미니보스 1·금군·훈련 보스 동작은 그대로다 (`BossActionRulesTests.ExistingBossData_NewFieldsStayOff`).

## 기획 → 데이터 대응
| 기획 | 데이터 (`FEnemyAttackDefinition` / `FBossRuleConfig`) |
|---|---|
| 같은 행동이 구간마다 가중치 다름 (근거리 1·2: 0~2.5m 25, 2.5~4m 50) | `BandWeights` (MinRange·MaxRange·Weight, 첫 번째로 맞는 구간). 비면 기존 `MinRange~Range·Weight` |
| 광역 쿨타임 10초, 쿨타임 중이면 빼고 다시 나눔 | `Cooldown` (행동을 시작할 때부터 셈) |
| 물러나기 FB_M01 (3m, 연속 금지, 세 방향 막히면 제외) | `Kind = Retreat` + `LungeDistance` 3 + 타임라인(Windup·Active·Recovery). 판정 없음 |
| 다가가기(2.5m까지 걷기 후 N08), 추적(10m까지 후 N10) | `Kind = Approach` + `ApproachRange`. 재생 없이 이동, 범위 안에 들어오면 간격 없이 다시 고름 |
| 연격 1·2의 4·5타 변형, 돌진 뒤 휘두르기 | `bChainsToNext` — 배열 다음 항목을 간격 없이 같은 타겟에게 이어서. 다음 항목은 가중치 0 |
| 공격 사이 간격 P1 0.8~1.3 / P2 0.5~1.0 | `FBossPhaseConfig.AttackIntervalMin/Max` (0이면 기본값) |
| 넋 소환: 페이즈 2, 쿨타임 15초, 고를 때마다 40%, 꽃비 직후 고정, 혼자면 국무 공격 쉼 | `FBossRuleConfig.Summon` (`MinPhase`·`Chance`·`Cooldown`·`bForceOnPhaseEntry`) |
| 살아 있고 접속한 플레이어 전원이 들어와야 시작 | `bEngageRequiresAllPlayers` |
| 등 뒤 피격 타겟 변경(R03) 없음 | 기존 `BackHitArcDegrees = 0` (데이터, 4단계). 플레이어 백어택 판정은 플레이어 쪽 값이라 영향 없음 |

## 규칙 세부 (코드)
- 선택 흐름: `Assets/Scripts/Combat/Core/BossRules.cs:45` `TickAttack`
  - 연결 공격: 앞부분이 끝나면 간격·행동 수 없이 뒷부분을 바로 돌려준다 (`BossRules.cs:54`). 직전 행동(×0.5)에는 앞부분만 남는다.
  - 소환 판정은 일반 선택 직전에만 (고정 첫 공격·연결 뒷부분에서는 안 함) (`BossRules.cs:119`). 혼자면 이번 회차를 쉬고 간격만 다시 잰다.
  - 다가가기 선택 시 -1을 돌려주고 `bApproaching`을 켠다 (`BossRules.cs:134`).
- 페이즈 전환은 연결 공격 도중(앞부분이 끝난 틱 포함)에는 시작하지 않는다 (`BossRules.cs:390`). 두뇌가 `TickPhase`를 `TickAttack`보다 먼저 부르기 때문.
- 전환 시작 때 강제 소환 예약 (`BossRules.cs:402`).
- 물러나기 가중치 0 조건 (`BossRules.cs:451`).
- 보조 규칙: `Assets/Scripts/Combat/Core/BossRules.Actions.cs` — 전원 진입 `:9`, 행동 끊기 `:15`, 행동 진행 중 `:24`, 소환 요청 소비 `:29`, 소환 판정 `:36`, 쿨타임 `:56`, 페이즈별 간격 `:79`, 구간 가중치 `:93`.
- 상태: `Assets/Scripts/Combat/Core/BossRuleState.cs` (`PlayingIndex`·`PendingChainIndex`·`bChainContinues`·`bApproaching`·소환 쿨타임·행동 쿨타임 배열).
- 데이터 타입: `Assets/Scripts/Combat/Core/FBossRuleConfig.cs:58` `FBossSummonConfig`, `:67` `EBossActionKind`, `:78` `FBossBandWeight`.

## Gameplay·Networking 연결
- `EnemyBrain`을 partial로 나눔: 보스 부분 → `Assets/Scripts/Gameplay/Enemy/EnemyBrain.Boss.cs` (동작 변경 없는 분리 후 테스트 700/700 PASS, 그 뒤 기능 추가).
  - 물러나기 방향: 타겟 반대·좌·우 중 전투 구역 안이고 `RetreatBlockerMask`에 막히지 않은 방향을 모아(`EnemyBrain.Boss.cs:114`) 무작위 1개. 이동은 Active 구간 동안 몸 방향은 그대로 (`:166`).
  - 소환 요청 → `BossSummonRequested` 이벤트 (`:49`). **구독자는 3단계에서 붙인다.**
  - 그로기·경직(`SetState` 비정상·`Stagger`)에서 `BossRules.InterruptAction` (`EnemyBrain.cs:217`, `:224`).
- `EnemyAttackPlayback`: 판정 없는 행동(`bDealsDamage` false)은 타임라인만 쓰고 무기 판정·투사체를 열지 않음 (`EnemyAttackPlayback.cs:92`, `:113`). 가드 불가 경고도 띄우지 않음 (`EnemyUnparryableWarning.cs:35`).
- `NetworkEnemy.Targeting.cs:24`: 연결 공격 사이에도 타겟 유지. `:30`: 생존 인원을 두뇌에 넘김(혼자 판정).
- `NetworkEnemy.BossFlow.cs:83`: 전원 진입 조건.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| EditMode 전체 (분리만 한 직후) | PASS 700/700 |
| EditMode 전체 (기능 추가 + `BossRules` 파일 분리 후) | PASS 717/717 |
| 신규 `BossActionRulesTests` 17개 (구간 가중치·쿨타임·물러나기 3·다가가기·연결 3·페이즈 간격·소환 4·전원 진입·기존 데이터 꺼짐) | PASS |
| 물러나기 실제 이동·방향 막힘 레이캐스트·연결 공격 재생·2인 | NOT RUN (Play 필요, 데이터가 생기는 4단계 이후) → 2인 외 아래 "1단계 Play 확인" |

## 1단계 Play 확인 (2026-11-28, 개발자 승인 1회 "AI가 실행")
`LV_DEV_Gyeongbokgung` 1인 호스트, `Time.timeScale` 2, 입력 없음. 플레이어를 순간이동으로 거리에 두고 HP를 계속 채우며 `AttackRequested`·공격 재생 끝·`bApproaching`을 기록했다. 시간은 게임 시간(초).

| 항목 | 결과 | 근거 |
|---|---|---|
| 0~2.5m 선택 (71회) | PASS | P01a 14·P04 13·P03 12·M01 12·P02a 11·P07 9. 물러나기가 25%보다 적은 것은 직전 ×0.5·연속 금지·막힘 때문 |
| 2.5~4m 선택 (31회) | PASS | P04 10·다가가기 9·P03 7·P07 5 (기획 25/30/25/20) |
| 4~10m 선택 (55회) | PASS | P08a 26·P06 17·P05 12 (기획 50/25/25) |
| 10m 밖 선택 | 표본 부족 (4회: 추적 3·P05 1) | 추적 중 멈춤 때문 (아래 FAIL) |
| 연결 공격 (P01a→b, P02a→b, P08a→b) | PASS 74/74 | 앞부분이 끝난 그 프레임에 뒷부분 시작 |
| 물러나기 거리 | PASS | 18회 2.1~3.04m (대부분 2.9~3.0) |
| 물러나기 연속 금지 | PASS | 연속 0회 (사이에 다가가기가 끼는 경우는 규칙상 허용) |
| 막힌 구석에서 물러나기 | 부분 확인 | 벽 쪽 구석 54회 선택 중 물러나기 0회. 한 방향만 열린 경우는 시험 위치가 건물 충돌체 안이라 판단 불가 |
| 광역 P07 쿨타임 10초 | PASS | 최소 간격 10.79초 (28회) |
| 공격 사이 간격 페이즈 1 | PASS | 0.81~1.31초, 156회 (1.31은 프레임 단위 오차) |
| 공격 사이 간격 페이즈 2 | PASS | 0.52~0.98초, 20회. 페이즈 2 첫 공격 꽃비 → 넋 강제 소환 |
| 미니보스 1 기존 동작 | PASS | 새 필드 전부 꺼짐(구간·쿨타임·연결·소환 확률 0), 등장 컷씬 → 공격 30회 모두 0~2.5m 항목, 간격 0.73~1.18초(설정 0.7~1.2), 다가가기·소환 없음 |
| **다가가기·추적 중 장애물에 걸리면 공격하지 않음** | **FAIL** | 아래 |
| 콘솔 Error | 0 | |
| 종료 후 씬 | 변경 없음 (DEV·Game·ART dirty 아님) | |

### FAIL — 다가가기·추적이 끝나지 않아 보스가 멈춤
- 관찰 3회: ① 6.5m에서 다가가기(2.5m)를 고른 뒤 게임 시간 180초 동안 공격 0회 ② 11m 추적 중 (-12.0, 244.1)에서 100초 동안 제자리 걸음, 공격 0회 ③ 재현: 국무 (-2.73, 242.62), 플레이어 남쪽 2.77m 기둥 뒤, 다가가기 상태로 50초 동안 속도 2·위치 그대로.
- 원인 ① 길찾기: `Assets/Scripts/Gameplay/Enemy/EnemyBrain.cs:120` — NavMesh 경로는 기둥을 돌아가는데(모서리 (-3.00, 242.67) → (-3.33, 242.33) …), 보스가 첫 모서리 0.3m 안에 있으면 다음 모서리가 아니라 **목적지로 직진**하고 다음 틱에 같은 모서리를 다시 받아 기둥(앞 0.57m)에 계속 부딪친다. 모든 적이 쓰는 공통 코드.
- 원인 ② 규칙: `Assets/Scripts/Combat/Core/BossRules.cs:86` — 다가가기·추적은 거리 안에 들어올 때까지 다른 행동을 고르지 않고, 시간 제한이 없다. 그래서 ①로 걸리면 끝나지 않는다.
- 실제 플레이 영향: 플레이어가 기둥 뒤 2.5~4m(또는 10m 밖)에 서 있으면 국무가 공격하지 않는다.

### 수정 (2026-11-28, 개발자 "A+B로 진행", DEC-107 추가)
- A 길찾기: `Assets/Scripts/Gameplay/Enemy/EnemyBrain.cs:130` `PickWaypoint` — 경로를 구할 때 이미 0.3m 안인 모서리를 건너뛰고 다음 모서리를 고른다. 남은 모서리가 없으면 목적지. 호출 `:113`. 순찰·추격 포함 모든 적.
- B 시간 제한: 데이터 `FEnemyAttackDefinition.ApproachTimeout` (`FEnemyCombatConfig.cs:34`, 기본 0 = 제한 없음). 다가가기 시작 때 포기 시각을 잡고(`BossRules.cs:141`, 상태 `BossRuleState.ApproachGiveUpTime`), 지나면 지금 거리에서 다시 고른다(`BossRules.cs:90`). 직전 행동은 다가가기라 ×0.5가 그대로 붙는다.
- 최종보스 임시값: 다가가기 3초(정상 약 0.75초), 추적 6초. 다른 적은 0.
- 테스트(신규 4): `TickAttack_ApproachTimeout_GivesUpAndPicksAtCurrentDistance`, `TickAttack_ApproachTimeoutZero_KeepsApproaching`, `FinalBossDataTests.ApproachActions_HaveTimeout`, `FinalBossDataTests.PickWaypoint_SkipsCornerAlreadyReached`. 미니보스 1 `ApproachTimeout` 0 검사를 `ExistingBossData_NewFieldsStayOff`에 더함.

### 수정 후 1인 Play 재확인 (2026-11-28, 개발자 승인 1회 "AI가 실행", 1배속)
| 항목 | 결과 | 근거 |
|---|---|---|
| A만: 같은 기둥 뒤 재현(시간 제한 무한으로 강제) | PASS | 0.45초 만에 기둥을 돌아 2.49m 도착 → 연격 시작 (수정 전 50초 제자리) |
| B 다가가기: 다가가는 동안 보스를 제자리에 묶음 | PASS | 3/3회 정확히 3.00초 뒤 포기 → 같은 거리 공격 선택 |
| B 추적: 11m에서 묶음 | PASS | 4/4회 6.01초 뒤 포기 → 원거리 공격 |
| 묶지 않은 11m 추적 | PASS | 7회 중 4회 0.1~4.7초에 도착, 3회는 6초 뒤 포기 (아래 "전투 구역 뒤쪽") |
| 경기장 무작위 위치 17곳 | PASS | 공격 36회, 요청 사이 최대 4.89초, 다가가기·추적 4회 모두 1.6초 안 |
| 일반 몹 순찰 (`Mob01_Z02_A_M1`) | PASS | 1m/s로 A↔B 왕복, 끝에서 되돌아감 |
| 일반 몹 추격·공격 | PASS | 5m에서 발견 → 3.5m/s 접근 → 공격 6회, 밀려나면 다시 붙음 |
| 콘솔 Error / 종료 후 씬 | 0 / 변경 없음 | |

### 새로 찾은 위험 — 전투 구역 뒤쪽 띠 (미수정, 레벨 결정 필요)
`FinalBoss_Arena`(z 229.2~257.2)가 근정전 뒷벽(z ≈ 256.1) 바깥 약 1m까지 덮는다. 그 띠(예: (-3.06, 257.07))는 NavMesh상 구역 밖 서쪽 문(x ≈ -16)으로 돌아가야만 닿아, 국무가 구역 경계(-14.2, 243.5)에 막힌다. 위 3회의 6초 포기가 이것이며 B로 공격은 다시 이어진다. 플레이어가 건물 뒤로 돌아 이 띠로 들어오면 전투가 시작되고 잠금 때문에 띠에 갇힐 수 있다 → 구역 z 끝을 뒷벽 안쪽으로 줄이는 것을 권장 (씬 변경이라 승인 필요).

## 남은 위험
- 물러나기 방향 기준이 "가장 가까운 플레이어"가 아니라 현재 타겟이다 (`shortcut:` 주석). 타겟 주기 전환과 어긋나면 바꾼다.
- ~~진입 돌진(`TickEntryLunge`)은 행동 쿨타임을 보지 않는다~~ → 2026-11-30 병합 정리에서 해소: 진입 돌진도 시각(`Now`)을 받아 행동 쿨타임을 본다. 최종보스는 진입 돌진을 끈다.
- 2026-11-30 DEC-113: 소환·물러나기 막힘은 `FinalBossAttackRules.cs`(소환 상태 포함), 물러나기 방향·소환 이벤트·공격 중 돌기는 `EnemyBrain.FinalBoss.cs`(`FinalBossBrain`)로 옮겼다. 공격 선택 흐름은 `BossAttackRules.cs`. 아래 줄 번호는 옮기기 전 기준 (`Design/Gameplay/Boss_RuleStructure.md`).
- 2026-11-30 병합 정리: 행동 쿨타임 저장소를 미니보스 1(cs:98)의 `BossRuleState.GetReadyTime`/`SetReadyTime` 하나로 합쳤다(`CooldownUntil` 제거). `IBossAttackOption.Chance`(기본 1)도 공통으로 적용된다. `TickAttack` 인자 순서는 `…, Now, RandomChance, RandomSummon, bAlone, bRetreatBlocked`.
- 다가가기 중 타겟이 계속 도망가면 계속 쫓는다 (기획상 의도와 같다고 판단, Play에서 확인).
