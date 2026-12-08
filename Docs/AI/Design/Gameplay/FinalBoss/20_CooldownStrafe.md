# 20 — 공격 사이 쿨타임 횡이동 (2026-12-09)

상위: [Enemy_FinalBoss.md](../Enemy_FinalBoss.md) · 상태: **implemented**, 콘솔 Error 0, 대상 EditMode PASS, Play NOT RUN. 결정: DEC-174.

## 1. 목적
보스가 타겟 앞에서 다음 공격을 기다리며 가만히 서 있는 것이 어색하다(개발자). 타겟을 본 채 옆으로 천천히 걷되, 벽을 뚫지 않게 가까운 벽 반대쪽으로 간다.

## 2. 동작
- 위치: `EnemyBrain.Boss.cs`의 "멈추는 거리 안, 다음 공격까지 대기" 분기(예전 `Vector3.zero`)가 `BossCooldownStrafe`를 부른다. 다가가기·물러나기·공격 재생 중에는 쓰지 않는다.
- 방향 고르기 (`BossStrafeRules.ChooseSide`, 순수 C#): 좌우 트인 거리 차가 `CooldownStrafeSideHysteresis` 이하면 걷던 방향 유지, 아니면 더 트인 쪽.
- 트인 거리 (`EnemyBrain.BossStrafe.cs`): 좌우로 `CooldownStrafeProbeDistance`를 3등분해 전투 구역 `Contains`로 잰 뒤, 몸 중간 높이에서 `Physics.RaycastNonAlloc`(기존 `RetreatHits` 버퍼, `RetreatBlockerMask`)로 물체까지 거리를 잰다. 자기 몸은 뺀다.
- 0.5초 넘게 쉬었다가 다시 시작하면 방향을 무작위로 고른다(매번 같은 쪽으로만 가지 않게).
- 벽 관통 방지는 기존 이동 경로(CharacterController 충돌 + 전투 구역 `ClampMotion`)가 그대로 맡는다.
- 애니메이션: `StrafeX` = 방향 × 속도 / `MoveSpeed`. `EnemyAnimatorDriver.SetStrafe`가 감쇠해서 넣고, 파라미터가 없는 컨트롤러는 건너뛴다(다른 적 영향 없음). 호스트만 계산하고 NetworkAnimator가 동기화한다.

## 3. 데이터
| `FBossRuleConfig` | 기본 | 국무 (`DA_Enemy_FinalBoss`) |
|---|---|---|
| `CooldownStrafeSpeed` (m/s, 0 = 끔) | 0 | 1 |
| `CooldownStrafeProbeDistance` (m) | 3 | 3 |
| `CooldownStrafeSideHysteresis` (m) | 0.5 | 0.5 |

`AC_Enemy_FinalBoss` `Locomotion`: 1D(Speed) → FreeformCartesian2D(StrafeX, Speed). 자식 Idle (0,0), Walk (0,0.44), Run (0,1), `A_Hero_DualBlade_WalkStrafe_Left` (-0.355, 0), `_Right` (0.355, 0). 옆걸음 클립 원래 속도 약 1.6m/s라 1m/s에서는 발이 조금 미끄러질 수 있다(Play에서 확인).

## 4. 검증
| 항목 | 결과 |
|---|---|
| 컴파일·콘솔 Error | PASS (0) |
| `BossStrafeRulesTests`(방향 고르기 3, 국무 데이터 속도 > 0·컨트롤러 2D 블렌드) | PASS |
| Play 1인·2인 | NOT RUN |

### Play 체크리스트
1. 공격 사이 대기 중 타겟을 본 채 옆으로 천천히 걷는지, 다리 동작이 옆걸음인지(미끄러짐 정도).
2. 벽·기둥·전투 구역 끝 가까이에서 반대쪽으로 가는지, 좌우로 떨지 않는지.
3. 벽을 뚫거나 전투 구역 밖으로 나가지 않는지.
4. 2인: 접속자 화면에서도 옆걸음 동작이 보이는지.

## 5. 위험
- `RetreatBlockerMask`가 Everything이라 다른 플레이어도 벽처럼 잰다(그 반대쪽으로 감 — 의도와 크게 다르지 않음).
- `EnemyAnimatorDriver.cs`, `FEnemyCombatConfig` 관련 파일, `DA_Enemy_FinalBoss`, `AC_Enemy_FinalBoss`는 이 작업 전부터 Pending Changes에 있던 파일이라 체크인 때 함께 묶인다.
