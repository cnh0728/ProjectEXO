# 미니보스 1 §5.29. 근거리 공격을 가드로 받으면 피해 0 + 가드만 풀림 (3단계)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-108](../../../Decisions/EnemyMiniBoss01/DEC-108.md)

## 목적
기획 5-3 "근거리 공격과 가드": 근거리 공격(P05·P06·P08)은 가드로는 막기만 하고 기회가 생기지 않으며, 패링으로만 기회를 만든다 — 패링(금) 주스킬 플레이어의 역할.

## 기존 동작 (DEC-084 ①)
`StaminaDamage` 101 → 기력 가득이어도 가드 브레이크: HP 피해 약 0.3(기력이 적을수록 큼), 기력 0, 경직 0.8~3초. 또 우클릭을 누르고 있으면 다음 프레임에 다시 가드에 들어가(`PlayerCombatController.cs:270`) "가드가 풀림"이 실제로는 없었다.

## 설계
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:52` | `bReleasesGuard` (기본 false) |
| `Scripts/Combat/Core/GuardReleaseRules.cs` (신규) | `ResolveGuardedDamage` — 켜지면 HP·기력 0, 아니면 기존 `ParryRules.ResolveGuard`. `CanEnterHeldGuard`·`NextReleaseLock` — 우클릭을 뗄 때까지 재가드 잠금 |
| `Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs:97` → `Scripts/Gameplay/Combat/WeaponTrace.cs` `BeginWindow` → `Scripts/Gameplay/Combat/Hurtbox.cs:19` `FTraceHit.bReleasesGuard` | 판정 창의 값을 적중 정보로 전달 (선택 인자, 기본 false) |
| `Scripts/Gameplay/Player/PlayerCombatController.Incoming.cs:77`·`:116` | 가드 결과 + `bReleasesGuard` → `ReleaseGuard`: 가드 밀림(0.25m), 가드 피격 동작, Idle, 잠금 켬 |
| `Scripts/Gameplay/Player/PlayerCombatController.cs:249`·`:270`·`:441` | Idle에서 잠금 갱신(우클릭 떼면 풀림), 누르고 있기만으로는 가드 진입 안 함, 새 가드 진입 시 잠금 해제 |
| `Scripts/Networking/NetworkEnemy.cs:351` | 호스트 HP 피해도 `GuardReleaseRules.ResolveGuardedDamage` (메시지 변화 없음) |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | P05·P06·P08 `bReleasesGuard` 켬, `StaminaDamage` 101 → 0 |

- 풀린 뒤 다음 근거리 판정은 가드 상태가 아니므로 정상 피해 (기획 예외 그대로).
- 두 플레이어 동시 패링 → 각자 판정 (기존).

## 검증
- 컴파일 Error 0. EditMode 714/714 PASS.
- 추가 `Tests/EditMode/GuardReleaseRulesTests.cs` 4개: 가드 풀림 공격은 피해·기력 0, 일반 공격은 기존 식과 같음, 풀린 뒤 누르고만 있으면 재가드 안 됨·떼면 풀림, 잠금 없으면 기존과 같음.
- 변경 `Tests/EditMode/EnemyWeakPointDataTests.cs` `MiniBoss01_CloseRangeAttacks_BreakFullStaminaGuard` → `MiniBoss01_CloseRangeAttacks_ReleaseGuardWithoutDamage` (DEC-084 ① 대체에 맞춤: 근거리만 켜짐, 기력 피해 0, 가득 기력에서 HP·기력 0).
- **Play 1인 (2026-11-29, 개발자 지시 "AI가 실행")**: 마우스 입력 주입은 게임 창에 포커스가 없어 무시됐다(`PointersAndKeyboardsRespectGameViewFocus`). 입력 설정을 바꾸지 않고, 플레이어의 가드 진입 함수(`EnterGuard`)를 직접 불러 가드·패링 상태를 만들었다. 보스 공격·판정·호스트 피해는 실제 경로.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 근거리 가드 → 풀림 | P05 2회·P06 2회: 판정 순간 Guard → Idle, HP·기력 그대로(예: HP 71.5·기력 100 / HP 48.1·기력 12.7), 경직(HitStun) 없음 | PASS |
| 호스트 HP 피해 | 위 4회 모두 HP 변화 없음 (1인 호스트 = 호스트 계산 경로) | PASS |
| 풀린 뒤 다음 근거리 | 가드 상태가 아니어서 P01 정상 피해 24 × 3 | PASS |
| 일반 공격 가드 (변경 없음) | P01·P02 가드 → 기력 51 소모, 모자라면 가드 브레이크·경직 (기존 그대로) | PASS |
| 근거리 패링 | P05 2회·P06 2회: 패링 창 안에서 받음 → 피해 0, 가드 유지(풀리지 않음), 보스 공격은 빈틈까지 계속 | PASS |
| 콘솔 | Error 0, 씬 더티 없음 | PASS |

  - ~~NOT RUN: "우클릭을 누르고 있어도 다시 가드되지 않음"~~ → **Play 1인 PASS (2026-11-29, 개발자 지시 "입력해서 테스트해봐", AI 실행)**. 입력 설정 `backgroundBehavior`·`editorInputBehaviorInPlayMode`를 실행 중 메모리에서만 IgnoreFocus·AllDeviceInputAlwaysGoesToGameView로 바꾸고(설정 에셋 파일 없음, 종료 전 원래 값으로 복원 확인) 마우스 우클릭 상태를 주입했다.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 누르고 있기 → 가드 | 우클릭 누름 0.12초 뒤 Guard | PASS |
| 근거리에 풀림 | P05 판정 순간 Guard → Idle, HP 100·기력 100 그대로 | PASS |
| 누른 채 재가드 없음 | 그 뒤 26초 동안 우클릭을 누른 채 Idle 유지, 이후 공격(P01·P02·P05·P06)은 정상 피해 | PASS |
| 뗐다가 다시 누름 | 뗀 뒤 다시 누르자 0.08초 만에 Guard | PASS |
| 두 번째 풀림 | P06에 다시 풀리고 누른 채 Idle 유지 | PASS |
| 콘솔 | Error 0, 씬 더티 없음, 입력 설정 원래 값 | PASS |

  - 참고(기존 동작, 이번 변경과 무관): 일반 공격(P02)에 가드 브레이크가 난 뒤에는 누르고 있으면 경직이 끝나자마자 다시 가드된다(기력 0.2에서도). 잠금은 `bReleasesGuard` 공격에만 걸린다. 가드 피격 동작이 끊겨 보이는지 등 화면 모습. 패링 뒤 연계 표시 생성(이번 변경과 무관).

## 위험·남은 것
- 가드 피격 동작 직후 가드 해제(`SetGuarding(false)`)라 동작이 짧게 끊겨 보일 수 있다 — Play로 확인.
- 플레이어 전투 코드(공용)를 건드렸다 — 담당 팀원 고지.
