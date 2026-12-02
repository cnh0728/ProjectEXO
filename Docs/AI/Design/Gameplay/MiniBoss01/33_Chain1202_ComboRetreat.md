# 미니보스 1 §5.33. 기획 12/02판 — 연속 행동·연속 중단·세 갈래·물러나기 반응·근거리 회전
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-124](../../../Decisions/EnemyMiniBoss01/DEC-124.md)

브랜치: `/main/MB1_Chain1202` (기획자 테스트용, 2026-12-02 개발자 요청으로 생성). main에는 아직 없다.

## 목적
기획자 피드백 "행동이 너무 느리다"에 따라 몬스터 기획안 5-3(12/02판)을 반영한다. 근접에서 행동을 하나로 끝내지 않고 몰아치게(N16), 거리가 벌어지면 쉬지 않고 다시 붙게(N17) 한다.

## 기존 동작 (11/27판 구현)
- 근접 0~1.5m 행동 1개 → 공격 사이 간격 0.4~1초 → 다시 고름. 물러나기 M01은 1m 안 근접 후보.
- 돌진 사거리 1.5~4m, 진입 돌진 4m·70%, 도약 5m 밖 40%, 걷기 기준 4m. 돌진 5m.
- 근거리 공격 중 회전 없음.

## 기획 → 구현
| 기획 | 구현 |
|---|---|
| N16 연속 행동: 페이즈1 1~2개 / 페이즈2 2~3개, 간격 없이 연결, 순서 연격 → 근거리 → 돌진, 연격 1번만, 같은 행동 반복 금지, 2개 이상 뒤 쉬는 시간 1~1.5초, 1개면 간격만, 연속 중 타겟 고정 | `MiniBoss01AttackRules.OnAttackCommitted`(연속 시작·수 결정), `OnActionEnded`(다음 행동을 `PendingChainIndex`로 바로 이어 씀), `PickComboNext`. 연속 중에는 `IsActionInProgress`가 참이라 타겟·페이즈가 바뀌지 않는다 |
| 페이즈2 마지막 자리 돌진 40%, 1.2m에서 멈추지 않고 8m 끝까지 | `PickComboNext` → `S.bComboFinisher`. `MiniBoss01Brain.PlayingMotion`이 이때 멈추는 거리를 무시한다 |
| N17: 행동이 끝날 때 타겟 1.5m 밖 → 쉬지 않고 1.5~3m 세 갈래 / 3m 초과 도약 40% 아니면 추적 | `OnActionEnded`가 연속을 끝내고 `NextAttackTime = 지금` → 같은 틱에 거리대로 다시 고른다 |
| N11·N12: 1.5~3m 돌진 / 계속 접근 / 도약 각 1/3, 도약 쿨이면 둘이 50%, 첫 공격은 계속 접근만 | `SelectMidBand` (`TrySelect`·`TrySelectEntry`). 계속 접근 = `bApproaching`(1.5m까지 걷고 다시 고르지 않음), 3m 밖으로 멀어지면 `PreSelect`가 접근을 멈춘다 |
| R06: 한 플레이어가 일반공격 연속 2타(2초 초기화, 플레이어마다 따로) + 쿨 8초 → 하던 행동을 마치고 물러나기, 연속 종료, 물러난 뒤 바로 다시 붙음. R05 > R06 > R04 | `BossHitReactionRules.CountRetreatHit` → `BossRules.RequestRetreat` → `PreSelect`가 행동이 끝난 틱에 M01 시작 → 끝나면 `NextAttackTime = 지금`. 경직·그로기(`InterruptAction`)는 대기 중인 물러나기도 지운다 |
| 연속 중 타겟 쓰러짐·끊김, 다른 플레이어가 꽃자리에 오름 → 하던 행동만 마치고 중단 | `NetworkEnemy.ShouldBreakBossCombo` → `BossRules.RequestComboBreak` |
| 근거리 P05·P06·P08은 예비 동작 동안 타겟 쪽 360°/s 회전, 판정부터 고정 | 공격 데이터 `bTurnsDuringWindup` + `MiniBoss01Brain.TurnDuringWindup` (경과 < `StrikeStart`) |

## 데이터 (`DA_Enemy_MiniBoss01`)
- `Boss.Combo`: 켬, 근접 1.5 / 세 갈래 상한 3, 연속 수 [1,2]~[2,3], 쉬는 시간 1~1.5, 마지막 돌진 단계 2·페이즈 1(=페이즈 2)부터·40%, 1회 제한 단계 0, 세 갈래 1/3씩, `LeapIndex` 9(M02), `RetreatIndex` 8(M01).
- 공격별 `ComboStage`: P01·P02 = 0, P05·P06·P08 = 1, P03·P04·P07 = 2, M01·M02 = -1. `bTurnsDuringWindup`: P05·P06·P08.
- 돌진 P03·P04·P07 사거리 4 → 3m, `LungeDistance` 5 → 8m. M01 가중치 1 → 0(무작위 후보에서 뺌). M02 최소 거리 5 → 3m.
- `WalkWithinRange` 4 → 3, `EntryLungeRange` 4 → 3, `EntryLungeChance` 0.7 → 1(진입하면 항상 세 갈래).
- `BossHitReaction`: `RetreatHitCount` 2, `RetreatHitResetSeconds` 2, `RetreatSkills` = 일반공격.

## 변경 파일
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Core/FBossComboConfig.cs` (새 파일) | 연속·세 갈래 설정, `IBossComboOption` |
| `Scripts/Combat/Core/MiniBoss01AttackRules.cs` (새 파일) | 미니보스 1 고유 규칙 전체 |
| `Scripts/Combat/Core/BossAttackRules.cs:29-58`, `:73`, `:96`, `:150`, `:174`, `:198` | 하위 클래스 훅 5개(`OnActionEnded`·`PreSelect`·`TrySelect`·`TrySelectEntry`·`OnAttackCommitted`), `Pick`·`CommitAttack` protected. 훅 기본값은 기존 동작 그대로 |
| `Scripts/Combat/Core/BossRules.Actions.cs:21-62` | `InterruptAction`이 연속·물러나기 대기를 지움, `IsActionInProgress`에 연속 포함, `RequestComboBreak`·`RequestRetreat`·`EndCombo` |
| `Scripts/Combat/Core/BossRuleState.cs` | 연속 상태 필드, `Reset` |
| `Scripts/Combat/Core/FBossRuleConfig.cs:48` | `Combo` 필드 (기본 꺼짐 → 다른 보스 영향 없음) |
| `Scripts/Combat/Core/BossHitReactionRules.cs:65` | `CountRetreatHit`(플레이어별 4칸) |
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:11-14` | `ComboStage`(기본 -1)·`bTurnsDuringWindup` |
| `Scripts/Combat/Data/FBossHitReactionConfig.cs:35` | R06 설정 (기본 0 = 끔) |
| `Scripts/Gameplay/Enemy/EnemyBrain.MiniBoss01.cs` | `MiniBoss01AttackRules` 사용, 근거리 회전, 마지막 돌진 끝까지 |
| `Scripts/Networking/NetworkEnemy.BossHitReaction.cs:32`, `NetworkEnemy.PlayerHits.cs:173` | 공격자 ID를 넘겨 R06을 센다 |
| `Scripts/Networking/NetworkEnemy.Targeting.cs:25`, `:63` | 연속 중단 조건 검사 |

다른 보스(미니보스 2·최종보스·금군)는 `Combo.bEnabled`가 꺼져 있고 `RetreatHitCount` 0이라 동작이 같다. 판정·이동은 모두 호스트, 결과는 기존 공격 RPC·NetworkTransform으로 간다(새 네트워크 메시지 없음).

## 해석·단순화 (기획과 다를 수 있는 곳)
- **클립 0.1초 겹침:** 다음 행동은 앞 행동이 끝난 틱에 바로 시작한다. 겹침은 애니메이터의 기존 전환(Any State 0.05초)을 그대로 쓴다. 0.1초 겹치려면 행동 시간을 앞당겨야 해서 판정 시각이 바뀐다 → 이번에는 하지 않았다.
- **돌진 8m:** 기존처럼 판정 구간 동안 나눠서 간다(기획 "클립 길이 동안"과 다름). 5m일 때보다 1.6배 빠르게 움직인다.
- **마지막 돌진의 플레이어 통과:** 기획 [TBD: 개발 확인]. Play에서 확인: 플레이어가 돌진 경로 정면에 서 있으면 CharacterController끼리 막혀 **이동 0~0.17m**(4회), 경로가 비어 있으면 8.09m·7.91m를 끝까지 간다. 즉 지금은 플레이어가 맞서 서 있으면 마지막 돌진이 제자리 공격처럼 보인다(판정은 적용). 통과시킬지는 기획 결정 필요.
- **3m 진입 중 쉬는 시간:** 진입 판정(`TickEntryLunge`)은 원래부터 공격 사이 간격을 보지 않는다. 쉬는 중이라도 3m 밖에서 안으로 들어오면 세 갈래를 고른다(기존 동작 유지).
- **페이즈 전환:** 연속 중 HP 60%에 닿으면 연속을 다 마친 뒤 전환한다(기획 "진행 중 행동을 마친 뒤"를 연속 전체로 해석).
- **타겟 주기 전환:** 연속 안 행동도 1회씩 센다.
- **R06 발동 타:** 그 타에는 들썩임(R04)을 재생하지 않는다(R06 > R04).
- **근거리 회전 중 타겟이 쓰러짐:** 회전을 멈추지 않는다(쓰러진 위치 쪽으로 돈다). `shortcut` — 문제가 보이면 고친다.
- **계속 접근 제한 시간:** 기획에 없어 0(제한 없음). 3m 밖으로 멀어지면 멈춘다.

## 검증
- 컴파일 Error 0.
- EditMode **898/899 PASS** (2026-12-02). 새 테스트 `Tests/EditMode/MiniBoss01ComboRulesTests.cs` 20개(연속 시작·수·순서·쉬는 시간, 중단, 세 갈래, 진입, 마지막 돌진, R06 순서·쿨, 중단 요청, 경직 중단, 꺼짐, 플레이어별 연속 타, 데이터 값). 기존 테스트 기대값을 12/02 값으로 갱신: `BossRulesTests`(진입 3m·100%, 걷기 3m, 돌진 사거리 3m, 근접 후보에서 M01 제외, 돌진 구간 2.5m 확인), `BossMoveRulesTests`(M01 가중치 0, M02 3m).
- FAIL 1건은 이번 변경과 무관: `FinalBossDataTests.ActionClips_StayNearGround` (최종보스 `FB_P02b` 클립 높이 0.96m > 0.5m). 최종보스 데이터·클립은 건드리지 않았다.
- **Play 1인 호스트 (2026-12-02, AI 실행, `LV_DEV_Gyeongbokgung`, 플레이어 입력 끄고 위치·피격 신호를 스크립트로 주입, 보스 HP 50%로 페이즈 2):**
  | 항목 | 결과 |
  |---|---|
  | 첫 공격은 단일 행동 + 간격 | PASS (P01, 간격 0.8초) |
  | 페이즈1 연속 1~2개, 순서·반복 금지, 쉬는 시간 | PASS (P05→P06, P02→P05 등, 쉬는 시간 1.08~1.47초) |
  | N17: 연속 중 2.3m로 빠짐 → 쉬지 않고 세 갈래 | PASS (행동 끝 즉시 계속 접근, 0.79m 걸어 1.48m에서 다시 연속) |
  | 페이즈 전환은 연속 뒤, 페이즈2 첫 공격 P07 단일 | PASS |
  | 페이즈2 연속 2~3개, 마지막 자리 돌진 | PASS (P06→P05→P03, P01→P04 등) |
  | 마지막 돌진 8m | 경로 비었을 때 PASS (8.09·7.91m), 플레이어 정면 FAIL(막힘, 위 해석 참고) |
  | 근거리 예비 동작 회전 | PASS (예비 동작 중 70° 옮기면 70.0° 따라 돎, 판정 뒤 −60° 옮겨도 −3.6~−4.4°만 — 측정 1프레임 차이) |
  | R06 물러나기 | PASS (2타째에 대기, 하던 P02를 마친 뒤 M01 1.93m, 바로 다시 붙음 — 돌진 P04) |
  | R06 쿨 8초 | PASS (물러난 뒤 2타 → 대기 안 함) |
  | 경직 중 물러나기 대기 지움 | PASS(설계대로) — 1회차 측정에서 보스 공격이 패링돼 경직되자 대기가 지워짐 |
  | 콘솔 Error | 0 |
- **Play에서 찾아 고친 버그:** 3m 안으로 들어오는 틱에 일반 선택과 진입 판정이 세 갈래를 **두 번** 굴려 돌진 확률이 1/3이 아니라 약 4/9였다(측정: 계속 접근이 나온 틱에 진입 판정이 P04 돌진을 다시 고름). `MiniBoss01AttackRules.TrySelectEntry`가 같은 틱에 이미 계속 접근이 정해졌으면 다시 굴리지 않게 고침 + 테스트 `EntryAtThreeMeters_SameTickAsMidBandApproach_DoesNotRollAgain`. 수정 뒤 EditMode **899/900** (실패 1건은 위와 같은 최종보스 클립).
- **NOT RUN:** 2인(게스트 화면 동기화), 실제 입력으로 하는 플레이 체감. 아래 체크리스트 2·4·6 확인 필요.

### Play 체크리스트
1. 근접에서 행동 2~3개가 끊김 없이 이어지는지, 연속 뒤 1~1.5초 쉬는지.
2. 근거리(P05·P06·P08) 예비 동작 동안 옆으로 돌면 보스가 따라 도는지, 판정 순간부터 방향이 고정되는지.
3. 연속 중 뒤로 빠지면(1.5m 밖) 바로 돌진·걷기·도약으로 다시 붙는지.
4. 페이즈 2 연속 마지막 돌진이 플레이어를 지나 끝까지 가는지(몸에 막히는지 확인).
5. 한 플레이어가 일반공격 2타를 이어 맞히면 하던 행동 뒤 물러나고 바로 다시 붙는지, 8초 안에는 다시 안 물러나는지.
6. 2인: 게스트 화면에서 연속 동작·회전·돌진 위치가 호스트와 같은지.
