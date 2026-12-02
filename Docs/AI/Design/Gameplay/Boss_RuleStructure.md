# 보스 규칙 상속 구조 (보스별 파일 분리)

- 상태: implemented (2026-11-30, DEC-113)
- 관련: DEC-066(보스 규칙 코어), DEC-107(최종보스), DEC-111(미니보스 1 이동 행동)

## 목적
보스 3개(미니보스 1·2: 팀원, 최종보스: 개발자)를 동시에 개발하면서 `BossRules.cs`·`EnemyBrain.cs`의 `TickBoss`에 두 사람이 기능을 덧붙여 병합 충돌이 났다(cs:98·99 병합, 2026-11-30). 공통 흐름은 한 곳에 두고, **보스 고유 동작은 하위 클래스 파일에만** 쓰게 해서 서로 같은 파일을 고칠 일을 줄인다.

## 기존 동작
- `BossRules`(static)가 공격 선택·소환·물러나기 막힘까지 한 함수(`TickAttack`)에서 처리하고, 보스마다 다른 입력(`RandomSummon`·`bAlone`·`bRetreatBlocked`)이 공통 시그니처에 붙어 있었다.
- `EnemyBrain.TickBoss` 한 함수에 미니보스 1 이동 행동(`BeginBossMove`)과 최종보스 물러나기·소환·공격 중 돌기가 함께 있었다.

## 구조
| 층 | 공통 (같이 쓰는 파일) | 최종보스 | 미니보스 1 |
|---|---|---|---|
| Core 규칙 | `Combat/Core/BossAttackRules.cs` — 공격 선택 흐름, 훅 `SkipsThisRound`·`IsBlocked`·`Reset` | `Combat/Core/FinalBossAttackRules.cs` — 넋 소환(혼자면 공격 쉼)·물러나기 막힘, 소환 상태 | (고유 규칙 없음 → 기본 규칙) |
| Gameplay 두뇌 | `Gameplay/Enemy/EnemyBrain.Boss.cs` — `TickBoss` 공통 흐름, 중첩 `BossBrain`(훅 `BeforeAttackTick`·`AfterAttackTick`·`OnAttackStarted`·`PlayingMotion`·`Reset`) | `Gameplay/Enemy/EnemyBrain.FinalBoss.cs` — `FinalBossBrain`, 물러나기 방향·이동, 소환 이벤트 | `Gameplay/Enemy/EnemyBrain.MiniBoss01.cs` — `MiniBoss01Brain`, 이동 행동(`EnemyBrain.BossMove.cs` 호출) |
| 데이터 | `FBossRuleConfig.RuleSet` (`EBossRuleSet`: Default 0 · MiniBoss01 1 · MiniBoss02 2 · FinalBoss 3) | `DA_Enemy_FinalBoss` RuleSet 3 | `DA_Enemy_MiniBoss01` RuleSet 1 |

- 미니보스 2 (2026-12-01, DEC-122): Core `Combat/Core/MiniBoss02AttackRules.cs`(뒤·좌·우가 모두 막히면 물러나기 제외), 두뇌 `Gameplay/Enemy/EnemyBrain.MiniBoss02.cs`(`MiniBoss02Brain` — 물러나기는 최종보스 파일의 방향 찾기·이동 함수를 그대로 부르고, 곡선 이동 공격은 `EnemyBrain.BossMove.cs`). 데이터 `DA_Enemy_MiniBoss02` RuleSet 2 (4단계). 상세 [MiniBoss02/03](MiniBoss02/03_Stage3_Brain.md).
- `BossRules`(static)에는 타겟·페이즈·전투 시작·가중치 도우미만 남고, `BossRules.TickAttack`·`TickEntryLunge`·`SelectAttack`은 `BossAttackRules.Default`로 넘기는 얇은 함수다(기존 호출·테스트 유지). 시그니처는 cs:98 그대로 `…, Now, RandomChance = 0f`.
- `BossBrain`은 `EnemyBrain` 안의 중첩 클래스라 private 멤버를 그대로 쓴다. 컴포넌트를 나누지 않아 프리팹·씬 참조는 바뀌지 않는다.
- 상태: 공통 상태는 `BossRuleState`, 보스 고유 상태는 하위 클래스 인스턴스(예: 최종보스 소환 쿨타임 `FinalBossAttackRules.SummonCooldownUntil`). 두뇌는 적마다 하나씩 만들고 `EnemyBrain.ResetBoss`가 `Reset`을 부른다.

## 데이터 흐름 (호스트, 매 틱)
`EnemyBrain.TickBoss` → `BossRules.TickPhase` → `Logic.BeforeAttackTick`(최종보스: 물러나기 방향 계산·혼자 여부·소환 난수를 규칙에 넣음) → `Logic.Rules.TickAttack`(공통 흐름 + 하위 클래스 훅) → `Logic.AfterAttackTick`(최종보스: 소환 요청 → `BossSummonRequested`) → `TickEntryLunge` → 재생 중이면 `Logic.PlayingMotion`, 시작하면 `Logic.OnAttackStarted`.

## 새 보스·기능 추가 방법
- **공통 기능만 쓰는 보스**: `RuleSet = Default`, 데이터·프리팹만 추가 (코드 없음, DEC-027).
- **보스 고유 동작이 있는 보스** (예: 미니보스 2): ① `EnemyBrain.MiniBoss02.cs`에 `MiniBoss02Brain : BossBrain` ② 필요하면 `Combat/Core/MiniBoss02AttackRules.cs`(`BossAttackRules` 상속) ③ `EnemyBrain.Boss.cs`의 `BossBrain.Create`에 case 한 줄 ④ 에셋 `RuleSet = MiniBoss02`. 공통 파일 수정은 ③ 한 줄이다.
- 훅이 모자라면 공통 파일에 `virtual` 훅을 하나 더하는 것만 공통 변경으로 한다(기존 동작은 기본 구현이 그대로 유지).

## 피할 수 없는 공통 변경 (충돌 가능)
- `EBossRuleSet` 값·`BossBrain.Create` case 추가, 새 공통 훅, 공통 데이터 필드(`FEnemyAttackDefinition`·`FBossRuleConfig`).
- 공용 테스트 파일 `BossRulesTests.cs`. 보스 고유 테스트는 보스별 파일(`BossActionRulesTests`·`BossSummonTests`·`FinalBossDataTests` / `BossMoveRulesTests`·`BossHitReactionTests`)에 둔다.

## 계획 대비 바뀐 점
- 계획의 "데이터 클래스 `FEnemyAttackDefinition`·`FBossRuleConfig`를 partial로 보스별 파일 분리"는 **하지 않았다.** partial로 나누면 필드 선언 순서가 컴파일 파일 순서를 따르게 되어, 누가 DA 에셋을 다시 저장할 때 YAML 필드 순서가 통째로 바뀐다(모든 적 DA). 이러면 에셋 병합 충돌이 오히려 늘어난다. 필드는 지금처럼 보스별 묶음(최종보스 묶음 / `[Header("이동 행동")]` 묶음)으로 같은 파일에 둔다.
- 미니보스 2는 `EBossRuleSet.MiniBoss02` 값만 두고 클래스는 만들지 않았다(쓰일 때 위 방법으로 추가).

## 변경 파일
- 추가: `Assets/Scripts/Combat/Core/BossAttackRules.cs`, `FinalBossAttackRules.cs`, `Assets/Scripts/Gameplay/Enemy/EnemyBrain.FinalBoss.cs`, `EnemyBrain.MiniBoss01.cs` (+ `.meta`)
- 변경: `BossRules.cs`(공격 선택 흐름 이동, 소환 강제 제거), `BossRules.Actions.cs`(소환 함수 이동, 도우미 internal), `BossRuleState.cs`(소환 상태 제거), `FBossRuleConfig.cs`(`RuleSet`·`EBossRuleSet`), `EnemyBrain.Boss.cs`(공통 흐름 + `BossBrain`), `DA_Enemy_MiniBoss01.asset`·`DA_Enemy_FinalBoss.asset`(`RuleSet` 한 줄), `BossActionRulesTests.cs`(최종보스 규칙 인스턴스 사용·RuleSet 검사 추가)
- 동작 변경 없음: 미니보스 1은 이동 행동만, 최종보스는 물러나기·소환·공격 중 돌기만 데이터에 있으므로 두뇌를 나눠도 같은 동작이다 (DA 확인: MiniBoss01 `bIsMove` 2개·Retreat/Approach 0, FinalBoss `bIsMove` 0·Retreat/Approach 3).

## 검증 (2026-11-30)
| 항목 | 결과 |
|---|---|
| 컴파일 (`dotnet build` 테스트 포함, Unity 콘솔 Error) | PASS, 오류 0 |
| EditMode 전체 (Unity) | 785/786 PASS. 실패 1 `EnemyFeedbackTests.MiniBoss01Feedback_AttackCueCount_MatchesCombatData` (공격 10 / 연출 칸 8) — cs:98에서 `DA_EnemyFeedback_MiniBoss01.asset`이 체크인되지 않은 기존 문제, 이번 변경과 무관 |
| 1인 Play | PASS (아래) |
| 2인 Play | NOT RUN |

### 1인 Play (2026-11-30, 개발자 승인 1회 "AI가 실행")
`LV_DEV_Gyeongbokgung` 1인 호스트, `Time.timeScale` 2, 입력 없음. 플레이어는 순간이동, HP는 계속 채움. `AttackRequested`·`BossSummonRequested`·보스 위치를 기록했다 (시간은 게임 시간). 에디터에 열려 있던 LV_Game·LV_ART는 실행 전에 닫았다가 끝난 뒤 다시 열었다 (변경 없음).

| 항목 | 결과 | 근거 |
|---|---|---|
| 두뇌 연결 | PASS | `MiniBoss01_Z03` → `MiniBoss01Brain`·`BossAttackRules`, `FinalBoss_Z06` → `FinalBossBrain`·`FinalBossAttackRules` |
| 미니보스 1 M01 물러나기 (0.7m) | PASS | 5회, 매번 1.96m 뒤로(거리 0.70 → 2.66), 1.67초, 사용 간격 9.4~13.2초 (쿨다운 8초) |
| 미니보스 1 M02 도약 (5m 넘음) | PASS | 구역 안에서 4회, 4.25~4.34m 이동해 타겟 앞 1.03m, 2.5초, 간격 13.0초 이상 (쿨다운 10초) |
| 미니보스 1 그 밖 | PASS | 등장 컷씬 → 전투, 연격·돌진 선택 정상, 페이즈 전환 |
| 최종보스 물러나기 | PASS | 14회, 2.31~3.04m, 모두 구역 안. 방향은 정반대(dot 1.0) 또는 옆(dot ≈ 0) |
| 최종보스 꽃비 다음 넋 강제 소환 | PASS | 꽃비 406.2초 → 다음 선택 409.4초에 소환 |
| 넋 소환 쿨타임 15초·40% | PASS | 6회, 간격 15.8~21.5초 |
| 혼자 남았을 때 소환 뒤 쉼 (2.6초) | PASS | 6회 모두 다음 공격까지 2.60~2.62초 |
| 공격 중 타겟 쪽 돌기 (`FB_P06`) | PASS (1회) | 0.5초에 옆으로 4m 비키자 37° 돌아 끝에 오차 0° |
| 재도전 초기화 | PASS | 소환 쿨타임 515.5 → 0, 페이즈 0, `PreFight` |
| 콘솔 Error / 종료 후 씬·에셋 | 0 / 변경 없음 (DA 차이는 `RuleSet` 한 줄씩뿐) | |

- 시험 설정 때문에 생긴 것(결함 아님): 플레이어를 구역 밖 8m에 두면 미니보스 1이 구역 경계에서 멈춰 M02 이동이 0m가 되고 공격하지 않는다(`BossArena.ClampMotion`, 기존 동작). 초기화 직후 플레이어가 구역 안에 있으면 바로 다시 전투가 시작된다.

## 미해결 위험
- 2인 Play 미확인 (두 번째 플레이어가 있을 때 `bAlone` false → 쉬지 않음은 EditMode 테스트로만 확인).
- `RuleSet`이 비어 있는(0) 에셋은 기본 두뇌라 보스 고유 동작이 꺼진다. `BossActionRulesTests.BossData_RuleSet_PicksBossOwnBrain`이 두 보스 에셋을 검사한다.
