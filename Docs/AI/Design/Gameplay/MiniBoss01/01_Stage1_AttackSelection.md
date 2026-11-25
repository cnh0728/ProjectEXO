# 미니보스 1 §5. 1단계 — 공격 선택 규칙 (2026-11-16)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

### 구조
- `Combat/Core/BossRules.cs` — 순수 C#. 금군의 `MobRules`와 같은 방식(BT 프레임워크 없이 순수 함수 + 상태 객체).
  - `IBossAttackOption : IMobAttackOption` — 거리(`MinRange`·`MaxRange`)·가중치는 일반몹과 같은 뜻이라 그대로 잇고, `bExcludedFromFirstAttack`만 더했다.
  - `BossRuleState` — `NextAttackTime`·`LastAttackIndex`·`bFirstAttackDone`. `Reset()`은 전투 시작·재도전 초기화용.
  - `BossRules.SelectAttack` — 거리 구간을 통과한 후보 중 가중치 랜덤, 직전 행동 × `RepeatWeightScale`, 첫 공격이면 제외 표시된 공격을 뺀다. 후보가 없으면 -1.
  - `BossRules.TickAttack` — 공격 재생 중에는 다시 평가하지 않고, 재생이 끝난 틱에 공격 사이 간격을 잰 뒤, 간격이 지나면 `SelectAttack`. 공격하지 않는 틱은 -1(호출자가 이동).
- `Combat/Core/FBossRuleConfig.cs` — `AttackIntervalMin` 0.7 / `AttackIntervalMax` 1.2 / `RepeatWeightScale` 0.5 (기획 5-4).

### 기획 ↔ 코드
| 기획 (5-3) | 코드 |
|---|---|
| 거리 구간 0~2.5m 근접 / 2.5~5m 돌진 / 5m 초과 추적 | 공격별 `MinRange`·`MaxRange`. 후보 없음 = -1 |
| 가중치 랜덤, 기본 가중치 같음, 직전 행동 ×0.5 | `SelectAttack` |
| 공격 사이 간격 0.7~1.2초 랜덤 | `TickAttack` |
| 첫 공격은 돌진 제외, 2.5m 밖이면 다가감 | `bExcludedFromFirstAttack` → -1 |
| 공격 중 재평가 없음 (3-2 평가 시점) | `TickAttack` |

### 이 단계에 넣지 않은 것
5m 진입 돌진(N12), 페이즈 2 첫 공격(N07)·페이즈별 공격 풀, 타겟, 태세, `FEnemyAttackDefinition`의 `IBossAttackOption` 구현, `EnemyBrain` 연결. 기존 적(훈련 보스·금군)의 동작·데이터·프리팹·씬은 바뀌지 않았다.

### 알려진 점
- 거리가 정확히 2.5m면 근접·돌진 구간이 겹쳐 둘 다 후보가 된다 (금군과 같은 포함 경계).
- 가중치 선택 루프가 `MobRules.SelectAttack`과 거의 같다. 동작 중인 금군 코드를 건드리지 않으려고 합치지 않았다 — 공용 함수로 묶는 것은 제안으로 남긴다.
