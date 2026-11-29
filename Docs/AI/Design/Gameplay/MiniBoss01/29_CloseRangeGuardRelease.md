# 미니보스 1 §5.29. 근거리 공격을 가드로 받으면 가드 뚫림 + 경직 0.8초, 피해 0 (3단계, 임시)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-110](../../../Decisions/EnemyMiniBoss01/DEC-110.md) (이전: [DEC-108](../../../Decisions/EnemyMiniBoss01/DEC-108.md))

## 목적
기획 5-3 "근거리 공격과 가드": 근거리 공격(P05·P06·P08)은 가드로는 기회가 생기지 않고 패링으로만 기회를 만든다 — 패링(금) 주스킬 플레이어의 역할. 기획자 확인(2026-11-30): 가드로 받으면 **가드가 뚫리고 플레이어 경직 0.8초**. 피해는 개발자 지시로 임시 0. 기획서 5-3 문구는 아직 "피해 0, 가드가 즉시 풀림"이라 갱신 요청이 필요하다.

## 기존 동작
- DEC-084 ①: `StaminaDamage` 101로 가드 브레이크 — HP 피해 약간, 기력 0, 경직 0.8~3초(넘친 피해 비례).
- DEC-108 (2026-11-29): `bReleasesGuard` — HP·기력 0, 경직 없이 가드만 풀림 + 우클릭을 뗄 때까지 재가드 잠금. 이번에 대체.

## 설계
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:52` | `GuardBreakStun` (float 초, 기본 0). 0보다 크면 가드로 받았을 때 강제 가드 브레이크 + 이 시간 고정 경직 |
| `Scripts/Combat/Core/GuardReleaseRules.cs:5`·`:10` | `IsForcedGuardBreak` (값 > 0), `ResolveGuardedDamage` — 강제 가드 브레이크면 HP·기력 0, 아니면 기존 `ParryRules.ResolveGuard` |
| `Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs:97` → `Scripts/Gameplay/Combat/WeaponTrace.cs:65` `BeginWindow` → `Scripts/Gameplay/Combat/Hurtbox.cs:19` `FTraceHit.GuardBreakStun` | 판정 창의 값을 적중 정보로 전달 (선택 인자, 기본 0) |
| `Scripts/Gameplay/Player/PlayerCombatController.Incoming.cs:77-81` | 가드 결과 + 강제 가드 브레이크 → 기존 가드 브레이크와 같은 `EnterHitStun(..., GuardBreak)` (넉백 = 공격 넉백, 가드 브레이크 동작 유지) 를 고정 시간으로, `bGuardBroken`=true → `GuardBreak` 피드백 |
| `Scripts/Gameplay/Player/PlayerCombatController.cs:268` | 재가드 잠금 제거 — 누르고 있으면 Idle에서 가드 진입 (DEC-108 이전과 같음) |
| `Scripts/Networking/NetworkEnemy.cs:351` | 호스트 HP 피해도 `GuardReleaseRules.ResolveGuardedDamage` (메시지 변화 없음) |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | P05·P06·P08 `GuardBreakStun` 0.8, 나머지 0. `StaminaDamage` 0 유지 |

- 경직 0.8초 동안 다음 근거리 판정은 가드 상태가 아니므로 정상 피해 (기획 예외 그대로).
- 경직이 끝난 뒤 우클릭을 누르고 있으면 다시 가드된다 — 일반 가드 브레이크와 같다.
- 두 플레이어 동시 패링 → 각자 판정 (기존). 패링은 변화 없음.
- 다른 적도 데이터 값만 넣으면 같은 규칙을 쓴다 (DEC-027).

## 검증
- 컴파일 Error 0. EditMode 716/716 PASS (2026-11-30, 잠금 테스트 2개 삭제·1개 추가로 717 → 716).
- `Tests/EditMode/GuardReleaseRulesTests.cs` 3개: 강제 가드 브레이크는 피해·기력 0, 0이면 기존 식과 같음, `IsForcedGuardBreak`는 0보다 클 때만. 재가드 잠금 테스트 2개는 기능 제거로 삭제.
- `Tests/EditMode/EnemyWeakPointDataTests.cs` `MiniBoss01_CloseRangeAttacks_BreakGuardWithFixedStunNoDamage`: 근거리 3개만 0.8, 나머지 0, 패링·가드 가능, 기력 피해 0, 가드 시 HP·기력 0.
- **Play 1인 (2026-11-30, 개발자 지시 "AI가 실행")**: `LV_DEV_Gyeongbokgung`, 1인 호스트. 플레이어를 보스 앞 6m로 옮기고 컷씬은 `GameplayInputLock.RaiseSkipPressed`로 건너뜀. 입력 설정 `backgroundBehavior`·`editorInputBehaviorInPlayMode`를 실행 중 메모리에서만 IgnoreFocus·AllDeviceInputAlwaysGoesToGameView로 바꾸고 우클릭을 `QueueStateEvent(Mouse, MouseState.WithButton(Right))`로 계속 누른 상태로 주입(종료 후 원래 값 복원 확인). 판정은 `IncomingAttackJudged`·상태 전이 로그로 기록. 페이즈 2는 `ServerDebugDamage`(보스 HP 5800).

| 항목 | 관찰 | 판정 |
|---|---|---|
| P05 가드 | 7회: Guarded + 뚫림, 경직 0.79~0.80초 (예: 145.98 → 146.78), HP 그대로(100·76), 기력 그대로(0·16·48·64·100에서 모두) | PASS |
| P06 가드 | 4회: 같음 (HP 76·100 그대로) | PASS |
| P08 가드 (페이즈 2) | 3회: 같음, 경직 0.79초, HP 100 그대로 | PASS |
| 호스트 HP | 위 모든 회차 HP 변화 없음 (1인 호스트 = 호스트 계산 경로) | PASS |
| 경직 뒤 누르고 있으면 재가드 | 모든 회차 경직 끝 0.01초 뒤 Guard | PASS |
| 일반 공격 가드 (변경 없음) | P01·P02: 기력 소모(100 → 49 → 0), 모자라면 가드 브레이크·경직 0.8~1.26초(피해 비례)·넘친 피해 | PASS |
| 경직 중 다음 판정 | P01 연타 다음 타가 경직 중 들어오면 정상 피해(Hit) | PASS |
| 가드 불가 공격 | P07: 가드 중이어도 Hit, 51 피해 (기존 그대로) | PASS |
| 콘솔 | 게임 Error 0 (검증용 주입 코드의 첫 시도 예외만 있었음 — 아래), 씬 더티 없음, 입력 설정 원래 값 | PASS |

  - 검증 도구 메모: 버튼에 `QueueDeltaStateEvent`를 쓰면 "bitfield controls" 예외가 난다(첫 시도 실패). 그 사이 가드 없이 맞아 한 번 사망·재시작했다. 마우스 전체 상태 이벤트로 바꾼 뒤 정상.
  - 참고(기존 동작, 이번 변경과 무관): 가드 브레이크 경직 중 연타의 다음 타에 맞으면 경직이 피격 경직(0.2초)으로 다시 잡혀 짧아진다. 근거리 3개는 1타라 해당 없음.
  - NOT RUN: 근거리 패링(코드 경로 변경 없음, DEC-108 때 PASS), 화면 모습(가드 브레이크 동작·피드백이 어색하지 않은지), 2인.

## 위험·남은 것
- 피해 0은 임시 — 기획 확정 시 `ResolveGuardedDamage`만 고치면 된다.
- 플레이어 전투 코드(공용 `FTraceHit`·`BeginWindow` 인자 형식 변경)를 건드렸다 — 담당 팀원 고지.
- 기획서 5-3 문구 갱신 요청.
