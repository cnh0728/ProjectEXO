# 23 — 넋이 나타나는 동안 대상 따라가기 · 연희 좌우 상모 제외 (DEC-187)

## 목적
2페이즈 넋 소환 공격이 플레이어에게 거의 들어가지 않던 문제를 고친다.

## 기존 동작과 원인 (Play 1인 재현, 2026-12-10)
| 넋 / 공격 | 플레이어 | 결과 |
|---|---|---|
| 여령 (자동 소환 2회) | 제자리 | 맞음 |
| 연희 MB2_P01 좌우 상모 | 제자리 | 안 맞음 (2m에서 상모가 닿지 않음) |
| 연희 MB2_P05·P06 | 제자리 | 맞음 |
| 여령 MB1_P06 | 소환 직후 옆으로 2.5m | 안 맞음 |

판정 → 플레이어 판정 → 호스트 피해 경로는 정상이었다. 넋이 소환 순간 자리·방향에 고정된 채 1.4초 뒤에 치기 때문에 움직이는 플레이어는 빈자리를 맞는다.

## 동작
- 호스트가 소환 메시지에 대상 `VictimObjectId`를 넣는다 (`NetworkEnemy.Summon.cs`). 각 피어는 그 NetworkObject를 찾아 `BossSpirit.Begin`에 넘긴다.
- `BossSpirit`은 나타나는 동안 매 프레임 `GetFollowPosition`(대상 높이, 넋이 있던 쪽으로 `SpawnDistance`)에 서서 대상을 바라본다. 공격이 시작되면 더 움직이지 않는다 → 다 나타난 뒤 치기 전까지(여령 0.6초) 회피할 수 있다.
- 끄기: `DA_Enemy_FinalBoss` → `Spirit.bFollowWhileAppearing`.
- 연희 넋 공격은 소고 내려치기(19)·소고 2연타(20) 둘이다. 좌우 상모 행동과 그 연출 칸은 지웠다.

## 변경 파일
- `Assets/Scripts/Gameplay/Enemy/BossSpirit.cs` — `Begin` 대상·거리 인자, `FollowVictim`, `GetFollowPosition`
- `Assets/Scripts/Networking/NetworkEnemy.Summon.cs` — `FSpiritSummonMessage.VictimObjectId`(+8바이트), 받는 쪽 대상 찾기
- `Assets/Scripts/Combat/Data/FEnemyCombatConfig.cs` — `FEnemySpiritConfig.bFollowWhileAppearing`
- `Assets/Editor/FinalBossSpiritBuilder.cs` — 연희 원본 공격 목록에서 MB2_P01 제외
- `Assets/Data/Combat/DA_Enemy_FinalBoss.asset` — 행동 19 삭제(22 → 21), 연희 `AttackIndices` 19·20, `bFollowWhileAppearing` 1
- `Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset` — 연출 칸 19(빈 넋 칸) 삭제
- 테스트: `BossSummonTests.GetFollowPosition_KeepsDistanceOnSpiritSideAtVictimHeight`, `BossSummonTests.FinalBossSpirits_FollowWhileAppearing_NoRopeSpin`, `FinalBossDataTests.SpiritAttacks_MatchMiniBossGuardRules`(6 → 5)

## 검증
- EditMode: `FinalBossDataTests`·`BossSummonTests`·`FinalBossPhaseAwakenTests` 42/42 PASS. 전체 1276 중 실패 5건은 이 변경과 무관한 기존 실패(씬·셰이더 관련).
- Play (재현용 1회, 고치기 전): 위 표.
- Play (고친 뒤 1인, `LV_DEV_Gyeongbokgung`, 2026-12-10, 콘솔 Error 0): PASS
  - 나타나는 중(0.3초) 옆으로 2.5m 이동 → 0.85초에 넋이 플레이어에게서 2.00m, 적중 (HP 100→59.2).
  - 다 나타난 뒤(0.95초) 옆으로 2.5m 이동 → 넋은 제자리(거리 3.20m), 빗나감 (HP 100 유지).
  - 자동 소환 6회: 연희 P05 1·P06 2, 여령 P05 1·P06 2 — 좌우 상모 없음, 6회 모두 적중.
- 2인 연결: NOT RUN.

## Play 체크리스트
1. 2페이즈에서 넋이 나타나는 동안 달리면 넋이 따라오며 나를 바라본다.
2. 넋이 다 나타난 뒤 옆으로 회피하면 빗나간다. 가만히 있거나 계속 달리면 맞는다.
3. 연희 넋이 좌우 상모 돌리기를 쓰지 않는다.
4. 2인: 게스트 화면에서도 넋이 같은 플레이어를 따라간다.

## 미해결 위험
- 피하기가 전보다 어려워진다(회피 여유는 다 나타난 뒤 치기 전까지).
- 각 피어가 보는 대상 위치가 이동 동기화 지연만큼 달라, 2인에서 넋 위치가 화면마다 조금 다를 수 있다. 판정은 맞는 사람 화면 기준이라 그 사람 화면은 정확하다.
