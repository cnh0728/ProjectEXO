# 최종보스 2단계 — 판정 모양·관통 투사체·공격 중 조준·배율 제외

상태: implemented (2026-11-27), 컴파일 Error 0, EditMode 724/724 PASS (신규 7), Play NOT RUN. 결정: DEC-107.

## 목적
최종보스 행동의 판정(기획 7-3 행동 요약·행동 데이터)을 **공통 데이터 필드**로 표현한다. 기본값은 기존 동작(무기 궤적·단발 투사체)이라 미니보스 1·금군은 그대로다.

## 기획 → 데이터 대응 (`FEnemyAttackDefinition`)
| 기획 | 데이터 |
|---|---|
| 광역 FB_P07 (국무 중심 원형), 연격 1 4·5타 (주변 원형) | `HitShape = Circle`, `ShapeRadius` |
| 휘두르기 FB_P04, 돌진 뒤 휘두르기 (전방 넓은 부채꼴) | `HitShape = Cone`, `ShapeRadius`·`ShapeAngle`(전체 각도) |
| 내려찍기 FB_P03 (전방 직선) | `HitShape = Box`, `ShapeLength`·`ShapeWidth` |
| 꽃비 FB_P09 (경기장 전체, 3회) | `HitShape = Circle` + 큰 `ShapeRadius`(경기장을 덮는 값), `HitCount` 3 |
| 원거리 1 FB_P05 (폭 1.2m × 20m, 관통) | 투사체 + `bPierce`, `ProjectileRadius` 0.6, `ProjectileSpeed × ProjectileLifetime` = 20m |
| 원거리 2 FB_P06 (3발, 발마다 그 순간 타겟 조준) | 투사체 `HitCount` 3 + `bTurnsToTarget` (공격 중 보스가 타겟 쪽으로 돌고, 발사는 정면) |
| 꽃비는 공격력 ×1.3을 받지 않음 | `bIgnoresPhasePower` |
| 연격 1~3타는 무기 궤적, 4·5타는 원형 | 1단계 연결 공격(`bChainsToNext`)으로 두 항목을 잇는다 |

## 구현
- 모양 판정(순수 계산): `Assets/Scripts/Combat/Core/EnemyHitShapeRules.cs:20` `Contains` — 적 기준 수평 좌표, 맞는 쪽 몸 반지름만큼 넓힌다. 부채꼴은 몸 안쪽까지 붙은 상대를 각도와 관계없이 맞힌다. `:51` 겹침 검사 구 반지름.
- 판정 실행: `Assets/Scripts/Gameplay/Enemy/EnemyAreaStrike.cs:46` — 판정 구간(Active) 동안 매 프레임 구 겹침 → `Hurtbox`(적 팀·투사체 전용 제외) → 모양 안이면 타마다 한 번 `FTraceHit`를 보낸다. 무기 궤적과 같은 경로라 패링·가드·회피·넉백은 맞는 쪽이 기존 규칙대로 판정하고, 피해는 호스트가 계산한다.
- 재생 연결: `EnemyAttackPlayback.cs:107`(창 열기), `:126`(매 프레임). 무기 창과 모양 창은 `CloseWindow`에서 함께 닫는다.
- 관통 투사체: `Assets/Scripts/Gameplay/Combat/Projectile.cs:191` `PierceStep` — 이번 이동 구간에서 벽보다 앞에 있는 `Hurtbox`를 모두 치고, 벽·기둥(트리거가 아닌 충돌체)에 닿으면 멈춘다. 캐릭터 이동 충돌체(`CharacterController`)는 벽으로 보지 않는다(`:200`). 비관통 투사체는 기존 코드 그대로.
- 공격 중 조준: `EnemyBrain.FinalBoss.cs:55` (`FinalBossBrain.PlayingMotion`, DEC-113) — 호스트가 보스를 돌리고 회전은 동기화되므로, 모든 피어가 정면으로 쏘면 발마다 타겟을 노린다.
- 배율 제외: `NetworkEnemy.cs:340`.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| EditMode 전체 | PASS 724/724 |
| 신규 `EnemyHitShapeTests` 7개 (원·부채꼴·직사각형·여유 반지름·겹침 반지름·전 적 데이터 모양 크기 > 0·관통은 투사체만) | PASS |
| 실제 판정(원·부채꼴·직사각형 적중), 관통 2인 동시 피격, 기둥 막힘, 발마다 조준, 2인 | NOT RUN (Play 필요, 4단계 데이터 이후) |

## 남은 위험
- 모양 판정은 맞는 쪽 `Hurtbox` 콜라이더 중심으로 잰다. 몸이 큰 대상은 여유 반지름(0.35m)보다 더 걸쳐도 빠질 수 있다 → Play에서 확인.
- 꽃비 "왕과 문 주변 판정 없음": 왕은 `Hurtbox`가 없어 자동으로 제외되지만, **문 주변 제외는 구현하지 않았다**. 플레이어는 전투 중 구역에 갇혀 있어 영향이 적다고 판단. 필요하면 5단계에서 제외 영역을 더한다.
- 발마다 조준은 회전 속도(`RotationSpeedDegrees`)만큼만 돌아서, 발 사이 간격이 짧고 타겟이 빠르게 옆으로 돌면 덜 따라간다 (기획 의도 "피할 수 있는 조준"에 맞다고 판단).
