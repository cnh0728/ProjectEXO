# 미니보스 1 §5.3 4단계 — 페이즈 전환 (2026-11-16)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

### 구조 (`BossRules.cs`·`FBossRuleConfig.cs`에 추가)
- `FBossRuleConfig.Phases` — 두 번째 이후 페이즈를 순서대로 적는 배열(`FBossPhaseConfig`: `HealthRatioThreshold`·`TransitionDuration`·`AttackPowerMultiplier`·`FirstAttackIndex`). 비어 있으면 페이즈가 없다. 미니보스 1 = 1개(0.6 / 2초 / 1.3 / P07).
- `IBossAttackOption.MinPhase` — 이 페이즈부터 후보가 되는 공격 (P07·P08 = 1). `SelectAttack`에 `Phase` 매개변수 추가.
- `BossRules.TickPhase(State, Cfg, HP 비율, 공격 재생 중, 그로기 중, Now)` → `EBossPhaseEvent{None, TransitionStarted, TransitionEnded}`. 공격 선택보다 먼저 부른다.
- `BossRuleState.bPhaseTransitioning` — 전환 연출 중. **호출자가 이 동안 피해를 0으로 하고(무적) 반응 행동을 하지 않는다** (5단계 연결).
- `BossRules.GetAttackPowerMultiplier` — 현재 페이즈의 공격력 배율. 호출자가 공격 피해에 곱한다 (5단계).
- `TickAttack`: 전환 중에는 공격하지 않고, 전환 직후에는 `FirstAttackIndex` 공격만 고른다.

### 기획 ↔ 코드
| 기획 (5-3 페이즈) | 코드 |
|---|---|
| HP 60% 이하 첫 도달, 1회만 | `TickPhase` — 페이즈가 올라가면 같은 기준으로 다시 전환하지 않는다 |
| 진행 중인 행동은 끝까지 마친 뒤 전환 | 공격 재생 중이면 시작하지 않는다 |
| 그로기 중 60% 도달 → 그로기 종료 후 전환 | 그로기 중이면 시작하지 않는다 |
| 전환 연출 2초, 무적 | `bPhaseTransitioning` (피해 0 적용은 5단계) |
| 공격력 ×1.3 | `GetAttackPowerMultiplier` (30 × 1.3 × 1.7 = 66.3 테스트) |
| P07·P08 추가, 가중치는 기존과 같음 | `MinPhase` |
| 전환 후 첫 공격 P07 고정 (N07) | `bPhaseFirstAttackPending` — 사거리(2.5~5m) 밖이면 다른 공격을 쓰지 않고 -1 |
| 재도전 시 페이즈 1부터 | `BossRuleState.Reset()` |

### 단순화·미룬 것
- N07 "2.5~5m 안에 있는 플레이어에게" — 지금은 현재 타겟과의 거리만 본다. 타겟이 아닌 플레이어가 그 구간에 있어도 그쪽으로 바꾸지 않는다.
- N07 "거리를 2.5~5m로 맞춘다(추적 또는 뒤로 물러남)" — 이동은 5단계. 코어는 `bPhaseFirstAttackPending`으로 알려 주기만 한다.
- 전환 연출 중 HP 0이 될 수 없음(무적)·연계 표시 유지는 5단계 연결에서 확인한다.
