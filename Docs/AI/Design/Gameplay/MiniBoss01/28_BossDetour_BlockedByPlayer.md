# 미니보스 1 §5.28. 다른 플레이어 몸에 막히면 옆으로 돌아가기
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-107](../../../Decisions/EnemyMiniBoss01/DEC-107.md)

## 목적
타겟이 아닌 플레이어가 길을 막고 서 있어도 보스가 멈추지 않고 타겟에게 간다. 막은 플레이어가 보스를 무한히 묶어 두는 악용을 막는다.

## 기존 동작
- 보스 접근(N13)은 `EnemyBrain.SteerDirection` — 내비 메시 경로의 다음 모서리로 직선 이동. 내비 메시에는 플레이어가 없다.
- 보스(반지름 0.6)·플레이어(0.35) `CharacterController`는 서로 막힌다. 정면으로 막히면 미끄러질 방향이 없어 제자리에 멈춘다.

## 설계
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Core/BossDetourRules.cs` (신규) | `BossDetourState`(막힌 시작 시각·우회 끝 시각·방향), `ReportMotion`(막힘 판정), `Steer`(우회 방향), `SideHint`(부딪힌 지점이 진행 방향 오른쪽 +, 왼쪽 −) |
| `Scripts/Combat/Core/FBossRuleConfig.cs:21` | `DetourBlockedSpeedRatio`·`DetourBlockedSeconds`·`DetourDuration`·`DetourForwardWeight`. 앞 셋 중 하나라도 0이면 꺼짐 |
| `Scripts/Gameplay/Enemy/EnemyBrain.cs:485` | 접근 이동 방향을 `BossDetourRules.Steer`로 바꿔 쓴다 |
| `Scripts/Gameplay/Enemy/EnemyBrain.cs:320`·`:399` | `Controller.Move` 앞뒤 위치 차이로 실제 속도를 재 `ReportMotion`에 넘긴다 |
| `Scripts/Gameplay/Enemy/EnemyBrain.cs:413` | `OnControllerColliderHit` — 다른 `CharacterController`에 부딪힌 지점 기록 |
| `Scripts/Gameplay/Enemy/EnemyBrain.cs:396` | 재도전 초기화(`ResetBoss`)에서 우회 상태도 지움 |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | 0.3 / 0.3초 / 0.6초 / 0.35 [임시] |

- 일반몹 이동(`TickMob`)은 바꾸지 않았다. 네트워크 메시지 변화 없음 (보스 위치는 호스트가 움직이고 NetworkTransform으로 동기화).
- 같은 작업에서 `EnemyBrain.cs`·`FBossRuleConfig.cs`의 주석을 지웠다(DEC-077, 동작 변화 없음). `EnemyBrain.cs` 521줄.

## 검증
- 컴파일 Error 0. EditMode 710/710 PASS.
- 추가 테스트 `Tests/EditMode/BossDetourRulesTests.cs` 8개: 잘 움직이면 우회 없음, 캐릭터가 아닌 것에 막히면 우회 없음, 막힌 시간 뒤 우회·시간 뒤 해제, 오른쪽에 막히면 왼쪽·왼쪽이면 오른쪽, 정면은 방향 유지, 값 0이면 꺼짐, 접근이 끊기면 막힌 시간 초기화, 미니보스 1 데이터 켜짐.
- **Play 2인 (2026-11-29, 개발자 지시 "AI가 실행")**: 보스를 꽃자리 남쪽 8m로 옮기고, 게스트는 꽃자리 위, 호스트는 보스와 게스트 사이 일직선(보스 2.5m 앞)에 고정.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 막힘 | 6m/s로 다가가다 호스트에 1.03m에서 막힘 | — |
| 우회 시작 | 막힌 뒤 0.32초에 우회 시작, 방향 오른쪽(정면이라 기본값) | PASS |
| 지나감 | 0.61초 우회 동안 호스트 옆을 돌아 3.1m 지나간 뒤 해제 | PASS |
| 타겟 도달 | 우회 해제 1.9초 뒤 게스트 1.33m에서 P05 → 게스트 적중 | PASS |
| `OnControllerColliderHit` | 다른 캐릭터 충돌로 호출됨 (우회가 시작된 것으로 확인) | PASS |
| 콘솔 | 호스트 Error 0 | PASS |

  - 지난번(우회 없음)에는 같은 배치에서 9m 떨어진 채 40초 넘게 멈췄다.
  - 시작 직후 16초 동안 보스가 타겟 없이 서 있었다. 보스를 강제로 순간이동시킨 직후라 테스트 방식 탓으로 보이나, 상태를 기록하지 않아 확인하지 못했다(추측).
  - 화면에서 옆으로 도는 모습은 보지 못했다 — 개발자 확인 필요.

## 위험·남은 것
- `OnControllerColliderHit`가 다른 `CharacterController`와 부딪힐 때 호출되는지는 Play로 확인해야 한다(확인 전 — Unity 문서상 Move 중 모든 충돌체에 호출).
- 우회하는 동안 보스가 옆을 보고 걷는다 — 어색하면 회전은 타겟 쪽을 유지하는 방안 검토.
- 막은 플레이어가 함께 옆으로 움직이면 우회가 반복될 수 있다(0.3초마다 다시 판정).
- 수치는 임시값. 플레이를 보고 조정.
