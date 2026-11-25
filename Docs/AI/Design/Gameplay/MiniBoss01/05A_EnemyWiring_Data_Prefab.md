# 미니보스 1 §5.4 5-A단계 — 적 동작 연결·데이터·프리팹 (2026-11-16)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

개발자 승인(2026-11-16 "권장안대로 시작"): ① `EEnemyState`에 페이즈 전환 값 8 추가(5-B에서 넣는다) ② 넉백을 적마다 끄는 옵션, 미니보스 1만 끔 ③ 5단계를 5-A·5-B로 나눔.

### 코드
- `FEnemyAttackDefinition` — `IBossAttackOption` 구현. 필드 `bExcludedFromFirstAttack`·`MinPhase` 추가(기본 false·0).
- `FEnemyCombatConfig` — `bUsesBossRules`(기본 false)·`Boss`(`FBossRuleConfig`)·`bKnockbackImmune`(기본 false) 추가. `FBossRuleConfig`에 `WalkWithinRange` 5·`WalkSpeed` 2.
- `EnemyBrain` — `bUsesBossRules`인 적은 `TickBoss`: 매 틱 `BossRules.TickAttack` → 공격이면 요청, 아니면 타겟에게 이동(5m 밖 `MoveSpeed` = 추적, 안 `Boss.WalkSpeed` = 걷기, `StopDistance` 안이면 바라보기만). 공격 중에는 방향 고정 + 돌진 이동. `Boss`(상태)·`ResetBoss()` 추가. 이동은 금군과 같은 NavMesh 경로.
- `NetworkEnemy` — `ServerSelectBossTarget`: 생존·접속 플레이어로 후보를 만들어 `BossRules.SelectTarget`. 공격 재생 중에는 다시 고르지 않는다. 피격 시 `BossRules.NotifyHit`(상태 Normal일 때만), `bKnockbackImmune`이면 넉백 생략, 리셋 시 `Brain.ResetBoss()`.
- 꽃자리 영역(`bOnStage`)은 아직 항상 false로 넘긴다 (6단계).
- 기존 적: `bUsesBossRules`·`bKnockbackImmune`이 꺼져 있어 훈련 보스·금군의 경로는 그대로다 (`ExistingEnemyData_DoesNotUseBossRules`).

### 데이터 `Assets/Data/Combat/DA_Enemy_MiniBoss01.asset`
HP 10000, 태세 100, 추적 4.5 / 걷기 2 m/s, 그로기 4초 ×2, 태세 표 10·20·50, 단독 축적 끔, 넉백 끔, 패링 경직 0초, 페이즈 1개(60% / 2초 / ×1.3 / 첫 공격 6번 = P07).

| # | ID | 거리(m) | 피해 | 타수 | 반격 | 가드 | 넉백 | 비고 |
|---|---|---|---|---|---|---|---|---|
| 0 | MB1_P01 | 0~2.5 | 24 | 3 | O | O | 0 | 연격 |
| 1 | MB1_P02 | 0~2.5 | 25.5 | 3 | O | O | 0 | 연격 |
| 2 | MB1_P03 | 2.5~5 | 51 | 1 | X | X | 2 | 돌진 5m, 첫 공격 제외 |
| 3 | MB1_P04 | 2.5~5 | 51 | 1 | X | X | 2 | 돌진 5m, 첫 공격 제외 |
| 4 | MB1_P05 | 0~2.5 | 28.5 | 1 | O | O | 1 | 근거리 (가드 풀림은 5-B) |
| 5 | MB1_P06 | 0~2.5 | 28.5 | 1 | O | O | 1 | 근거리 |
| 6 | MB1_P07 | 2.5~5 | 51 | 1 | X | X | 2 | 돌진, 페이즈 2 |
| 7 | MB1_P08 | 0~2.5 | 30.9 | 1 | O | O | 1 | 근거리, 페이즈 2 |

- 피해 = 공격력 30 × 기획 배율(페이즈 1 기준). 페이즈 2의 ×1.3은 5-B에서 곱한다.
- **[임시]**: 예고·판정·빈틈 시간(연격 0.6 / 0.2 × 3타 / 1.0, 근거리 0.6 / 0.25 / 0.9, 돌진 0.8 / 0.5 / 1.5), 타 사이 간격, 돌진 거리 5m, 애니메이션 트리거(`Attack0`·`Attack1` 재사용). [2026-11-16 변경] 여기 적었던 "칼 궤적 길이 `BladeLength` 1.8m"는 읽지 않는 필드라 효과가 없었다 — 실제 판정 길이는 프리팹의 `WeaponTrace.BladeLength` 2.4m (§6.2 수정). 기획 값은 `[TBD: 에셋 구매 후]`.

### 프리팹 `Assets/Prefabs/PF_Enemy_MiniBoss01.prefab`
`PF_Enemy`의 프리팹 베리언트. 바꾼 것은 `EnemyBrain.Data` = `DA_Enemy_MiniBoss01` 하나. 모델·애니메이터·무기는 `PF_Enemy` 그대로(임시 휴머노이드, 개발자 지시). 크기 2.3m·머리·발 비율은 적용하지 않았다. `DefaultNetworkPrefabs.asset`에 NGO가 자동 등록했다. **씬에는 배치하지 않았다.**

### 기존 규칙과 충돌 — 예고 이미지 (결정 대기)
기획 3-1은 "반격 불가 공격은 별도 예고 이펙트 없이 동작 크기로 구분"인데, 기존 테스트 `EnemyAttackDataTests`(DEC-063)는 가드 불가 공격이 있는 모든 적 데이터에 예고 이미지를 요구한다. 개발자 지시(DEC-063)가 기획보다 우선이라 **훈련 보스와 같은 임시 이미지(`T_FX_UnparryableWarning`)를 넣었다** — 돌진 P03·P04·P07 준비 동작 동안 머리 위에 표시된다. 기획대로 없애려면 DEC-063 범위를 바꾸는 결정이 필요하다.
