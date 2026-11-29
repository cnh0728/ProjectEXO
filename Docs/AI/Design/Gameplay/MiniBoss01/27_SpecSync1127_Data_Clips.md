# 미니보스 1 §5.27. 기획 11/27판 반영 — 수치·클립 (1·2단계)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-106](../../../Decisions/EnemyMiniBoss01/DEC-106.md)

## 목적
기획 "몬스터 기획안" 5-3·5-4(11/27)의 거리·속도·간격·판정 길이와 지정 애니메이션 클립으로, 예전 임시 데이터와 임시 클립(Hero 검·쌍검)을 바꾼다. 3단계(근거리 가드 처리)·4단계(막타 끄기)와 클립 이동·발/몸통 판정·R04/R05·M01/M02는 이 문서 범위 밖이다.

## 1단계 — 수치 (`DA_Enemy_MiniBoss01`, `PF_Enemy_MiniBoss01`)
| 항목 | 이전 | 지금 |
|---|---|---|
| 근접 공격 거리 (P01·P02·P05·P06·P08) | 0~2.5 | 0~1.5 |
| 돌진 거리 (P03·P04·P07) | 2.5~5 | 1.5~4 |
| `MoveSpeed` (추적) | 4.5 | 6 |
| `Boss.WalkWithinRange` · `EntryLungeRange` | 5 · 5 | 4 · 4 |
| `Boss.AttackInterval` | 0.7~1.2 | 0.4~1 |
| `StopDistance` | 1.8 | 1.2 |
| `WeaponTrace.BladeLength` (프리팹) | 2.2 | 2.5 |
| `WeakPoint.Bones` | 본 22개 | LeftFoot, RightFoot |
| `UnparryableWarningSprite` | T_FX_UnparryableWarning | 없음 (기획 3-1·3-5) |
| P04 `TraceLength` | 0 | 1.3 (몸통 충돌 대신 몸 앞 짧은 판정 — 임시) |

## 2단계 — 클립 (`AC_Enemy_MiniBoss01`)
| 행동 | 트리거 | 클립 |
|---|---|---|
| P01 연격 1 | Attack5 | KillerDoll_AttackForward05 |
| P02 연격 2 | Attack6 | `A_MiniBoss01_P02_Combo` (AF02 + AF03 앞 1.43초, 0.1초 겹침, 3.5초) |
| P03 돌진 1 | Attack4 | KillerDoll_AttackForwardHandStandKicks02 |
| P04 돌진 2 | Attack2 | KillerDoll_DodgeForward |
| P05 근거리 1 | Attack0 | KillerDoll_AttackForward01 |
| P06 근거리 2 | Attack1 | KillerDoll_AttackInPlace01 |
| P07 돌진 3 | Attack3 | KillerDoll_AttackForward06 |
| P08 근거리 3 | **Attack7 (신규)** | KillerDoll_AttackInPlace03 |
| 그로기 | bGroggy | `A_MiniBoss01_Groggy` (Death02 + IdleDeath02RiseUp, 4.67초, 상태 속도 1.167 → 4초) |
| 페이즈 전환 | **bPhaseChange (신규)** | `A_MiniBoss01_PhaseChange` (IdleCurtsy 1.0~4.25초 인사 구간, 상태 속도 1.617 → 2초) |
| 사망 | Death | `A_MiniBoss01_Death01` (Death01 복제, 반복 없음, 1.87초) |
| 걷기 / 추적 | Speed | WalkForward01 ×1.64 (경계 2/6) / RunForward01 ×1.13 — 배율은 키 3.6m 실측(`EnemyBodyScaleTool.MeasureWalkClipSpeed`), 떨림 검사 삭제 (DEC-106 ⑥) |

- 새 `.anim`은 원본 팩을 고치지 않고 커브를 샘플링해 `Assets/Art/Animation/MiniBoss_01/`에 만들었다(DEC-074).
- `bPhaseChange`: `EnemyAnimatorDriver.SetPhaseChange` — 파라미터가 없는 컨트롤러는 건너뛴다(`bPreFight`와 같은 방식). `NetworkEnemy.ApplyStatePresentation`에서 상태가 `PhaseChange`일 때 켠다.
- 막타 컷씬 길이 `DA_BossFinisher_MiniBoss01.PostImpactSeconds` 2 → 1.867 (사망 클립 길이와 같아야 함, `BossFinisherTests`).

## 공격 시간 (임시 측정값)
클립을 1배속으로 재생하도록 총 시간 = 클립 길이. 타격 시점은 손 속도 정점(EditMode 검사와 같은 방식)으로 잡았다. 기획 `[TBD]` — 기획자에게 전달할 값.

| 행동 | 예고 | 판정(타당) | 간격 | 빈틈 | 총 |
|---|---|---|---|---|---|
| P01 | ~~0.105~~ → 타별 시작 0.40 · 0.83 · 0.98 (`HitStartTimes`, 2026-11-29 개발자 지시 "첫 타 예고 0.4초") | 0.15 ×3 | – | 0.537 | 1.667 |
| P02 | 타별 시작 0.855 · 1.195 · 3.345 (`HitStartTimes`) | 0.15 ×3 | – | 0.005 | 3.5 |
| P03 | 0.33 | 2.27 | – | 0.733 | 3.333 |
| P04 | 0.25 | 0.9 | – | 0.183 | 1.333 |
| P05 | 0.7 | 0.2 | – | 1.1 | 2.0 |
| P06 | 1.0 | 0.2 | – | 0.467 | 1.667 |
| P07 | 0.4 | 0.7 | – | 0.733 | 1.833 |
| P08 | 0.5 | 0.15 | – | 0.683 | 1.333 |

## 타별 판정 시작 시각 (공용, DEC-106 ⑦)
- `FEnemyAttackDefinition.HitStartTimes`(공격 시작 기준, 초). 길이 = 타수일 때만 쓰고, 아니면 `Windup + 타 번호 × (Active + HitInterval)`.
- `StrikeStart`(첫 타 시작)·`GetHitStart(타)`·`GetHitAt(경과 시간)`을 정의에 두고 `StrikeDuration`·`TotalDuration`도 이걸로 계산한다: `Scripts/Combat/Data/FEnemyCombatConfig.cs`.
- `EnemyAttackPlayback.Tick`이 판정 창을 고를 때 이 함수를 쓴다. 타 인스턴스 ID(기본 + 타 번호)·마지막 타 넉백·돌진 구간은 그대로다.

## 검증
- 컴파일 Error 0.
- EditMode 702/702 PASS.
- 테스트 기대값 갱신: `BossRulesTests`(거리·속도·간격·멈춤 거리·예고 이미지 없음, 휘두름 검사는 `GetHitStart` 사용), `BossFinisherTests`(사망 클립 Death01), `EnemyAttackDataTests`(보스 규칙 적은 예고 이미지 검사 제외).
- 추가 3개 (`EnemyAttackDataTests`): 빈 배열 = 기존 공식, 배열 값으로 타 시각 결정, 모든 DA의 배열 길이·오름차순·겹침 없음.
- 삭제 1개: `BossRulesTests.MiniBoss01Controller_LocomotionClips_HeadJitterBelowLimit` (DEC-106 ⑥, 개발자 지시).
### Play 확인 (2026-11-29, 개발자 지시 "너도 해보세요. 2인테스트도", AI 실행)
방법: `LV_DEV_Gyeongbokgung`. 플레이어는 입력 없이 서 있고 호스트가 `ServerRespawnAt`으로 위치만 옮겼다(HP 50 미만이면 100으로 되돌림). 페이즈는 `ServerDebugDamage`로 HP 5900, 그로기는 규칙 상태를 직접 그로기로, 사망은 `ServerDebugKill`. 2인은 MPPM Player 2(`AutoJoin`)를 켜고 게스트를 꽃자리 위에, 호스트를 6.5m 밖에 두었다. 게스트 에디터에서는 보스 애니메이터 상태·클립을 따로 기록했다.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 전투 시작·이동 (1인) | 인트로 뒤 5.07m에서 시작, 4m 밖 6.0m/s → 4m 안 걷기 2.0m/s, 1.19m에서 정지 | PASS |
| 근접 선택 (1인) | 1.49m 첫 공격 P05, 1.2m에서 P01·P02·P05 | PASS |
| 돌진 선택 (1인) | 3m 유지 → P03·P04만, 피해 51, 1.17~1.20m 앞에서 정지. 8m→3m 이동 순간 간격 무시 돌진(N12) | PASS |
| 공격 사이 간격 (1인) | 0.47~0.65초 | PASS |
| P01·P02 타 시점 (1인) | P01 0.10·0.46·0.83초, P02 0.86·1.19·3.33초 (`HitStartTimes`대로) | PASS |
| 페이즈 전환 (1인·2인) | `PhaseChange` 2.01초, 애니메이터 PhaseChange ×1.62, 첫 공격 P07, 피해 ×1.3 (P07 66.3·P01 31.2·P02 33.15·P05·P06 37.05·P08 40.17) | PASS |
| 그로기 (1인·2인) | 4.01초, Groggy ×1.17 | PASS |
| 사망 (1인·2인) | `Dead` → Groggy(막타 유지) → Death(`A_MiniBoss01_Death01`) | PASS |
| 무대 타겟 (2인) | 게스트가 꽃자리 위인 동안 연속 13회 + 페이즈 2 이후 전부 게스트 공격, 호스트 피격 0 | PASS |
| 게스트 쪽 피격 판정 (2인) | P01·P02(3타 포함)·P05·P06·P07·P08 게스트 판정으로 적중 | PASS |
| 게스트 애니메이터 동기화 (2인) | Attack0·1·3·5·6·7, PhaseChange(A_MiniBoss01_PhaseChange ×1.62), Groggy ×1.17, Death(A_MiniBoss01_Death01) | PASS |
| 콘솔 | 게스트 Error 0. 호스트 Error 1건 "Receive queue is full ... (128)" (전송 계층, Player 2 실행 직후 — 이번 변경과 무관해 보임, 추측) | 주의 |

**관찰 (미수정)**
- ~~2인에서 보스가 게스트에게 점점 붙어 0.4m까지 들어갔다~~ → **테스트 방식 탓으로 확인 (2026-11-29 재실행, 개발자 지시 "원인 조사", AI 실행 2인).** A(게스트를 한 번만 세워 둠): 보스는 매번 1.19~1.20m에서 멈춤, 더 붙지 않음. B(공격이 끝날 때마다 게스트를 고정 지점으로 순간이동): 보스 이동량은 구간마다 0.00~0.07m뿐이고, 거리가 줄어든 순간은 모두 순간이동(0.96m) 직후였다. 넉백으로 밀린 게스트 쪽으로 보스가 조금 다가간 뒤, 게스트를 원래 지점(이제 보스 몸 안쪽)으로 되돌려 놓아 0.23m까지 겹친 것. 게임 코드 문제 아님.
- (새로 봄) 타겟이 아닌 플레이어가 보스와 타겟 사이 일직선에 서 있으면, 보스가 그 몸에 막혀 9m 떨어진 채 40초 넘게 멈췄다. 보스 이동은 경로를 돌아가지 않는다(내비 메시가 없으면 직선). 테스트에서는 호스트를 그 자리에 계속 붙잡아 둔 탓이지만, 실제 플레이에서도 한 명이 길을 막고 서 있으면 생길 수 있다(추측) — 이번 변경 전부터 있던 동작.
- 돌진 몇 회가 플레이어를 지나쳐 8m 떨어진 곳에서 끝났다. 플레이어를 보스 뒤·옆으로 순간 이동시킨 직후 바로 돌진한 경우라 테스트 방식 탓으로 보인다(추측). 실제 조작에서는 개발자 Play로 확인.
- 인트로가 끝나는 순간 첫 공격(P06)이 방향을 맞추기 전에 나가 빗나갔다 (2인 1회).
- 그로기 진입 0.33초 뒤 게스트 쪽 판정으로 P08 피해가 1회 들어왔다 — 그로기로 끊긴 공격의 클라이언트 판정이 늦게 도착한 경우. 이번 변경 전부터 있던 동작으로 보임(추측).

**NOT RUN**: 패링·가드(근거리 가드 처리는 3단계), 실제 입력으로 회피, 화면 모습(떨림·클립 깨짐 — "격함" P03·P06·P08), 약점 발목 점등(활을 든 플레이어가 없어 주기가 돌지 않음), 타겟 주기 전환(꽃자리 밖 2인), 연계로 태세 감소.

## 위험·남은 것
- P01 예고 0.105초는 클립 첫 휘두름이 0.15초라 패링하기 매우 짧다 — 기획 확인 필요.
- 애니메이터 트리거·불 파라미터가 하나씩 늘었다. NetworkAnimator(서버 권한) 동기화는 Play 2인에서 확인해야 한다.
- 걷기·추적 중 머리·상체가 떨려 보일 수 있다 (기획 클립 선택, 검사 없음).
- P02는 3타가 클립 끝에 붙어 빈틈이 0.005초다 — 다음 행동까지는 공격 사이 간격(0.4~1초)만 남는다.
- 꽃자리 위 추적 클립(RunForward03)·클립 이동 거리·발/몸통 판정은 다음 계획.
