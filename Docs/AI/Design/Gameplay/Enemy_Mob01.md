# 일반몹 — 금군 (Mob01)

상태: **1~5단계 implemented** (규칙 코어·데이터 / 전투 연결 / 월드 동작 / 호스트 끊김 알림 / 정식 레벨 배치·NavMesh). 정식 레벨 Play·2인 NOT RUN. 결정: DEC-064.
기획 출처: "잡몹 기획안" 3~4장 (2026-11-14 개발자 전달). 우선순위: 개발자 지시 > 기획 문서 > 기존 구현.

## 1. 목적
길목의 일반몹 금군을 기획안의 Behavior Tree(N00~N17)대로 동작시킨다. 새 몹 종은 코드 수정 없이 `DA_Enemy_*` 추가로 붙인다 (DEC-027).

## 2. 기획과 다르게 확정된 것 (개발자 지시, 2026-11-14)
| 항목 | 기획안 | 확정 |
|---|---|---|
| 타겟 | 가까운 플레이어, 원거리 피격 시 쏜 플레이어로 전환 | 금군은 **보이는(감지 조건을 통과한) 플레이어 중 가장 가까운 쪽**, 아무도 안 보이면 가장 가까운 플레이어 (2026-11-17 변경). 비전투 중 원거리 피격 감지 때만 쏜 플레이어 추격(N15). "패턴 2개쯤 수행 후 어그로 전환"은 보스용 — 미구현 |
| 호스트 끊김 | 개발 재량 | 방 종료. 참가자는 알림 화면 → 메인 (4단계) |
| 절 직후 타겟 | 마지막으로 때린 플레이어 | 가까운 플레이어 |
| 금군 가드 | 깨는 수단 없음 | 강공격 = 가드 브레이크, 경직 `GuardBreakStunDuration`(임시 0.8초) |
| 백어택 | — | 일반몹 즉사. 배율로 처리(`Mob.BackAttackMultiplier` 임시 10), 연출용 인터페이스는 2단계 |
| 돌진 A04·A05 | 반격 불가 | 패링 가능·가드 불가. 금군 공격은 전부 패링 가능 (2단계: 가드 가능 여부를 패링과 분리) |
| Z04 M3 정찰 | 가로 왕복 | 세로 왕복(좁은 길 탐색, 5단계) |
| 패링당함 | (구현) 공격 취소 + 경직 1.2초 | **모든 적** 경직 시간 0초(데이터 `ParriedStaggerDuration`으로 조절, 기능은 유지) → 공격 계속 |
| 공격 판정 | 부채꼴·직선 범위 | 기존 칼 궤적(`WeaponTrace`) 유지 |
| 이동 | — | NavMesh 경로 + 기존 CharacterController 이동, NavMesh 없으면 직선 (3단계) |
| 가드 기력 | — | 공격별 기력 피해 값, 0이면 기존 식(피해 × 계수) (2단계) |

## 3. 구조 (1단계 구현분)
- `Combat/Core/MobRules.cs` — 순수 C#. BT 프레임워크 없이 기획 우선순위 순서 그대로 확인한다.
  - `Tick(State, Cfg, Attacks, Senses, Now) → FMobDecision{Hold/Patrol/Chase/Attack, AttackIndex, bHealFull, bChaseShooter}`
  - `OnHit(State, Cfg, FMobHit, Now) → FMobHitResult{DamageMultiplier, Reaction, bHealFull}` — 절 0.1배, 가드 0/0.3배, 가드 연속 타수(R07), 가드 브레이크, 경직/움찔, 비전투 피격 → 전투 진입, 이탈 거리 밖 원거리 피격 → 추격 + 회복
  - `SelectAttack` — 거리 조건 통과 후보 중 가중치 랜덤, 직전 행동 × 0.5, 첫 공격 고정
  - `TryStartBow` — 전역 절 신호(정찰 중만 참여), `ApplyDeath`
  - 관측값(`FMobSenses`: 감지 여부·가장 가까운 플레이어 거리·쏜 플레이어 거리·공격 재생 중·난수)은 호스트 Gameplay 계층이 채운다 (3단계).
- `Combat/Core/FMobRuleConfig.cs` — 수치 전부 (기획 4-4). `FEnemyCombatConfig.Mob`에 중첩, `bUsesMobRules`로 켠다.
- `EEnemyState`에 `Patrol`·`Alert`·`Bowing`·`Guard`·`Stunned` 추가(값 3~7). 일반몹의 전투 중 = `Normal`. 기존 0~2는 그대로.
- `FEnemyAttackDefinition`에 `MinRange`·`Weight` 추가, `IMobAttackOption` 구현(거리 상한은 기존 `Range`).
- `Assets/Data/Combat/DA_Enemy_Mob01.asset` — HP 100, 추적 3.5m/s, 공격 5종(A01~A05). 피해 = 공격력 15 × 배율을 계산한 값.

## 3.1 전투 연결 (2단계 구현분, 2026-11-14)
- **패링 경직 (개발자 지시로 ⑧ 수정)**: 없애지 않고 `ParriedStaggerDuration`을 **0초**로 둔다(`DA_Enemy_TrainingBoss`·`DA_Enemy_Mob01`, 코드 기본값도 0). 0이면 막힌 타만 무효이고 공격은 계속, 0보다 크면 이전처럼 공격 취소 + 그 시간만큼 경직. `EnemyBrain.Stagger`는 그대로(스모크 스크립트가 사용).
- **가드 가능 분리**: `FEnemyAttackDefinition.bGuardable` → `FTraceHit.bGuardable` → `ParryRules.Resolve(패링 가능, 가드 가능, …)`. 호스트도 `Guarded` 보고를 `bGuardable`로 확인. 훈련 보스 Grab은 패링·가드 모두 불가로 명시. A04·A05 = 패링 가능·가드 불가.
- **기력 피해**: `StaminaDamage` → `FTraceHit.StaminaDamage` → `ParryRules.ResolveGuard(피해, 기력 피해, …)`. 0이면 기존 식. 소유자(기력)·호스트(HP)가 같은 식.
- **다단 공격**: `HitCount`·`HitInterval`. 타임라인 = 준비 → (판정 → 간격) × 타수 → 빈틈. 타마다 판정 창과 인스턴스 ID(첫 타 + n)가 따로라 따로 패링·가드된다. 호스트가 타수만큼 ID를 예약한다. 넉백은 마지막 타만. A02·A03 = 3타.
- **돌진**: `LungeDistance`. 판정 구간 동안 정면으로 `거리 ÷ 판정 구간` 속도로 이동, 타겟 앞(`StopDistance`)과 벽(CharacterController)에서 멈춘다. A04·A05 = 6m, 판정 0.6초(임시).
- **두뇌 연결**: `EnemyBrain.TickMob` — `bUsesMobRules`인 적은 `MobRules.Tick`의 결정을 실행. `NetworkEnemy`가 `MobRules.OnHit`으로 상태 배율·피격 반응을 받고 `StateValue`에 일반몹 상태를 내보낸다. 일반몹은 태세·연계 표시 처리를 건너뛴다.
- **백어택**: 일반몹은 `Mob.BackAttackMultiplier`(10)를 공격자 수치 대신 쓴다. 백어택으로 처치되면 `BackAttackKillRpc` → 프리팹에 붙은 `IBackAttackKillPresenter` 구현체를 모든 피어에서 호출(구현체는 아직 없음).
- 가드·움찔 전용 동작 없음(경직·가드 브레이크는 기존 Hit 트리거).

## 3.2 월드 동작 (3단계 구현분, 2026-11-14)
- **정찰 경로**: A = 배치 위치, B = `EnemyBrain.PatrolPointB`(씬 배치 데이터, 시작 시 월드 좌표로 고정). `Mob.PatrolSpeed`로 A↔B 왕복. B가 비면 제자리 대기.
- **복귀(N07)**: 전투 이탈 후 경로에서 0.5m 넘게 벗어나 있으면 경로 위 가장 가까운 지점으로 걸어간 뒤 왕복을 잇는다. 이동 중에도 감지·절이 작동(정찰 상태).
- **경로 탐색**: `SteerDirection` — `NavMesh.CalculatePath`의 다음 모서리를 따라가고 이동은 기존 CharacterController. `PathRefreshSeconds`(0.3)마다 다시 구함. NavMesh가 없거나 경로가 없으면 직선. 정찰·복귀·추적·원거리 추격 공통.
- **감지(N15)**: 감지 범위 + 정면 시야각(`Mob.DetectFovDegrees`, 임시 360 = 제한 없음) + 눈높이(`EyeHeight`) 직선이 `SightBlockerMask` 레이어에 가리지 않음. [2026-11-17 변경, 개발자 요청] 생존 플레이어마다 검사해 보이는 플레이어 중 가장 가까운 쪽을 타겟으로 고른다(`NetworkEnemy.FindNearestAlivePlayer` → `EnemyBrain.CanSee`). 가까운 쪽이 벽 뒤고 먼 쪽이 보이면 먼 쪽을 감지·추적한다. 아무도 안 보이면 이전처럼 가장 가까운 플레이어(추적·이탈 거리 판정 유지). 비용: 적 1마리당 프레임마다 Linecast 최대 2회(플레이어 2명, 이전 1회).
- **동시 절(N02)**: 호스트 시계 ÷ `Mob.BowPeriod`의 회차가 바뀌는 순간 정찰 중인 몹이 절한다 — 주기가 같으면 전부 같은 순간이라 전역 타이머 오브젝트가 없다. 클라이언트에는 `StateValue = Bowing`으로 전달. 방향 = 씬의 `BowFocusPoint`(근정전) 쪽, 없으면 보던 방향. 스폰·재생성 직후에는 다음 회차부터 참여.
- **사망·재생성(N01, 4-5)**: 처치 → `CorpseSeconds` + `DissolveSeconds` 뒤 렌더러 숨김(RPC) → `RespawnDelay` 뒤부터 "접속한 모든 플레이어가 정찰 경로에서 `RespawnClearDistance` 이상"이 되는 순간 A 지점에서 정찰 상태로 재생성. 같은 NetworkObject 재사용(디스폰 없음, `NetworkTransform.Teleport`). 체크포인트 재시작·디버그 리셋도 A 지점으로. 일반몹 리셋은 표식 쿨타임을 지우지 않는다.
- **HP 바**: `EnemyHealthBarLayer` — 상태가 Patrol·Bowing·Dead면 숨김(일반몹 전투 중만 표시). 보스는 변화 없음.
- **미구현·임시**: 디졸브 이펙트(FX_Dissolve 없음 → 그 시간만큼 지난 뒤 그냥 숨김), 절·가드·감지 반응·움찔 전용 동작(클립 없음), 절 구령 소리, 세이프존, 드롭, R05. 늦게 접속한 클라이언트는 숨겨진 시체를 재생성 전까지 본다.

## 3.3 프리팹 (2026-11-14)
- `Assets/Prefabs/PF_Enemy_Mob01.prefab` — `PF_Enemy`의 **프리팹 베리언트**. 바꾼 것: `EnemyBrain.Data` = `DA_Enemy_Mob01`, 자식 `PatrolPointB`(로컬 (0, 0, 10), `EnemyBrain.PatrolPointB`에 연결). 모델·애니메이터·무기는 `PF_Enemy` 그대로(임시, 금군 모델·클립 없음).
- 배치할 때: 인스턴스를 A 지점에 놓고 자식 `PatrolPointB`를 B 지점으로 옮긴다(인스턴스 오버라이드).
- 씬 배치: `LV_NetSpike`에 시험용 1마리 + `BowFocusPoint`(2026-11-14, 개발자 승인). 정식 레벨 배치는 5단계(씬 변경 승인 필요). `DefaultNetworkPrefabs.asset`은 바뀌지 않았다 — 씬에 미리 놓는 방식이라 등록이 필요 없고, 런타임에 새로 스폰하려면 등록해야 한다.
- 검증: `MobRulesTests.MobPrefab_ReferencesMobDataAndPatrolPoint`.

## 3.4 호스트 끊김 (4단계, 2026-11-14)
호스트가 끊기면 방이 끝나고 금군의 AI·절 타이머도 함께 끝난다(이어받지 않음). 참가자 알림 화면은 `Design/UI/Game_Flow.md` "호스트 끊김 알림". 2인 Play NOT RUN.

## 3.5 정식 레벨 배치·NavMesh (5단계, 2026-11-14)
개발자 결정: **`LV_Game_Gyeongbokgung`만 관리**한다. `LV_DEV`는 LV_Game을 Additive로 불러 쓴다(DEC-065, 같은 날 전환). NavMesh는 시스템 씬의 NavMeshSurface. 아트 씬(`LV_ART_Gyeongbokgung`)은 수정하지 않았다.

**좌표 변환 (기획 → 월드)** — 아트 씬 지형을 측정해 맞췄다. 북쪽 = +z, 동쪽 = +x.
- Z02: 바닥 `Z02_Floor` x[-55..55] z[63..135] (110 × 72m, 기획 도면의 "구역 110×72m"). 기획 좌표의 원점(행각 안쪽 북서 모서리)은 바닥에서 4m 안쪽 → **x = 기획x − 51, z = 131 − 기획y**. 확인: 금천 z[92..97] = 기획 y 34~39(남쪽 조합 y ≥ 48.7, 북쪽 조합 y ≤ 26.1 사이), M1이 흥례문 안쪽 약 12m, D 조합(z 110.8·116.3)이 유화문 G02(z 104~112) 앞.
- Z04: 북쪽 칸 `Z04N_Floor` x[-147..-91] z[211..267], 남쪽 칸 `Z04S_Floor` x[-145..-94] z[149..210] → **x = 기획x − 147, z = 267 − 기획y**. 확인: 내부 문 z 211 = 기획 y 56, G03 z 149 = 기획 y 118, G04 z[236..246] = 기획 y 21~31.

| 이름 | A (x, z) | B (x, z) | 비고 |
|---|---|---|---|
| Mob01_Z02_A_M1 | (-8.4, 82.4) | (11.6, 82.4) | 필수. 유인/은신 2단계로 북쪽 3m 이동 (DEC-140) |
| Mob01_Z02_B_M2 | (-41.2, 81.4) | (-29.4, 71.5) | |
| Mob01_Z02_C_M3 | (44.1, 82.3) | (31.4, 71.5) | |
| Mob01_Z02_D_M4 / M5 | (-19.6, 116.3) / (-19.6, 110.8) | (-5.5, 116.3) / (-5.5, 110.8) | 필수 |
| Mob01_Z02_E_M6 | (15.7, 124.5) | (37.3, 124.5) | |
| Mob01_Z02_E_M7 | (43.1, 119.6) | (43.1, 104.9) | |
| Mob01_Z04_A_M1 / M2 | (-123.0, 177.7) / (-128.5, 173.0) | (-112.5, 177.7) / (-115.0, 173.0) | 필수. 유인/은신 2단계 이동 (DEC-140) |
| Mob01_Z04_B_M3 | (-120.0, 206.0) | (-120.0, 195.0) | 필수. **개발자 지시: 세로 왕복** — 좁은 길(`Z04S_Path` x[-124..-116]) 중앙을 내부 문 앞에서 남쪽으로 11m (기획은 가로 (20.9, 66.7)↔(32.3, 66.7)) |
| Mob01_Z04_B_M4 | (-141.86, 199.81) | (-132.36, 196.01) | 필수. **기획 좌표에서 경로 수직 방향으로 1.5m 이동** — 원래 직선 위에 나무(`Z04_Tree_W04_S_Trunk`)가 있었다 |
| Mob01_Z04_B_M5 | (-99.5, 198.4) | (-109.9, 202.2) | 필수 |
| Mob01_Z04_C_M6 | (-144.1, 234.5) | (-144.1, 223.1) | |
| Mob01_Z04_C_M7 | (-139.4, 228.8) | (-131.8, 222.1) | |
| Mob01_Z04_C_M8 | (-125.5, 239.5) | (-114.1, 239.5) | **월대 위(높이 2m)로 조정** — 기획 좌표의 A는 월대 서쪽 바닥이었다. 실제 월대는 x[-127..-111] z[235..243], 계단은 남쪽(x ≈ -119) |
| Mob01_Z04_D_M9 | (-131.0, 263.4) | (-112.0, 263.4) | 유인/은신 2단계 이동 (DEC-140) |
| Mob01_Z04_D_M10 | (-144.7, 264.0) | (-144.7, 257.3) | |

- 모두 씬 루트의 `PF_Enemy_Mob01` 인스턴스(이름 = `Mob01_<구역>_<조합>_<번호>`), A = 인스턴스 위치(바닥 + 0.05m), B = 자식 `PatrolPointB`. 시작 방향: Z02 북쪽, Z04 동쪽(근정전 쪽).
- `BowFocusPoint` = (-12, 0, 241) — 근정전(`GJJ_Geunjeongjeon` x[-43..19] z[213..270]) 중심.
- **NavMesh**: `LV_Game`의 `NavMeshSurface`(전체 수집, 물리 콜라이더 기준, 기본 에이전트). 아트 씬을 연 상태에서 구웠고 데이터는 `Assets/Scenes/LV_Game_Gyeongbokgung/NavMesh-LV_Game_Gyeongbokgung.asset`. 삼각형 6,992개, 굽는 데 0.5초. 굽는 동안 LV_Game의 다른 오브젝트는 꺼서(훈련 보스·아이템) 제외했다. **아트가 지형·콜라이더를 바꾸면 다시 구워야 한다**(LV_Game + LV_ART를 함께 열고 NavMeshSurface의 Bake).
- 배치 시점 확인(에디터, 2026-11-14): 17개 A·B 지점 모두 NavMesh 위(오차 ≤ 0.13m), A→B 경로 전부 PathComplete, 조정 뒤 직선 경로를 막는 콜라이더 없음.
- **다시 굽기 (2026-11-20)**: 아트가 연못 바닥 `Z03_PondBed`를 +1.02m 올려서(cs:47) 연못 NavMesh가 옛 높이에 남아 있었다. LV_DEV+LV_Game+LV_ART를 연 상태에서 같은 NavMeshSurface 설정으로 **기존 데이터 에셋에 덮어 구움**(`NavMeshBuilder.UpdateNavMeshData` — GUID 그대로, 씬 파일 무변경). 소스 381개 모두 LV_ART 지형(LV_Game 오브젝트 0). 결과: 삼각형 6,992 → 6,941, 연못 바닥 2m 격자 NavMesh 위 459 → 2,562 / 2,646점, `PatrolPointB` 가진 19개 A·B 모두 NavMesh 위·A→B PathComplete 19/19(전후 동일), 북쪽 다리(-119.9, 142) NavMesh 위, 경회루 1층 → 금군 경로 PathComplete. 굽는 시간 0.56초. Play NOT RUN.
- **낮은 엄폐물 (2026-12-04, DEC-140)**: 씬 루트 `StealthCovers`의 `PF_Cover_*` 11개는 `NavMeshObstacle` carving으로 NavMesh에 구멍을 낸다(다시 굽지 않음). 위치는 `Stealth_Lure.md` §11.
- ~~스폰 구역 튜토리얼 금군 (DEC-143)~~: Z01 6마리는 튜토리얼 기획안 적용(DEC-145)으로 지웠다. 정식 레벨 금군은 다시 17마리. 튜토리얼 금군은 Z02 B M2(호스트)·C M3(참가자)가 맡는다. 튜토리얼 동안은 호스트가 `NetworkEnemy.Tutorial.cs`로 고정 행동·피해 0·HP 10% 하한·확정 드롭 1개를 적용하고, 감지·이탈·절은 쓰지 않는다(`Design/UI/Tutorial_Quest.md` "튜토리얼 금군").
- `DefaultNetworkPrefabs.asset`에 `PF_Enemy_Mob01`이 자동 등록됐다(NGO).
- 시험 배치: `LV_NetSpike`의 금군 1마리·`BowFocusPoint`는 그 씬이 개발자 PC의 `hidden_changes.conf`로 숨겨져 있어 **로컬 전용**이다(`UVCS_WORKFLOW.md` 체크인 제외).
- 검증: `MobRulesTests.GameLevelScene_HasPlannedMobs_BowFocusPoint_AndNavMeshData` (2026-12-04 이름 변경, 23마리). **레벨 배치 Play 1인 PASS**(2026-11-14, LV_DEV → LV_Game Additive로 확인 — 17마리 스폰·Patrol·NavMesh 위, Z04 B M4 감지·추적, 16마리 동시 절이 근정전 방향). 메인 화면에서 들어가는 정식 흐름·2인은 NOT RUN.

## 3.6 유인/은신 (2026-12-04, DEC-140)
감지·타겟 규칙이 바뀌었다: 시야각 120°, 서서 움직이는 플레이어 4m 근접 감지, 앉은 플레이어 낮은 시야선, **감지한 플레이어 중 가장 가까운 쪽**만 타겟(§2 타겟 행·§3.2 감지는 이 규칙으로 대체), 방울 소리 확인 상태 `Investigate`. 상세 → [Stealth_Lure.md](Stealth_Lure.md).

## 3.7 수치·3연타 클립 (2026-12-10, DEC-176)
- HP 100 → 250: 쌍검 평타(80·90·130 × 명식 배율 0.82~1.57)로 3~4방. 막기 조건 `GuardTriggerLightHits` 2 → 4(4번째 타는 맞고 그 뒤 막기).
- 3연타 A02·A03: `AC_Enemy`에 `Attack2` 트리거·상태 추가(다른 상태와 같은 전이: Any → 0.05초, 끝 0.95에서 Locomotion), 클립 `Mob_01/Clips/Sword/Attack/A_Hero_Sword_Combo_Attack_Wave_05_All`(2.68초, 수평 이동 0.33m — 금군은 루트모션이 꺼져 있어 5.7m 전진하는 `Combo_02_All`은 몸이 미끄러져 쓰지 않음). `HitStartTimes` 0.47·0.83·1.20(오른손 속도 정점), Recovery 1.28 → 전체 2.68초로 클립 속도 1. `PF_Enemy`(같은 컨트롤러)는 `Attack2`를 부르지 않아 영향 없음.
- 검증 테스트: `Mob01ArtTests.MultiHitAttacks_Mob01Data_PlayMatchingMultiHitClip`(여러 타 공격은 클립·타격 시점이 있고, 트리거 상태가 같은 클립을 재생).
- Play 2인 검증 (2026-12-10, 입력 주입): 호스트(일반 배율 0.804) 평타 4대에 사망 250 → 185.7 → 121.4 → 57.0 → 0 **PASS**(첫 타는 경직). 4번째 타로 죽어 막기 전환은 실전에서 안 보임. A02 강제 재생 → 애니메이터 클립 `Wave_05_All`, 1.4m 앞 호스트가 0.53·0.83·1.20초에 3번 맞음(100 → 89.5 → 79 → 68.5) **PASS**. 공격 중 금군 이동 1.06m(공격 뒤 추적 포함, 미끄러짐 여부는 눈으로 확인 필요). 튜토리얼 금군·가드·패링 반응은 NOT RUN.

## 4. BT 노드 ↔ 코드
| 노드 | 코드 |
|---|---|
| N01 사망 | `ApplyDeath`, `Tick` Dead |
| N02 동시 절 | `TryStartBow`, `Tick` Bowing, `OnHit` Bowing(0.1배·반응 없음) |
| N03 반격에 막힘 | 아무 전이 없음 (경직 제거) |
| N04 절 직후 반격 | `Tick` Bowing 종료 + `bHitWhileBowing` → 전투, 첫 공격 |
| N05 가드 | `OnHit` 연속 타수 → Guard / `bGuardPending`, `Tick` Guard 해제 |
| N06a·b 경직·움찔 | `OnHit` → `Hitstun`(재피격 시 재시작) / `Flinch` |
| N07 전투 이탈 | `Tick` → `Disengage`(상태 초기화 + `bHealFull`) |
| N08~N14 공격 선택 | `Tick` + `SelectAttack` (N10·N11은 4~8m에서 돌진만 후보라 N14와 같은 결과) |
| N12 등 뒤 피격 | 전투 중 매 틱 타겟을 향해 도는 것으로 대체 (3단계) |
| N15 감지 | `Tick` Patrol → Alert, `OnHit` 비전투 피격 |
| N16·N17 | `EMobAction.Chase`·`Patrol` |

## 5. 알려진 단순화·보류
- 가드 해제: 호스트가 콤보 종료를 모른다 → 마지막 일반공격 피격 후 `GuardComboGapSeconds`(0.8) + `GuardReleaseDelay`(0.5) 동안 추가 타가 없으면 해제.
- 비전투 중 피격은 감지 반응(Alert) 없이 경직 → 전투.
- R05(타겟 기력 0 → 연속 베기 가중치 ×2): 기력이 호스트에 동기화되지 않아 보류 (네트워크 데이터 추가 승인 필요).
- 세이프존 규칙: 세이프존 코드가 없어 보류. 드롭: 아이템 기획서 미수령. 절 구령 소리: 에셋 없음.
- 금군 모델·Sword Animations Pack이 프로젝트에 없음 → `DA_Enemy_Mob01`의 클립 참조는 비어 있고 트리거는 `Attack0`/`Attack1` 재사용(임시).

## 6. 검증
| 항목 | 결과 |
|---|---|
| Core 어셈블리 단독 컴파일 (dotnet, Unity 밖) | PASS (2026-11-14) |
| `MobRulesTests` 규칙 22개 (NUnitLite, Unity 밖) | PASS 22/22 (2026-11-14) |
| Unity 컴파일 Error 0 | PASS (2026-11-14) |
| Unity EditMode 전체 + 데이터 검증 | PASS 378/378 (2026-11-14, 5단계 후. 기존 349 + 신규 29) |
| Play 1인 호스트 `LV_NetSpike` (2026-11-14, 개발자 승인 1회, AI 실행 — 아래 §6.1) | PASS 11항목, 화면 표시·실제 입력 경로는 NOT RUN |

### 6.1 Play 1인 확인 (2026-11-14)
`LV_NetSpike`에 `PF_Enemy_Mob01` 1마리(A (-14, -4) ↔ B (-14, 6), 확인 뒤 훈련 보스와 겹치지 않게 x = -24로 옮김)와 `BowFocusPoint`(0, 0, 40)를 배치. 플레이어 위치는 순간이동, 플레이어 공격은 호스트 수신 경로 `ServerApplyMeleeHit` 직접 호출(스모크의 게스트 주입과 같은 방식), 금군 공격은 실제 재생·칼 궤적·플레이어 피격 판정 경로. 훈련 보스는 `Stagger`로 정지.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 정찰 | 1.0m/s로 A↔B 왕복, 끝에서 돌아섬, 상태 Patrol | PASS |
| 감지 → 추적 | 7m에서 Alert 0.8초 → Normal, 3.5m/s 추적 | PASS |
| 첫 공격·공격 간격 | 2.5m에서 A01, 이후 간격 1.2~1.4초, A01·A02·A03 섞임 | PASS |
| 피해·다단 | A01 15, A02 10.5 × 3타(타마다 따로 피격), 인스턴스 ID 3개 예약(#3 → 다음 #6), 마지막 타 넉백 1m | PASS |
| 타겟 사망 → 이탈, 전멸 재시작 | Patrol 복귀, 체크포인트 리셋 시 A 지점 | PASS |
| 동시 절 | Time 90·135(45초 배수)에 Bowing 3초, 기준점 쪽으로 회전(yaw 178 → 19~21). 전투 중이던 45초 회차는 불참 | PASS |
| 절 중 피격 | 피해 6.16(= 61.6 × 0.1), 절 유지, 끝난 뒤 추적해 첫 공격 A01 | PASS |
| 가드·가드 브레이크 | 일반 2타(64.3 × 2) → Guard, 일반 0, 회피공격 18.5(×0.3), 강공격 34.3(×0.3) + Stunned 0.8초, 경직 중 61.6(×1), 이후 Normal | PASS |
| 백어택 | 등 뒤 강공격 → `LastBackAttack` True, HP 100 → 0 | PASS |
| 재생성 | 처치 후 41.5초에 A 지점 Patrol, 렌더러 표시 | PASS (숨김 구간은 직접 확인 못 함) |
| 돌진 | 5.9m에서 A05(패링 가능·가드 불가), 준비 중 제자리, 판정 중 4.63m 이동해 1.28m 앞 정지 | PASS |
| 패링 경직 0초 | 판정 중 Parried 보고 → 공격 계속(Active 유지), 경직 없음, 피해 없음 | PASS |
| 콘솔 Error / 종료 후 씬 더티 | 0건 / 없음 | PASS |

확인하지 못한 것(NOT RUN): 머리 위 HP 바 표시, 시체 숨김 화면, 가림(벽 뒤) 감지, NavMesh 경로(씬에 NavMesh 없음 → 직선), 실제 입력으로 하는 패링·가드(돌진 가드 불가·기력 피해), 원거리 추격, 훈련 보스의 패링 후 공격 지속, 2인.
관찰: 공격 사이 간격(1.0~1.5초) 동안 3.5m/s로 추적하므로 플레이어가 6m쯤 벌려도 대부분 다가와 근접 공격을 한다 — 돌진은 간격이 끝난 순간 4~8m일 때만 나온다(기획 규칙 그대로).

## 7. 남은 일
- 정식 레벨(LV_Game) Play 확인: 2인, 17마리 정찰·감지·절(근정전 방향)·재생성, NavMesh 우회(Z04 숲·내부 문·월대 계단), HP 바, 호스트 끊김 알림.
- 정식 흐름 Play 확인, 클론 화면에서 금군 상태·HP 바 확인(2인 MPPM 접속·동기화는 PASS — 2026-11-14, 클론은 로그로 간접 확인). 개발 씬 1인은 PASS(2026-11-14, `NetSpike_SessionMovement.md` §3.2: 17마리 스폰·정찰·NavMesh 위, 감지·추적, 16마리 동시 절·근정전 방향).
- 금군 모델은 2026-12-04 넣음 → [Enemy_Mob01_Model.md](Enemy_Mob01_Model.md) (Play 확인·환도 남음). 클립(Sword Animations Pack)·디졸브 이펙트·절 구령 소리, 세이프존, 드롭, R05(기력 동기화), 보스용 "패턴 2개 후 어그로 전환".
