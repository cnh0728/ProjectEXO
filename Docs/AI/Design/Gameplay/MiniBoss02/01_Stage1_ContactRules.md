# 미니보스 2 1단계 — 공용 판정 규칙

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 결정: DEC-120
상태: implemented (2026-12-01), 컴파일 Error 0, EditMode 804/805 PASS (신규 14 전부 PASS, 실패 1건은 기존 `FinalBossDataTests.ActionClips_StayNearGround`), Play NOT RUN (보스 프리팹은 4단계).

## 목적
기획 6-3의 상모·소고 판정 규칙을 보스 공용 데이터와 규칙으로 만든다. 새 필드의 기본값은 기존 동작이라 미니보스 1·최종보스·금군은 그대로다.

## 기획 → 데이터 (`FEnemyAttackDefinition`)
| 기획 | 데이터 |
|---|---|
| 상모 끈·발에 판정, 끈 길이 3m·끝으로 갈수록 두꺼움 | `HitShape = Chain` + `ChainParts[] { Chain, Damage }`. 체인 본·굵기는 프리팹 `EnemyStrikeChain`(본 배열·뿌리/끝 반지름), 순서는 `EnemyAttackPlayback.StrikeChains` |
| 끈 1.2 / 발 1.5, 같은 순간 닿으면 큰 쪽 1회 | 부위별 `Damage`, `ChainContactRules.IsStronger` |
| 피해 쿨타임 1초, 끈과 발 공유, 다른 행동으로 이어짐 | `ContactCooldown` 1. 쿨타임 기록은 `EnemyChainStrike` 인스턴스(적 하나에 하나)에 두고 행동이 바뀌어도 지우지 않는다 |
| P01 마지막 1회만 패링 | `HitParryable[]` (길이 = 타수). 비어 있으면 `bParryable` |
| 가드 불가 행동의 첫 접촉은 막고 가드 풀림 | `bGuardBlocksFirstContact` (+ `bGuardable` 꺼짐) |
| P04 직후 P07 금지, 같은 행동 두 번 금지 | `BlocksNext[]` (Attacks 번호, 자기 번호 = 연속 금지) |

## 구현
- **접촉 번호**: 호스트는 공격 번호로 공격 데이터를 찾는다. 체인 공격은 `타수 × 접촉 칸 × 부위` 개의 번호를 잡고(`InstanceCount`, 접촉 칸 = ⌊Active / 쿨타임⌋ + 1), 접촉마다 `ChainContactRules.EncodeOffset`으로 다른 번호를 붙인다. 네트워크 메시지 형식은 바뀌지 않는다.
  - `Assets/Scripts/Combat/Core/ChainContactRules.cs`, `Assets/Scripts/Combat/Data/FEnemyCombatConfig.cs:60`~`:92`
  - 호스트 번호 예약: `Assets/Scripts/Networking/NetworkEnemy.Summon.cs:160`, 기억 용량 16 → 64 (`NetworkEnemy.cs:17`), 번호 → (공격, 첫 번호) `NetworkEnemy.cs:381`
- **체인 판정 실행**: `Assets/Scripts/Gameplay/Enemy/EnemyChainStrike.cs` — 판정 구간 동안 매 프레임 체인 구간마다 캡슐 겹침 → `Hurtbox`(적 팀·투사체 전용 제외) → 플레이어(Owner)별로 피해가 큰 부위 하나 → 쿨타임이 지났으면 `FTraceHit`. 연결: `EnemyAttackPlayback.cs:117`, `:141`.
- **타별 패링**: `EnemyAttackPlayback.cs:108`에서 타마다 값을 정해 무기 궤적·모양·투사체·체인에 넘긴다. 패링 불가 경고는 첫 타 기준(`EnemyUnparryableWarning.cs:35`). 호스트 검증도 타별(`NetworkEnemy.cs:336`~`:346`).
- **첫 접촉 가드**: `FTraceHit`에 `bGuardBlocksFirstContact`·`ContactGroup`(행동의 첫 번호) 추가(`Hurtbox.cs:21`). 맞는 쪽: 가드 중이고 이 행동에서 처음이면 가드로 판정 → 피해 0, 가드 풀림(`Idle`), 이 행동 번호 기록(`PlayerCombatController.Incoming.cs:66`, `:78`). 호스트: 피해자·행동별 1회만 인정, 그 외는 피격으로 바꿈(`NetworkEnemy.cs:342`, 전멸 초기화 때 비움 `NetworkEnemy.DeathReset.cs:203`). 규칙: `Combat/Core/GuardFirstContactRules.cs`.
- **금지 조합**: `IBossAttackOption.BlocksNext`(`BossRules.cs:20`), 가중치 0 처리 `BossAttackRules.cs:278`·`:286`. 테스트 대역 3개에 속성 추가.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | 804/805 PASS — 실패 1건 `FinalBossDataTests.ActionClips_StayNearGround`(최종보스 임시 클립, 기존, `FinalBoss/99_OpenIssues.md`) |
| 신규 `MiniBoss02ContactRulesTests` 14개 | PASS — 접촉 칸 수, 번호 왕복·중복 없음, 쿨타임, 큰 부위 우선, 첫 접촉 1회, 기본값 = 기존 동작, 마지막 타만 패링, 끈+발 번호 해석, 금지 조합·연속 금지, 실제 캡슐 겹침으로 1초 뒤 새 번호로 재타격·다른 행동으로 쿨타임 유지·끈+발 동시 = 발 1회·체인 밖 미적중 |
| Play | NOT RUN — 보스 프리팹이 없다(4단계). |

## 남은 위험 / 미확정
- 체인 구간은 두 끝 중 큰 반지름 캡슐로 본다(`EnemyStrikeChain.cs` shortcut). 본 간격만큼 조금 넓다.
- 첫 접촉으로 가드가 풀린 뒤 가드 버튼을 계속 누르고 있으면 다시 가드 자세가 될 수 있지만, 같은 행동의 이후 접촉은 피격으로 처리된다(기획 "이후 접촉은 정상 피해").
- 첫 접촉 막기는 피드백에 "가드 풀림"으로 보고된다(`bGuardBroken`). 가드 브레이크 소리·연출이 나는지 Play로 확인.
- 체인 굵기(반지름)는 모델 모양에 맞추는 값이라 피격 캡슐처럼 프리팹에 둔다 (DEC-027 "컴포넌트 인라인 설정 금지"의 예외로 기록, DEC-120).
