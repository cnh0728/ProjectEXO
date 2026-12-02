# 미니보스 2 3단계 — 두뇌 (물러나기·곡선 이동 공격)

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 결정: DEC-122 · 구조: [Boss_RuleStructure](../Boss_RuleStructure.md)
상태: implemented (2026-12-01), 컴파일 Error 0, EditMode 827/828 PASS (신규 5 전부 PASS, 실패 1건은 기존 `FinalBossDataTests.ActionClips_StayNearGround`), Play NOT RUN (보스 프리팹은 4단계).

## 목적
기획 6-3의 행동 선택·이동 규칙 가운데 공용 코드에 없던 것만 만든다. 나머지는 4단계 데이터로 붙는다.

## 기획 → 구현
| 기획 | 처리 |
|---|---|
| 거리 구간·가중치 표, 직전 행동 ×0.5, 같은 행동 두 번·P04 → P07 금지 | 기존 `FBossBandWeight`·`RepeatWeightScale`·`BlocksNext` — 4단계 데이터 |
| 추적 4.5 / 걷기 2m/s (6m 기준), 페이즈 2 간격 0.4~0.8초·공격력 ×1.3·P04 추가 | 기존 `MoveSpeed`·`WalkWithinRange`·`WalkSpeed`·`FBossPhaseConfig`·`MinPhase` — 4단계 데이터 |
| 페이즈 2 첫 공격 P04 고정, 2.5~6m로 맞춤 | 기존 `FirstAttackIndex` + 사거리보다 가까우면 뒤로 걷기 (`EnemyBrain.Boss.cs`) — 4단계 데이터 |
| M01 물러나기: 뒤·왼·오른 중 막히지 않은 방향 무작위 3m, 셋 다 막히면 제외 | **새로**: `MiniBoss02AttackRules.IsBlocked` + `MiniBoss02Brain`이 최종보스 파일의 `FindRetreatDirections`·`RetreatMotion`을 그대로 부름 |
| P03 돌며 이동 / P04·P07 타겟 쪽 도약하며 공격 | **새로**: 판정 공격도 `MoveCurve`에 키가 있으면 곡선대로 이동 (`bHasMoveCurve`) |
| 이동 경로·착지 지점이 벽 너머 | 벽·구역 경계 앞에서 멈추고 동작은 끝까지 재생 (DEC-111과 같은 처리) |

## 변경 파일
- `Assets/Scripts/Combat/Data/FEnemyCombatConfig.cs:158` — `bHasMoveCurve` (MoveCurve 툴팁에 설명 추가)
- `Assets/Scripts/Gameplay/Enemy/EnemyBrain.BossMove.cs:19` — 이동 시작 조건 `bIsMove || bHasMoveCurve`. 판정은 `bIsMove`가 꺼져 있으면 그대로 열린다
- `Assets/Scripts/Gameplay/Enemy/EnemyBrain.Boss.cs:128` — `EBossRuleSet.MiniBoss02` → `MiniBoss02Brain`
- 새 파일: `Assets/Scripts/Combat/Core/MiniBoss02AttackRules.cs`, `Assets/Scripts/Gameplay/Enemy/EnemyBrain.MiniBoss02.cs`
- 최종보스 파일은 고치지 않았다 (개발자 결정 A-①).

## 기존 보스 영향
공용 이동 조건이 넓어졌지만, 현재 `DA_Enemy_*` 가운데 이동 곡선에 키가 있는 항목은 미니보스 1의 M01·M02(둘 다 `bIsMove`)뿐이라 동작이 같다. `ExistingBossData_MoveCurveOnlyOnMoveActions`가 이 상태를 지킨다 (미니보스 2 데이터는 제외).

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (콘솔 Error) | PASS (0) |
| `MiniBoss02BrainRulesTests` 5개 — 막히면 물러나기 제외 / 열리면 고를 수 있음 / 페이즈 1에서 P04 제외 / P04 다음은 P07·P04 제외 / 기존 보스 이동 곡선 보호 | PASS (첫 실행에서 테스트 보조 함수가 간격 0이라 직전 행동이 덮이는 테스트 결함 1건 → 간격 0.5초로 고쳐 PASS) |
| EditMode 전체 | 827/828, 실패 1건 기존 |
| Play (물러나기 방향·도약 착지·벽 앞 멈춤) | NOT RUN — 4단계 프리팹 이후 |

## 남은 위험
- 물러나기 방향 함수는 최종보스 파일에 있다. 그 파일에서 함수 이름·동작이 바뀌면 미니보스 2도 바뀐다 (컴파일이 잡음).
- `FindRetreatDirections`는 가장 가까운 플레이어 대신 현재 타겟 기준 (최종보스와 같은 shortcut).
