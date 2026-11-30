# 미니보스 1 §5.31. 6단계 — 물러나기 M01 · 도약 M02
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-111](../../../Decisions/EnemyMiniBoss01/DEC-111.md)

## 목적
기획 5-3(11/27판)의 이동 행동 두 가지를 넣는다. 2인에서도 호스트 화면과 게스트 화면이 같아야 한다.
- **M01 물러나기:** 대상이 1m 안이면 근접 공격 후보에 들어간다(가중치는 다른 근접 공격과 같음). JumpInPlace를 재생하며 0.6초 동안 2m 뒤로 물러난다. 판정 없음, 무적 없음, 쿨다운 8초, 1·2페이즈.
- **M02 도약:** 공격을 고를 때 대상이 5m 밖이고 쿨다운 10초가 끝났으면 40% 확률로 도약하고, 아니면 추격한다. JumpForward를 재생하며 대상 1m 앞에 착지한다. 착지 판정 없음. 전투 첫 공격과 2페이즈 첫 공격 대기 중에는 쓰지 않는다.

## 기존 동작
보스 행동은 모두 "공격"이었다. 피해 없는 이동 행동, 공격별 쿨다운, 확률 조건이 없었다.

## 설계
이동 행동을 공격 목록(`DA_Enemy_MiniBoss01.Attacks`)의 항목으로 넣는다(`bIsMove`). 따로 두면 고르기·네트워크·애니메이션 경로를 새로 만들어야 한다. 항목으로 넣으면 기존 경로를 그대로 쓴다.
1. 호스트 `BossRules.TickAttack`가 거리·쿨다운·확률로 고른다.
2. `PlayAttackRpc(ClientsAndHost)`가 모든 쪽에서 `EnemyAttackPlayback`을 재생한다.
3. 애니메이터 트리거(Attack8·Attack9)는 NetworkAnimator가 전달한다.
4. 위치는 서버 권한 NetworkTransform이 전달한다.

이동은 호스트만 한다. 이동 행동은 어느 쪽에서도 판정 창을 열지 않는다.

| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Core/BossRules.cs:12-14` | `IBossAttackOption`에 `Cooldown`·`Chance` 추가 |
| `Scripts/Combat/Core/BossRuleState.cs:39-59` | `BossRuleState`에 공격별 다시 쓸 수 있는 시각(`GetReadyTime`)을 두고 `Reset`에서 지운다. 최종보스 행동 쿨타임도 같은 배열을 쓴다 (2026-11-30 병합 정리) |
| `Scripts/Combat/Core/BossAttackRules.cs:181-205`, `:263` | `SelectWithChance`·`PassesChance`, 가중치 계산 `EffectiveWeight`: 쿨다운 중인 항목은 가중치 0. 고른 항목이 확률에 실패하면 그 항목을 쿨다운 동안 잠그고 한 번 더 고른다(그것도 실패하면 이번 판단은 추격) |
| `Scripts/Combat/Core/BossAttackRules.cs:165`, `BossRules.Actions.cs:29` | `CommitAttack` → `StartCooldown`: 쿨다운이 있는 항목은 쓰면 다시 쓸 수 있는 시각을 기록 |
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:66-100` | `bIsMove`·`Cooldown`·`Chance`·`MoveCurve`(경과 초 → 진행도 0~1)·`MoveDistance`·`bMoveToTarget`·`MoveTargetGap`·`bMoveAway`, `GetMoveProgress`·`ResolveMoveDistance` |
| `Scripts/Gameplay/Enemy/EnemyBrain.BossMove.cs` (새 파일, partial) | 시작 때 방향·총 거리를 정해 두고, 매 프레임 `진행도 차 × 총 거리`만큼 옮긴다. 기존 `Arena.ClampMotion` → `CharacterController.Move`를 지나므로 구역 경계·벽·기둥에서 멈춘다 |
| `Scripts/Gameplay/Enemy/EnemyBrain.MiniBoss01.cs:14`, `:19` (`MiniBoss01Brain`, 2026-11-30 DEC-113 이동) | 재생 중 이동 행동이면 `BossMoveMotion`, 고를 때 `BeginBossMove`. 보스 경로만 바뀌고 금군 경로는 그대로 |
| `Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs:85` | 이동 행동은 판정 창을 열지 않는다 (호스트·게스트 모두) |
| `Animation/Enemy/AC_Enemy_MiniBoss01.controller` | 트리거·상태 Attack8(KillerDoll_JumpInPlace), Attack9(A_MiniBoss01_Leap). 설정은 Attack7과 같음(ActionSpeed, Any State 0.05초, Locomotion으로 0.95/0.1) |
| `Art/Animation/MiniBoss_01/A_MiniBoss01_Leap.anim` (새 파일) | KillerDoll_JumpForward 복제본. 수평 이동을 포즈에 굽지 않음(`loopBlendPositionXZ` false). 외부 팩 클립은 고치지 않음 (DEC-074) |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | 공격 9·10번 `MB1_M01`·`MB1_M02` (아래 표) |
| `Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset` | 연출 칸 2개 추가(비어 있음, 공격 수와 맞춤) |

| 항목 | MB1_M01 | MB1_M02 |
|---|---|---|
| 트리거 / 클립 | Attack8 / KillerDoll_JumpInPlace (1.667초) | Attack9 / A_MiniBoss01_Leap (2.5초) |
| 거리 | 0 ~ 1m | 5m ~ (상한 없음, 1000) |
| 쿨다운 / 확률 | 8초 / 100% | 10초 / 40% |
| 첫 공격 제외 | 아니오 | 예 |
| 이동 | 뒤로 2m, 0.40→1.00초 직선 | 대상 − 1m, 클립 루트 Z 이동을 0~1로 바꾼 곡선 (0~2.125초) |
| 피해·넉백·경직 | 0 | 0 |

- 진행도는 클립 시간에 맞췄다(동작 속도 1배 = 클립 길이 = 행동 시간). 도약 곡선은 클립의 앞으로 나가는 양과 같으므로 발이 미끄러지지 않는다.
- 도약 거리는 시작 때 정한다. 도약 중에 대상이 쓰러지거나 나가도 원래 착지 지점으로 간다(기획 5-3 예외).
- 착지 지점이 벽·기둥·구역 경계에 막히면 막힌 곳 바로 앞에서 멈춘다. 기획의 [TBD: 개발] 항목은 이 동작으로 처리했다.

## 검증
- 컴파일 Error 0. EditMode **723/723 PASS** (2026-11-30).
- 기존 테스트 수정: `BossRulesTests` 공격 수 8 → 10, 1m 근접 후보에 8번 추가, 칼 닿는 거리 검사에서 이동 행동 제외.
- 새 테스트 `Tests/EditMode/BossMoveRulesTests.cs` 7개: 쿨다운 동안 다시 안 고름, 확률 실패 시 쿨다운 동안 잠김, 도약은 첫 공격으로 안 씀, Reset이 쿨다운을 지움, 이동 거리 계산, M01·M02 데이터가 기획 값과 같음, 도약 곡선이 클립 루트 이동과 같음(±0.05)·뒤로 가지 않음·복제 클립이 프로젝트 폴더에 있고 수평 이동을 굽지 않음.
- **Play 2인 (2026-11-30, 개발자 지시 "AI가 실행")**: `LV_DEV_Gyeongbokgung`, MPPM Player 2(`AutoJoin`). 컷씬은 `GameplayInputLock.RaiseSkipPressed`로 건너뛰었다. 호스트가 행동이 끝날 때마다 대상 플레이어를 `ServerRespawnAt`으로 옮기고(M01은 0.8m, M02는 구역 안 8m), HP 70 미만이면 100으로 되돌렸다.

| 항목 | 관찰 | 판정 |
|---|---|---|
| M01 선택 | 0.8m에서 근접 공격 6회 중 1회 M01 (나머지 P02·P05·P06) | PASS |
| M01 이동 | +0.41초 0.04m → +0.62초 0.73m → +1.05초 2.00m, 끝에서 1.97m (0.4~1.0초 사이 2m) | PASS |
| M01 피해 | 대상 HP 100 유지 | PASS |
| M02 선택 | 대상 6.89m에서 선택, 착지 판정 없음 | PASS |
| M02 이동 | 2.5초 동안 5.86m, 착지 후 대상까지 1.03m. 1.87초 이후 이동 없음 | PASS |
| M02 경계 | 대상이 구역 밖(5.42m)일 때 도약했고 보스는 구역 경계에 막혀 0.01m만 이동(경계에서 멈춤 동작 확인) | PASS (테스트 배치 실수로 확인됨) |
| 트리거 동기화 | Attack8·9는 Attack0~7과 같은 NetworkAnimator 트리거 메시지로 간다. 프리팹 파라미터 목록에 없는 파라미터는 기본 동기화(NGO `NetworkAnimator` 코드 확인) — 프리팹 변경 불필요 | 코드 확인 |
| 콘솔 / 씬 | 호스트 Error 0, 종료 후 씬 3개 더티 없음, Player 2 비활성화 | PASS |

- **게스트 화면 — 개발자 확인 (2026-11-30):** 2인 Play에서 호스트가 대상 플레이어를 구역 안 8m에 두고 도약을 직접 시작시키는 시연을 반복(1차 35회 착지 0.99~1.07m, 2차 4회 — 그중 1회는 보스가 스스로 고른 도약, 9.68m 이동 후 1.03m). 개발자가 Player 2 창을 보고 "확인했습니다". 콘솔 Error 0, 씬 더티 없음. 1차 시연 직후 다시 켜다가 Unity가 GPU 오류(D3D12 887a0005)로 꺼짐 — 같은 날 두 번, 둘 다 에디터 2개가 동시에 그릴 때(원인 미확인).
- **물러나기 시연 — 개발자 확인 (2026-11-30, 1인 호스트, 개발자 지시 "1인으로"):** 대상을 보스 0.8m 앞(구역 가운데 반대쪽)에 두고 물러나기를 직접 시작시켜 24회 반복. 매번 1.97~1.98m 후퇴, 끝난 뒤 대상까지 2.77~2.78m, HP 100 유지. 개발자 "다 봤습니다". 콘솔 Error 0, 씬·데이터 변경 없음.
- (이전 기록) **NOT RUN — 게스트 화면:** 게스트 에디터(MPPM 클론)가 MCP에 연결되지 않아, 게스트 쪽 애니메이터 상태와 보스 위치를 직접 기록하지 못했다. 개발자가 게스트 창에서 확인해야 한다: 물러나기·도약 동작이 재생되는지, 보스가 호스트와 같은 위치에 착지하는지, 끊기거나 순간이동하지 않는지.
- NOT RUN: 2페이즈 첫 공격 대기 중 도약 미사용(규칙 테스트로만 확인), 도약 중 대상 쓰러짐·접속 끊김, 기둥에 막힐 때의 화면 모습.

## 관찰 (수정하지 않음)
- [2026-11-30 개발자 확인] 개발자 플레이에서도 도약이 거의 안 나옴("걍 따라오지 도약을 볼 만한 일이 안생기는데"). 판단 구조 설명 후 개발자 결정: "기획대로 가죠" — 코드 변경 없음. 대기가 끝난 뒤에는 추격 중에도 매 프레임 판단하므로 기획의 "5m 밖이면 40% 도약, 아니면 추격"과 같다. 남은 선택지(실패 시 재시도 간격 단축, 5m·40% 조정)는 기획자 확인 사항으로 둔다.
- 도약은 실제로 잘 안 나온다. 공격이 끝난 뒤 다음 판단까지 0.7~1.2초 동안 보스가 4.5m/s로 쫓아가서, 판단 시점에는 대부분 5m 안(돌진 범위)이 된다. 66초 동안 8m에 둔 대상에게 도약 1회였다. 기획 의도보다 드물면 판단 시점이나 거리 기준을 조정해야 한다.
- M01·M02도 행동 1회로 세므로 타겟 전환(3회)과 등 뒤 피격 예약을 소모한다.

## 위험·남은 것
- 확률 실패 시 쿨다운 동안 잠그는 것은 해석이다. 기획은 "40% 확률로 도약, 아니면 추격"만 정한다. 잠그지 않으면 매 프레임 다시 굴려 사실상 100%가 된다.
- 도약 거리 상한이 없다(구역 안이면 어디서든 대상 1m 앞까지).
- 임시 아트: 물러나기·도약 클립은 KillerDoll 팩 동작이다. 정식 모델이 오면 클립과 도약 곡선을 다시 만든다(`MiniBoss01LeapClip_HasHorizontalTravel_AndCurveFollowsIt`가 어긋남을 잡는다).
