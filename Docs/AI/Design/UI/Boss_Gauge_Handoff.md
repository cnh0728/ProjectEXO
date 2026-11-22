# 보스 게이지 UI — 팀원 인수인계

상태: **HP 바 구현됨 (2026-11-22, DEC-091 → `Boss_HealthBar.md`)** · 태세(그로기) 게이지는 대기 · 작성 2026-11-22
관련: `Design/Gameplay/Enemy_MiniBoss01.md` §3 7단계, `Design/UI/Combat_HUD.md`, DEC-083(표식 UI)

## 1. 할 일
화면 **하단 가운데에 고정**된 보스 게이지(이름·HP·그로기 게이지). 적 머리 위 HP 바(`EnemyHealthBarLayer`)와는 별개다.

## 2. 읽을 값 (모두 `NetworkEnemy`, 호스트가 쓰고 모든 피어가 읽기만)
| 표시 | 값 | 최대값 |
|---|---|---|
| HP | `Health.Value` | `Config.MaxHealth` |
| 그로기(태세) 게이지 | `Posture.Value` (0이 되면 그로기) | `Config.MaxPosture` (`Config.bUsesPosture`가 false면 게이지 없음) |
| 상태 | `State` (`EEnemyState`: `PreFight` 전투 전 · `Intro` 컷씬 · `Normal` · `Groggy` · `PhaseChange` 페이즈 전환 · `Dead`) | — |
| 연계 표식 | `bHasMark`, `MarkOwner.Value`, `MarkRemainingSeconds` | `MarkDuration` |

- 보스 판별: `Config.bUsesBossRules` (미니보스 1). 훈련 보스는 `bUsesPosture`만 켜져 있다. 일반몹은 `Config.bUsesMobRules`.
- 적 목록: `NetworkEnemy.Registry` (스폰·디스폰 때 갱신, `FindObjectsByType` 폴링 금지 — DEC-021 ⑤).
- 값은 `OnValueChanged`로 받거나 매 프레임 읽어도 된다 (HUD 다른 부분은 매 프레임 읽는다).

## 3. 표시 규칙 (기획 미확정 — 개발자·기획 확인 필요)
- 언제 보일지: 제안 — `State`가 `PreFight`·`Intro`·`Dead`가 아닐 때(전투 중). 컷씬 중에는 `CinematicScreen.bActive`이면 HUD 전체가 이미 숨는다.
- 이름 문자열: 지금 데이터에 보스 이름 필드가 없다. 넣으려면 `FEnemyCombatConfig`에 필드 추가(데이터 형식 변경 — 승인 사항).
- 그로기 게이지는 연계 완성으로만 줄어든다(미니보스 1, DEC-067). 그로기 중 표시(깜빡임 등)는 기획 확인.

## 4. 넣을 자리·지켜야 할 것
- 코드: `Assets/Scripts/Networking/Hud/` — `CombatHud`가 코드로 위젯을 만드는 방식(`HudWidgets`, `HudGauge`)을 따르면 배칭·도메인 리로드 처리가 같이 된다 (`Combat_HUD.md`, `UI_Batching.md`).
- **화면 위치**: 연계 표식 표시(`CoopMarkIndicator`)가 하단 가운데 170px 높이에 있다. 보스 게이지는 그 아래(대략 하단 40~130px)에 두거나, 겹치면 `CombatHud.MarkBottomOffset`을 올린다.
- 수치·색·위치는 인스펙터 값으로 (DEC-027), 코드 주석 금지 (DEC-077), 네트워크 메시지 추가 불필요 — 위 값이 이미 동기화된다.
- 스프라이트를 쓰면 아틀라스는 `UI_Batching.md` 규칙대로.

## 5. 검증
EditMode 전체 PASS, Play는 1인 호스트로 미니보스 1 전투(HP·그로기·페이즈 전환 표시)와 2인(클라이언트에서도 같은 값)을 확인한다.
