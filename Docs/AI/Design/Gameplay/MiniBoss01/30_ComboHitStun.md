# 미니보스 1 §5.30. 연타 공격만 플레이어 피격 경직 0.2초
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-109](../../../Decisions/EnemyMiniBoss01/DEC-109.md)

## 목적
첫 타를 맞으면 연격 나머지가 확정으로 들어가던 문제를 없애, 연격 도중 회피·패링으로 빠져나갈 틈을 만든다 (기획 5-3 "타마다 따로 패링").

## 기존 동작
플레이어 피격 경직 0.45초(`DA_PlayerCombat.HitStunDuration`), 경직 중 입력 없음. P01 타 시작 0.10·0.46·0.83초(간격 0.36), P02 0.855·1.195·3.345초 → 경직이 끝나기 전에 다음 타가 와서 경직이 이어진다.

## 설계
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:54` | `HitStunOverride` (기본 0 = 플레이어 기본값) |
| `Scripts/Combat/Core/HitStunRules.cs` (신규) | `Resolve(공격 값, 플레이어 기본값)` — 공격 값 > 0이면 그 값 |
| `Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs:97` → `Scripts/Gameplay/Combat/WeaponTrace.cs` `BeginWindow` → `Scripts/Gameplay/Combat/Hurtbox.cs` `FTraceHit.HitStunOverride` | 판정 창의 값을 적중 정보로 전달 (선택 인자, 기본 0) |
| `Scripts/Gameplay/Player/PlayerCombatController.Incoming.cs:87` | 피격 경직 = `HitStunRules.Resolve(Hit.HitStunOverride, Config.HitStunDuration)` |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | P01·P02 `HitStunOverride` 0.2 |

- 가드 브레이크 경직·투사체·플레이어 무기는 그대로. 네트워크 메시지 변화 없음(경직은 맞은 플레이어 소유자에서만).

## 비교 테스트 (2026-11-29, 개발자 직접 조작, 코드 변경 전 실행 중 값)
보스는 P01·P02만, 공격마다 HP 100 초기화. 회피를 누른 경우만:

| 경직 | 공격 | 횟수 | 맞은 타 수 |
|---|---|---|---|
| 0.2초 | P01 | 12 | 1타 5 / 2타 6 / 3타 1 |
| 0.2초 | P02 | 7 | 0타 4 / 1타 2 / 2타 1 |
| 0초 | P01 | 16 | 1타 14 / 3타 2 |
| 0초 | P02 | 7 | 0타 1 / 1타 3 / 2타 3 |

(AI 자동 비교 영상은 키보드 입력 주입이 게임에 들어가지 않아 회피가 한 번도 나가지 않았음 — 무효. 회피 함수 직접 호출로 다시 찍은 기록: 0.45초 P01 3타 확정, 0.2초·0초 모두 첫 타 후 회피 성공.)

## 검증
- 컴파일 Error 0. EditMode 717/717 PASS.
- 추가 `Tests/EditMode/HitStunRulesTests.cs` 3개: 값 없으면 기본값, 값 있으면 그 값, 미니보스 1은 P01·P02만 0.2이고 경직이 1·2타 간격보다 짧음.
- Play NOT RUN (구현 후). 확인할 것: P01·P02 맞은 뒤 0.2초 경직, P05 등 다른 공격은 0.45초 그대로.

## P01 첫 타 예고 0.4초 (2026-11-29, 개발자 지시 "일단 0.4초로 넣어두자")
- 이전: 0.105초 — 기획 값이 아니라, 클립 `KillerDoll_AttackForward05`의 첫 휘두름(손 속도 정점 0.15초)에 등간격 3타를 맞춘 임시값이었다. 사람이 보고 반응할 수 없다.
- 지금: 타별 시작 0.40 · 0.83 · 0.98초 (휘두름 정점 0.50 · 0.90 · 1.02초에 맞춤, `MiniBoss01Data_MultiHitAttacks_HitWindowsMatchClipSwings` PASS). 빈틈 0.537초, 총 1.667초(클립 길이 그대로).
- 근거: 시각 반응 0.2~0.25초 + 회피 무적 시작 0.05초 + 여유 → 0.4초 이상. P08(0.5초)보다 조금 빨라 "가장 빠른 연격" 성격 유지.
- 주의: 2·3타 간격이 0.15초(2타 판정 창이 끝나자마자 3타)라 2타를 맞으면 3타도 사실상 확정이다. 1·2타 간격은 0.43초로 경직 0.2초보다 길어 빠져나갈 틈이 있다.
- 같은 문제: 돌진 P03(0.33초)·P04(0.25초) 예고도 짧다 — 회피로만 대응하는 공격이라 기획 확인 필요.

## 위험·남은 것
- 0.2초는 사람이 반응하기에 빠듯하다(P01 경직 뒤 다음 타까지 약 0.16초). 회피를 눌러도 P01 2타를 맞는 경우가 절반 정도였다.
- 0초 채택 시 "0 = 기본값" 규칙 변경 필요 (DEC-109 ③).
- 공용 판정 구조체·플레이어 피격 처리 변경 — 플레이어 담당 고지.
